using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Filters;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Controllers;

/// <summary>
/// The signed-in user's streak and history, up to their local date (the
/// X-Local-Date header).
/// </summary>
[ApiController]
[Authorize]
[RequireLocalDate]
[Route("api/history")]
public sealed class HistoryController(HistoryService history) : ControllerBase
{
    /// <summary>A page of past workouts, newest first; 400 for a page below 1.</summary>
    [HttpGet]
    public async Task<ActionResult<HistoryPageDto>> Get(
        [FromQuery, Range(1, int.MaxValue)] int page = 1, CancellationToken cancellationToken = default) =>
        await history.GetPageAsync(page, cancellationToken);

    [HttpGet("streak")]
    public async Task<ActionResult<StreakDto>> Streak(CancellationToken cancellationToken) =>
        await history.GetStreakAsync(cancellationToken);

    /// <summary>Progress on every exercise the user has done.</summary>
    [HttpGet("exercises")]
    public async Task<ActionResult<IReadOnlyList<ExerciseProgressDto>>> Exercises(CancellationToken cancellationToken) =>
        Ok(await history.GetExercisesAsync(cancellationToken));
}
