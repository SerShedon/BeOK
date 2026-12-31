using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Domain;
using BeOk.Energy.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Controllers;

public sealed record ReflectionInput(string? Moment, string? Wish, string? Step, string? Notes,
    int? Interest, int? Meaning, int? Energy);

[ApiController]
[Authorize(Policy = "user")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/reflections")]
public sealed class ReflectionsController(BeOkDbContext db, ICurrentUserAccessor user) : ControllerBase
{
    private IQueryable<Reflection> Mine() => db.Set<Reflection>().Where(x => x.OwnerId == user.UserId);

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken token) =>
        Ok(await Mine().OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Select(x => new { x.Id, x.CreatedAt, x.Moment, x.Wish, x.Step, x.Notes, x.Interest, x.Meaning, x.Energy })
            .ToListAsync(token));

    [HttpPost]
    public async Task<IActionResult> Save(ReflectionInput input, CancellationToken token)
    {
        string?[] texts = [input.Moment, input.Wish, input.Step, input.Notes];
        int?[] scores = [input.Interest, input.Meaning, input.Energy];
        if (texts.All(string.IsNullOrWhiteSpace) && scores.All(x => x == null) ||
            texts.Any(x => x?.Length > 2000) || input.Step?.Length > 120 || scores.Any(x => x is < 1 or > 5))
        {
            return Problem(statusCode: 400, title: "Добавьте хотя бы один ответ и проверьте длину текста и оценки.");
        }

        var entry = new Reflection
        {
            OwnerId = user.UserId,
            CreatedAt = DateTimeOffset.UtcNow,
            Moment = input.Moment?.Trim() ?? "",
            Wish = input.Wish?.Trim() ?? "",
            Step = input.Step?.Trim() ?? "",
            Notes = input.Notes?.Trim() ?? "",
            Interest = input.Interest,
            Meaning = input.Meaning,
            Energy = input.Energy
        };
        db.Add(entry);
        await db.SaveChangesAsync(token);
        return Ok(new { entry.Id, entry.CreatedAt });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken token)
    {
        var count = await Mine().Where(x => x.Id == id).ExecuteDeleteAsync(token);
        return count == 0 ? NotFound() : NoContent();
    }
}
