using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace WorkoutTracker.Api.Security;

/// <summary>Headers that tell the browser what this site may do (#89).</summary>
public static partial class SecurityHeaders
{
    public static void UseSecurityHeaders(this WebApplication app)
    {
        var policy = ContentSecurityPolicy(ReadIndexPage(app.Environment));

        app.Use((context, next) =>
        {
            var headers = context.Response.Headers;
            headers.StrictTransportSecurity = "max-age=31536000";
            headers.ContentSecurityPolicy = policy;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";

            // Reset links carry a token in the address; never pass it on.
            headers["Referrer-Policy"] = "no-referrer";
            return next(context);
        });
    }

    /// <summary>
    /// Only this site's own files, plus Google Fonts. The few scripts written
    /// inside index.html are allowed by their hashes, worked out from the page,
    /// so editing them needs no change here.
    /// </summary>
    private static string ContentSecurityPolicy(string indexPage)
    {
        // A browser hashes the text with Unix line endings.
        var hashes = InlineScript().Matches(indexPage.ReplaceLineEndings("\n"))
            .Select(m => $"'sha256-{Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(m.Groups[1].Value)))}'");

        return string.Join(
            "; ",
            "default-src 'self'",
            // Blazor WebAssembly needs 'wasm-unsafe-eval' to run.
            $"script-src 'self' 'wasm-unsafe-eval' {string.Join(' ', hashes)}",
            "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com",
            "font-src 'self' https://fonts.gstatic.com",
            // The service worker fetches the fonts itself.
            "connect-src 'self' https://fonts.googleapis.com https://fonts.gstatic.com",
            "img-src 'self' data:",
            "object-src 'none'",
            "base-uri 'self'",
            "form-action 'self'",
            "frame-ancestors 'none'");
    }

    private static string ReadIndexPage(IWebHostEnvironment environment)
    {
        var file = environment.WebRootFileProvider.GetFileInfo("index.html");
        if (!file.Exists)
        {
            return string.Empty;
        }

        using var reader = new StreamReader(file.CreateReadStream());
        return reader.ReadToEnd();
    }

    [GeneratedRegex("<script>(.*?)</script>", RegexOptions.Singleline)]
    private static partial Regex InlineScript();
}
