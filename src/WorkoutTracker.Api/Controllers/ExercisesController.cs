using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/exercises")]
public sealed class ExercisesController(ExerciseService exercises) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ExerciseDto>> Get(CancellationToken cancellationToken) =>
        exercises.GetApprovedAsync(cancellationToken);
}
