namespace BeOk.Energy.Api.Domain;

public static class PlanLoadAdapter
{
    public static bool SuggestSimplification(int energy, int stress, RecoveryProgress progress, bool overload)
        => overload || progress == RecoveryProgress.OffTrack || stress >= 4 || energy <= 2;

    public static int LoadForDay(RecoveryPlan plan, DateOnly date)
    {
        var hidden = plan.Log?.Days.FirstOrDefault(day => day.Date == date)?.Hidden;
        if (hidden is null)
        {
            return plan.LoadScore;
        }

        return plan.Priorities.Count(p => !hidden.Contains("p:" + p)) * 2
            + plan.Practices.Count(p => !hidden.Contains("r:" + p));
    }

    // Before load snapshots were stored, the server always reduced the baseline by two, down to three.
    public static int HistoricalLoad(RecoveryPlan plan, RecoveryCheckIn entry) =>
        entry.LoadAtCheckIn ?? (entry.Overload || entry.Stress >= 4 || entry.Energy <= 2
            ? Math.Max(3, plan.LoadScore - 2)
            : plan.LoadScore);
}
