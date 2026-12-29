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

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 20, 20, 59, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task Local_midnight_resets_screen_and_carries_only_yesterdays_alcohol()
    {
        await fixture.ResetAsync();
        var clock = new Clock();
        using var api = fixture.WithClock(clock);
        const string path = "/api/daily-state?zone=Europe%2FMoscow";
        var input = new { day = "2026-12-20", revision = 0, goal = 7000, screen = 121, alcohol = true };
        (await api.PostAsJsonAsync(path, input)).EnsureSuccessStatusCode();
        clock.Now = clock.Now.AddMinutes(1);
        (await api.PostAsJsonAsync(path, input with { revision = 1 })).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var next = await api.PostAsJsonAsync(path, new { day = "2026-12-21", goal = 7000 });
        next.EnsureSuccessStatusCode();
        var data = await next.Content.ReadFromJsonAsync<JsonElement>();
        data.GetProperty("effects").EnumerateArray().Select(x => x.GetString()).Should().Equal("alcohol");
        data.GetProperty("current").GetProperty("mood").ValueKind.Should().Be(JsonValueKind.Null);
        clock.Now = clock.Now.AddDays(1);
        var later = await api.GetFromJsonAsync<JsonElement>(path);
        later.GetProperty("yesterday").GetBoolean().Should().BeFalse();
        later.GetProperty("history").GetArrayLength().Should().Be(2);
    }

    [Fact]
    public async Task Concurrent_writers_cannot_overwrite_ratings_and_repeated_quests_do_not_multiply_xp()
    {
        await fixture.ResetAsync();
        var clock = new Clock();
        using var api = fixture.WithClock(clock);
        const string path = "/api/daily-state?zone=UTC";
        var input = new { day = "2026-12-20", goal = 7000, revision = 0, energy = 2, mood = 3, walk = true };
        (await api.PostAsJsonAsync(path, input)).EnsureSuccessStatusCode();
        var initial = clock.Now;
        clock.Now = clock.Now.AddMinutes(10);
        var updated = input with { revision = 1, energy = 4 };
        var responses = await Task.WhenAll(api.PostAsJsonAsync(path, updated), api.PostAsJsonAsync(path, updated));
        responses.Select(x => x.StatusCode).Should().BeEquivalentTo([HttpStatusCode.OK, HttpStatusCode.Conflict]);
        var current = (await api.GetFromJsonAsync<JsonElement>(path)).GetProperty("current");
        current.GetProperty("moodAt").GetDateTimeOffset().Should().Be(initial);
        current.GetProperty("energyAt").GetDateTimeOffset().Should().Be(clock.Now);
        current.GetProperty("experience").GetInt32().Should().Be(10);
        var cancel = await api.PostAsJsonAsync(path, updated with { revision = 2, walk = false });
        cancel.EnsureSuccessStatusCode();
        (await cancel.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("current").GetProperty("experience").GetInt32().Should().Be(0);
    }

    [Fact]
    public void Each_quest_contributes_once_and_can_be_removed_independently()
    {
        var now = new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);
        var state = new DailyState { Zone = "UTC", Goal = 7000 };
        state.Effects(now, false).Should().BeEmpty();
        state.Experience.Should().Be(0);
        var quests = new Dictionary<string, Action<bool>>
        {
            ["walk"] = value => { state.Walk = value; state.WalkAt = now; },
            ["stretch"] = value => state.Stretch = value,
            ["steps"] = value => state.Steps = value ? 7000 : 6999,
            ["music"] = value => state.Music = value,
            ["workout"] = value => state.Workout = value,
            ["talk"] = value => state.Talk = value,
        };
        foreach (var mark in quests.Values)
        {
            mark(true);
        }

        foreach (var (key, mark) in quests)
        {
            mark(false);
            state.Experience.Should().Be(50);
            state.Effects(now, false).Should().NotContain(key);
            mark(true);
            mark(true);
            state.Experience.Should().Be(60);
            state.Effects(now, false).Should().BeEquivalentTo(quests.Keys);
        }
    }
}
