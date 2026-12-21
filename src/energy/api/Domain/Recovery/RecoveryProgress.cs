namespace BeOk.Energy.Api.Domain;

/// <summary>
/// Describes how a user is progressing against their recovery focus on a given day.
/// Numeric values are persisted as PostgreSQL <c>smallint</c> values.
/// </summary>
public enum RecoveryProgress : short
{
    /// <summary>Progress is on track.</summary>
    OnTrack = 1,

    /// <summary>Progress is partial.</summary>
    Partial = 2,

    /// <summary>Progress slipped because of overload.</summary>
    OffTrack = 3,
}

/// <summary>
/// Maps the recovery progress enum to the stable string values used by the HTTP API.
/// </summary>
public static class RecoveryProgressMapping
{
    /// <summary>
    /// Parses an API progress value without accepting unknown or differently cased values.
    /// </summary>
    public static bool TryParse(string? value, out RecoveryProgress progress)
    {
        switch (value)
        {
            case "on-track":
                progress = RecoveryProgress.OnTrack;
                return true;
            case "partial":
                progress = RecoveryProgress.Partial;
                return true;
            case "off-track":
                progress = RecoveryProgress.OffTrack;
                return true;
            default:
                progress = default;
                return false;
        }
    }

    /// <summary>
    /// Returns the stable lower-case value exposed by the HTTP API.
    /// </summary>
    public static string ToApiValue(this RecoveryProgress progress)
    {
        return progress switch
        {
            RecoveryProgress.OnTrack => "on-track",
            RecoveryProgress.Partial => "partial",
            RecoveryProgress.OffTrack => "off-track",
            _ => throw new ArgumentOutOfRangeException(nameof(progress), progress, "Unknown recovery progress."),
        };
    }
}
