using System.Security.Cryptography;
using System.Text;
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
        CancellationToken cancellationToken,
        TimeZoneInfo? zone = null)
    {
        zone ??= TimeZoneInfo.Utc;
        var window = PeriodWindow.For(reference, zone);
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

        var keys = actions.Select(action => Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes($"{ownerId:N}:{action.Identity}")))).ToArray();
        var ratings = keys.Length == 0 ? new Dictionary<string, string>() :
            await _dbContext.Set<ActionFeedback>().AsNoTracking()
                .Where(row => row.OwnerId == ownerId && keys.Contains(row.ActionKey))
                .ToDictionaryAsync(row => row.ActionKey, row => row.Rating, cancellationToken);

        var counts = events.CountBy(item => (DeviceCalendar.Day(item.CreatedAt, zone), item.Kind))
            .ToDictionary();
        var firstDay = DeviceCalendar.Day(reference, zone).AddDays(-6);
        var days = Enumerable.Range(0, 7)
            .Select(offset => firstDay.AddDays(offset))
            .Select(day => new DayCountsResponse(
                day,
                counts.GetValueOrDefault((day, EnergyEventKind.Drainer)),
                counts.GetValueOrDefault((day, EnergyEventKind.Restorer))))
            .ToList();

        var drainerCount = days.Sum(day => day.DrainerCount);
        var restorerCount = days.Sum(day => day.RestorerCount);
        double? averageImpact = events.Count == 0 ? null : events.Average(energyEvent => energyEvent.Impact);

        var previousStart = DeviceCalendar.Start(firstDay.AddDays(-7), zone);
        var previous = await _dbContext.EnergyEvents.AsNoTracking()
            .Where(e => e.OwnerId == ownerId && e.CreatedAt >= previousStart && e.CreatedAt < window.StartAt)
            .GroupBy(e => e.Kind)
            .Select(group => new { Kind = group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.Kind, item => item.Count, cancellationToken);
        var oldDrainers = previous.GetValueOrDefault(EnergyEventKind.Drainer);
        var oldRestorers = previous.GetValueOrDefault(EnergyEventKind.Restorer);
        var comparable = previous.Count > 0 && events.Count > 0;
        var comparison = new WeekComparison(
            new PeriodResponse(previousStart, window.StartAt.AddTicks(-1)),
            oldDrainers, oldRestorers,
            comparable ? drainerCount - oldDrainers : null,
            comparable ? restorerCount - oldRestorers : null);

        return new EnergyInsightsResponse(
            new PeriodResponse(window.StartAt, window.EndAt),
            new InsightsSummaryResponse(drainerCount, restorerCount, averageImpact),
            days,
            drainers.Select(ToResponse).ToList(),
            restorers.Select(ToResponse).ToList(),
            quickWins.Select(ToResponse).ToList(),
            actions.Select((action, index) => new EnergyActionResponse(
                action.Title,
                action.Detail,
                action.Effect,
                action.Difficulty,
                keys[index],
                ratings.GetValueOrDefault(keys[index]))).ToList(),
            comparison)
        {
            Leaders = BuildLeaders(events, drainers, restorers)
        };
    }

    private static WeeklyLeaders BuildLeaders(IReadOnlyList<EnergyEvent> events,
        IReadOnlyList<EnergyTypeAggregate> drainers, IReadOnlyList<EnergyTypeAggregate> restorers)
    {
        static FactorLeader Energy(EnergyTypeAggregate group) =>
            new(group.Type, group.Count, group.AverageImpact, group.EventIds);

        static FactorLeader[] Top(IEnumerable<FactorLeader> values, Func<FactorLeader, double> score)
        {
            var rows = values.ToArray();
            if (rows.Length == 0)
            {
                return [];
            }

            var best = rows.Max(score);
            return rows.Where(x => score(x) == best).OrderByDescending(x => x.Count)
                .ThenBy(x => x.Type, StringComparer.Ordinal).ToArray();
        }

        var mood = events.Where(x => x.MoodImpact.HasValue)
            .GroupBy(x => x.Type.Trim().ToLowerInvariant())
            .Select(g => new FactorLeader(g.First().Type.Trim(), g.Count(),
                g.Average(x => x.MoodImpact!.Value), g.Select(x => x.Id).ToArray())).ToArray();
        return new(Top(drainers.Select(Energy), x => x.Average),
            Top(drainers.Select(Energy), x => x.Count),
            Top(restorers.Select(Energy), x => x.Average),
            Top(mood.Where(x => x.Average < 0), x => -x.Average),
            Top(mood.Where(x => x.Average > 0), x => x.Average));
    }

    private static EnergyTypeAggregateResponse ToResponse(EnergyTypeAggregate aggregate)
    {
        return new EnergyTypeAggregateResponse(
            aggregate.Type,
            aggregate.Count,
            aggregate.AverageImpact,
            aggregate.AverageEffort, aggregate.EventIds);
    }
}
