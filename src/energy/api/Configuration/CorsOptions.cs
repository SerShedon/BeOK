namespace BeOk.Energy.Api.Configuration;

public sealed class CorsOptions
{
    public const string SectionName = "Cors";
    public const string PolicyName = "LocalFrontend";

    public string[] AllowedOrigins { get; set; } = [];
}
