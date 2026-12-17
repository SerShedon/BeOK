using BeOk.Api.Contracts.EnergyEvents;
using BeOk.Api.Data;
using BeOk.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Api.Services;

public sealed class EnergyEventService : IEnergyEventService
{
    private readonly BeOkDbContext _dbContext;

    public EnergyEventService(BeOkDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<EnergyEventResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var entities = await _dbContext.EnergyEvents
            .AsNoTracking()
            .OrderByDescending(entity => entity.CreatedAt)
            .ToListAsync(cancellationToken);

        return entities.Select(EnergyEventResponse.FromEntity).ToList();
    }

    public async Task<EnergyEventCreationResult> CreateAsync(
        CreateEnergyEventRequest request,
        CancellationToken cancellationToken)
    {
        var errors = EnergyEventValidation.Validate(request);
        if (errors.Count != 0)
        {
            return new EnergyEventCreationResult(null, errors);
        }

        EnergyEventKindMapping.TryParse(request.Kind, out var kind);

        var entity = new EnergyEvent
        {
            Id = Guid.NewGuid(),
            Kind = kind,
            Type = request.Type.Trim(),
            Context = request.Context.Trim(),
            Impact = request.Impact,
            Effort = request.Effort,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        _dbContext.EnergyEvents.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new EnergyEventCreationResult(EnergyEventResponse.FromEntity(entity), errors);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.EnergyEvents.FindAsync([id], cancellationToken);
        if (entity is null)
        {
            return false;
        }

        _dbContext.EnergyEvents.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
