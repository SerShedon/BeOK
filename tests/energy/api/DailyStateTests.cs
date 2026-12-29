using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BeOk.Energy.Api.Domain;

namespace BeOk.Energy.Api.Tests;

[Collection(PostgresApiCollection.Name)]
public sealed class DailyStateTests(PostgresApiFixture fixture)
{
    [Fact]
    public async Task Survey_is_private_and_checks_revision_and_screen_boundary()
    {
        await fixture.ResetAsync();
        var api = fixture.Client;
        const string path = "/api/daily-state?zone=UTC";
        var today = await api.GetFromJsonAsync<JsonElement>(path);
        var input = new { day = today.GetProperty("day").GetString(), revision = 0, goal = 7000, screen = 120, walk = true };
        var first = await api.PostAsJsonAsync(path, input);
        first.EnsureSuccessStatusCode();
        var result = await first.Content.ReadFromJsonAsync<JsonElement>();
        result.GetProperty("effects").GetArrayLength().Should().Be(1);
        result.GetProperty("current").GetProperty("experience").GetInt32().Should().Be(10);
        (await api.PostAsJsonAsync(path, input)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var next = await api.PostAsJsonAsync(path, input with { revision = 1, screen = 121 });
        next.EnsureSuccessStatusCode();
        (await next.Content.ReadAsStringAsync()).Should().Contain("\"effects\":[\"screen\"");
        (await api.PostAsJsonAsync(path, input with { revision = 2 })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("X-Test-User", "someone-else");
        var other = await (await api.SendAsync(request)).Content.ReadFromJsonAsync<JsonElement>();
        other.GetProperty("current").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public void Four_hours_expire_the_effect_but_preserve_daily_xp()
    {
        var now = DateTimeOffset.UtcNow;
        var state = new DailyState { Zone = "UTC", Walk = true, WalkAt = now, Goal = 7000 };
        state.Effects(now, false).Should().Equal("walk");
        state.Effects(now.AddHours(4), true).Should().Equal("alcohol");
        state.Experience.Should().Be(10);
    }
}
