namespace BeOk.Energy.Api.Domain;

/// <summary>
/// Aggregated statistics for a single event type within a reporting window.
/// </summary>
public sealed record EnergyTypeAggregate
{
    public Guid[] EventIds { get; init; } = [];

    /// <summary>
    /// Gets the display value of the event type.
    /// </summary>
    public required string Type { get; init; }

    /// <summary>
    /// Gets how many times the type occurred.
    /// </summary>
    public required int Count { get; init; }

    /// <summary>
    /// Gets the average perceived impact (1 to 5) across the occurrences.
    /// </summary>
    public required double AverageImpact { get; init; }

    /// <summary>
    /// Gets the average effort (1 to 5) for restorers, or zero when no effort values exist.
    /// </summary>
    public required double AverageEffort { get; init; }
}
