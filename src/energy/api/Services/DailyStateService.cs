using BeOk.Energy.Api.Contracts;
using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BeOk.Energy.Api.Services;

public sealed record DayResult(DaySnapshot? Value, string? Error = null, bool Conflict = false);

public sealed partial class DailyStateService(BeOkDbContext db, ICurrentUserAccessor user, TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    private IQueryable<DailyState> Mine()
    {
        var owner = user.UserId;
        return db.Set<DailyState>().Where(x => x.OwnerId == owner);
    }

    private static DayResult Stale() => new(null, "День или ответы изменились. Загрузите свежие данные.", true);

    public async Task<DaySnapshot> Read(TimeZoneInfo tz, CancellationToken token)
    {
        var now = _clock.GetUtcNow();
        var day = DeviceCalendar.Day(now, tz);
        var progress = await Progress(day, token);
        var rows = await Mine().AsNoTracking().Where(x => x.Day <= day)
            .OrderByDescending(x => x.Day).Take(31).ToListAsync(token);
        var c = rows.FirstOrDefault(x => x.Day == day);
        var yesterday = rows.Any(x => x.Day == day.AddDays(-1) && x.Alcohol == true);
        var entry = c is null ? null : new DayEntry(c.Day, c.Revision, c.Mood, c.Energy, c.Sleep,
            c.SleepPlus, c.Screen, c.ScreenPlus, c.Steps, c.StepsPlus, c.Goal, c.Rest, c.Alcohol,
            c.Walk, c.Stretch, c.Workout, c.Music, c.Talk, c.UpdatedAt, c.MoodAt, c.EnergyAt, c.WalkAt, c.Experience);
        var history = rows.Where(x => x.Day < day).Take(30).Select(x => new PastDay(
            x.Day, x.Mood, x.Energy, x.Experience + progress.Quests.Where(q => q.CompletedDay == x.Day).Sum(q => q.Reward), x.Sleep, x.SleepPlus, x.Screen, x.ScreenPlus, x.Steps, x.StepsPlus));
        string[]? EffectsOn(DateOnly date)
        {
            var row = rows.FirstOrDefault(x => x.Day == date);
            if (row == null)
            {
                return null;
            }

            var priorDate = date.AddDays(-1);
            var prior = rows.FirstOrDefault(x => x.Day == priorDate);
            var at = date == day ? now : row.UpdatedAt;
            var result = row.Effects(at, prior?.Alcohol == true).ToList();
            if (progress.Quests.Any(q => q.CompletedDay == priorDate))
            {
                result.Add("ownPath");
            }

            if (prior?.Experience > 0)
            {
                result.Add("momentum");
            }

            return result.ToArray();
        }

        var effects = EffectsOn(day);
        EffectDay[] week = progress.Level < 8 ? [] : Enumerable.Range(0, 7)
            .Select(i => day.AddDays(-i))
            .Select(date => new EffectDay(date, date == day ? effects : EffectsOn(date))).ToArray();
        return new(day, entry, yesterday, effects ?? [], c?.RecentWalk(now), history, progress, week);
    }

    public async Task<DayResult> Save(TimeZoneInfo tz, DayInput input, CancellationToken token)
    {
        var now = _clock.GetUtcNow();
        var day = DeviceCalendar.Day(now, tz);
        if (day != input.Day)
        {
            return Stale();
        }

        if (input.Mood is < 1 or > 5 || input.Energy is < 1 or > 5 ||
            input.Sleep is < 0 or > 1440 || input.Screen is < 0 or > 1440 ||
            input.Steps is < 0 or > 200000 || input.Goal is < 1 or > 200000 ||
            input.SleepPlus && input.Sleep != 600 || input.ScreenPlus && input.Screen != 360 ||
            input.StepsPlus && input.Steps != 15000)
        {
            return new(null, "Проверьте выбранные значения.");
        }

        var owner = await Owner(token);
        var before = await Progress(day, token);
        var state = await Mine().SingleOrDefaultAsync(x => x.Day == day, token);
        if ((state?.Revision ?? 0) != input.Revision)
        {
            return Stale();
        }

        if (state is null)
        {
            state = new DailyState { OwnerId = user.UserId, Day = day, Zone = tz.Id };
            db.Add(state);
        }
        if (state.Screen > 120 && input.Screen is null or <= 120)
        {
            return new(null, "Лимит экрана уже превышен. Дебаф останется до полуночи.");
        }

        var previous = state.Revision == 0 ? 0 : state.Experience;
        state.UpdatedAt = now;
        state.Revision++;
        state.UpdateRatings(input.Mood, input.Energy, now);
        state.Sleep = input.Sleep;
        state.SleepPlus = input.SleepPlus;
        state.Screen = input.Screen;
        state.ScreenPlus = input.ScreenPlus;
        state.Steps = input.Steps;
        state.StepsPlus = input.StepsPlus;
        state.Goal = input.Goal;
        state.Rest = input.Rest;
        state.Alcohol = input.Alcohol;
        if (input.Walk != state.Walk || input.RenewWalk)
        {
            state.WalkAt = input.Walk.HasValue ? now : null;
        }

        state.Walk = input.Walk;
        state.Stretch = input.Stretch;
        state.Workout = input.Workout;
        state.Music = input.Music;
        state.Talk = input.Talk;
        owner.HighestLevel = Progression.Level(before.Total - previous + state.Experience,
            state.Mood != null && state.Energy != null, before.Level);
        owner.ProgressRevision++;
        if (state.Revision == 1 && (owner.RestDays & (1 << (int)day.DayOfWeek)) == 0)
        {
            await RepeatToday(day, tz, token);
        }

        return await Commit(tz, token);
    }

    private async Task<DayResult> Commit(TimeZoneInfo tz, CancellationToken token)
    {
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateConcurrencyException) { return Stale(); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Stale();
        }
        return new(await Read(tz, token));
    }
}
