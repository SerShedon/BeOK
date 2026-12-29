namespace BeOk.Energy.Api.Contracts.Recovery;

public sealed record CreateRecoveryCheckInRequest(
    int Energy,
    int Stress,
    string Progress,
    bool Overload,
    Guid PlanId,
    string? TimeZoneId = null);
