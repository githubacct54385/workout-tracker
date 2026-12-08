using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Controllers;

/// <summary>Account emails and reset links only: nothing here reads anyone's workouts or plans.</summary>
[ApiController]
[AdminOnly]
[Route("api/admin")]
public sealed partial class AdminController(
    UserManager<IdentityUser<Guid>> userManager,
    ICurrentUser currentUser,
    TimeProvider clock,
    ILogger<AdminController> logger) : ControllerBase
{
    [HttpGet("accounts")]
    public async Task<IReadOnlyList<AccountResponse>> Accounts()
    {
        var admins = (await userManager.GetUsersInRoleAsync(AdminAccess.Role)).Select(a => a.Id).ToHashSet();
        var users = await userManager.Users.OrderBy(u => u.NormalizedEmail).ToListAsync();
        return users.Where(u => !admins.Contains(u.Id)).Select(u => new AccountResponse(u.Id, u.Email!)).ToList();
    }

    /// <summary>A one-time link, returned once and never stored or logged.</summary>
    [HttpPost("accounts/{id:guid}/reset-link")]
    public async Task<ActionResult<ResetLinkResponse>> CreateResetLink(Guid id)
    {
        var user = await userManager.FindByIdAsync(id.ToString());
        if (user is null || await userManager.IsInRoleAsync(user, AdminAccess.Role))
        {
            return NotFound();
        }

        var token = await userManager.GenerateUserTokenAsync(
            user, HandResetTokenOptions.ProviderName, UserManager<IdentityUser<Guid>>.ResetPasswordTokenPurpose);
        var now = clock.GetUtcNow();
        LogLinkCreated(logger, now, currentUser.Id, user.Id);

        // After the "#" so the token is never sent to a server or written to its logs.
        return new ResetLinkResponse(
            $"reset-password#email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(token)}");
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Reset link created at {Time:u} by admin {AdminId} for account {UserId}")]
    private static partial void LogLinkCreated(ILogger logger, DateTimeOffset time, Guid adminId, Guid userId);
}
