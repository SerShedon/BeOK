using BeOk.Api.Contracts.Insights;

namespace BeOk.Api.Services;

public interface IEnergyInsightsService
{
    Task<EnergyInsightsResponse> GetAsync(DateTimeOffset reference, CancellationToken cancellationToken);
}
