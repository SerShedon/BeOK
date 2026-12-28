namespace BeOk.Energy.Api.Contracts.Recovery;

public sealed record CreateRecoveryPlanRequest(
    string GoalText,
    int HorizonDays,
    string CriteriaText,
    IReadOnlyList<string> Priorities,
    IReadOnlyList<string> Practices,
    string? TimeZoneId = null);
