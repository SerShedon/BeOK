using BeOk.Energy.Api.Contracts.EnergyEvents;
using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Domain;
using BeOk.Energy.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Controllers;

[ApiController]
[Authorize(Policy = "user")]
[Route("api/event-templates")]
public sealed class EventTemplatesController(BeOkDbContext db, ICurrentUserAccessor user) : ControllerBase
{
    private IQueryable<EventTemplate> Mine() => db.Set<EventTemplate>().Where(x => x.OwnerId == user.UserId);

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken token) =>
        Ok(await Mine().OrderBy(x => x.Type).ThenBy(x => x.Id)
            .Select(x => new { x.Id, x.Kind, x.Type, x.Context, x.Impact, x.Effort }).ToListAsync(token));

    [HttpPost]
    public async Task<IActionResult> Save(CreateEnergyEventRequest input, CancellationToken token)
    {
        var errors = EnergyEventValidation.Validate(input);
        if (errors.Count != 0)
        {
            return BadRequest(new ValidationProblemDetails(errors));
        }

        var template = new EventTemplate
        {
            OwnerId = user.UserId,
            Kind = input.Kind.Trim().ToLowerInvariant(),
            Type = input.Type.Trim(),
            Context = input.Context.Trim(),
            Impact = input.Impact,
            Effort = input.Effort
        };
        db.Add(template);
        await db.SaveChangesAsync(token);
        return Ok(new { template.Id });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken token)
    {
        var item = await Mine().SingleOrDefaultAsync(x => x.Id == id, token);
        if (item == null)
        {
            return NotFound();
        }

        db.Remove(item);
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateConcurrencyException) { return NotFound(); }
        return NoContent();
    }
}
