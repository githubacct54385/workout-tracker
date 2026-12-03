using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Filters;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Controllers;

/// <summary>
/// The signed-in user's workout for their local date, sent in the
/// X-Local-Date header (400 when it is missing or not accepted).
/// </summary>
[ApiController]
[Authorize]
[RequireLocalDate]
[Route("api/today")]
public sealed class TodayController(TodayService today) : ControllerBase
{
    /// <summary>
    /// 200 with today's workout, or with a rest day and the next training day;
    /// 404 when the user has no plan that applies today.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<TodayDto>> Get(CancellationToken cancellationToken) =>
        await today.GetAsync(cancellationToken) is { } workout ? workout : NotFound();
}
