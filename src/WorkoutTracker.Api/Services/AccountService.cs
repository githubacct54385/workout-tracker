using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WorkoutTracker.Api.Data;
using WorkoutTracker.Shared.Models;

namespace WorkoutTracker.Api.Services;

/// <summary>Deletes a user's own account (#88).</summary>
public sealed class AccountService(
    UserManager<IdentityUser<Guid>> userManager,
    SignInManager<IdentityUser<Guid>> signInManager,
    AppDbContext db)
{
    /// <summary>
    /// Removes the account and everything belonging to it. A wrong password
    /// counts toward the lockout. Exercises they suggested that were approved
    /// stay in the shared library, no longer linked to anyone.
    /// </summary>
    public async Task<IdentityResult> DeleteAsync(IdentityUser<Guid> user, string password, CancellationToken cancellationToken)
    {
        // The admin is managed on the server, with the create-admin command.
        if (await userManager.IsInRoleAsync(user, AdminAccess.Role))
        {
            return Failed("Admin", "The admin account can't be deleted here.");
        }

        var check = await signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (!check.Succeeded)
        {
            return Failed("Password", check.IsLockedOut
                ? "Too many wrong passwords. Try again in 15 minutes."
                : "The password is wrong.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var privateExercises = db.ExerciseSubmissions
            .Where(s => s.SubmittedByUserId == user.Id)
            .Select(s => s.ExerciseId);
        await db.Exercises
            .Where(e => e.Status != ExerciseStatus.Approved && privateExercises.Contains(e.Id))
            .ExecuteDeleteAsync(cancellationToken);

        // The admin's note on the invite code may say who it was for.
        await db.InviteCodes
            .Where(c => c.UsedByUserId == user.Id)
            .ExecuteUpdateAsync(c => c.SetProperty(x => x.Note, (string?)null), cancellationToken);

        // The database removes the rest with the user (see UserForeignKey).
        var result = await userManager.DeleteAsync(user);
        if (result.Succeeded)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return result;
    }

    private static IdentityResult Failed(string code, string description) =>
        IdentityResult.Failed(new IdentityError { Code = code, Description = description });
}
