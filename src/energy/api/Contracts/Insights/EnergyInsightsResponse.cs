namespace BeOk.Energy.Api.Contracts.Insights;

public sealed record FactorLeader(string Type, int Count, double Average, Guid[] EventIds);
public sealed record WeeklyLeaders(FactorLeader[] StrongestLoss, FactorLeader[] MostFrequentLoss,
    FactorLeader[] StrongestGain, FactorLeader[] MoodLoss, FactorLeader[] MoodGain);

public sealed record EnergyInsightsResponse
{
    public EnergyInsightsResponse(
        PeriodResponse period,
        InsightsSummaryResponse summary,
        IReadOnlyList<DayCountsResponse> days,
        IReadOnlyList<EnergyTypeAggregateResponse> drainers,
        IReadOnlyList<EnergyTypeAggregateResponse> restorers,
        IReadOnlyList<EnergyTypeAggregateResponse> quickWins,
        IReadOnlyList<EnergyActionResponse> actions,
        WeekComparison comparison)
    {
        Period = period;
        Summary = summary;
        Days = days;
        Drainers = drainers;
        Restorers = restorers;
        QuickWins = quickWins;
        Actions = actions;
        Comparison = comparison;
    }

    public WeeklyLeaders? Leaders { get; init; }

    /// <summary>Reporting window in UTC.</summary>
    public PeriodResponse Period { get; }

    public WeekComparison Comparison { get; }

    /// <summary>Chronological UTC calendar dates including days without events.</summary>
    public IReadOnlyList<DayCountsResponse> Days { get; }

    /// <summary>Week summary counts and average impact.</summary>
    public InsightsSummaryResponse Summary { get; }

    /// <summary>Drainer patterns ranked by frequency and impact.</summary>
    public IReadOnlyList<EnergyTypeAggregateResponse> Drainers { get; }

    /// <summary>Restorer patterns ranked by frequency and impact.</summary>
    public IReadOnlyList<EnergyTypeAggregateResponse> Restorers { get; }

    /// <summary>High-impact, low-effort restorers.</summary>
    public IReadOnlyList<EnergyTypeAggregateResponse> QuickWins { get; }

    /// <summary>Prioritized weekly actions.</summary>
    public IReadOnlyList<EnergyActionResponse> Actions { get; }
}

public sealed record PeriodResponse(DateTimeOffset StartAt, DateTimeOffset EndAt);

public sealed record DayCountsResponse(DateOnly Date, int DrainerCount, int RestorerCount);

public sealed record InsightsSummaryResponse(
    int DrainerCount,
    int RestorerCount,
    double? AverageImpact);

public sealed record EnergyTypeAggregateResponse(
    string Type,
    int Count,
    double AverageImpact,
    double AverageEffort, Guid[]? EventIds = null);

public sealed record EnergyActionResponse(
    string Title,
    string Detail,
    string Effect,
    string Difficulty,
    string ActionKey,
    string? Rating);

public sealed record WeekComparison(
    PeriodResponse PreviousPeriod,
    int PreviousDrainerCount,
    int PreviousRestorerCount,
    int? DrainerChange,
    int? RestorerChange);
