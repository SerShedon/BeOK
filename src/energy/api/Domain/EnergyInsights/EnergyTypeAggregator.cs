namespace BeOk.Energy.Api.Domain;

/// <summary>
/// Groups energy events by type (case-insensitive, trimmed) and ranks them by frequency and impact.
/// </summary>
public static class EnergyTypeAggregator
{
    /// <summary>
    /// Aggregates events of the specified kind into ranked type statistics.
    /// </summary>
    public static IReadOnlyList<EnergyTypeAggregate> Aggregate(
        IEnumerable<EnergyEvent> events,
        EnergyEventKind kind)
    {
        var grouped = new Dictionary<string, Group>(StringComparer.Ordinal);

        foreach (var energyEvent in events.Where(energyEvent => energyEvent.Kind == kind))
        {
            var displayType = energyEvent.Type.Trim();
            var key = displayType.ToLowerInvariant();

            if (!grouped.TryGetValue(key, out var group))
            {
                group = new Group(displayType);
                grouped[key] = group;
            }

            group.Ids.Add(energyEvent.Id);
            group.Impacts.Add(energyEvent.Impact);

            if (kind == EnergyEventKind.Restorer && energyEvent.Effort is not null)
            {
                group.Efforts.Add(energyEvent.Effort.Value);
            }
        }

        return grouped.Values
            .Select(group => new EnergyTypeAggregate
            {
                Type = group.Type,
                Count = group.Ids.Count,
                EventIds = group.Ids.ToArray(),
                AverageImpact = Average(group.Impacts),
                AverageEffort = Average(group.Efforts),
            })
            .OrderByDescending(item => item.Count * item.AverageImpact)
            .ThenByDescending(item => item.Count)
            .ThenByDescending(item => item.AverageImpact)
            .ToList();
    }

    private static double Average(IReadOnlyCollection<int> values)
    {
        return values.Count == 0 ? 0 : values.Average();
    }

    private sealed class Group(string type)
    {
        public string Type { get; } = type;

        public List<Guid> Ids { get; } = [];

        public List<int> Impacts { get; } = [];

        public List<int> Efforts { get; } = [];
    }
}
