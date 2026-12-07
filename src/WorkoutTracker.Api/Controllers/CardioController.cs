using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Filters;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Controllers;

/// <summary>The signed-in user's cardio. Another user's entry is always a 404.</summary>
[ApiController]
[Authorize]
[Route("api/cardio")]
public sealed class CardioController(CardioService cardio) : ControllerBase
{
    /// <summary>The user's entries from one date to another, for example ?from=2026-12-01&amp;to=2026-12-07.</summary>
    [HttpGet]
    public Task<IReadOnlyList<CardioEntryDto>> Get(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken cancellationToken) =>
        cardio.GetBetweenAsync(from, to, cancellationToken);

    /// <summary>201 with the new entry; 200 when the same ID is sent again; 400 or 409 when refused.</summary>
    [HttpPost]
    [RequireLocalDate]
    public async Task<IActionResult> Log(CardioRequest request, CancellationToken cancellationToken)
    {
        var result = await cardio.LogAsync(request, cancellationToken);
        return result.Outcome == CardioOutcome.Created
            ? StatusCode(StatusCodes.Status201Created, result.Entry)
            : Respond(result);
    }

    [HttpPut("{id:guid}")]
    [RequireLocalDate]
    public async Task<IActionResult> Edit(Guid id, CardioRequest request, CancellationToken cancellationToken) =>
        Respond(await cardio.EditAsync(id, request, cancellationToken));

    /// <summary>204, also when it was already deleted; 404 when the user has no such entry.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await cardio.DeleteAsync(id, cancellationToken);
        return result.Outcome == CardioOutcome.Ok ? NoContent() : Respond(result);
    }

    private IActionResult Respond(CardioResult result) => result.Outcome switch
    {
        CardioOutcome.Ok => Ok(result.Entry),
        CardioOutcome.NotFound => NotFound(),
        CardioOutcome.Conflict => Problem(title: result.Error, statusCode: StatusCodes.Status409Conflict),
        _ => Problem(title: result.Error, statusCode: StatusCodes.Status400BadRequest),
    };
}
