using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Filters;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Controllers;

/// <summary>Takes in what the signed-in user's devices saved while offline.</summary>
[ApiController]
[Authorize]
[Route("api/sync")]
public sealed class SyncController(SetSyncService sync) : ControllerBase
{
    /// <summary>Saves a batch of sets; 200 with one result per set, 400 when the batch is too big. Needs X-Local-Date.</summary>
    [HttpPost("sets")]
    [RequireLocalDate]
    public async Task<ActionResult<SyncSetsResponse>> Sets(SyncSetsRequest request, CancellationToken cancellationToken)
    {
        if (request.Sets.Count > SyncSetsRequest.MaxSets)
        {
            return Problem(title: "Too many sets at once.", statusCode: StatusCodes.Status400BadRequest);
        }

        return await sync.SyncAsync(request, cancellationToken);
    }
}
