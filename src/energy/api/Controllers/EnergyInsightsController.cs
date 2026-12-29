using BeOk.Energy.Api.Contracts.Insights;
using BeOk.Energy.Api.Domain;
using BeOk.Energy.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeOk.Energy.Api.Controllers;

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
        [FromQuery] string? zone,
        CancellationToken cancellationToken)
    {
        if (!DeviceCalendar.TryZone(zone, out var calendar))
        {
            return BadRequest("Неизвестный часовой пояс.");
        }

        var insights = await _energyInsightsService.GetAsync(
            reference ?? DateTimeOffset.UtcNow,
            cancellationToken, calendar);

        return Ok(insights);
    }
}
