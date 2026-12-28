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

    [HttpPost("{id:guid}")]
    public async Task<ActionResult<EnergyEventResponse>> Update(
        Guid id, CreateEnergyEventRequest request, CancellationToken cancellationToken)
    {
        var result = await _energyEventService.UpdateAsync(id, request, cancellationToken);
        if (result is null)
        {
            return Problem(statusCode: 404, title: "Запись не найдена. Обновите журнал.");
        }

        return result.IsValid ? Ok(result.Event) :
            BadRequest(new ValidationProblemDetails(result.Errors.ToDictionary()) { Status = 400 });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var deleted = await _energyEventService.DeleteAsync(id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
