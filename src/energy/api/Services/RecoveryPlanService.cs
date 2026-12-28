using BeOk.Energy.Api.Contracts.Recovery;
using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Services;

public sealed class RecoveryPlanService : IRecoveryPlanService
{
    private readonly BeOkDbContext _dbContext;
    private readonly ICurrentUserAccessor _currentUser;

    public RecoveryPlanService(BeOkDbContext dbContext, ICurrentUserAccessor currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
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
            CreatedAt = DateTimeOffset.UtcNow,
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
        var plan = await GetActivePlanAsync(cancellationToken);
        if (plan is null)
        {
            return new RecoveryCheckInOutcome(
                null,
                new Dictionary<string, string[]> { ["plan"] = ["Сначала сохраните цель восстановления и фокус-план."] });
        }

        var errors = new Dictionary<string, string[]>();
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
            RecoveryPlanId = plan.Id,
            Energy = request.Energy,
            Stress = request.Stress,
            Progress = progress,
            Overload = request.Overload,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        _dbContext.RecoveryCheckIns.Add(checkIn);
        await _dbContext.SaveChangesAsync(cancellationToken);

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

        return checkIns.Select(item => ToCheckInResponse(item, Adapt(plan, item).LoadScore)).ToList();
    }

    private async Task<RecoveryPlan?> GetActivePlanAsync(CancellationToken cancellationToken)
    {
        var ownerId = _currentUser.UserId;
        return await _dbContext.RecoveryPlans
            .AsNoTracking()
            .Where(item => item.IsActive && item.OwnerId == ownerId)
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.Id)
            .FirstOrDefaultAsync(cancellationToken);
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

    private static RecoveryPlanResponse BuildResponse(RecoveryPlan plan, RecoveryCheckIn? latestCheckIn)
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

        var adapted = Adapt(plan, latestCheckIn);
        var adjustment = new DailyAdjustmentResponse(
            adapted.DailyAdjustment.Note,
            adapted.DailyAdjustment.CheckInAt,
            adapted.DailyAdjustment.Energy,
            adapted.DailyAdjustment.Stress,
            adapted.DailyAdjustment.Progress,
            adapted.DailyAdjustment.Overload,
            adapted.DailyAdjustment.BaselineLoad);

        return new RecoveryPlanResponse(goal, adapted.Priorities, adapted.Practices, adapted.LoadScore, adjustment);
    }

    private static AdaptedPlan Adapt(RecoveryPlan plan, RecoveryCheckIn latestCheckIn)
    {
        var planData = new RecoveryPlanData
        {
            GoalText = plan.GoalText,
            HorizonDays = plan.HorizonDays,
            CriteriaText = plan.CriteriaText,
            Priorities = plan.Priorities,
            Practices = plan.Practices,
            LoadScore = plan.LoadScore,
        };

        return PlanLoadAdapter.Adapt(
            planData,
            latestCheckIn.Energy,
            latestCheckIn.Stress,
            latestCheckIn.Progress.ToApiValue(),
            latestCheckIn.Overload,
            latestCheckIn.CreatedAt);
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
