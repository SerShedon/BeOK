using BeOk.Api.Contracts.Insights;
using BeOk.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeOk.Api.Controllers;

[ApiController]
[Authorize(Policy = "user")]
[Route("api/energy-insights")]
public sealed class EnergyInsightsController : ControllerBase
{
    private readonly IEnergyInsightsService _energyInsightsService;

    public EnergyInsightsController(IEnergyInsightsService energyInsightsService)
    {
        _energyInsightsService = energyInsightsService;
    }

    [HttpGet]
    public async Task<ActionResult<EnergyInsightsResponse>> Get(
        [FromQuery] DateTimeOffset? reference,
        CancellationToken cancellationToken)
    {
        var insights = await _energyInsightsService.GetAsync(
            reference ?? DateTimeOffset.UtcNow,
            cancellationToken);

        return Ok(insights);
    }
}
