namespace BeOk.Energy.Api.Domain;

/// <summary>
/// A short, prioritized action derived from weekly energy insights.
/// </summary>
public sealed record EnergyAction
{
    /// <summary>
    /// Gets the action headline.
    /// </summary>
    public required string Title { get; init; }

    public required string Identity { get; init; }

    /// <summary>
    /// Gets the explanatory detail text.
    /// </summary>
    public required string Detail { get; init; }

    /// <summary>
    /// Gets the expected effect label.
    /// </summary>
    public required string Effect { get; init; }

    /// <summary>
    /// Gets the difficulty label.
    /// </summary>
    public required string Difficulty { get; init; }
}
