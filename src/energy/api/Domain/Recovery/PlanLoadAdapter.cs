namespace BeOk.Energy.Api.Domain;

/// <summary>
/// The daily adaptation computed from a recovery plan and the latest check-in.
/// </summary>
public sealed record DailyAdjustment
{
    /// <summary>Gets the human-readable note describing the adaptation.</summary>
    public required string Note { get; init; }

    /// <summary>Gets the UTC timestamp of the check-in that produced the adaptation.</summary>
    public required DateTimeOffset CheckInAt { get; init; }

    /// <summary>Gets the reported energy level (1 to 5).</summary>
    public required int Energy { get; init; }

    /// <summary>Gets the reported stress level (1 to 5).</summary>
    public required int Stress { get; init; }

    /// <summary>Gets the reported progress value.</summary>
    public required string Progress { get; init; }

    /// <summary>Gets whether overload was reported.</summary>
    public required bool Overload { get; init; }

    /// <summary>Gets the baseline plan load score before adaptation.</summary>
    public required int BaselineLoad { get; init; }
}

/// <summary>
/// The result of adapting a recovery plan to a check-in: the reduced focus plus the adjustment record.
/// </summary>
public sealed record AdaptedPlan
{
    /// <summary>Gets the (possibly reduced) priorities for the day.</summary>
    public required IReadOnlyList<string> Priorities { get; init; }

    /// <summary>Gets the (possibly reduced) practices for the day.</summary>
    public required IReadOnlyList<string> Practices { get; init; }

    /// <summary>Gets the resulting load score, never greater than the baseline.</summary>
    public required int LoadScore { get; init; }

    /// <summary>Gets the daily adjustment details.</summary>
    public required DailyAdjustment DailyAdjustment { get; init; }
}

/// <summary>
/// Reduces plan load in response to a daily check-in without ever increasing it.
/// </summary>
public static class PlanLoadAdapter
{
    /// <summary>
    /// Adapts the plan to the check-in, lowering load when the user reported low energy, high stress, or overload.
    /// </summary>
    public static AdaptedPlan Adapt(
        RecoveryPlanData plan,
        int energy,
        int stress,
        string progress,
        bool overload,
        DateTimeOffset checkInAt)
    {
        var baselineLoad = plan.LoadScore;
        var targetLoad = baselineLoad;
        var note = "План оставлен без увеличения нагрузки.";

        if (overload || stress >= 4 || energy <= 2)
        {
            targetLoad = Math.Max(3, baselineLoad - 2);
            note = "Нагрузка снижена: оставлен упрощенный вариант на день.";
        }

        var (priorities, practices) = ClampLoad(plan.Priorities, plan.Practices, targetLoad);
        var adjustedLoad = priorities.Count * 2 + practices.Count;
        var loadScore = Math.Min(adjustedLoad, baselineLoad);

        return new AdaptedPlan
        {
            Priorities = priorities,
            Practices = practices,
            LoadScore = loadScore,
            DailyAdjustment = new DailyAdjustment
            {
                Note = note,
                CheckInAt = checkInAt,
                Energy = energy,
                Stress = stress,
                Progress = progress,
                Overload = overload,
                BaselineLoad = baselineLoad,
            },
        };
    }

    private static (List<string> Priorities, List<string> Practices) ClampLoad(
        IReadOnlyList<string> priorities,
        IReadOnlyList<string> practices,
        int maxLoad)
    {
        var reducedPriorities = new List<string>(priorities);
        var reducedPractices = new List<string>(practices);

        while (reducedPriorities.Count * 2 + reducedPractices.Count > maxLoad)
        {
            if (reducedPriorities.Count > 1)
            {
                reducedPriorities.RemoveAt(reducedPriorities.Count - 1);
                continue;
            }

            if (reducedPractices.Count > 1)
            {
                reducedPractices.RemoveAt(reducedPractices.Count - 1);
                continue;
            }

            break;
        }

        return (reducedPriorities, reducedPractices);
    }
}
