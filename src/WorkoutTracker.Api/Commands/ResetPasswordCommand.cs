using Microsoft.AspNetCore.Identity;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Commands;

/// <summary>
/// <c>dotnet WorkoutTracker.Api.dll reset-password you@example.com</c>, run on
/// the server by whoever looks after it. The new password is typed at a prompt,
/// so it never lands in shell history or the process list.
/// </summary>
public static class ResetPasswordCommand
{
    public const string Name = "reset-password";

    /// <summary>Returns the process exit code: 0 when the password was changed.</summary>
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
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            output.WriteLine("No account has that email.");
            return 1;
        }

        var password = readSecret($"New password (at least {PasswordRules.MinimumLength} characters): ") ?? string.Empty;
        if (password.Length > PasswordRules.MaximumLength)
        {
            output.WriteLine($"The password can be at most {PasswordRules.MaximumLength} characters.");
            return 1;
        }

        if (password != readSecret("Type it again: "))
        {
            output.WriteLine("The passwords don't match. Nothing was changed.");
            return 1;
        }

        var result = await scope.ServiceProvider.GetRequiredService<PasswordService>().ResetAsync(user, password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                output.WriteLine(error.Description);
            }

            return 1;
        }

        output.WriteLine("Password changed. You can log in with it now.");
        return 0;
    }

    /// <summary>Prompts on the console without showing what is typed.</summary>
    public static string? ReadSecretFromConsole(string prompt)
    {
        Console.Write(prompt);
        if (Console.IsInputRedirected)
        {
            return Console.ReadLine();
        }

        var typed = new System.Text.StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return typed.ToString();
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (typed.Length > 0)
                {
                    typed.Length--;
                }
            }
            else if (!char.IsControl(key.KeyChar))
            {
                typed.Append(key.KeyChar);
            }
        }
    }
}
