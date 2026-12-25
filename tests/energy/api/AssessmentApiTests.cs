using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace BeOk.Energy.Api.Tests;

[Collection(PostgresApiCollection.Name)]
public sealed class AssessmentApiTests(PostgresApiFixture fixture)
{
    private const string Path = "/api/assessments";

    [Fact]
    public async Task Preview_and_invalid_answers_leave_history_empty()
    {
        await fixture.ResetAsync();
        var preview = await fixture.Client.PostAsJsonAsync(Path + "/preview", new[] { 0, 3, 2, 1, 0 });
        (await preview.Content.ReadFromJsonAsync<int[]>()).Should().Equal(1, 2, 3, 0, 4);
        foreach (var zones in new[] { new[] { 0, 1 }, new[] { 0, 1, 2, 4 } })
        {
            var response = await fixture.Client.PostAsJsonAsync(Path, new { factors = new int[5], zones });
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }
        var result = await fixture.Client.GetFromJsonAsync<JsonElement>(Path);
        result.GetProperty("history").EnumerateArray().Should().BeEmpty();
    }

    [Fact]
    public async Task History_compares_adjacent_snapshots_only_for_current_user()
    {
        await fixture.ResetAsync();
        foreach (var zones in new[] { new int[4], new[] { 3, 1, 2, 2 }, new[] { 2, 2, 2, 2 } })
        {
            var response = await fixture.Client.PostAsJsonAsync(Path, new { factors = new int[5], zones });
            response.EnsureSuccessStatusCode();
        }
        var result = await fixture.Client.GetFromJsonAsync<JsonElement>(Path);
        var history = result.GetProperty("history");
        history.EnumerateArray().Should().HaveCount(3);
        history[0].TryGetProperty("risk", out _).Should().BeFalse();
        history[0].GetProperty("changes").Deserialize<string[]>().Should().Equal("улучшение", "ухудшение", "без изменений", "без изменений");
        using var request = new HttpRequestMessage(HttpMethod.Get, Path);
        request.Headers.Add("X-Test-User", "another-person");
        var other = await fixture.Client.SendAsync(request);
        (await other.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("history").EnumerateArray().Should().BeEmpty();
    }

    [Fact]
    public async Task Bat_scores_are_separate_and_private()
    {
        await fixture.ResetAsync();
        const string endpoint = Path + "/bat12";
        foreach (var invalid in new[] { new int[12], Enumerable.Repeat(1, 11).ToArray(), Enumerable.Repeat(6, 12).ToArray() })
        {
            var rejected = await fixture.Client.PostAsJsonAsync(endpoint, invalid);
            rejected.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        var response = await fixture.Client.PostAsJsonAsync(endpoint, new[] { 1, 1, 1, 2, 2, 3, 3, 3, 4, 5, 5, 5 });
        response.EnsureSuccessStatusCode();
        var score = await response.Content.ReadFromJsonAsync<JsonElement>();
        score.GetProperty("total").GetDecimal().Should().Be(2.92m);
        score.GetProperty("scales").Deserialize<decimal[]>().Should().Equal(1m, 2.33m, 3.33m, 5m);
        var history = await fixture.Client.GetFromJsonAsync<JsonElement>(endpoint);
        history.EnumerateArray().Should().ContainSingle();
        score.GetProperty("change").ValueKind.Should().Be(JsonValueKind.Null);
        var next = await fixture.Client.PostAsJsonAsync(endpoint, Enumerable.Repeat(3, 12).ToArray());
        next.EnsureSuccessStatusCode();
        var second = await next.Content.ReadFromJsonAsync<JsonElement>();
        var change = second.GetProperty("change");
        change.GetProperty("previousAt").GetDateTimeOffset().Should().Be(score.GetProperty("createdAt").GetDateTimeOffset());
        change.GetProperty("total").GetDecimal().Should().Be(0.08m);
        change.GetProperty("scales").Deserialize<decimal[]>().Should().Equal(2m, 0.67m, -0.33m, -2m);
        var saved = await fixture.Client.GetFromJsonAsync<JsonElement>(endpoint);
        saved[0].GetProperty("change").GetRawText().Should().Be(change.GetRawText());
        var weekly = await fixture.Client.GetFromJsonAsync<JsonElement>(Path);
        weekly.GetProperty("history").EnumerateArray().Should().BeEmpty();
        using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        request.Headers.Add("X-Test-User", "another-person");
        var other = await fixture.Client.SendAsync(request);
        (await other.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().Should().BeEmpty();
    }
}
