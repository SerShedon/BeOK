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

    [Theory]
    [InlineData(0, false, 1)]
    [InlineData(0, true, 2)]
    [InlineData(19, true, 2)]
    [InlineData(20, true, 3)]
    [InlineData(59, true, 3)]
    [InlineData(60, true, 4)]
    [InlineData(119, true, 4)]
    [InlineData(120, true, 5)]
    [InlineData(199, true, 5)]
    [InlineData(200, true, 6)]
    [InlineData(299, true, 6)]
    [InlineData(300, true, 7)]
    [InlineData(449, true, 7)]
    [InlineData(450, true, 8)]
    [InlineData(599, true, 8)]
    [InlineData(600, true, 9)]
    [InlineData(799, true, 9)]
    [InlineData(800, true, 10)]
    [InlineData(999, true, 10)]
    [InlineData(1000, true, 11)]
    [InlineData(1299, true, 11)]
    [InlineData(1300, true, 12)]
    [InlineData(1599, true, 12)]
    [InlineData(1600, true, 13)]
    [InlineData(1999, true, 13)]
    [InlineData(2000, true, 14)]
    [InlineData(2499, true, 14)]
    [InlineData(2500, true, 15)]
    public void Progression_unlocks(int xp, bool rated, int level) =>
        Progression.Level(xp, rated, 0).Should().Be(level);

    [Theory]
    [InlineData(1, 7)]
    [InlineData(2, 12)]
    [InlineData(3, 15)]
    public async Task New_horizons_require_their_level_but_old_goals_remain_editable(int period, int required)
    {
        await fixture.ResetAsync();
        var api = fixture.Client;
        var state = await api.GetFromJsonAsync<JsonElement>("/api/daily-state?zone=UTC");
        var day = state.GetProperty("day").GetString();
        await using var db = fixture.OpenDatabase();
        var owner = db.Users.Single();
        owner.HighestLevel = required - 1;
        await db.SaveChangesAsync();
        const string path = "/api/daily-state/quests?zone=UTC";
        var cmd = new { day, action = "create", title = "Goal", gift = "Gift", period, due = day };
        (await api.PostAsJsonAsync(path, cmd)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        owner.HighestLevel = required;
        await db.SaveChangesAsync();
        (await api.PostAsJsonAsync(path, cmd)).EnsureSuccessStatusCode();
        db.ChangeTracker.Clear();
        db.Users.Single().HighestLevel = 3;
        await db.SaveChangesAsync();
        var id = db.Set<PersonalQuest>().Single().Id;
        var change = new { day, action = "edit", title = "Updated", gift = "Gift", period, due = day, id, revision = 1 };
        (await api.PostAsJsonAsync(path, change)).EnsureSuccessStatusCode();
        var repeat = new { day, action = "repeat", id, revision = 2, repeatMask = 2 };
        (await api.PostAsJsonAsync(path, repeat)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Activity_creates_one_goal_today_and_only_repeats_on_selected_days_until_stopped()
    {
        await fixture.ResetAsync();
        var clock = new Clock();
        using var api = fixture.WithClock(clock);
        const string path = "/api/daily-state?zone=UTC";
        const string commands = "/api/daily-state/quests?zone=UTC";
        var day = new DateOnly(2026, 12, 20); // Sunday
        await api.GetAsync(path);
        await using var db = fixture.OpenDatabase();
        db.Users.Single().HighestLevel = 5;
        await db.SaveChangesAsync();
        var activity = new
        {
            action = "activity",
            day,
            due = day,
            period = 0,
            title = "Гитара",
            gift = "Кино",
            repeatMask = 12,
            revision = 1 // Tuesday and Wednesday
        };
        async Task Reject(object command) =>
            (await api.PostAsJsonAsync(commands, command)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await Reject(activity with { revision = 0 });
        async Task<JsonElement> Survey(int revision = 0)
        {
            var response = await api.PostAsJsonAsync(path, new { day, goal = 7000, revision });
            response.EnsureSuccessStatusCode();
            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("progress");
        }
        await Survey();
        db.ChangeTracker.Clear();
        db.Users.Single().HighestLevel = 4;
        await db.SaveChangesAsync();
        await Reject(activity);
        db.Users.Single().HighestLevel = 5;
        await db.SaveChangesAsync();
        await Reject(activity with { repeatMask = 0 });
        await Reject(activity with { repeatMask = 128 });
        await Reject(activity with { period = 1 });
        await Reject(activity with { due = day.AddDays(1) });
        var created = await api.PostAsJsonAsync(commands, activity);
        created.EnsureSuccessStatusCode();
        (await api.PostAsJsonAsync(commands, activity)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        var initial = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("progress");
        initial.GetProperty("total").GetInt32().Should().Be(0);
        var id = initial.GetProperty("quests").EnumerateArray().Single().GetProperty("id").GetGuid();
        (await api.PostAsJsonAsync(commands, new { day, action = "complete", id, revision = 2 })).EnsureSuccessStatusCode();
        void NextDay()
        {
            day = day.AddDays(1);
            clock.Now = clock.Now.AddDays(1);
        }
        NextDay();
        (await Survey()).GetProperty("quests").GetArrayLength().Should().Be(1);
        NextDay();
        (await Survey()).GetProperty("quests").GetArrayLength().Should().Be(2);
        var tuesday = await Survey(1);
        var quests = tuesday.GetProperty("quests").EnumerateArray().ToArray();
        quests.Should().HaveCount(2);
        quests[1].GetProperty("gift").GetString().Should().Be("Кино");
        quests[1].GetProperty("repeatMask").GetInt32().Should().Be(0);
        var stop = new { day, id, action = "repeat", repeatMask = 0, revision = tuesday.GetProperty("revision").GetInt32() };
        (await api.PostAsJsonAsync(commands, stop)).EnsureSuccessStatusCode();
        NextDay();
        var wednesday = await Survey();
        wednesday.GetProperty("quests").GetArrayLength().Should().Be(2);
        wednesday.GetProperty("total").GetInt32().Should().Be(10);
    }

    [Fact]
    public async Task Personal_rewards_survive_reload_and_never_duplicate()
    {
        await fixture.ResetAsync();
        var clock = new Clock();
        using var api = fixture.WithClock(clock);
        const string path = "/api/daily-state?zone=UTC";
        const string commands = "/api/daily-state/quests?zone=UTC";
        var day = new DateOnly(2026, 12, 20);
        var survey = new { day, mood = 3, energy = 4, goal = 7000, walk = true, talk = true };
        (await api.PostAsJsonAsync(path, survey)).EnsureSuccessStatusCode();
        await using (var db = fixture.OpenDatabase())
        {
            db.Users.Single().HighestLevel = 15;
            await db.SaveChangesAsync();
        }
        var revision = 1;
        async Task<JsonElement> Change(string action, int period, Guid? id = null, DateOnly? reminder = null)
        {
            var command = new { action, period, id, day, revision, title = "Альбом", gift = "Кино", due = day, repeatMask = 127, reminder };
            var response = await api.PostAsJsonAsync(commands, command);
            response.EnsureSuccessStatusCode();
            revision++;
            (await api.PostAsJsonAsync(commands, command)).StatusCode.Should().Be(HttpStatusCode.Conflict);
            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("progress");
        }
        var total = 20;
        var rewards = new[] { 10, 30, 80, 200 };
        for (var i = 0; i < 4; i++)
        {
            var created = await Change("create", i);
            var id = created.GetProperty("quests").EnumerateArray().Single(q => q.GetProperty("period").GetInt32() == i).GetProperty("id").GetGuid();
            var completed = await Change("complete", i, id);
            total += rewards[i];
            completed.GetProperty("total").GetInt32().Should().Be(total);
            if (i == 1)
            {
                await Change("repeat", i, id);
            }

            if (i == 2)
            {
                await Change("remind", i, id, day.AddDays(2));
            }

            if (i == 0)
            {
                var muted = await Change("remind", i, id);
                muted.GetProperty("quests")[0].GetProperty("reminder").ValueKind.Should().Be(JsonValueKind.Null);
                muted.GetProperty("quests")[0].GetProperty("receivedAt").ValueKind.Should().Be(JsonValueKind.Null);
            }
            if (i != 3)
            {
                continue;
            }

            await Change("receive", i, id);
            var undone = await Change("undo", i, id);
            undone.GetProperty("total").GetInt32().Should().Be(140);
            undone.GetProperty("level").GetInt32().Should().Be(15);
            var restored = await Change("complete", i, id);
            restored.GetProperty("total").GetInt32().Should().Be(340);
            restored.GetProperty("quests").EnumerateArray().Count(q => q.GetProperty("receivedAt").ValueKind == JsonValueKind.String).Should().Be(1);
        }
        clock.Now = clock.Now.AddDays(1);
        var next = await api.PostAsJsonAsync(path, new { day = day.AddDays(1), goal = 7000 });
        next.EnsureSuccessStatusCode();
        var fresh = await api.GetFromJsonAsync<JsonElement>(path);
        fresh.GetProperty("effects").EnumerateArray().Select(x => x.GetString()).Should().BeEquivalentTo("ownPath", "momentum");
        var progress = fresh.GetProperty("progress");
        progress.GetProperty("quests").GetArrayLength().Should().Be(5);
        progress.GetProperty("today").GetInt32().Should().Be(0);
        progress.GetProperty("total").GetInt32().Should().Be(340);
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("X-Test-User", "another-player");
        var other = (await (await api.SendAsync(request)).Content.ReadFromJsonAsync<JsonElement>()).GetProperty("progress");
        other.GetProperty("quests").GetArrayLength().Should().Be(0);
        other.GetProperty("total").GetInt32().Should().Be(0);
        clock.Now = clock.Now.AddDays(1);
        var expired = await api.PostAsJsonAsync(path, new { day = day.AddDays(2), goal = 7000 });
        (await expired.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("effects").GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task Undo_yesterdays_goal_removes_only_its_buff()
    {
        await fixture.ResetAsync();
        var clock = new Clock();
        using var api = fixture.WithClock(clock);
        const string path = "/api/daily-state?zone=UTC";
        const string route = "/api/daily-state/quests?zone=UTC";
        var day = new DateOnly(2026, 12, 20);
        (await api.PostAsJsonAsync(path, new { day, walk = true, talk = true, goal = 7000 })).EnsureSuccessStatusCode();
        var create = new { day, revision = 1, action = "create", title = "Цель", gift = "Кино", due = day };
        var result = await api.PostAsJsonAsync(route, create);
        var id = (await result.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("progress").GetProperty("quests")[0].GetProperty("id").GetGuid();
        (await api.PostAsJsonAsync(route, new { day, revision = 2, action = "complete", id })).EnsureSuccessStatusCode();
        day = day.AddDays(1);
        clock.Now = clock.Now.AddDays(1);
        (await api.PostAsJsonAsync(path, new { day, goal = 7000 })).EnsureSuccessStatusCode();
        (await api.PostAsJsonAsync(route, new { day, revision = 4, action = "undo", id })).EnsureSuccessStatusCode();
        var fresh = await api.GetFromJsonAsync<JsonElement>(path);
        fresh.GetProperty("effects").EnumerateArray().Select(x => x.GetString()).Should().Equal("momentum");
        fresh.GetProperty("progress").GetProperty("total").GetInt32().Should().Be(20);
    }

    [Fact]
    public async Task Lifetime_progress_includes_days_outside_history()
    {
        await fixture.ResetAsync();
        var clock = new Clock();
        using var api = fixture.WithClock(clock);
        const string path = "/api/daily-state?zone=UTC";
        for (var i = 0; i < 40; i++)
        {
            var input = new { day = DateOnly.FromDateTime(clock.Now.UtcDateTime), goal = 7000, walk = true };
            (await api.PostAsJsonAsync(path, input)).EnsureSuccessStatusCode();
            clock.Now = clock.Now.AddDays(1);
        }
        clock.Now = clock.Now.AddDays(30);
        var fresh = await api.GetFromJsonAsync<JsonElement>(path);
        fresh.GetProperty("history").GetArrayLength().Should().Be(30);
        fresh.GetProperty("progress").GetProperty("total").GetInt32().Should().Be(400);
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 20, 20, 59, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task Week_distinguishes_missing_surveys_and_reconstructs_effects_at_last_local_save()
    {
        await fixture.ResetAsync();
        var clock = new Clock();
        using var api = fixture.WithClock(clock);
        const string path = "/api/daily-state?zone=Europe%2FMoscow";
        var start = new DateOnly(2026, 12, 20);
        async Task Save(int offset, bool walk = false)
        {
            var data = new { day = start.AddDays(offset), goal = 7000, walk = walk ? true : (bool?)null };
            (await api.PostAsJsonAsync(path, data)).EnsureSuccessStatusCode();
        }
        await Save(0, true);
        var locked = await api.GetFromJsonAsync<JsonElement>(path);
        locked.GetProperty("effectWeek").GetArrayLength().Should().Be(0);
        await using var db = fixture.OpenDatabase();
        db.Users.Single().HighestLevel = 8;
        await db.SaveChangesAsync();
        clock.Now = clock.Now.AddMinutes(1);
        await Save(1);
        clock.Now = clock.Now.AddDays(2);
        await Save(3);
        clock.Now = clock.Now.AddDays(3);
        await Save(6, true);
        clock.Now = clock.Now.AddDays(1);
        await Save(7);
        var result = await api.GetFromJsonAsync<JsonElement>(path);
        var week = result.GetProperty("effectWeek");
        week.GetArrayLength().Should().Be(7);
        week[0].GetProperty("effects").GetRawText().Should().Be(result.GetProperty("effects").GetRawText());
        week[1].GetProperty("effects").EnumerateArray().Select(x => x.GetString()).Should().Equal("walk");
        week[2].GetProperty("effects").ValueKind.Should().Be(JsonValueKind.Null);
        week[4].GetProperty("effects").GetArrayLength().Should().Be(0);
        week[6].GetProperty("day").GetString().Should().Be("2026-12-21");
        week[6].GetProperty("effects").EnumerateArray().Select(x => x.GetString()).Should().Equal("momentum");
        using var other = fixture.WithClock(clock);
        other.DefaultRequestHeaders.Add("X-Test-User", "other-week");
        await other.GetAsync(path);
        db.Users.Single(x => x.ExternalId == "other-week").HighestLevel = 8;
        await db.SaveChangesAsync();
        var isolated = await other.GetFromJsonAsync<JsonElement>(path);
        isolated.GetProperty("effectWeek").EnumerateArray().Should().OnlyContain(x => x.GetProperty("effects").ValueKind == JsonValueKind.Null);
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
