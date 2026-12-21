namespace BeOk.Energy.Api.Domain;

/// <summary>
/// Validated recovery plan values produced by <see cref="RecoveryPlanFactory"/>.
/// </summary>
public sealed record RecoveryPlanData
{
    /// <summary>Gets the trimmed recovery goal text.</summary>
    public required string GoalText { get; init; }

    /// <summary>Gets the recovery horizon in days (3 to 21).</summary>
    public required int HorizonDays { get; init; }

    /// <summary>Gets the trimmed progress criteria text.</summary>
    public required string CriteriaText { get; init; }

    /// <summary>Gets the normalized priorities (up to 3).</summary>
    public required IReadOnlyList<string> Priorities { get; init; }

    /// <summary>Gets the normalized practices (up to 3).</summary>
    public required IReadOnlyList<string> Practices { get; init; }

    /// <summary>Gets the computed load score (priorities * 2 + practices).</summary>
    public required int LoadScore { get; init; }
}

/// <summary>
/// Outcome of creating a recovery plan.
/// </summary>
public sealed record RecoveryPlanCreationResult
{
    public RecoveryPlanCreationResult(
        RecoveryPlanData? plan,
        IReadOnlyDictionary<string, string[]> errors)
    {
        Plan = plan;
        Errors = errors;
    }

    /// <summary>Gets the created plan when validation succeeds.</summary>
    public RecoveryPlanData? Plan { get; }

    /// <summary>Gets the validation errors keyed by field.</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    /// <summary>Gets whether the plan is valid.</summary>
    public bool IsValid => Errors.Count == 0;
}

/// <summary>
/// Builds and validates constrained recovery focus plans.
/// </summary>
public static class RecoveryPlanFactory
{
    /// <summary>Minimum allowed recovery horizon in days.</summary>
    public const int MinHorizonDays = 3;

    /// <summary>Maximum allowed recovery horizon in days.</summary>
    public const int MaxHorizonDays = 21;

    /// <summary>Maximum number of priorities in a plan.</summary>
    public const int MaxPriorities = 3;

    /// <summary>Maximum number of practices in a plan.</summary>
    public const int MaxPractices = 3;

    /// <summary>
    /// Validates the input and builds a constrained recovery plan.
    /// </summary>
    public static RecoveryPlanCreationResult Create(
        string? goalText,
        int horizonDays,
        string? criteriaText,
        IReadOnlyList<string>? priorities,
        IReadOnlyList<string>? practices)
    {
        var errors = new Dictionary<string, string[]>();
        var goal = goalText?.Trim() ?? string.Empty;
        var criteria = criteriaText?.Trim() ?? string.Empty;

        if (string.IsNullOrEmpty(goal))
        {
            errors["goalText"] = ["Цель восстановления обязательна."];
        }

        if (string.IsNullOrEmpty(criteria))
        {
            errors["criteriaText"] = ["Критерий прогресса обязателен."];
        }

        if (horizonDays is < MinHorizonDays or > MaxHorizonDays)
        {
            errors["horizonDays"] = [$"Горизонт восстановления должен быть от {MinHorizonDays} до {MaxHorizonDays} дней."];
        }

        var scope = GoalScopeAssessment.Assess(goal, criteria);
        if (scope.IsOverscoped)
        {
            errors["goalScope"] = [string.Join(" ", scope.Reasons.Append(scope.Suggestion)).Trim()];
        }

        var normalizedPriorities = NormalizeList(priorities).Take(MaxPriorities).ToList();
        var normalizedPractices = NormalizeList(practices).Take(MaxPractices).ToList();

        if (normalizedPriorities.Count == 0)
        {
            errors["priorities"] = ["Нужен хотя бы один приоритет."];
        }

        if (normalizedPractices.Count == 0)
        {
            errors["practices"] = ["Нужна хотя бы одна практика."];
        }

        if (errors.Count != 0)
        {
            return new RecoveryPlanCreationResult(null, errors);
        }

        var plan = new RecoveryPlanData
        {
            GoalText = goal,
            HorizonDays = horizonDays,
            CriteriaText = criteria,
            Priorities = normalizedPriorities,
            Practices = normalizedPractices,
            LoadScore = normalizedPriorities.Count * 2 + normalizedPractices.Count,
        };

        return new RecoveryPlanCreationResult(plan, errors);
    }

    private static IEnumerable<string> NormalizeList(IReadOnlyList<string>? raw)
    {
        return (raw ?? [])
            .Select(item => (item ?? string.Empty).Trim())
            .Where(item => item.Length > 0)
            .Distinct(StringComparer.Ordinal);
    }
}
