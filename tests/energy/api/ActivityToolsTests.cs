using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BeOk.Energy.Api.Domain;

namespace BeOk.Energy.Api.Tests;

[Collection(PostgresApiCollection.Name)]
public sealed class ActivityToolsTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task Mood_impact_is_optional_validated_and_editable()
    {
        await fixture.ResetAsync();
        var api = fixture.Client;
        const string path = "/api/energy-events";
        var input = new { kind = "drainer", type = "A", context = "B", impact = 3, moodImpact = (int?)-2, timeZoneId = "UTC" };
        (await api.PostAsJsonAsync(path, input with { moodImpact = 3 })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var response = await api.PostAsJsonAsync(path, input);
        response.EnsureSuccessStatusCode();
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        created.GetProperty("moodImpact").GetInt32().Should().Be(-2);
        var url = path + "/" + created.GetProperty("id").GetGuid();
        foreach (var score in new int?[] { 2, 0, null })
        {
            (await api.PostAsJsonAsync(url, input with { moodImpact = score })).EnsureSuccessStatusCode();
            var saved = (await api.GetFromJsonAsync<JsonElement>(path))[0];
            saved.GetProperty("moodImpact").Deserialize<int?>().Should().Be(score);
        }
    }

    [Theory]
    [InlineData("/api/reflections")]
    [InlineData("/api/event-templates")]
    public async Task Saved_items_are_optional_private_and_removable(string path)
    {
        await fixture.ResetAsync();
        var api = fixture.Client;
        using var other = fixture.WithClock(TimeProvider.System);
        other.DefaultRequestHeaders.Add("X-Test-User", "unrelated");
        object input = path.EndsWith("reflections", StringComparison.Ordinal)
            ? new { moment = "Гитара", step = "Урок", energy = 2, meaning = 5 }
            : new { kind = "restorer", type = "Музыка", context = "В парке", impact = 4, effort = 1 };
        (await api.PostAsJsonAsync(path, new { energy = 9 })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var result = await api.PostAsJsonAsync(path, input);
        result.EnsureSuccessStatusCode();
        var id = (await result.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        (await api.GetFromJsonAsync<JsonElement>(path)).GetArrayLength().Should().Be(1);
        (await api.GetFromJsonAsync<JsonElement>("/api/energy-events")).GetArrayLength().Should().Be(0);
        (await other.GetFromJsonAsync<JsonElement>(path)).GetArrayLength().Should().Be(0);
        (await other.DeleteAsync($"{path}/{id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await api.DeleteAsync($"{path}/{id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await api.GetFromJsonAsync<JsonElement>(path)).GetArrayLength().Should().Be(0);
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task Chain_plan_rest_and_feedback_share_one_progress_revision()
    {
        await fixture.ResetAsync();
        var clock = new Clock();
        using var api = fixture.WithClock(clock);
        var day = DateOnly.FromDateTime(clock.Now.UtcDateTime);
        const string path = "/api/daily-state?zone=UTC";
        const string commands = "/api/daily-state/quests?zone=UTC";
        (await api.PostAsJsonAsync(path, new { day, goal = 7000 })).EnsureSuccessStatusCode();
        await using var db = fixture.OpenDatabase();
        var owner = db.Users.Single();
        owner.HighestLevel = 15;
        var plan = new RecoveryPlan
        {
            Id = Guid.CreateVersion7(),
            OwnerId = owner.Id,
            CreatedAt = clock.Now,
            Priorities = ["Встреча"],
            Practices = ["Музыка"],
            IsActive = true,
            HorizonDays = 7
        };
        db.Add(plan);
        await db.SaveChangesAsync();
        var revision = 1;
        async Task<JsonElement> Act(string action, Guid? id = null, Guid? previousId = null,
            int repeatMask = 0, string? rating = null, bool reject = false, Guid? planId = null)
        {
            var response = await api.PostAsJsonAsync(commands, new
            {
                day,
                action,
                id,
                previousId,
                revision,
                repeatMask,
                title = "Занятие",
                due = day,
                gift = "Кино",
                planId,
                stepKey = planId.HasValue ? "r:Музыка" : null,
                rating
            });
            if (reject)
            {
                response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
                return default;
            }
            response.EnsureSuccessStatusCode();
            revision++;
            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("progress");
        }

        await Act("create", planId: Guid.NewGuid(), reject: true);
        await Act("create", previousId: Guid.NewGuid(), reject: true);
        var first = await Act("activity", repeatMask: 127, planId: plan.Id);
        var head = first.GetProperty("quests")[0].GetProperty("id").GetGuid();
        var next = await Act("create", previousId: head);
        var tail = next.GetProperty("quests")[1].GetProperty("id").GetGuid();
        await Act("complete", tail, reject: true);
        await Act("cancel", head, reject: true);
        await Act("rate", head, rating: "helped", reject: true);
        await Act("complete", head);
        db.ChangeTracker.Clear();
        db.RecoveryPlans.Single().Log!.Days.Single().Done.Should().Equal("r:Музыка");
        await Act("complete", tail);
        await Act("undo", head, reject: true);
        var rated = await Act("rate", head, rating: "helped");
        rated.GetProperty("total").GetInt32().Should().Be(20);
        rated.GetProperty("quests")[0].GetProperty("rating").GetString().Should().Be("helped");
        await Act("rest", repeatMask: 128, reject: true);
        await Act("rest", repeatMask: 2);
        for (var i = 1; i <= 2; i++)
        {
            clock.Now = clock.Now.AddDays(1);
            day = day.AddDays(1);
            var response = await api.PostAsJsonAsync(path, new { day, goal = 7000 });
            response.EnsureSuccessStatusCode();
            var quests = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("progress").GetProperty("quests");
            quests.GetArrayLength().Should().Be(i + 1);
            if (i == 2)
            {
                quests[2].GetProperty("sourceId").GetGuid().Should().Be(head);
                quests[2].GetProperty("planId").GetGuid().Should().Be(plan.Id);
            }
        }
    }
}
