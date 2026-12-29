using BeOk.Energy.Api.Contracts.Recovery;

namespace BeOk.Energy.Api.Services;

public interface IRecoveryPlanService
{
    Task<RecoveryPlanCreationOutcome> EditAsync(Guid id, CreateRecoveryPlanRequest request, CancellationToken token);
    Task<RecoveryPlanCreationOutcome> SetDayAsync(Guid id, DayChoice request, CancellationToken token);
    Task<bool> FinishAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<ArchivedPlan>> HistoryAsync(CancellationToken cancellationToken);

    Task<RecoveryPlanResponse?> GetActiveAsync(CancellationToken cancellationToken);

    Task<RecoveryPlanCreationOutcome> CreateAsync(
        CreateRecoveryPlanRequest request,
        CancellationToken cancellationToken);

    Task<RecoveryCheckInOutcome> SubmitCheckInAsync(
        CreateRecoveryCheckInRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<RecoveryCheckInResponse>> GetCheckInsAsync(CancellationToken cancellationToken);
}

public sealed record RecoveryPlanCreationOutcome
{
    public RecoveryPlanCreationOutcome(
        RecoveryPlanResponse? plan,
        IReadOnlyDictionary<string, string[]> errors)
    {
        Plan = plan;
        Errors = errors;
    }

    public RecoveryPlanResponse? Plan { get; }

    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public bool IsValid => Errors.Count == 0;

    public bool NotFound { get; init; }
}

public sealed record RecoveryCheckInOutcome
{
    public RecoveryCheckInOutcome(
        RecoveryCheckInSubmissionResponse? submission,
        IReadOnlyDictionary<string, string[]> errors)
    {
        Submission = submission;
        Errors = errors;
    }

    public bool Conflict { get; init; }

    public RecoveryCheckInSubmissionResponse? Submission { get; }

    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public bool IsValid => Errors.Count == 0;
}
