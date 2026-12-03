using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace WorkoutTracker.IntegrationTests;

public class FrontEndHostingTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Theory]
    [InlineData("/")]
    [InlineData("/some/client/route")]
    public async Task NonApiRoute_ServesFrontEndIndex(string path)
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("<div id=\"app\">", html);

        // Asset placeholders are not rewritten when the API publishes the
        // front end, so index.html must reference the plain script name.
        Assert.Contains("_framework/blazor.webassembly.js", html);
        Assert.DoesNotContain("{fingerprint}", html);
    }

    [Fact]
    public async Task UnknownApiRoute_ReturnsNotFound()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
