using BeOk.Energy.Api.Contracts.Recovery;
using BeOk.Energy.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeOk.Energy.Api.Controllers;

[ApiController]
[Authorize(Policy = "user")]
[Route("api/recovery-checkins")]
public sealed class RecoveryCheckInsController : ControllerBase
{
    private readonly IRecoveryPlanService _recoveryPlanService;

    public RecoveryCheckInsController(IRecoveryPlanService recoveryPlanService)
    {
        _recoveryPlanService = recoveryPlanService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RecoveryCheckInResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var checkIns = await _recoveryPlanService.GetCheckInsAsync(cancellationToken);
        return Ok(checkIns);
    }

    [HttpPost]
    public async Task<ActionResult<RecoveryCheckInSubmissionResponse>> Create(
        CreateRecoveryCheckInRequest request,
        CancellationToken cancellationToken)
    {
        var outcome = await _recoveryPlanService.SubmitCheckInAsync(request, cancellationToken);
        if (outcome.Conflict)
        {
            return Conflict(new ValidationProblemDetails(outcome.Errors.ToDictionary()) { Status = 409 });
        }

        if (!outcome.IsValid)
        {
            return BadRequest(BuildProblem(outcome.Errors));
        }

        return Created("/api/recovery-checkins", outcome.Submission);
    }

    private static ValidationProblemDetails BuildProblem(IReadOnlyDictionary<string, string[]> errors)
    {
        return new ValidationProblemDetails(errors.ToDictionary(pair => pair.Key, pair => pair.Value))
        {
            Status = StatusCodes.Status400BadRequest,
        };
    }
}
