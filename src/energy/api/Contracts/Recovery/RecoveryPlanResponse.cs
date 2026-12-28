namespace BeOk.Energy.Api.Contracts.Recovery;

public sealed record RecoveryPlanResponse
{
    public Guid Id { get; init; }
    public DateOnly EndDate { get; init; }
    public DateOnly Today { get; init; }
    public Domain.PlanLog Log { get; init; } = new([], []);

    public RecoveryPlanResponse(
        RecoveryGoalResponse goal,
        IReadOnlyList<string> priorities,
        IReadOnlyList<string> practices,
        int loadScore,
        DailyAdjustmentResponse? dailyAdjustment)
    {
        Goal = goal;
        Priorities = priorities;
        Practices = practices;
        LoadScore = loadScore;
        DailyAdjustment = dailyAdjustment;
    }

    /// <summary>Gets the recovery goal details.</summary>
    public RecoveryGoalResponse Goal { get; }

    /// <summary>Gets the priorities for the day (reduced after a disruptive check-in).</summary>
    public IReadOnlyList<string> Priorities { get; }

    /// <summary>Gets the practices for the day (reduced after a disruptive check-in).</summary>
    public IReadOnlyList<string> Practices { get; }

    /// <summary>Gets the current load score.</summary>
    public int LoadScore { get; }

    /// <summary>Gets the daily adjustment, or null when there is no check-in yet.</summary>
    public DailyAdjustmentResponse? DailyAdjustment { get; }
}

public sealed record RecoveryGoalResponse(
    string Text,
    int HorizonDays,
    string Criteria,
    DateTimeOffset CreatedAt);

public sealed record DailyAdjustmentResponse(
    string Note,
    DateTimeOffset CheckInAt,
    int Energy,
    int Stress,
    string Progress,
    bool Overload,
    int BaselineLoad);

public sealed record DayChoice(DateOnly Date, string[] Done, string[] Hidden);

public sealed record ArchivedPlan(RecoveryPlanResponse Plan, string Reason, DateOnly EndedOn,
    IReadOnlyList<RecoveryCheckInResponse> CheckIns);
