using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace BeOk.Energy.Api.Tests;

[Collection(PostgresApiCollection.Name)]
public sealed class EnergyInsightsApiTests(PostgresApiFixture fixture)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Device_zone_controls_week_and_invalid_identifiers_are_rejected()
    {
        await fixture.ResetAsync();
        const string path = "/api/energy-insights?reference=2026-12-20T21:00:00Z&zone=";
        var response = await fixture.Client.GetFromJsonAsync<JsonElement>(path + "Europe%2FMoscow");
        response.GetProperty("days")[6].GetProperty("date").GetString().Should().Be("2026-12-21");
        (await fixture.Client.GetAsync(path + "Fake%2FZone")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Get_returns_ranked_insights_and_actions()
    {
        await fixture.ResetAsync();
        await fixture.Client.PostAsJsonAsync("/api/energy-events", new
        {
            kind = "drainer",
            type = "Почта",
            context = "Работа",
            impact = 5,
            effort = (int?)null,
        });
        await fixture.Client.PostAsJsonAsync("/api/energy-events", new
        {
            kind = "restorer",
            type = "Прогулка",
            context = "После обеда",
            impact = 5,
            effort = 1,
        });

        var insights = await fixture.Client.GetFromJsonAsync<InsightsDto>(
            "/api/energy-insights",
            JsonOptions);

        insights.Should().NotBeNull();
        insights!.Drainers.Should().ContainSingle(item => item.Type == "Почта" && item.Count == 1);
        insights.QuickWins.Should().ContainSingle(item => item.Type == "Прогулка");
        insights.Actions.Should().NotBeEmpty();
        insights.Days.Should().HaveCount(7);
        insights.Days.Sum(day => day.DrainerCount).Should().Be(1);
        insights.Days.Sum(day => day.RestorerCount).Should().Be(1);
    }

    [Fact]
    public async Task Feedback_follows_the_idea_and_only_its_owner_can_change_it()
    {
        await fixture.ResetAsync();
        const string path = "/api/energy-insights";
        const string feedback = path + "/feedback";
        async Task<JsonElement> Actions()
        {
            var result = await fixture.Client.GetFromJsonAsync<JsonElement>(path);
            return result.GetProperty("actions");
        }

        async Task Add(string type, string kind, int? effort)
        {
            var result = await fixture.Client.PostAsJsonAsync("/api/energy-events",
                new { kind, type, context = "Работа", impact = 5, effort });
            result.EnsureSuccessStatusCode();
        }

        await Add("Почта", "drainer", null);
        var key = (await Actions())[0].GetProperty("actionKey").GetString();
        var body = new { actionKey = key, rating = "helped" };
        var invalid = await fixture.Client.PostAsJsonAsync(feedback, body with { rating = "invalid" });
        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        foreach (var rating in new[] { "neutral", "helped", "helped" })
        {
            var response = await fixture.Client.PostAsJsonAsync(feedback, body with { rating = rating });
            response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        }

        using var other = new HttpRequestMessage(HttpMethod.Post, feedback) { Content = JsonContent.Create(body) };
        other.Headers.Add("X-Test-User", "another-user");
        (await fixture.Client.SendAsync(other)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        using var delete = new HttpRequestMessage(HttpMethod.Delete, $"{feedback}/{key}");
        delete.Headers.Add("X-Test-User", "another-user");
        (await fixture.Client.SendAsync(delete)).EnsureSuccessStatusCode();

        await Add("почта", "drainer", null);
        await Add("Прогулка", "restorer", 1);
        var reordered = await Actions();
        reordered[1].GetProperty("actionKey").GetString().Should().Be(key);
        reordered[1].GetProperty("rating").GetString().Should().Be("helped");
        reordered[0].GetProperty("rating").GetString().Should().BeNull();
        (await fixture.Client.DeleteAsync($"{feedback}/{key}")).EnsureSuccessStatusCode();
        (await Actions())[1].GetProperty("rating").GetString().Should().BeNull();
    }

    [Fact]
    public async Task Get_rejects_invalid_reference()
    {
        await fixture.ResetAsync();

        var response = await fixture.Client.GetAsync("/api/energy-insights?reference=not-a-date");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private sealed record InsightsDto(
        PeriodDto Period,
        SummaryDto Summary,
        List<DayDto> Days,
        List<AggregateDto> Drainers,
        List<AggregateDto> Restorers,
        List<AggregateDto> QuickWins,
        List<ActionDto> Actions);

    private sealed record DayDto(DateOnly Date, int DrainerCount, int RestorerCount);

    private sealed record PeriodDto(DateTimeOffset StartAt, DateTimeOffset EndAt);

    private sealed record SummaryDto(int DrainerCount, int RestorerCount, double? AverageImpact);

    private sealed record AggregateDto(string Type, int Count, double AverageImpact, double AverageEffort);

    private sealed record ActionDto(string Title, string Detail, string Effect, string Difficulty);
}
