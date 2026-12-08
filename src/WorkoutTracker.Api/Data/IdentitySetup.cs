using System.Security.Claims;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Data;

public static class IdentitySetup
{
    /// <summary>Sign-ins last 30 days and renew while the app is used.</summary>
    public static readonly TimeSpan SignInLifetime = TimeSpan.FromDays(30);

    public static IServiceCollection AddAppIdentity(this IServiceCollection services)
    {
        services
            .AddIdentityCore<IdentityUser<Guid>>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = false;

                // Length over character mix, following current NIST guidance.
                options.Password.RequiredLength = PasswordRules.MinimumLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredUniqueChars = 1;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders()
            .AddTokenProvider<HandResetTokenProvider>(HandResetTokenOptions.ProviderName);

        services.Configure<DataProtectionTokenProviderOptions>(
            options => options.TokenLifespan = PasswordResetService.LinkLifetime);

        services
            .AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddIdentityCookies();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "WorkoutTracker.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = SignInLifetime;
            options.SlidingExpiration = true;

            // The API answers with status codes instead of redirecting to a login page.
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        // The periodic check that a sign-in is still good rebuilds who the user is.
        // Keep the note that they used a second factor.
        services.Configure<SecurityStampValidatorOptions>(options => options.OnRefreshingPrincipal = context =>
        {
            if (context.CurrentPrincipal?.FindFirst("amr") is { } method && context.NewPrincipal?.Identity is ClaimsIdentity identity)
            {
                identity.AddClaim(method.Clone());
            }

            return Task.CompletedTask;
        });

        services.AddAuthorization();

        // Keys that protect the cookie live in the database, so sign-ins survive
        // container restarts and redeploys.
        services.AddDataProtection()
            .SetApplicationName("WorkoutTracker")
            .PersistKeysToDbContext<AppDbContext>();

        return services;
    }
}
