namespace BeOk.Energy.Api.Domain;

/// <summary>
/// Represents the seven-day analytics window used by weekly insights.
/// </summary>
public sealed record PeriodWindow
{
    /// <summary>
    /// Gets the inclusive start of the window (the beginning of the UTC day that is six days before the reference date).
    /// </summary>
    public DateTimeOffset StartAt { get; init; }

    /// <summary>
    /// Gets the exclusive end of the window (the beginning of the UTC day after the reference date).
    /// </summary>
    public DateTimeOffset EndExclusive { get; init; }

    /// <summary>
    /// Gets the inclusive end of the window for presentation, one tick before <see cref="EndExclusive"/>.
    /// </summary>
    public DateTimeOffset EndAt => EndExclusive.AddTicks(-1);

    /// <summary>
    /// Builds a seven-day window ending on the UTC day of the given reference time.
    /// </summary>
    public static PeriodWindow For(DateTimeOffset reference)
    {
        var dayStartUtc = new DateTimeOffset(reference.UtcDateTime.Date, TimeSpan.Zero);
        var startAt = dayStartUtc.AddDays(-6);

        return new PeriodWindow
        {
            StartAt = startAt,
            EndExclusive = dayStartUtc.AddDays(1),
        };
    }

    /// <summary>
    /// Checks whether an event timestamp falls inside the window.
    /// </summary>
    public bool Contains(DateTimeOffset createdAt)
    {
        return createdAt >= StartAt && createdAt < EndExclusive;
    }
}
