using BeOk.Energy.Api.Contracts.Insights;
using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Services;

public sealed class EnergyInsightsService : IEnergyInsightsService
{
    private readonly BeOkDbContext _dbContext;
    private readonly ICurrentUserAccessor _currentUser;

    public EnergyInsightsService(BeOkDbContext dbContext, ICurrentUserAccessor currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    public async Task<EnergyInsightsResponse> GetAsync(
        DateTimeOffset reference,
        CancellationToken cancellationToken)
    {
        var window = PeriodWindow.For(reference);
        var ownerId = _currentUser.UserId;

        var events = await _dbContext.EnergyEvents
            .AsNoTracking()
            .Where(energyEvent => energyEvent.OwnerId == ownerId
                && energyEvent.CreatedAt >= window.StartAt
                && energyEvent.CreatedAt < window.EndExclusive)
            .ToListAsync(cancellationToken);

        var drainers = EnergyTypeAggregator.Aggregate(events, EnergyEventKind.Drainer);
        var restorers = EnergyTypeAggregator.Aggregate(events, EnergyEventKind.Restorer);
        var quickWins = EnergyActionsBuilder.SelectQuickWins(restorers);
        var actions = EnergyActionsBuilder.Build(drainers, restorers);

        var counts = events.CountBy(item => (DateOnly.FromDateTime(item.CreatedAt.UtcDateTime), item.Kind))
            .ToDictionary();
        var firstDay = DateOnly.FromDateTime(window.StartAt.UtcDateTime);
        var days = Enumerable.Range(0, (window.EndExclusive - window.StartAt).Days)
            .Select(offset => firstDay.AddDays(offset))
            .Select(day => new DayCountsResponse(
                day,
                counts.GetValueOrDefault((day, EnergyEventKind.Drainer)),
                counts.GetValueOrDefault((day, EnergyEventKind.Restorer))))
            .ToList();

        var drainerCount = days.Sum(day => day.DrainerCount);
        var restorerCount = days.Sum(day => day.RestorerCount);
        double? averageImpact = events.Count == 0 ? null : events.Average(energyEvent => energyEvent.Impact);

        return new EnergyInsightsResponse(
            new PeriodResponse(window.StartAt, window.EndAt),
            new InsightsSummaryResponse(drainerCount, restorerCount, averageImpact),
            days,
            drainers.Select(ToResponse).ToList(),
            restorers.Select(ToResponse).ToList(),
            quickWins.Select(ToResponse).ToList(),
            actions.Select(action => new EnergyActionResponse(
                action.Title,
                action.Detail,
                action.Effect,
                action.Difficulty)).ToList());
    }

    private static EnergyTypeAggregateResponse ToResponse(EnergyTypeAggregate aggregate)
    {
        return new EnergyTypeAggregateResponse(
            aggregate.Type,
            aggregate.Count,
            aggregate.AverageImpact,
            aggregate.AverageEffort);
    }
}
