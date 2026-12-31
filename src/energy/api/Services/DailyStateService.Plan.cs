using BeOk.Energy.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Services;

public sealed partial class DailyStateService
{
    private async Task<RecoveryPlan?> LinkedPlan(Guid? id, string? key, DateTimeOffset now, CancellationToken token)
    {
        var plan = await db.RecoveryPlans.SingleOrDefaultAsync(
            x => x.OwnerId == user.UserId && x.Id == id && x.IsActive, token);
        if (plan == null || plan.Expired(now))
        {
            return null;
        }

        return plan.Priorities.Any(x => "p:" + x == key) || plan.Practices.Any(x => "r:" + x == key) ? plan : null;
    }

    private static void MarkStep(RecoveryPlan plan, string key, DateOnly date)
    {
        var log = plan.Log ?? new PlanLog([], []);
        var day = log.Days.FirstOrDefault(d => d.Date == date) ?? new PlanDay(date, [], []);
        if (day.Hidden.Contains(key) || day.Done.Contains(key))
        {
            return;
        }

        var updated = day with { Done = [.. day.Done, key] };
        plan.Log = log with { Days = [updated, .. log.Days.Where(x => x.Date != date)] };
    }
}
