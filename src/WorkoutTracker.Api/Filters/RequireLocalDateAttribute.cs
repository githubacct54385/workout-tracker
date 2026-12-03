using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using WorkoutTracker.Api.Services;

namespace WorkoutTracker.Api.Filters;

/// <summary>
/// Returns 400 before the action runs when the request has no acceptable
/// local date (see <see cref="IUserClock"/>). Put it on any controller or
/// action that uses <see cref="IUserClock.Today"/>. Authorization runs first,
/// so a signed-out request still gets 401.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class RequireLocalDateAttribute : Attribute, IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        var clock = context.HttpContext.RequestServices.GetRequiredService<IUserClock>();
        if (!clock.TryGetToday(out _, out var error))
        {
            context.Result = new BadRequestObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Your local date is missing or not accepted.",
                Detail = error,
            });
        }
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
