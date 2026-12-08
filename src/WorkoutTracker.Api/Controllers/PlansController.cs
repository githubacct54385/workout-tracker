using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Filters;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Controllers;

/// <summary>
/// The signed-in user's workout plan. Every action needs the user's local
/// date in the X-Local-Date header (400 when it is missing or more than a day
/// from the server's date).
/// </summary>
[ApiController]
[Authorize]
[RequireLocalDate]
[Route("api/plans")]
public sealed class PlansController(PlanService plans, PlanEditService edits) : ControllerBase
{
    /// <summary>
    /// Creates the user's first plan, starting today. 201 with the plan; 400
    /// with the reasons when the choices are not valid; 409 when the user
    /// already has a plan (regenerate it instead).
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create(PlanChoicesRequest choices, CancellationToken cancellationToken)
    {
        var result = await plans.CreateAsync(choices, cancellationToken);
        return result.Outcome == PlanOutcome.Ok
            ? CreatedAtAction(nameof(GetCurrent), result.Plan)
            : Failure(result);
    }

    /// <summary>
    /// Replaces the user's plan. 200 with the new plan, whose StartsOn is today
    /// when nothing is logged today and tomorrow otherwise; 400 when the
    /// choices are not valid; 404 when the user has no plan yet.
    /// </summary>
    [HttpPost("regenerate")]
    public async Task<IActionResult> Regenerate(PlanChoicesRequest choices, CancellationToken cancellationToken)
    {
        var result = await plans.RegenerateAsync(choices, cancellationToken);
        return result.Outcome == PlanOutcome.Ok ? Ok(result.Plan) : Failure(result);
    }

    /// <summary>The plan that applies today; 404 when there is none.</summary>
    [HttpGet("current")]
    public async Task<ActionResult<PlanDto>> GetCurrent(CancellationToken cancellationToken) =>
        await plans.GetCurrentAsync(cancellationToken) is { } plan ? plan : NotFound();

    /// <summary>
    /// A regenerated plan that starts after today (because a set was already
    /// logged today); 404 when there is none.
    /// </summary>
    [HttpGet("next")]
    public async Task<ActionResult<PlanDto>> GetNext(CancellationToken cancellationToken) =>
        await plans.GetNextAsync(cancellationToken) is { } plan ? plan : NotFound();

    /// <summary>What can be added to a day of the user's plan; 404 when the day isn't on it.</summary>
    [HttpGet("days/{planDayId:guid}/exercise-options")]
    public async Task<ActionResult<IReadOnlyList<AddableExerciseDto>>> Addable(
        Guid planDayId, CancellationToken cancellationToken) =>
        await edits.GetAddableAsync(planDayId, cancellationToken) is { } options ? Ok(options) : NotFound();

    /// <summary>
    /// Adds an exercise to a day. 200 with the edited plan, whose StartsOn is
    /// tomorrow when a set is logged today; 400 when the day is full; 404 when
    /// the day or exercise isn't available.
    /// </summary>
    [HttpPost("days/{planDayId:guid}/exercises")]
    public async Task<IActionResult> AddExercise(
        Guid planDayId, AddExerciseRequest request, CancellationToken cancellationToken)
    {
        var result = await edits.AddAsync(planDayId, request.ExerciseId, cancellationToken);
        return result.Outcome == PlanOutcome.Ok ? Ok(result.Plan) : Failure(result);
    }

    /// <summary>
    /// Removes an exercise from its day. 200 with the edited plan; 400 for the
    /// day's only exercise; 404 when it isn't on the plan.
    /// </summary>
    [HttpDelete("exercises/{plannedExerciseId:guid}")]
    public async Task<IActionResult> RemoveExercise(Guid plannedExerciseId, CancellationToken cancellationToken)
    {
        var result = await edits.RemoveAsync(plannedExerciseId, cancellationToken);
        return result.Outcome == PlanOutcome.Ok ? Ok(result.Plan) : Failure(result);
    }

    private ObjectResult Failure(PlanResult result)
    {
        var status = result.Outcome switch
        {
            PlanOutcome.AlreadyHasPlan => StatusCodes.Status409Conflict,
            PlanOutcome.NoPlan => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status400BadRequest,
        };

        var problem = new ValidationProblemDetails(
            new Dictionary<string, string[]> { ["plan"] = [.. result.Errors] })
        {
            Status = status,
            Title = result.Errors.Count > 0 ? result.Errors[0] : "The plan could not be saved.",
        };
        return StatusCode(status, problem);
    }
}
