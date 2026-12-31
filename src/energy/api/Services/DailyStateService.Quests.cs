using BeOk.Energy.Api.Contracts;
using BeOk.Energy.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Services;

public sealed partial class DailyStateService
{
    private IQueryable<PersonalQuest> Quests() => db.Set<PersonalQuest>().Where(x => x.OwnerId == user.UserId);

    private Task<User> Owner(CancellationToken token) => db.Users.SingleAsync(x => x.Id == user.UserId, token);

    private async Task<ProgressView> Progress(DateOnly day, CancellationToken token)
    {
        var owner = await Owner(token);
        var days = await Mine().AsNoTracking().Where(x => x.Day <= day)
            .Select(x => new { x.Day, x.Experience, Rated = x.Mood != null && x.Energy != null }).ToListAsync(token);
        var quests = await Quests().AsNoTracking().OrderByDescending(x => x.Pinned).ThenBy(x => x.Due)
            .ThenBy(x => x.Id).ToListAsync(token);
        var completed = quests.Where(x => x.CompletedDay <= day).ToArray();
        int Since(DateOnly start) => days.Where(x => x.Day >= start).Sum(x => x.Experience)
            + completed.Where(x => x.CompletedDay >= start).Sum(x => x.Reward);
        var total = Since(DateOnly.MinValue);
        var level = Progression.Level(total, days.Any(x => x.Rated), owner.HighestLevel);
        var saved = await db.Users.Where(u => u.Id == owner.Id).Select(u => new SavedSections(
            db.EnergyEvents.Any(x => x.OwnerId == u.Id),
            db.RecoveryPlans.Any(x => x.OwnerId == u.Id),
            db.Set<Assessment>().Any(x => x.OwnerId == u.Id),
            db.Set<Bat12Assessment>().Any(x => x.OwnerId == u.Id),
            db.RecoveryCheckIns.Any(x => x.OwnerId == u.Id))).SingleAsync(token);
        return new(owner.ProgressRevision, level, Since(day), total, Since(day.AddDays(-6)),
            Progression.Thresholds, Progression.Rewards, Progression.PeriodLevels, saved,
            quests.Select(x => new QuestView(x.Id, x.Title, x.Gift, x.Period, x.Due, x.Pinned,
                x.RepeatMask, x.Cancelled, x.CompletedAt, x.ReceivedAt, x.Reminder, x.CompletedDay, x.Reward,
                x.SourceId, x.Occurrence, x.PlanId, x.StepKey, x.PreviousId, x.Rating)).ToArray(),
            completed.Any(x => x.CompletedDay == day.AddDays(-1)),
            days.Any(x => x.Day == day.AddDays(-1) && x.Experience > 0), owner.RestDays);
    }

    private async Task RepeatToday(DateOnly day, TimeZoneInfo tz, CancellationToken token)
    {
        var bit = 1 << (int)day.DayOfWeek;
        var templates = await Quests().Where(x => !x.Cancelled && (x.RepeatMask & bit) != 0).ToListAsync(token);
        foreach (var source in templates)
        {
            db.Add(new PersonalQuest
            {
                OwnerId = user.UserId,
                Title = source.Title,
                Gift = source.Gift,
                Due = day,
                SourceId = source.Id,
                Occurrence = day,
                PlanId = source.PlanId,
                StepKey = source.StepKey,
                Zone = tz.Id
            });
        }
    }

