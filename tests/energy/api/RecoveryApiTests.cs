using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace BeOk.Energy.Api.Tests;

[Collection(PostgresApiCollection.Name)]
public sealed class RecoveryApiTests(PostgresApiFixture fixture)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Concurrent_replacements_leave_one_active_plan()
    {
        await fixture.ResetAsync();

        var responses = await Task.WhenAll(Enumerable.Range(1, 6).Select(i =>
            CreatePlanAsync($"Снизить вечернее истощение {i}", 7, ["Одна задача"], ["Прогулка"])));

        responses.Should().OnlyContain(response => response.StatusCode == HttpStatusCode.Created);
        (await fixture.CountActivePlansAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Get_returns_no_content_when_plan_missing()
    {
        await fixture.ResetAsync();

        var response = await fixture.Client.GetAsync("/api/recovery-plan");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Post_creates_plan_and_get_returns_it()
    {
        await fixture.ResetAsync();

        var created = await CreatePlanAsync("Снизить вечернее истощение", 7,
            ["Одна ключевая задача", "Буфер между встречами"], ["10 минут прогулки"]);

        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var plan = await created.Content.ReadFromJsonAsync<PlanDto>(JsonOptions);
        plan.Should().NotBeNull();
        plan!.Goal.Text.Should().Be("Снизить вечернее истощение");
        plan.LoadScore.Should().Be(5);
        plan.DailyAdjustment.Should().BeNull();

        var fetched = await fixture.Client.GetFromJsonAsync<PlanDto>("/api/recovery-plan", JsonOptions);
        fetched!.Goal.Text.Should().Be("Снизить вечернее истощение");
    }

    [Fact]
    public async Task Post_rejects_overscoped_goal()
    {
        await fixture.ResetAsync();

        var response = await fixture.Client.PostAsJsonAsync("/api/recovery-plan", new
        {
            goalText = "Полностью изменить все аспекты жизни сразу и всегда держать идеальный режим",
            horizonDays = 7,
            criteriaText = "Сделать сразу много направлений",
            priorities = new[] { "Одна ключевая задача" },
            practices = new[] { "10 минут прогулки" },
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Post_check_in_without_plan_is_rejected()
    {
        await fixture.ResetAsync();

        var response = await fixture.Client.PostAsJsonAsync("/api/recovery-checkins", new
        {
            energy = 3,
            stress = 3,
            progress = "on-track",
            overload = false,
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Check_in_suggests_changes_without_removing_steps()
    {
        await fixture.ResetAsync();
        var created = await CreatePlanAsync("План", 7,
            ["Приоритет 1", "Приоритет 2", "Приоритет 3"], ["Практика 1", "Практика 2", "Практика 3"]);
        var baseline = await created.Content.ReadFromJsonAsync<PlanDto>(JsonOptions);

        var response = await fixture.Client.PostAsJsonAsync("/api/recovery-checkins", new
        {
            planId = baseline!.Id,
            energy = 1,
            stress = 5,
            progress = "off-track",
            overload = true,
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var submission = await response.Content.ReadFromJsonAsync<SubmissionDto>(JsonOptions);
        submission.Should().NotBeNull();
        submission!.Plan.LoadScore.Should().BeLessThanOrEqualTo(baseline!.LoadScore);
        submission.Plan.DailyAdjustment.Should().NotBeNull();
        submission.Plan.DailyAdjustment!.Note.Should().Contain("Можно упростить");

        var history = await fixture.Client.GetFromJsonAsync<List<CheckInDto>>("/api/recovery-checkins", JsonOptions);
        history.Should().ContainSingle().Which.LoadScore.Should().Be(submission.Plan.LoadScore);
        submission.CheckIn.LoadScore.Should().Be(baseline.LoadScore);
        var next = await fixture.Client.PostAsJsonAsync("/api/recovery-checkins", new
        {
            planId = baseline.Id,
            energy = 5,
            stress = 1,
            progress = "on-track",
            overload = false,
        });
        next.EnsureSuccessStatusCode();
        var both = await fixture.Client.GetFromJsonAsync<List<CheckInDto>>("/api/recovery-checkins", JsonOptions);
        both!.Select(item => item.LoadScore).Should().Equal(baseline.LoadScore, submission.CheckIn.LoadScore);
        (await CreatePlanAsync("Новый план", 7, ["Дело"], ["Пауза"])).EnsureSuccessStatusCode();
        var stale = await fixture.Client.PostAsJsonAsync("/api/recovery-checkins",
            new { planId = baseline.Id, energy = 2, stress = 2, progress = "on-track", overload = false });
        stale.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var empty = await fixture.Client.GetFromJsonAsync<List<CheckInDto>>("/api/recovery-checkins", JsonOptions);
        empty.Should().BeEmpty();
    }

    [Fact]
    public async Task Device_zone_is_saved_with_both_utc_instants()
    {
        await fixture.ResetAsync();
        const string timeZoneId = "Europe/Moscow";
        var created = await CreatePlanAsync("План", 7, ["Дело"], ["Пауза"]);
        var plan = await created.Content.ReadFromJsonAsync<PlanDto>(JsonOptions);
        var entry = new { kind = "drainer", type = "Почта", context = "Работа", impact = 3, timeZoneId };
        (await fixture.Client.PostAsJsonAsync("/api/energy-events", entry)).EnsureSuccessStatusCode();
        var check = new { planId = plan!.Id, energy = 3, stress = 3, progress = "on-track", overload = false, timeZoneId };
        (await fixture.Client.PostAsJsonAsync("/api/recovery-checkins", check)).EnsureSuccessStatusCode();
        (await fixture.Client.PostAsJsonAsync("/api/energy-events", entry with { timeZoneId = "unknown" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await fixture.Client.PostAsJsonAsync("/api/recovery-checkins", check with { timeZoneId = "unknown" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        await using var db = fixture.OpenDatabase();
        var stored = db.EnergyEvents.Single();
        var recorded = db.RecoveryCheckIns.Single();
        stored.TimeZoneId.Should().Be(timeZoneId);
        recorded.TimeZoneId.Should().Be(timeZoneId);
        stored.CreatedAt.Offset.Should().Be(TimeSpan.Zero);
        recorded.CreatedAt.Offset.Should().Be(TimeSpan.Zero);
    }

    private Task<HttpResponseMessage> CreatePlanAsync(
        string goal,
        int horizon,
        string[] priorities,
        string[] practices)
    {
        return fixture.Client.PostAsJsonAsync("/api/recovery-plan", new
        {
            goalText = goal,
            horizonDays = horizon,
            criteriaText = "4 из 7 дней без перегруза",
            priorities,
            practices,
        });
    }

    private sealed record PlanDto(Guid Id, GoalDto Goal, List<string> Priorities, List<string> Practices, int LoadScore, DailyAdjustmentDto? DailyAdjustment);

    private sealed record GoalDto(string Text, int HorizonDays, string Criteria, DateTimeOffset CreatedAt);

    private sealed record DailyAdjustmentDto(string Note, DateTimeOffset CheckInAt, int Energy, int Stress, string Progress, bool Overload, int BaselineLoad);

    private sealed record SubmissionDto(CheckInDto CheckIn, PlanDto Plan);

    private sealed record CheckInDto(Guid Id, int Energy, int Stress, string Progress, bool Overload, DateTimeOffset CreatedAt, int LoadScore);
}
