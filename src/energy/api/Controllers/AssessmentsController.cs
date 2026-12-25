using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Domain;
using BeOk.Energy.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Controllers;

[ApiController]
[Authorize(Policy = "user")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("api/assessments")]
public sealed class AssessmentsController(BeOkDbContext db, ICurrentUserAccessor user) : ControllerBase
{
    public record Answers(int[] Factors, int[] Zones);

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken token)
    {
        var rows = await db.Set<Assessment>().AsNoTracking().Where(x => x.OwnerId == user.UserId)
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).ToListAsync(token);
        return Ok(new
        {
            AssessmentScale.Factors,
            AssessmentScale.Zones,
            History = rows.Select((row, i) => AssessmentScale.Profile(row, rows.ElementAtOrDefault(i + 1)))
        });
    }

    [HttpPost("preview")]
    public IActionResult Preview([FromBody] int[] factors) =>
        AssessmentScale.Valid(factors, AssessmentScale.Factors.Length)
            ? Ok(AssessmentScale.Rank(factors))
            : Problem(statusCode: 400, title: "Заполните все вопросы о контексте.");

    [HttpPost]
    public async Task<IActionResult> Save(Answers answers, CancellationToken token)
    {
        if (!AssessmentScale.Valid(answers.Factors, AssessmentScale.Factors.Length) ||
            !AssessmentScale.Valid(answers.Zones, AssessmentScale.Zones.Length))
        {
            return Problem(statusCode: 400, title: "Опрос неполный. Выберите частоту для каждого ответа.");
        }

        db.Add(new Assessment
        {
            Id = Guid.CreateVersion7(),
            OwnerId = user.UserId,
            CreatedAt = DateTimeOffset.UtcNow,
            Factors = answers.Factors,
            Zones = answers.Zones
        });
        await db.SaveChangesAsync(token);
        return await Get(token);
    }
}
