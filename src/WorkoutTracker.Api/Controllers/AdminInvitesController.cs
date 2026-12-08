using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Controllers;

[ApiController]
[AdminOnly]
[Route("api/admin/invites")]
public sealed class AdminInvitesController(InviteService invites) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<InviteResponse>> List(CancellationToken cancellationToken) =>
        invites.ListAsync(cancellationToken);

    [HttpPost]
    public async Task<CreatedInviteResponse> Create(CreateInviteRequest request, CancellationToken cancellationToken) =>
        new(await invites.CreateAsync(request.Note, cancellationToken));

    /// <summary>Deletes a code nobody has used, for example one that may have leaked.</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await invites.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
