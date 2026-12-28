using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace BeOk.Energy.Api.Tests;

[Collection(PostgresApiCollection.Name)]
public sealed class EnergyEventsApiTests(PostgresApiFixture fixture)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Edit_preserves_timestamp_and_rejects_invalid_or_foreign_updates()
    {
        await fixture.ResetAsync();
        const string path = "/api/energy-events";
        var original = new { kind = "drainer", type = "Звонок", context = "Утро", impact = 4 };
        (await fixture.Client.PostAsJsonAsync(path, original)).EnsureSuccessStatusCode();
        var before = (await fixture.Client.GetFromJsonAsync<EnergyEventDto[]>(path))!.Single();
        var url = $"{path}/{before.Id}";
        using var other = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(original) };
        other.Headers.Add("X-Test-User", "other-editor");
        (await fixture.Client.SendAsync(other)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await fixture.Client.PostAsJsonAsync(url, original with { impact = 0 })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var edit = new { kind = "restorer", type = " Пауза ", context = "День", impact = 5, effort = 2 };
        (await fixture.Client.PostAsJsonAsync(url, edit)).StatusCode.Should().Be(HttpStatusCode.OK);
        var after = (await fixture.Client.GetFromJsonAsync<EnergyEventDto[]>(path))!.Single();
        after.Should().BeEquivalentTo(new { before.Id, before.CreatedAt, Kind = "restorer", Type = "Пауза", Effort = 2 });
        var insights = await fixture.Client.GetFromJsonAsync<JsonElement>("/api/energy-insights");
        insights.GetProperty("summary").GetProperty("restorerCount").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task Get_returns_empty_list_for_new_database()
    {
        await fixture.ResetAsync();

        var events = await fixture.Client.GetFromJsonAsync<List<EnergyEventDto>>("/api/energy-events", JsonOptions);

        events.Should().NotBeNull().And.BeEmpty();
    }

    [Fact]
    public async Task Post_creates_drainer_with_server_generated_id_and_timestamp()
    {
        await fixture.ResetAsync();
        var before = DateTimeOffset.UtcNow;

        var response = await fixture.Client.PostAsJsonAsync("/api/energy-events", new
        {
            kind = "drainer",
            type = "  Созвон  ",
            context = "  После обеда  ",
            impact = 4,
            effort = (int?)null,
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<EnergyEventDto>(JsonOptions);
        created.Should().NotBeNull();
        created!.Id.Should().NotBe(Guid.Empty);
        created.Kind.Should().Be("drainer");
        created.Type.Should().Be("Созвон");
        created.Context.Should().Be("После обеда");
        created.Impact.Should().Be(4);
        created.Effort.Should().BeNull();
        created.CreatedAt.Should().BeOnOrAfter(before).And.BeOnOrBefore(DateTimeOffset.UtcNow);
        GetIdFromLocation(response.Headers.Location?.ToString()).Should().Be(created.Id);
    }

    [Fact]
    public async Task Post_creates_restorer_with_effort()
    {
        await fixture.ResetAsync();

        var response = await fixture.Client.PostAsJsonAsync("/api/energy-events", new
        {
            kind = "restorer",
            type = "Прогулка",
            context = "После работы",
            impact = 5,
            effort = 2,
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<EnergyEventDto>(JsonOptions);
        created.Should().NotBeNull();
        created!.Effort.Should().Be(2);
    }

    [Fact]
    public async Task Get_returns_created_event()
    {
        await fixture.ResetAsync();
        await fixture.Client.PostAsJsonAsync("/api/energy-events", new
        {
            kind = "drainer",
            type = "Встреча",
            context = "Работа",
            impact = 3,
            effort = (int?)null,
        });

        var events = await fixture.Client.GetFromJsonAsync<List<EnergyEventDto>>("/api/energy-events", JsonOptions);

        events.Should().NotBeNull().And.ContainSingle();
        events![0].Type.Should().Be("Встреча");
    }

    [Fact]
    public async Task Post_rejects_invalid_event_without_saving()
    {
        await fixture.ResetAsync();

        var response = await fixture.Client.PostAsJsonAsync("/api/energy-events", new
        {
            kind = "drainer",
            type = " ",
            context = "Контекст",
            impact = 6,
            effort = 2,
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/problem+json");
        var events = await fixture.Client.GetFromJsonAsync<List<EnergyEventDto>>("/api/energy-events", JsonOptions);
        events.Should().BeEmpty();
    }

    [Fact]
    public async Task Delete_removes_existing_event()
    {
        await fixture.ResetAsync();
        var createResponse = await fixture.Client.PostAsJsonAsync("/api/energy-events", new
        {
            kind = "drainer",
            type = "Встреча",
            context = "Работа",
            impact = 3,
            effort = (int?)null,
        });
        var created = await createResponse.Content.ReadFromJsonAsync<EnergyEventDto>(JsonOptions);
        created.Should().NotBeNull();

        var deleteResponse = await fixture.Client.DeleteAsync($"/api/energy-events/{created!.Id}");
        var events = await fixture.Client.GetFromJsonAsync<List<EnergyEventDto>>("/api/energy-events", JsonOptions);

        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
        events.Should().BeEmpty();
    }

    [Fact]
    public async Task Delete_returns_not_found_for_unknown_id()
    {
        await fixture.ResetAsync();

        var response = await fixture.Client.DeleteAsync($"/api/energy-events/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Cors_does_not_allow_unlisted_origin()
    {
        await fixture.ResetAsync();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/energy-events");
        request.Headers.Add("Origin", "https://example.com");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        using var response = await fixture.Client.SendAsync(request);

        response.Headers.Should().NotContainKey("Access-Control-Allow-Origin");
    }

    private static Guid? GetIdFromLocation(string? location)
    {
        var id = location?.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
        return Guid.TryParse(id, out var parsed) ? parsed : null;
    }

    private sealed record EnergyEventDto
    {
        public EnergyEventDto(
            Guid id,
            string kind,
            string type,
            string context,
            int impact,
            int? effort,
            DateTimeOffset createdAt)
        {
            Id = id;
            Kind = kind;
            Type = type;
            Context = context;
            Impact = impact;
            Effort = effort;
            CreatedAt = createdAt;
        }

        public Guid Id { get; }

        public string Kind { get; }

        public string Type { get; }

        public string Context { get; }

        public int Impact { get; }

        public int? Effort { get; }

        public DateTimeOffset CreatedAt { get; }
    }
}
