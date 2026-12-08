using System.Net;
using FluentAssertions;

namespace Shop.Api.Tests;

[Collection(ApiCollection.Name)]
public class HealthEndpointTests(ApiFixture factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetHealth_Always_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetUnknownRoute_Always_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/no-such-route");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
