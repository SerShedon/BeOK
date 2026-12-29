using BeOk.Energy.Api.Contracts.Recovery;
using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Services;

public sealed class RecoveryPlanService : IRecoveryPlanService
{
    private readonly BeOkDbContext _dbContext;
    private readonly ICurrentUserAccessor _currentUser;
    private readonly TimeProvider _clock;

    public RecoveryPlanService(BeOkDbContext dbContext, ICurrentUserAccessor currentUser, TimeProvider? clock = null)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _clock = clock ?? TimeProvider.System;
    }

    public async Task<RecoveryPlanResponse?> GetActiveAsync(CancellationToken cancellationToken)
    {
        var plan = await GetActivePlanAsync(cancellationToken);
        if (plan is null)
        {
            return null;
        }

        var latestCheckIn = await GetLatestCheckInAsync(plan.Id, cancellationToken);
        return BuildResponse(plan, latestCheckIn);
    }

    public async Task<RecoveryPlanCreationOutcome> CreateAsync(
        CreateRecoveryPlanRequest request,
        CancellationToken cancellationToken)
    {
        var validation = RecoveryPlanFactory.Create(
            request.GoalText,
            request.HorizonDays,
            request.CriteriaText,
            request.Priorities,
            request.Practices);

        if (!validation.IsValid)
        {
            return new RecoveryPlanCreationOutcome(null, validation.Errors);
        }

        var ownerId = _currentUser.UserId;
        if (request.TimeZoneId is not null && !TimeZoneInfo.TryFindSystemTimeZoneById(request.TimeZoneId, out _))
        {
            return new(null, new Dictionary<string, string[]> { ["timeZoneId"] = ["Неизвестный часовой пояс."] });
        }

        var data = validation.Plan!;
        await using var transaction = _dbContext.Database.IsNpgsql()
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;
        if (transaction is not null)
        {
            // Lock the owner even when there is no previous plan to lock.
            await _dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT 1 FROM users WHERE \"Id\" = {ownerId} FOR UPDATE", cancellationToken);
        }

        var activePlans = await _dbContext.RecoveryPlans
            .Where(item => item.IsActive && item.OwnerId == ownerId)
            .ToListAsync(cancellationToken);

        foreach (var activePlan in activePlans)
        {
            activePlan.IsActive = false;
            activePlan.ClosedAt = _clock.GetUtcNow();
            activePlan.CloseReason = activePlan.Expired(activePlan.ClosedAt.Value) ? "expired" : "replaced";
        }

        if (activePlans.Count > 0)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        var plan = new RecoveryPlan
        {
            Id = Guid.CreateVersion7(),
            OwnerId = ownerId,
            GoalText = data.GoalText,
            HorizonDays = data.HorizonDays,
            CriteriaText = data.CriteriaText,
            LoadScore = data.LoadScore,
            IsActive = true,
            TimeZoneId = request.TimeZoneId,
            CreatedAt = _clock.GetUtcNow(),
            Priorities = data.Priorities.ToList(),
            Practices = data.Practices.ToList(),
        };

        _dbContext.RecoveryPlans.Add(plan);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return new RecoveryPlanCreationOutcome(BuildResponse(plan, latestCheckIn: null), new Dictionary<string, string[]>());
    }

    public async Task<RecoveryCheckInOutcome> SubmitCheckInAsync(
        CreateRecoveryCheckInRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = _dbContext.Database.IsNpgsql()
            ? await _dbContext.Database.BeginTransactionAsync(cancellationToken)
            : null;
        if (transaction is not null)
        {
            await _dbContext.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT 1 FROM recovery_plans WHERE \"OwnerId\" = {_currentUser.UserId} AND \"Id\" = {request.PlanId} FOR UPDATE", cancellationToken);
        }

        var plan = await GetActivePlanAsync(cancellationToken);
        if (request.PlanId != Guid.Empty && plan?.Id != request.PlanId)
        {
            return new(null, new Dictionary<string, string[]> { ["plan"] = ["План изменился. Обновите страницу."] }) { Conflict = true };
        }

        if (plan is null || request.PlanId == Guid.Empty)
        {
            return new RecoveryCheckInOutcome(
                null,
                new Dictionary<string, string[]> { ["plan"] = ["Укажите активный план восстановления."] });
        }

        var errors = new Dictionary<string, string[]>();
        if (!DeviceCalendar.TryZone(request.TimeZoneId, out _))
        {
            errors["timeZoneId"] = ["Неизвестный часовой пояс."];
        }

        if (request.Energy is < 1 or > 5)
        {
            errors["energy"] = ["Энергия должна быть числом от 1 до 5."];
        }

        if (request.Stress is < 1 or > 5)
        {
            errors["stress"] = ["Стресс должен быть числом от 1 до 5."];
        }

        if (!RecoveryProgressMapping.TryParse(request.Progress, out var progress))
        {
            errors["progress"] = ["Прогресс должен быть on-track, partial или off-track."];
        }

        if (errors.Count != 0)
        {
            return new RecoveryCheckInOutcome(null, errors);
        }

        var checkIn = new RecoveryCheckIn
        {
            Id = Guid.CreateVersion7(),
            OwnerId = plan.OwnerId,
            TimeZoneId = request.TimeZoneId,
            RecoveryPlanId = plan.Id,
            Energy = request.Energy,
            Stress = request.Stress,
            Progress = progress,
            Overload = request.Overload || progress == RecoveryProgress.OffTrack,
            CreatedAt = _clock.GetUtcNow(),
        };

        checkIn.LoadAtCheckIn = PlanLoadAdapter.LoadForDay(plan, plan.LocalDay(checkIn.CreatedAt));
        _dbContext.RecoveryCheckIns.Add(checkIn);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        var adjusted = BuildResponse(plan, checkIn);
        var submission = new RecoveryCheckInSubmissionResponse(
            ToCheckInResponse(checkIn, adjusted.LoadScore),
            adjusted);

        return new RecoveryCheckInOutcome(submission, new Dictionary<string, string[]>());
    }

    public async Task<IReadOnlyList<RecoveryCheckInResponse>> GetCheckInsAsync(CancellationToken cancellationToken)
    {
        var plan = await GetActivePlanAsync(cancellationToken);
        if (plan is null)
        {
            return [];
        }

        var ownerId = _currentUser.UserId;
        var checkIns = await _dbContext.RecoveryCheckIns
            .AsNoTracking()
            .Where(item => item.RecoveryPlanId == plan.Id && item.OwnerId == ownerId)
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.Id)
            .ToListAsync(cancellationToken);

        return checkIns.Select(item => ToCheckInResponse(item, PlanLoadAdapter.HistoricalLoad(plan, item))).ToList();
    }

    private async Task<RecoveryPlan?> GetActivePlanAsync(CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.UserId;
        var plan = await _dbContext.RecoveryPlans
            .Where(item => item.IsActive && item.OwnerId == ownerId)
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.Id)
            .FirstOrDefaultAsync(cancellationToken);
        return plan is not null && !plan.Expired(_clock.GetUtcNow()) ? plan : null;
    }

    public async Task<RecoveryPlanCreationOutcome> EditAsync(Guid id, CreateRecoveryPlanRequest request, CancellationToken token)
    {
        var plan = await GetActivePlanAsync(token);
        if (plan is null || plan.Id != id)
        {
            return new RecoveryPlanCreationOutcome(null, new Dictionary<string, string[]>()) { NotFound = true };
        }

        var validation = RecoveryPlanFactory.Create(request.GoalText, plan.HorizonDays, request.CriteriaText,
            request.Priorities, request.Practices);
        if (!validation.IsValid)
        {
            return new(null, validation.Errors);
        }

        var entries = await _dbContext.RecoveryCheckIns
            .Where(c => c.OwnerId == plan.OwnerId && c.RecoveryPlanId == id && c.LoadAtCheckIn == null)
            .ToListAsync(token);
        foreach (var entry in entries)
        {
            entry.LoadAtCheckIn = PlanLoadAdapter.HistoricalLoad(plan, entry);
        }

        var log = plan.Log ?? new PlanLog([], []);
        var old = new PlanVersion(_clock.GetUtcNow(), plan.GoalText, plan.CriteriaText,
            [.. plan.Priorities], [.. plan.Practices]);
        plan.Log = log with { Versions = [old, .. log.Versions] };
        var data = validation.Plan!;
        plan.GoalText = data.GoalText;
        plan.CriteriaText = data.CriteriaText;
        plan.Priorities = [.. data.Priorities];
        plan.Practices = [.. data.Practices];
        plan.LoadScore = data.LoadScore;
        if (!await SaveChangesAsync(token))
        {
            return new(null, new Dictionary<string, string[]> { ["plan"] = ["План изменился. Обновите страницу."] });
        }

        return new(BuildResponse(plan, await GetLatestCheckInAsync(id, token)), validation.Errors);
    }

    public async Task<RecoveryPlanCreationOutcome> SetDayAsync(Guid id, DayChoice request, CancellationToken token)
    {
        var plan = await GetActivePlanAsync(token);
        if (plan is null || plan.Id != id)
        {
            return new RecoveryPlanCreationOutcome(null, new Dictionary<string, string[]>()) { NotFound = true };
        }

        var log = plan.Log ?? new PlanLog([], []);
        var today = plan.LocalDay(_clock.GetUtcNow());
        var keys = plan.Priorities.Select(x => "p:" + x).Concat(plan.Practices.Select(x => "r:" + x)).ToHashSet();
        var selected = request.Done.Concat(request.Hidden).ToArray();
        if (request.Date != today || selected.Any(k => !keys.Contains(k)) ||
            selected.Distinct().Count() != selected.Length || request.Hidden.Length >= keys.Count)
        {
            return new(null, new Dictionary<string, string[]> { ["day"] = ["Проверьте дату и оставьте хотя бы один шаг."] });
        }

        // Preserve work completed before a same-day edit removed or renamed a step.
        var old = log.Days.FirstOrDefault(d => d.Date == today);
        var done = request.Done.Concat((old?.Done ?? []).Except(keys)).ToArray();
        var day = new PlanDay(today, done, request.Hidden);
        plan.Log = log with { Days = [day, .. log.Days.Where(d => d.Date != today)] };
        if (!await SaveChangesAsync(token))
        {
            return new(null, new Dictionary<string, string[]> { ["day"] = ["План изменился. Обновите страницу."] });
        }

        return new(BuildResponse(plan, await GetLatestCheckInAsync(id, token)), new Dictionary<string, string[]>());
    }

    public async Task<bool> FinishAsync(Guid id, CancellationToken token)
    {
        var plan = await GetActivePlanAsync(token);
        if (plan is null || plan.Id != id)
        {
            return false;
        }

        plan.IsActive = false;
        plan.ClosedAt = _clock.GetUtcNow();
        plan.CloseReason = "finished";
        return await SaveChangesAsync(token);
    }

    private async Task<bool> SaveChangesAsync(CancellationToken token)
    {
        try
        {
            await _dbContext.SaveChangesAsync(token);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public async Task<IReadOnlyList<ArchivedPlan>> HistoryAsync(CancellationToken token)
    {
        var owner = _currentUser.UserId;
        var now = _clock.GetUtcNow();
        var all = await _dbContext.RecoveryPlans.AsNoTracking().Where(x => x.OwnerId == owner)
            .OrderByDescending(x => x.CreatedAt).ToListAsync(token);
        var plans = all.Where(x => !x.IsActive || x.Expired(now)).ToList();
        if (plans.Count == 0)
        {
            return [];
        }

        var ids = plans.Select(x => x.Id).ToArray();
        var entries = await _dbContext.RecoveryCheckIns.AsNoTracking()
            .Where(x => x.OwnerId == owner && ids.Contains(x.RecoveryPlanId))
            .OrderByDescending(x => x.CreatedAt).ToListAsync(token);
        var grouped = entries.ToLookup(x => x.RecoveryPlanId);
        return plans.Select(p => new ArchivedPlan(BuildResponse(p, null),
            p.IsActive ? "expired" : p.CloseReason ?? "replaced",
            p.ClosedAt is null || p.CloseReason == "expired" ? p.EndDate : p.LocalDay(p.ClosedAt.Value),
            grouped[p.Id].Select(x => ToCheckInResponse(x, PlanLoadAdapter.HistoricalLoad(p, x))).ToList())).ToList();
    }

    private async Task<RecoveryCheckIn?> GetLatestCheckInAsync(Guid planId, CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.UserId;
        return await _dbContext.RecoveryCheckIns
            .AsNoTracking()
            .Where(item => item.RecoveryPlanId == planId && item.OwnerId == ownerId)
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private RecoveryPlanResponse BuildResponse(RecoveryPlan plan, RecoveryCheckIn? latestCheckIn)
    {
        var today = plan.LocalDay(_clock.GetUtcNow());
        return Describe(plan, latestCheckIn is not null && plan.LocalDay(latestCheckIn.CreatedAt) == today ? latestCheckIn : null)
            with
        {
            Id = plan.Id,
            Today = today,
            EndDate = plan.EndDate,
            Log = plan.Log ?? new([], []),
            LoadScore = PlanLoadAdapter.LoadForDay(plan, today),
        };
    }

    private static RecoveryPlanResponse Describe(RecoveryPlan plan, RecoveryCheckIn? latestCheckIn)
    {
        var goal = new RecoveryGoalResponse(
            plan.GoalText,
            plan.HorizonDays,
            plan.CriteriaText,
            plan.CreatedAt);

        if (latestCheckIn is null)
        {
            return new RecoveryPlanResponse(goal, plan.Priorities, plan.Practices, plan.LoadScore, null);
        }

        var suggest = PlanLoadAdapter.SuggestSimplification(latestCheckIn.Energy, latestCheckIn.Stress,
            latestCheckIn.Progress, latestCheckIn.Overload);
        var adjustment = new DailyAdjustmentResponse(
            suggest ? "Можно упростить план на сегодня." : "План оставлен без увеличения нагрузки.",
            latestCheckIn.CreatedAt, latestCheckIn.Energy, latestCheckIn.Stress,
            latestCheckIn.Progress.ToApiValue(), latestCheckIn.Overload, plan.LoadScore, suggest);
        return new RecoveryPlanResponse(goal, plan.Priorities, plan.Practices, plan.LoadScore, adjustment);
    }

    private static RecoveryCheckInResponse ToCheckInResponse(RecoveryCheckIn checkIn, int loadScore)
    {
        return new RecoveryCheckInResponse(
            checkIn.Id,
            checkIn.Energy,
            checkIn.Stress,
            checkIn.Progress.ToApiValue(),
            checkIn.Overload,
            checkIn.CreatedAt,
            loadScore);
    }
}
