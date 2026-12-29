namespace BeOk.Energy.Api.Domain;

/// <summary>
/// Represents the seven-day analytics window used by weekly insights.
/// </summary>
public sealed record PeriodWindow
{
    /// <summary>
    /// Gets the inclusive start of the window (the beginning of the local day that is six days before the reference date).
    /// </summary>
    public DateTimeOffset StartAt { get; init; }

    /// <summary>
    /// Gets the exclusive end of the window (the beginning of the local day after the reference date).
    /// </summary>
    public DateTimeOffset EndExclusive { get; init; }

    /// <summary>
    /// Gets the inclusive end of the window for presentation, one tick before <see cref="EndExclusive"/>.
    /// </summary>
    public DateTimeOffset EndAt => EndExclusive.AddTicks(-1);

    /// <summary>
    /// Builds a seven-day window ending on the local day of the given reference time.
    /// </summary>
    public static PeriodWindow For(DateTimeOffset reference, TimeZoneInfo? zone = null)
    {
        zone ??= TimeZoneInfo.Utc;
        var day = DeviceCalendar.Day(reference, zone);
        return new PeriodWindow
        {
            StartAt = DeviceCalendar.Start(day.AddDays(-6), zone),
            EndExclusive = DeviceCalendar.Start(day.AddDays(1), zone),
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
