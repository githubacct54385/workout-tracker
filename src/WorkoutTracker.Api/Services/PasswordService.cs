using Microsoft.AspNetCore.Identity;

namespace WorkoutTracker.Api.Services;

/// <summary>Changes passwords. The plain text is never stored or logged.</summary>
public sealed class PasswordService(
    UserManager<IdentityUser<Guid>> userManager,
    SignInManager<IdentityUser<Guid>> signInManager)
{
    /// <summary>
    /// Changes a signed-in user's password. A wrong current password counts
    /// toward the lockout, so this can't be used to guess it. Other devices
    /// are signed out; this one stays signed in.
    /// </summary>
    public async Task<IdentityResult> ChangeAsync(IdentityUser<Guid> user, string currentPassword, string newPassword)
    {
        var check = await signInManager.CheckPasswordSignInAsync(user, currentPassword, lockoutOnFailure: true);
        if (!check.Succeeded)
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = "CurrentPassword",
                Description = check.IsLockedOut
                    ? "Too many wrong passwords. Try again in 15 minutes."
                    : "The current password is wrong.",
            });
        }

        var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (result.Succeeded)
        {
            await signInManager.RefreshSignInAsync(user);
        }

        return result;
    }

    /// <summary>
    /// Sets a new password without the old one and lifts any lockout. Only for
    /// whoever runs the server; no web request reaches this.
    /// </summary>
    public async Task<IdentityResult> ResetAsync(IdentityUser<Guid> user, string newPassword)
    {
        // Check first, so a refused password leaves the old one in place.
        foreach (var validator in userManager.PasswordValidators)
        {
            var valid = await validator.ValidateAsync(userManager, user, newPassword);
            if (!valid.Succeeded)
            {
                return valid;
            }
        }

        user.PasswordHash = userManager.PasswordHasher.HashPassword(user, newPassword);
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;

        // Saves the user and signs out every device.
        return await userManager.UpdateSecurityStampAsync(user);
    }
}
