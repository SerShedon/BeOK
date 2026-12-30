using BeOk.Energy.Api.Contracts;
using BeOk.Energy.Api.Domain;
using BeOk.Energy.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeOk.Energy.Api.Controllers;

[ApiController]
[Authorize(Policy = "user")]
[Route("api/daily-state")]
public sealed class DailyStateController(DailyStateService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Read([FromQuery] string zone, CancellationToken token)
    {
        if (!DeviceCalendar.TryZone(zone, out var tz))
        {
            return BadRequest();
        }

        return Ok(await service.Read(tz, token));
    }

    [HttpPost("quests")]
    public async Task<IActionResult> ChangeQuest([FromQuery] string zone, QuestCommand input, CancellationToken token)
    {
        if (!DeviceCalendar.TryZone(zone, out var tz))
        {
            return BadRequest();
        }

        var result = await service.ChangeQuest(tz, input, token);
        return result.Value is { } day ? Ok(day)
            : Problem(statusCode: result.Conflict ? 409 : 400, title: result.Error);
    }

    [HttpPost]
    public async Task<IActionResult> Save([FromQuery] string zone, DayInput input, CancellationToken token)
    {
        if (!DeviceCalendar.TryZone(zone, out var tz))
        {
            return BadRequest();
        }

        var result = await service.Save(tz, input, token);
        return result.Value is { } day ? Ok(day)
            : Problem(statusCode: result.Conflict ? 409 : 400, title: result.Error);
    }
}
