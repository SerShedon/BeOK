using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace BeOk.Energy.Api.Tests;

[Collection(PostgresApiCollection.Name)]
public sealed class EnergyInsightsApiTests(PostgresApiFixture fixture)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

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
