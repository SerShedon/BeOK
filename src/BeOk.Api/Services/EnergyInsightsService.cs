using BeOk.Api.Contracts.Insights;
using BeOk.Api.Data;
using BeOk.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Api.Services;

public sealed class EnergyInsightsService : IEnergyInsightsService
{
    private readonly BeOkDbContext _dbContext;

    public EnergyInsightsService(BeOkDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<EnergyInsightsResponse> GetAsync(
        DateTimeOffset reference,
        CancellationToken cancellationToken)
    {
        var window = PeriodWindow.For(reference);

        var events = await _dbContext.EnergyEvents
            .AsNoTracking()
            .Where(energyEvent => energyEvent.CreatedAt >= window.StartAt
                && energyEvent.CreatedAt < window.EndExclusive)
            .ToListAsync(cancellationToken);

        var drainers = EnergyTypeAggregator.Aggregate(events, EnergyEventKind.Drainer);
        var restorers = EnergyTypeAggregator.Aggregate(events, EnergyEventKind.Restorer);
        var quickWins = EnergyActionsBuilder.SelectQuickWins(restorers);
        var actions = EnergyActionsBuilder.Build(drainers, restorers);

        var drainerCount = events.Count(energyEvent => energyEvent.Kind == EnergyEventKind.Drainer);
        var restorerCount = events.Count(energyEvent => energyEvent.Kind == EnergyEventKind.Restorer);
        double? averageImpact = events.Count == 0 ? null : events.Average(energyEvent => energyEvent.Impact);

        return new EnergyInsightsResponse(
            new PeriodResponse(window.StartAt, window.EndAt),
            new InsightsSummaryResponse(drainerCount, restorerCount, averageImpact),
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
