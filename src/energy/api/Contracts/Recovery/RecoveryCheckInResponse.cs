namespace BeOk.Energy.Api.Contracts.Recovery;

public sealed record RecoveryCheckInResponse(
    Guid Id,
    int Energy,
    int Stress,
    string Progress,
    bool Overload,
    DateTimeOffset CreatedAt);

public sealed record RecoveryCheckInSubmissionResponse(
    RecoveryCheckInResponse CheckIn,
    RecoveryPlanResponse Plan);
