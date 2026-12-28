using BeOk.Energy.Api.Contracts.Recovery;
using BeOk.Energy.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeOk.Energy.Api.Controllers;

[ApiController]
[Authorize(Policy = "user")]
[Route("api/recovery-plan")]
public sealed class RecoveryPlanController : ControllerBase
{
    private readonly IRecoveryPlanService _recoveryPlanService;

    public RecoveryPlanController(IRecoveryPlanService recoveryPlanService)
    {
        _recoveryPlanService = recoveryPlanService;
    }

    [HttpGet]
    public async Task<ActionResult<RecoveryPlanResponse>> Get(CancellationToken cancellationToken)
    {
        var plan = await _recoveryPlanService.GetActiveAsync(cancellationToken);
        if (plan is null)
        {
            return NoContent();
        }

        return Ok(plan);
    }

    [HttpPost("{id:guid}/day")]
    public async Task<ActionResult<RecoveryPlanResponse>> Day(Guid id, DayChoice request, CancellationToken token)
    {
        var result = await _recoveryPlanService.SetDayAsync(id, request, token);
        if (result.NotFound)
        {
            return NotFound();
        }

        return result.IsValid ? Ok(result.Plan) : BadRequest(BuildProblem(result.Errors));
    }

    [HttpPost("{id:guid}/edit")]
    public async Task<ActionResult<RecoveryPlanResponse>> Edit(Guid id, CreateRecoveryPlanRequest request, CancellationToken token)
    {
        var result = await _recoveryPlanService.EditAsync(id, request, token);
        if (result.NotFound)
        {
            return NotFound();
        }

        return result.IsValid ? Ok(result.Plan) : BadRequest(BuildProblem(result.Errors));
    }

    [HttpGet("history")]
    public Task<IReadOnlyList<ArchivedPlan>> History(CancellationToken token) => _recoveryPlanService.HistoryAsync(token);

    [HttpPost("{id:guid}/finish")]
    public async Task<IActionResult> Finish(Guid id, CancellationToken token) =>
        await _recoveryPlanService.FinishAsync(id, token) ? NoContent() : NotFound();

    [HttpPost]
    public async Task<ActionResult<RecoveryPlanResponse>> Create(
        CreateRecoveryPlanRequest request,
        CancellationToken cancellationToken)
    {
        var outcome = await _recoveryPlanService.CreateAsync(request, cancellationToken);
        if (!outcome.IsValid)
        {
            return BadRequest(BuildProblem(outcome.Errors));
        }

        return Created("/api/recovery-plan", outcome.Plan);
    }

    private static ValidationProblemDetails BuildProblem(IReadOnlyDictionary<string, string[]> errors)
    {
        return new ValidationProblemDetails(errors.ToDictionary(pair => pair.Key, pair => pair.Value))
        {
            Status = StatusCodes.Status400BadRequest,
        };
    }
}
