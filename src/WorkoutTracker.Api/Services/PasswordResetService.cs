using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using WorkoutTracker.Api.Email;

namespace WorkoutTracker.Api.Services;

/// <summary>Remembers who was just emailed, so nobody's inbox can be flooded.</summary>
public sealed class ResetEmailCooldown(TimeProvider clock)
{
    public static readonly TimeSpan Wait = TimeSpan.FromMinutes(2);

    private readonly Dictionary<Guid, DateTimeOffset> _lastSent = new();

    public bool TryStart(Guid userId)
    {
        var now = clock.GetUtcNow();
        lock (_lastSent)
        {
            if (_lastSent.TryGetValue(userId, out var last) && now - last < Wait)
            {
                return false;
            }

            _lastSent[userId] = now;
            return true;
        }
    }
}

/// <summary>The "forgot password" flow: email a link, then accept a new password with it.</summary>
public sealed class PasswordResetService(
    UserManager<IdentityUser<Guid>> userManager,
    EmailOutbox outbox,
    ResetEmailCooldown cooldown,
    IOptions<EmailOptions> options)
{
    public static readonly TimeSpan LinkLifetime = TimeSpan.FromHours(1);

    /// <summary>Emails a reset link if the account exists. Says nothing either way.</summary>
    public async Task RequestAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null || !cooldown.TryStart(user.Id))
        {
            return;
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);

        // After the "#" so the token is never sent to a server or written to its logs.
        var link = new Uri(
            options.Value.PublicUrl!,
            $"reset-password#email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(token)}");

        outbox.Add(new OutgoingEmail(
            user.Email!,
            "Reset your Workout Tracker password",
            $"""
            Open this link to choose a new password. It works once, for one hour.

            {link.AbsoluteUri}

            If you didn't ask for this, ignore this email. Your password has not changed.
            """));
    }

    /// <summary>
    /// Sets the new password if the link is good, lifts any lockout and signs
    /// out every device.
    /// </summary>
    public async Task<IdentityResult> ResetAsync(string email, string token, string newPassword)
    {
        var user = await userManager.FindByEmailAsync(email);
        var result = user is null
            ? IdentityResult.Failed(userManager.ErrorDescriber.InvalidToken())
            : await userManager.ResetPasswordAsync(user, token, newPassword);

        // The link may be one an admin sent by hand. Those are checked separately,
        // since they last longer.
        if (!result.Succeeded && user is not null && await userManager.VerifyUserTokenAsync(
                user, HandResetTokenOptions.ProviderName, UserManager<IdentityUser<Guid>>.ResetPasswordTokenPurpose, token))
        {
            result = await userManager.ResetPasswordAsync(
                user, await userManager.GeneratePasswordResetTokenAsync(user), newPassword);
        }

        if (result.Succeeded)
        {
            await userManager.SetLockoutEndDateAsync(user!, null);
            await userManager.ResetAccessFailedCountAsync(user!);
        }

        return result;
    }
}
