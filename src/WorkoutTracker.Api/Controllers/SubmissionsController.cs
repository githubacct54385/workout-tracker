using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Controllers;

/// <summary>The signed-in user's own submissions.</summary>
[ApiController]
[Authorize]
[Route("api/exercises/submissions")]
public sealed class SubmissionsController(SubmissionService submissions, ICurrentUser currentUser) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<SubmissionResponse>> Get(CancellationToken cancellationToken) =>
        submissions.GetMineAsync(currentUser.Id, cancellationToken);

    [HttpPost]
    public async Task<IActionResult> Submit(ExerciseDetails details, CancellationToken cancellationToken) =>
        await submissions.SubmitAsync(currentUser.Id, details, cancellationToken) is { } refused
            ? Problem(statusCode: StatusCodes.Status400BadRequest, title: refused)
            : NoContent();
}
