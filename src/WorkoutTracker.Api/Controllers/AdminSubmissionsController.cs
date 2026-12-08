using Microsoft.AspNetCore.Mvc;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Controllers;

[ApiController]
[AdminOnly]
[Route("api/admin/submissions")]
public sealed class AdminSubmissionsController(SubmissionService submissions) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<PendingSubmissionResponse>> Get(CancellationToken cancellationToken) =>
        submissions.GetPendingAsync(cancellationToken);

    [HttpPost("{id:guid}/approve")]
    public async Task<IActionResult> Approve(
        Guid id, ApproveSubmissionRequest request, CancellationToken cancellationToken)
    {
        var (found, refused) = await submissions.ApproveAsync(id, request, cancellationToken);
        return !found ? NotFound()
            : refused is not null ? Problem(statusCode: StatusCodes.Status400BadRequest, title: refused)
            : NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    public async Task<IActionResult> Reject(
        Guid id, RejectSubmissionRequest request, CancellationToken cancellationToken) =>
        await submissions.RejectAsync(id, request.Note, cancellationToken) ? NoContent() : NotFound();
}
