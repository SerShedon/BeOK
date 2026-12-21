using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace BeOk.Energy.Api.Tests;

[Collection(PostgresApiCollection.Name)]
public sealed class AuthenticationApiTests(PostgresApiFixture fixture)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Domain_endpoint_returns_unauthorized_without_token()
    {
        await fixture.ResetAsync();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/energy-events");
        request.Headers.Add("X-Test-Anonymous", "true");

        var response = await fixture.Client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Health_endpoints_are_anonymous()
    {
        var response = await fixture.Client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Users_are_isolated_by_owner()
    {
        await fixture.ResetAsync();

        await fixture.Client.PostAsJsonAsync("/api/energy-events", new
        {
            kind = "drainer",
            type = "Почта",
            context = "Работа",
            impact = 4,
            effort = (int?)null,
        }, JsonOptions);

        using var otherUser = new HttpRequestMessage(HttpMethod.Get, "/api/energy-events");
        otherUser.Headers.Add("X-Test-User", "second-user");
        var otherResponse = await fixture.Client.SendAsync(otherUser);
        var otherEvents = await otherResponse.Content.ReadFromJsonAsync<List<EnergyEventDto>>(JsonOptions);

        otherEvents.Should().NotBeNull().And.BeEmpty();

        var ownEvents = await fixture.Client.GetFromJsonAsync<List<EnergyEventDto>>("/api/energy-events", JsonOptions);
        ownEvents.Should().ContainSingle();
    }

    private sealed record EnergyEventDto(Guid Id, string Kind, string Type);
}
