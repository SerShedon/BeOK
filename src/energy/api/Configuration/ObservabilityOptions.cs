namespace BeOk.Energy.Api.Configuration;

public sealed class ObservabilityOptions
{
    public const string SectionName = "Observability";

    public bool Enabled { get; set; }

    public string ServiceName { get; set; } = "beok-api";

    public string? OtlpEndpoint { get; set; }
}
