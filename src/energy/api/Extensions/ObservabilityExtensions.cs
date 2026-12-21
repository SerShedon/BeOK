using BeOk.Energy.Api.Configuration;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

namespace BeOk.Energy.Api.Extensions;

public static class ObservabilityExtensions
{
    public static WebApplicationBuilder AddBeOkObservability(this WebApplicationBuilder builder)
    {
        var options = builder.Configuration
            .GetSection(ObservabilityOptions.SectionName)
            .Get<ObservabilityOptions>() ?? new ObservabilityOptions();

        if (!options.Enabled)
        {
            return builder;
        }

        var endpoint = options.OtlpEndpoint;

        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
            logging.AddOtlpExporter(exporter => ApplyEndpoint(exporter, endpoint));
        });

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(options.ServiceName))
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation()
                .AddOtlpExporter(exporter => ApplyEndpoint(exporter, endpoint)));

        return builder;
    }

    private static void ApplyEndpoint(OtlpExporterOptions exporter, string? endpoint)
    {
        if (!string.IsNullOrWhiteSpace(endpoint) && Uri.TryCreate(endpoint, UriKind.Absolute, out var uri))
        {
            exporter.Endpoint = uri;
        }
    }
}