    public async Task<DayResult> ChangeQuest(TimeZoneInfo tz, QuestCommand cmd, CancellationToken token)
    {
        var now = _clock.GetUtcNow();
        var day = DeviceCalendar.Day(now, tz);
        var owner = await Owner(token);
        if (cmd.Day != day || owner.ProgressRevision != cmd.Revision)
        {
            return Stale();
        }

        var before = await Progress(day, token);
        if (before.Level < 3)
        {
            return new(null, "Личные цели доступны с третьего уровня.");
        }

        if (cmd.Action == "rest")
        {
            if (before.Level < 5 || cmd.RepeatMask is < 0 or > 127)
            {
                return new(null, "Проверьте дни отдыха.");
            }

            owner.RestDays = cmd.RepeatMask;
            owner.ProgressRevision++;
            return await Commit(tz, token);
        }

        var activity = cmd.Action == "activity";
        if (activity && (before.Level < 5 || cmd.Period != 0 || cmd.Due != day ||
            cmd.RepeatMask is < 1 or > 127 || !await Mine().AnyAsync(x => x.Day == day, token)))
        {
            return new(null, "С пятого уровня после опроса можно создать дело на сегодня и выбрать дни повтора.");
        }

        var create = cmd.Action == "create" || activity;
        var q = create ? new PersonalQuest { OwnerId = user.UserId, Zone = tz.Id }
            : await Quests().SingleOrDefaultAsync(x => x.Id == cmd.Id, token);
        if (q == null || q.Cancelled)
        {
            return Stale();
        }

        var active = q.CompletedAt == null;
        var delta = 0;
        switch (cmd.Action)
        {
            case "activity":
            case "create":
            case "edit" when active:
                if (string.IsNullOrWhiteSpace(cmd.Title) || string.IsNullOrWhiteSpace(cmd.Gift) ||
                    cmd.Title.Length > 120 || cmd.Gift.Length > 120 || cmd.Period is < 0 or > 3 ||
                    cmd.Due == null || cmd.Due < day && cmd.Due != q.Due)
                {
                    return new(null, "Проверьте цель, подарок и дату.");
                }

                if ((create || cmd.Period != q.Period) && before.Level < Progression.PeriodLevels[cmd.Period])
                {
                    return new(null, "Этот срок пока не открыт.");
                }
                if (cmd.PlanId != null || cmd.StepKey != null)
                {
                    if (await LinkedPlan(cmd.PlanId, cmd.StepKey, now, token) == null)
                    {
                        return new(null, "Шаг плана недоступен. Обновите план или уберите связь.");
                    }
                }

                q.PlanId = cmd.PlanId;
                q.StepKey = cmd.StepKey;
                if (create && cmd.PreviousId != null)
                {
                    if (activity || !before.Quests.Any(x => x.Id == cmd.PreviousId && !x.Cancelled))
                    {
                        return new(null, "Выберите доступную предыдущую цель.");
                    }

                    q.PreviousId = cmd.PreviousId;
                }

                if (create)
                {
                    q.RepeatMask = activity ? cmd.RepeatMask : 0;
                    db.Add(q);
                }

                q.Title = cmd.Title.Trim();
                if (q.ReceivedAt == null)
                {
                    q.Gift = cmd.Gift.Trim();
                }

                q.Period = cmd.Period;
                q.Due = cmd.Due.Value;
                break;
            case "complete" when active:
                if (q.PreviousId != null && !before.Quests.Any(x => x.Id == q.PreviousId && x.CompletedAt != null))
                {
                    return new(null, "Сначала выполните предыдущую цель.");
                }

                if (q.PlanId != null && await LinkedPlan(q.PlanId, q.StepKey, now, token) is { } plan)
                {
                    MarkStep(plan, q.StepKey!, plan.LocalDay(now));
                }

                q.CompletedAt = now;
                q.CompletedDay = day;
                q.Zone = tz.Id;
                q.Pinned = false;
                q.Reminder = q.ReceivedAt == null ? day : null;
                delta = q.Reward;
                break;
            case "undo" when !active:
                if (before.Quests.Any(x => x.PreviousId == q.Id && x.CompletedAt != null))
                {
                    return new(null, "Сначала верните в работу следующий шаг.");
                }

                q.Rating = null;
                q.CompletedAt = null;
                q.CompletedDay = null;
                q.Reminder = null;
                delta = -q.Reward;
                break;
            case "cancel" when active:
                if (before.Quests.Any(x => x.PreviousId == q.Id && !x.Cancelled))
                {
                    return new(null, "Сначала отмените следующие шаги цепочки.");
                }

                q.Cancelled = true;
                q.Pinned = false;
                q.RepeatMask = 0;
                break;
            case "rate" when !active && cmd.Rating is null or "helped" or "neutral" or "worse":
                q.Rating = cmd.Rating;
                break;
            case "receive" when !active && q.ReceivedAt == null:
                q.ReceivedAt = now;
                q.Reminder = null;
                break;
            case "remind" when !active && q.ReceivedAt == null && (cmd.Reminder == null || cmd.Reminder > day):
                q.Reminder = cmd.Reminder;
                break;
            case "pin" when active && before.Level >= 4:
                var pinned = await Quests().Where(x => x.Pinned && x.Id != q.Id).ToListAsync(token);
                foreach (var item in pinned)
                {
                    item.Pinned = false;
                }

                q.Pinned = !q.Pinned;
                break;
            case "repeat" when q.PreviousId == null && (before.Level >= 5 || cmd.RepeatMask == 0) && cmd.RepeatMask is >= 0 and <= 127:
                q.RepeatMask = cmd.RepeatMask;
                break;
            default:
                return new(null, "Действие недоступно.");
        }
        owner.HighestLevel = Progression.Level(before.Total + delta, true, before.Level);
        owner.ProgressRevision++;
        return await Commit(tz, token);
    }
}
