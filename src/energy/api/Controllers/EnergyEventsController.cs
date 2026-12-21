using BeOk.Energy.Api.Contracts.EnergyEvents;
using BeOk.Energy.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeOk.Energy.Api.Controllers;

[ApiController]
[Authorize(Policy = "user")]
[Route("api/energy-events")]
public sealed class EnergyEventsController : ControllerBase
{
    private readonly IEnergyEventService _energyEventService;

    public EnergyEventsController(IEnergyEventService energyEventService)
    {
        _energyEventService = energyEventService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<EnergyEventResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var events = await _energyEventService.GetAllAsync(cancellationToken);
        return Ok(events);
    }

    [HttpPost]
    public async Task<ActionResult<EnergyEventResponse>> Create(
        CreateEnergyEventRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _energyEventService.CreateAsync(request, cancellationToken);
        if (!result.IsValid)
        {
            var problemDetails = new ValidationProblemDetails(result.Errors.ToDictionary(
                error => error.Key,
                error => error.Value))
            {
                Status = StatusCodes.Status400BadRequest,
            };

            return BadRequest(problemDetails);
        }

        return Created($"/api/energy-events/{result.Event!.Id}", result.Event);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await _energyEventService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
