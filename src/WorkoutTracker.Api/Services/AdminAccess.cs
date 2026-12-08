using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace WorkoutTracker.Api.Services;

public static class AdminAccess
{
    public const string Role = "Admin";

    /// <summary>An admin who signed in with a second factor, not just a password.</summary>
    public static bool IsAdmin(ClaimsPrincipal user) => user.IsInRole(Role) && user.HasClaim("amr", "mfa");
}

/// <summary>Answers "not found" to everyone else, so the admin API doesn't show it exists.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class AdminOnlyAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!AdminAccess.IsAdmin(context.HttpContext.User))
        {
            context.Result = new NotFoundResult();
        }
    }
}
