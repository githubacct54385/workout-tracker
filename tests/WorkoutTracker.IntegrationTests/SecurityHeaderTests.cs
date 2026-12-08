using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace WorkoutTracker.IntegrationTests;

public class SecurityHeaderTests(TestAppFactory factory) : IClassFixture<TestAppFactory>
{
    [Theory]
    [InlineData("/")]
    [InlineData("/api/health")]
    [InlineData("/api/auth/me")]
    [InlineData("/css/app.css")]
    public async Task EveryResponse_CarriesTheSecurityHeaders(string path)
    {
        using var response = await factory.CreateBrowserClient().GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal("max-age=31536000", Header(response, "Strict-Transport-Security"));
        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
        Assert.Equal("DENY", Header(response, "X-Frame-Options"));
        Assert.Equal("no-referrer", Header(response, "Referrer-Policy"));
        Assert.Contains("frame-ancestors 'none'", Header(response, "Content-Security-Policy"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ThePolicy_AllowsExactlyTheScriptsInTheServedPage()
    {
        using var response = await factory.CreateBrowserClient().GetAsync(new Uri("/", UriKind.Relative));
        var page = (await response.Content.ReadAsStringAsync()).ReplaceLineEndings("\n");
        var scripts = Regex.Matches(page, "<script>(.*?)</script>", RegexOptions.Singleline);
        var policy = Header(response, "Content-Security-Policy");

        Assert.NotEmpty(scripts);
        Assert.All(scripts, s => Assert.Contains(
            $"'sha256-{Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(s.Groups[1].Value)))}'",
            policy,
            StringComparison.Ordinal));
        Assert.DoesNotMatch("<[^>]+ on[a-z]+=", page);
    }

    private static string Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) || response.Content.Headers.TryGetValues(name, out values)
            ? string.Join(",", values)
            : string.Empty;
}
