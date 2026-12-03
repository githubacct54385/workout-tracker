using System.Net;
using System.Net.Http.Json;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.IntegrationTests;

public class HealthEndpointTests(TestAppFactory factory)
    : IClassFixture<TestAppFactory>
{
    [Fact]
    public async Task GetHealth_ReturnsHealthy()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.Equal(HealthResponse.Healthy, body?.Status);
    }
}
