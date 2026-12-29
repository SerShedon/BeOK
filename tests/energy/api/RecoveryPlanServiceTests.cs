using BeOk.Energy.Api.Contracts.Recovery;
using BeOk.Energy.Api.Data;
using BeOk.Energy.Api.Domain;
using BeOk.Energy.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace BeOk.Energy.Api.Tests;

public sealed class RecoveryPlanServiceTests
{
    private static readonly Guid OwnerId = Guid.CreateVersion7();

    [Fact]
    public async Task GetActive_returns_null_when_no_plan_exists()
    {
        await using var dbContext = CreateDbContext();
        var service = new RecoveryPlanService(dbContext, new FixedCurrentUser(OwnerId));

        var plan = await service.GetActiveAsync(CancellationToken.None);

        plan.Should().BeNull();
    }

    [Fact]
    public async Task Create_persists_plan_and_returns_base_view()
    {
        await using var dbContext = CreateDbContext();
        var service = new RecoveryPlanService(dbContext, new FixedCurrentUser(OwnerId));

        var outcome = await service.CreateAsync(
            new CreateRecoveryPlanRequest(
                "Снизить вечернее истощение",
                7,
                "4 из 7 дней заканчиваю работу без перегруза",
                ["Одна ключевая задача", "Буфер между встречами"],
                ["10 минут прогулки"]),
            CancellationToken.None);

        outcome.IsValid.Should().BeTrue();
        outcome.Plan.Should().NotBeNull();
        outcome.Plan!.LoadScore.Should().Be(5);
        outcome.Plan.DailyAdjustment.Should().BeNull();
        (await dbContext.RecoveryPlans.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Create_returns_errors_without_persisting_invalid_plan()
    {
        await using var dbContext = CreateDbContext();
        var service = new RecoveryPlanService(dbContext, new FixedCurrentUser(OwnerId));

        var outcome = await service.CreateAsync(
            new CreateRecoveryPlanRequest("", 7, "", [], []),
            CancellationToken.None);

        outcome.IsValid.Should().BeFalse();
        outcome.Errors.Keys.Should().Contain(["goalText", "criteriaText", "priorities", "practices"]);
        (await dbContext.RecoveryPlans.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Creating_a_new_plan_deactivates_the_previous_one()
    {
        await using var dbContext = CreateDbContext();
        var service = new RecoveryPlanService(dbContext, new FixedCurrentUser(OwnerId));

        await service.CreateAsync(ValidPlan("Первый план"), CancellationToken.None);
        await service.CreateAsync(ValidPlan("Второй план"), CancellationToken.None);

        var active = await dbContext.RecoveryPlans.Where(plan => plan.IsActive).ToListAsync();
        active.Should().ContainSingle();
        active[0].GoalText.Should().Be("Второй план");
    }

    [Fact]
    public async Task Submit_check_in_without_active_plan_returns_error()
    {
        await using var dbContext = CreateDbContext();
        var service = new RecoveryPlanService(dbContext, new FixedCurrentUser(OwnerId));

        var outcome = await service.SubmitCheckInAsync(
            new CreateRecoveryCheckInRequest(3, 3, "on-track", false, Guid.Empty),
            CancellationToken.None);

        outcome.IsValid.Should().BeFalse();
        outcome.Errors.Should().ContainKey("plan");
        (await dbContext.RecoveryCheckIns.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Submit_check_in_adapts_plan_without_increasing_load()
    {
        await using var dbContext = CreateDbContext();
        var service = new RecoveryPlanService(dbContext, new FixedCurrentUser(OwnerId));
        var created = await service.CreateAsync(ValidPlan("План"), CancellationToken.None);
        var baselineLoad = created.Plan!.LoadScore;

        var outcome = await service.SubmitCheckInAsync(
            new CreateRecoveryCheckInRequest(1, 5, "off-track", true, dbContext.RecoveryPlans.Single().Id),
            CancellationToken.None);

        outcome.IsValid.Should().BeTrue();
        outcome.Submission.Should().NotBeNull();
        outcome.Submission!.Plan.LoadScore.Should().Be(baselineLoad);
        outcome.Submission.Plan.DailyAdjustment.Should().NotBeNull();
        outcome.Submission.Plan.DailyAdjustment!.Note.Should().Contain("Можно упростить");
        (await dbContext.RecoveryCheckIns.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Submit_check_in_rejects_out_of_range_values()
    {
        await using var dbContext = CreateDbContext();
        var service = new RecoveryPlanService(dbContext, new FixedCurrentUser(OwnerId));
        await service.CreateAsync(ValidPlan("План"), CancellationToken.None);

        var outcome = await service.SubmitCheckInAsync(
            new CreateRecoveryCheckInRequest(0, 6, "unknown", false, dbContext.RecoveryPlans.Single().Id),
            CancellationToken.None);

        outcome.IsValid.Should().BeFalse();
        outcome.Errors.Keys.Should().Contain(["energy", "stress", "progress"]);
    }

    [Fact]
    public async Task Get_check_ins_returns_history_newest_first()
    {
        await using var dbContext = CreateDbContext();
        var service = new RecoveryPlanService(dbContext, new FixedCurrentUser(OwnerId));
        await service.CreateAsync(ValidPlan("План"), CancellationToken.None);
        await service.SubmitCheckInAsync(new CreateRecoveryCheckInRequest(3, 3, "on-track", false, dbContext.RecoveryPlans.Single().Id), CancellationToken.None);
        await service.SubmitCheckInAsync(new CreateRecoveryCheckInRequest(2, 4, "partial", true, dbContext.RecoveryPlans.Single().Id), CancellationToken.None);

        var history = await service.GetCheckInsAsync(CancellationToken.None);

        history.Should().HaveCount(2);
        history[0].Energy.Should().Be(2);
        history[1].Energy.Should().Be(3);
    }

    [Fact]
    public async Task Daily_choices_are_owner_scoped_reversible_and_expire()
    {
        await using var db = CreateDbContext();
        var clock = new TestClock();
        var service = new RecoveryPlanService(db, new FixedCurrentUser(OwnerId), clock);
        var other = new RecoveryPlanService(db, new FixedCurrentUser(Guid.NewGuid()), clock);
        var plan = (await service.CreateAsync(ValidPlan("Цель") with { TimeZoneId = "Europe/Moscow" }, default)).Plan!;
        var choice = new DayChoice(plan.Today, ["p:Приоритет 1"], ["r:Практика 2"]);
        (await other.SetDayAsync(plan.Id, choice, default)).NotFound.Should().BeTrue();
        (await service.SetDayAsync(plan.Id, choice with { Hidden = choice.Done }, default)).IsValid.Should().BeFalse();
        (await service.SetDayAsync(plan.Id, choice, default)).Plan!.LoadScore.Should().Be(8);
        (await service.SetDayAsync(plan.Id, choice with { Done = [] }, default)).Plan!.Log.Days.Single().Done.Should().BeEmpty();
        await service.SetDayAsync(plan.Id, choice, default);
        clock.Now = clock.Now.AddMinutes(1);
        (await service.SetDayAsync(plan.Id, choice, default)).IsValid.Should().BeFalse();
        var next = await service.GetActiveAsync(default);
        next!.Today.Should().Be(plan.Today.AddDays(1));
        next.Log.Days.Single().Done.Should().Equal(choice.Done);
        next.LoadScore.Should().Be(plan.LoadScore);
    }

    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.Parse("2026-12-01T20:59:00Z");
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task Plans_end_at_local_midnight_or_by_owner_and_keep_history()
    {
        await using var db = CreateDbContext();
        var clock = new TestClock();
        var service = new RecoveryPlanService(db, new FixedCurrentUser(OwnerId), clock);
        var other = new RecoveryPlanService(db, new FixedCurrentUser(Guid.NewGuid()), clock);
        var request = ValidPlan("Цель") with { TimeZoneId = "Europe/Moscow" };
        var plan = (await service.CreateAsync(request, default)).Plan!;
        await service.SubmitCheckInAsync(new(3, 3, "partial", false, plan.Id), default);
        clock.Now = clock.Now.AddDays(6);
        (await service.GetActiveAsync(default))!.DailyAdjustment.Should().BeNull();
        clock.Now = clock.Now.AddMinutes(1);
        (await service.GetActiveAsync(default)).Should().BeNull();
        (await service.HistoryAsync(default)).Should().ContainSingle().Which.Reason.Should().Be("expired");
        var next = (await service.CreateAsync(request, default)).Plan!;
        (await other.FinishAsync(next.Id, default)).Should().BeFalse();
        (await service.FinishAsync(plan.Id, default)).Should().BeFalse();
        (await service.FinishAsync(next.Id, default)).Should().BeTrue();
        (await other.HistoryAsync(default)).Should().BeEmpty();
        var history = await service.HistoryAsync(default);
        history.Should().HaveCount(2);
        history.Last().CheckIns.Should().ContainSingle();
        history.First().Reason.Should().Be("finished");
    }

    private static CreateRecoveryPlanRequest ValidPlan(string goal)
    {
        return new CreateRecoveryPlanRequest(
            goal,
            7,
            "4 из 7 дней без перегруза",
            ["Приоритет 1", "Приоритет 2", "Приоритет 3"],
            ["Практика 1", "Практика 2", "Практика 3"]);
    }

    private static BeOkDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<BeOkDbContext>()
            .UseInMemoryDatabase($"recovery-{Guid.NewGuid()}")
            .Options;

        return new BeOkDbContext(options);
    }
}
