using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Filters;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Controllers;

/// <summary>
/// The signed-in user's logged sets. Another user's set is always a 404, so
/// nobody can read, edit or delete it.
/// </summary>
[ApiController]
[Authorize]
[Route("api/sets")]
public sealed class SetsController(SetLogService sets) : ControllerBase
{
    /// <summary>
    /// Logs a set of an exercise on today's workout; needs the X-Local-Date
    /// header. 201 with the new set; 200 with the set already logged when the
    /// same ID is sent again; 400 when the reps or weight are not accepted; 404
    /// when the exercise is not on the user's workout today; 409 when another
    /// user's set has the ID.
    /// </summary>
    [HttpPost]
    [RequireLocalDate]
    public async Task<IActionResult> Log(LogSetRequest request, CancellationToken cancellationToken)
    {
        var result = await sets.LogAsync(request, cancellationToken);
        return result.Outcome == SetOutcome.Created
            ? CreatedAtAction(nameof(Get), new { id = result.Set!.Id }, result.Set)
            : Respond(result);
    }

    /// <summary>One of the user's sets (including a deleted one); 404 when they have no such set.</summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SetLogDto>> Get(Guid id, CancellationToken cancellationToken) =>
        await sets.GetAsync(id, cancellationToken) is { } set ? set : NotFound();

    /// <summary>The user's sets (not deleted) on a date, for example ?date=2026-12-07.</summary>
    [HttpGet]
    public Task<IReadOnlyList<SetLogDto>> GetOnDate([FromQuery] DateOnly date, CancellationToken cancellationToken) =>
        sets.GetOnDateAsync(date, cancellationToken);

    /// <summary>
    /// Changes a set's reps and weight. 200 with the set; 400 when they are not
    /// accepted; 404 when the user has no such set or it is deleted.
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, EditSetRequest request, CancellationToken cancellationToken) =>
        Respond(await sets.EditAsync(id, request, cancellationToken));

    /// <summary>Deletes a set (its row is kept). 204, also when it was already deleted; 404 when the user has no such set.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await sets.DeleteAsync(id, cancellationToken);
        return result.Outcome == SetOutcome.Ok ? NoContent() : Respond(result);
    }

    private IActionResult Respond(SetResult result)
    {
        if (result.Outcome == SetOutcome.Ok)
        {
            return Ok(result.Set);
        }

        var status = result.Outcome switch
        {
            SetOutcome.NotFound => StatusCodes.Status404NotFound,
            SetOutcome.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };
        return Problem(title: result.Error, statusCode: status);
    }
}
