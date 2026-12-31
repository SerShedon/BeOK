using BeOk.Energy.Api.Contracts.EnergyEvents;
using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Services;

public sealed class EnergyEventService : IEnergyEventService
{
    private readonly BeOkDbContext _dbContext;
    private readonly ICurrentUserAccessor _currentUser;

    public EnergyEventService(BeOkDbContext dbContext, ICurrentUserAccessor currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<IReadOnlyList<EnergyEventResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.UserId;
        var entities = await _dbContext.EnergyEvents
            .AsNoTracking()
            .Where(entity => entity.OwnerId == ownerId)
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

        if (!DeviceCalendar.TryZone(request.TimeZoneId, out _))
        {
            return new(null, new Dictionary<string, string[]> { ["timeZoneId"] = ["Неизвестный часовой пояс."] });
        }

        var entity = new EnergyEvent
        {
            Id = Guid.CreateVersion7(),
            OwnerId = _currentUser.UserId,
            TimeZoneId = request.TimeZoneId,
            Kind = kind,
            Type = request.Type.Trim(),
            Context = request.Context.Trim(),
            Impact = request.Impact,
            MoodImpact = request.MoodImpact,
            Effort = request.Effort,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        _dbContext.EnergyEvents.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new EnergyEventCreationResult(EnergyEventResponse.FromEntity(entity), errors);
    }

    public async Task<EnergyEventCreationResult?> UpdateAsync(
        Guid id, CreateEnergyEventRequest request, CancellationToken cancellationToken)
    {
        var entity = await _dbContext.EnergyEvents.SingleOrDefaultAsync(
            item => item.Id == id && item.OwnerId == _currentUser.UserId, cancellationToken);
        if (entity is null)
        {
            return null;
        }

        var errors = EnergyEventValidation.Validate(request);
        if (errors.Count != 0)
        {
            return new EnergyEventCreationResult(null, errors);
        }

        EnergyEventKindMapping.TryParse(request.Kind, out var kind);
        entity.Kind = kind;
        entity.Type = request.Type.Trim();
        entity.Context = request.Context.Trim();
        entity.Impact = request.Impact;
        entity.MoodImpact = request.MoodImpact;
        entity.Effort = request.Effort;
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return null;
        }

        return new EnergyEventCreationResult(EnergyEventResponse.FromEntity(entity), errors);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.UserId;
        var entity = await _dbContext.EnergyEvents
            .FirstOrDefaultAsync(item => item.Id == id && item.OwnerId == ownerId, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        _dbContext.EnergyEvents.Remove(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}
