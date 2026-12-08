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
public sealed class TodayController(TodayService today, SwapService swaps) : ControllerBase
{
    /// <summary>
    /// 200 with today's workout, or with a rest day and the next training day;
    /// 404 when the user has no plan that applies today.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<TodayDto>> Get(CancellationToken cancellationToken) =>
        await today.GetAsync(cancellationToken) is { } workout ? workout : NotFound();

    /// <summary>
    /// A coming-up training day, read-only, for example GET /api/today/preview/2026-12-04.
    /// 200 with the day; 404 on a rest day or with no plan; 400 for today, an
    /// earlier date, or one more than a week ahead.
    /// </summary>
    [HttpGet("preview/{date}")]
    public async Task<ActionResult<DayPreviewDto>> Preview(DateOnly date, CancellationToken cancellationToken)
    {
        var result = await today.GetPreviewAsync(date, cancellationToken);
        if (!result.InRange)
        {
            return Problem(
                title: $"Only the next {TodayService.LookAheadDays} days can be previewed.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        return result.Day is { } day ? day : NotFound();
    }

    /// <summary>
    /// An earlier day, read-only, for example GET /api/today/past/2026-12-03:
    /// the sets logged that day and its stats. 200 for any date before today
    /// (a missed or rest day has no sets); 400 for today or a later date.
    /// </summary>
    [HttpGet("past/{date}")]
    public async Task<ActionResult<PastDayDto>> Past(DateOnly date, CancellationToken cancellationToken)
    {
        var result = await today.GetPastDayAsync(date, cancellationToken);
        return result.Day is { } day
            ? day
            : Problem(title: "Only earlier days can be looked back at.", statusCode: StatusCodes.Status400BadRequest);
    }

    /// <summary>What can take an exercise's place today; 404 when it isn't on today's workout.</summary>
    [HttpGet("exercises/{plannedExerciseId:guid}/swaps")]
    public async Task<ActionResult<IReadOnlyList<SwapOptionDto>>> SwapOptions(
        Guid plannedExerciseId, CancellationToken cancellationToken) =>
        await swaps.GetOptionsAsync(plannedExerciseId, cancellationToken) is { } options ? Ok(options) : NotFound();

    /// <summary>
    /// Swaps an exercise for today, and from now on when asked. 204; 404 when
    /// that choice isn't available; 409 when the plan can't take it.
    /// </summary>
    [HttpPut("exercises/{plannedExerciseId:guid}/swap")]
    public async Task<IActionResult> Swap(
        Guid plannedExerciseId, SwapExerciseRequest request, CancellationToken cancellationToken) =>
        await swaps.SwapAsync(plannedExerciseId, request.ExerciseId, request.FromNowOn, cancellationToken) switch
        {
            SwapOutcome.Ok => NoContent(),
            SwapOutcome.CannotChangePlan => Problem(
                title: "Your new plan can't take this swap. Swap it for today only, or edit it on the Plan page.",
                statusCode: StatusCodes.Status409Conflict),
            _ => NotFound(),
        };
}
