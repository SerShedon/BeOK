using BeOk.Energy.Api.Contracts.EnergyEvents;

namespace BeOk.Energy.Api.Services;

public interface IEnergyEventService
{
    Task<IReadOnlyList<EnergyEventResponse>> GetAllAsync(CancellationToken cancellationToken);

    Task<EnergyEventCreationResult> CreateAsync(
        CreateEnergyEventRequest request,
        CancellationToken cancellationToken);

    Task<EnergyEventCreationResult?> UpdateAsync(Guid id, CreateEnergyEventRequest request, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}

public sealed record EnergyEventCreationResult
{
    public EnergyEventCreationResult(
        EnergyEventResponse? energyEvent,
        IReadOnlyDictionary<string, string[]> errors)
    {
        Event = energyEvent;
        Errors = errors;
    }

    public EnergyEventResponse? Event { get; }

    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public bool IsValid => Errors.Count == 0;
}
