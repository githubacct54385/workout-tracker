using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;

namespace WorkoutTracker.Api.Services;

/// <summary>
/// Limits sign-in attempts per visitor, on top of the per-account lockout, so one
/// visitor can't try many accounts or lock them out one after another.
/// </summary>
public static class SignInRateLimit
{
    public const string Policy = "sign-in";

    public const string Message = "Too many attempts. Wait a minute and try again.";

    private const int DefaultPerMinute = 10;

    public static IServiceCollection AddSignInRateLimit(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(Policy, context =>
            {
                var configuration = context.RequestServices.GetRequiredService<IConfiguration>();
                var limit = configuration.GetValue("RateLimits:SignInPerMinute", DefaultPerMinute);
                return RateLimitPartition.GetFixedWindowLimiter(
                    Visitor(context, configuration),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = limit, Window = TimeSpan.FromMinutes(1) });
            });
            options.OnRejected = async (rejected, cancellationToken) =>
            {
                rejected.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await rejected.HttpContext.Response.WriteAsJsonAsync(
                    new ProblemDetails { Status = StatusCodes.Status429TooManyRequests, Title = Message },
                    cancellationToken);
            };
        });
        return services;
    }

    /// <summary>
    /// The visitor's address. On Fly.io every connection comes from its proxy, which
    /// puts the real address in a header. Anywhere else that header could be made up,
    /// so it is ignored. Fly sets FLY_APP_NAME itself.
    /// </summary>
    private static string Visitor(HttpContext context, IConfiguration configuration)
    {
        if (!string.IsNullOrEmpty(configuration["FLY_APP_NAME"])
            && context.Request.Headers["Fly-Client-IP"].ToString() is { Length: > 0 } forwarded)
        {
            return forwarded;
        }

        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }
}
