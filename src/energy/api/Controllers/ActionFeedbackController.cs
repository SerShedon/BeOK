using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Domain;
using BeOk.Energy.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Controllers;

[ApiController]
[Authorize(Policy = "user")]
[Route("api/energy-insights/feedback")]
public sealed class ActionFeedbackController(
    IEnergyInsightsService insights, BeOkDbContext db, ICurrentUserAccessor user) : ControllerBase
{
    public record RequestBody(string ActionKey, string Rating);

    [HttpPost]
    public async Task<IActionResult> Save(RequestBody body, CancellationToken token)
    {
        if (body.Rating is not ("helped" or "neutral" or "worse"))
        {
            return Problem(statusCode: 400, title: "Выберите один из вариантов оценки.");
        }

        var now = DateTimeOffset.UtcNow;
        var current = await insights.GetAsync(now, token);
        if (!current.Actions.Any(action => action.ActionKey == body.ActionKey))
        {
            return Problem(statusCode: 409, title: "Список идей изменился. Обновите страницу.");
        }

        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO action_feedback ("Id", "OwnerId", "ActionKey", "Rating", "UpdatedAt")
            VALUES ({Guid.CreateVersion7()}, {user.UserId}, {body.ActionKey}, {body.Rating}, {now})
            ON CONFLICT ("OwnerId", "ActionKey") DO UPDATE
            SET "Rating" = EXCLUDED."Rating", "UpdatedAt" = EXCLUDED."UpdatedAt"
            """, token);
        return NoContent();
    }

    [HttpDelete("{key}")]
    public async Task<IActionResult> Delete(string key, CancellationToken token)
    {
        await db.Set<ActionFeedback>().Where(row => row.OwnerId == user.UserId && row.ActionKey == key)
            .ExecuteDeleteAsync(token);
        return NoContent();
    }
}
