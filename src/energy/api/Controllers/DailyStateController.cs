using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Domain;
using BeOk.Energy.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BeOk.Energy.Api.Controllers;

public sealed record DayInput(DateOnly Day, int Revision, int? Mood, int? Energy,
    int? Sleep, bool SleepPlus, int? Screen, bool ScreenPlus, int? Steps, bool StepsPlus, int Goal,
    bool? Rest, bool? Alcohol, bool? Walk, bool? Stretch, bool Workout, bool Music, bool Talk, bool RenewWalk);

[ApiController]
[Authorize(Policy = "user")]
[Route("api/daily-state")]
public sealed class DailyStateController(BeOkDbContext db, ICurrentUserAccessor user, TimeProvider? clock = null) : ControllerBase
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    private IQueryable<DailyState> Mine()
    {
        var owner = user.UserId;
        return db.Set<DailyState>().Where(x => x.OwnerId == owner);
    }

    private IActionResult Stale() => Problem(statusCode: 409, title: "День или ответы изменились. Загрузите свежие данные.");

    [HttpGet]
    public async Task<IActionResult> Read([FromQuery] string zone, CancellationToken token)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(zone, out var tz))
        {
            return BadRequest();
        }

        var now = _clock.GetUtcNow();
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, tz).DateTime);
        var rows = await Mine().AsNoTracking().Where(x => x.Day <= day)
            .OrderByDescending(x => x.Day).Take(31).ToListAsync(token);
        var current = rows.FirstOrDefault(x => x.Day == day);
        var yesterday = rows.Any(x => x.Day == day.AddDays(-1) && x.Alcohol == true);
        return Ok(new
        {
            day,
            current,
            yesterday,
            effects = current?.Effects(now, yesterday).ToArray() ?? [],
            recentWalk = current?.RecentWalk(now),
            history = rows.Where(x => x.Day < day).Take(30).Select(x => new
            {
                x.Day,
                x.Mood,
                x.Energy,
                x.Experience,
                x.Sleep,
                x.SleepPlus,
                x.Screen,
                x.ScreenPlus,
                x.Steps,
                x.StepsPlus,
            }),
        });
    }

    [HttpPost]
    public async Task<IActionResult> Save([FromQuery] string zone, DayInput input, CancellationToken token)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(zone, out var tz))
        {
            return BadRequest();
        }

        var now = _clock.GetUtcNow();
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, tz).DateTime);
        if (day != input.Day)
        {
            return Stale();
        }

        if (input.Mood is < 1 or > 5 || input.Energy is < 1 or > 5 ||
            input.Sleep is < 0 or > 1440 || input.Screen is < 0 or > 1440 ||
            input.Steps is < 0 or > 200000 || input.Goal is < 1 or > 200000 ||
            input.SleepPlus && input.Sleep != 600 || input.ScreenPlus && input.Screen != 360 ||
            input.StepsPlus && input.Steps != 15000)
        {
            return Problem(statusCode: 400, title: "Проверьте выбранные значения.");
        }

        var state = await Mine().SingleOrDefaultAsync(x => x.Day == day, token);
        if ((state?.Revision ?? 0) != input.Revision)
        {
            return Stale();
        }

        if (state is null)
        {
            state = new DailyState { OwnerId = user.UserId, Day = day, Zone = zone };
            db.Add(state);
        }
        if (state.Screen > 120 && input.Screen is null or <= 120)
        {
            return Problem(statusCode: 400, title: "Лимит экрана уже превышен. Дебаф останется до полуночи.");
        }

        state.UpdatedAt = now;
        state.Revision++;
        state.Mood = input.Mood;
        state.Energy = input.Energy;
        state.Sleep = input.Sleep;
        state.SleepPlus = input.SleepPlus;
        state.Screen = input.Screen;
        state.ScreenPlus = input.ScreenPlus;
        state.Steps = input.Steps;
        state.StepsPlus = input.StepsPlus;
        state.Goal = input.Goal;
        state.Rest = input.Rest;
        state.Alcohol = input.Alcohol;
        if (input.Walk != state.Walk || input.RenewWalk)
        {
            state.WalkAt = input.Walk.HasValue ? now : null;
        }

        state.Walk = input.Walk;
        state.Stretch = input.Stretch;
        state.Workout = input.Workout;
        state.Music = input.Music;
        state.Talk = input.Talk;
        try
        {
            await db.SaveChangesAsync(token);
        }
        catch (DbUpdateConcurrencyException) { return Stale(); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Stale();
        }
        return await Read(zone, token);
    }
}
