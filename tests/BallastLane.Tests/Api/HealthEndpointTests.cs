using System.Net;
using System.Net.Http.Json;

namespace BallastLane.Tests.Api;

public class HealthEndpointTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient client;
    public HealthEndpointTests(ApiFactory factory) => client = factory.CreateSession();

    [Fact]
    public async Task Health_is_public_and_returns_the_service_status()
    {
        using var response = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.NotNull(result);
        Assert.Equal("ok", result.Status);
        Assert.Equal("BallastLane.TaskManager", result.Service);
    }

    private sealed record HealthResponse(string Status, string Service);
}
