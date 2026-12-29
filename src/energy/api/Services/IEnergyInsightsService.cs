using BeOk.Energy.Api.Contracts.Insights;

namespace BeOk.Energy.Api.Services;

public interface IEnergyInsightsService
{
    Task<EnergyInsightsResponse> GetAsync(DateTimeOffset reference, CancellationToken cancellationToken, TimeZoneInfo? zone = null);
}
