using Microsoft.AspNetCore.Identity;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Commands;

/// <summary>
/// <c>dotnet WorkoutTracker.Api.dll create-admin admin@example.com</c>, run on the
/// server. Creates the admin account with two-factor sign-in, or sets an existing
/// admin up again after a lost password or phone. It never turns an ordinary
/// account into an admin.
/// </summary>
public static class CreateAdminCommand
{
    public const string Name = "create-admin";

    private const int RecoveryCodes = 10;

    /// <summary>Returns the process exit code: 0 when the admin is ready to sign in.</summary>
    public static async Task<int> RunAsync(
        IServiceProvider services, string[] args, Func<string, string?> readSecret, TextWriter output)
    {
        if (args is not [Name, var email])
        {
            output.WriteLine($"Usage: dotnet WorkoutTracker.Api.dll {Name} <email>");
            return 1;
        }

        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser<Guid>>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var user = await users.FindByEmailAsync(email);
        if (user is not null && !await users.IsInRoleAsync(user, AdminAccess.Role))
        {
            output.WriteLine("That email belongs to an ordinary account. Use a different one for the admin.");
            return 1;
        }

        var password = readSecret($"Admin password (at least {PasswordRules.MinimumLength} characters): ") ?? string.Empty;
        if (password.Length is < PasswordRules.MinimumLength or > PasswordRules.MaximumLength)
        {
            output.WriteLine(
                $"The password must be {PasswordRules.MinimumLength} to {PasswordRules.MaximumLength} characters. Nothing was changed.");
            return 1;
        }

        if (password != readSecret("Type it again: "))
        {
            output.WriteLine("The passwords don't match. Nothing was changed.");
            return 1;
        }

        var isNew = user is null;
        if (user is null)
        {
            if (!await roles.RoleExistsAsync(AdminAccess.Role))
            {
                Check(await roles.CreateAsync(new IdentityRole<Guid>(AdminAccess.Role)));
            }

            user = new IdentityUser<Guid> { UserName = email, Email = email };
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                foreach (var error in created.Errors)
                {
                    output.WriteLine(error.Description);
                }

                return 1;
            }

            Check(await users.AddToRoleAsync(user, AdminAccess.Role));
        }
        else
        {
            // Two-factor stays off until the new key is confirmed, which keeps the admin pages shut.
            Check(await users.SetTwoFactorEnabledAsync(user, false));
            Check(await scope.ServiceProvider.GetRequiredService<PasswordService>().ResetAsync(user, password));
        }

        Check(await users.ResetAuthenticatorKeyAsync(user));
        var key = await users.GetAuthenticatorKeyAsync(user);
        output.WriteLine("Add this key to your authenticator app (time-based, 6 digits):");
        output.WriteLine($"  {key}");

        var code = readSecret("Type the 6-digit code it shows: ")?.Replace(" ", string.Empty, StringComparison.Ordinal);
        if (!await users.VerifyTwoFactorTokenAsync(user, users.Options.Tokens.AuthenticatorTokenProvider, code ?? string.Empty))
        {
            if (isNew)
            {
                Check(await users.DeleteAsync(user));
                output.WriteLine("That code isn't right. No account was created; run the command again.");
            }
            else
            {
                output.WriteLine("That code isn't right. Run the command again to finish setting up the admin.");
            }

            return 1;
        }

        Check(await users.SetTwoFactorEnabledAsync(user, true));
        output.WriteLine("Recovery codes. Each works once if you lose your phone. Save them now; they aren't shown again:");
        foreach (var recoveryCode in await users.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodes) ?? [])
        {
            output.WriteLine($"  {recoveryCode}");
        }

        output.WriteLine("The admin is ready. Log in with the password and a code.");
        return 0;
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
