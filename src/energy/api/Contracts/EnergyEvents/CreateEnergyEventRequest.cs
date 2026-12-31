namespace BeOk.Energy.Api.Contracts.EnergyEvents;

public sealed record CreateEnergyEventRequest
{
    public CreateEnergyEventRequest(
        string kind,
        string type,
        string context,
        int impact,
        int? effort)
    {
        Kind = kind;
        Type = type;
        Context = context;
        Impact = impact;
        Effort = effort;
    }

    public int? MoodImpact { get; init; }
    public string? TimeZoneId { get; init; }

    public string Kind { get; }

    public string Type { get; }

    public string Context { get; }

    public int Impact { get; }

    public int? Effort { get; }
}
