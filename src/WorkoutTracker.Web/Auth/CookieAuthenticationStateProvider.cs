using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using WorkoutTracker.Shared.Dtos;
using WorkoutTracker.Web.Offline;

namespace WorkoutTracker.Web.Auth;

/// <summary>Outcome of a sign-up or log-in attempt, with messages to show.</summary>
public sealed record AuthResult(bool Succeeded, IReadOnlyList<string> Errors)
{
    /// <summary>The password was right and a code is needed to finish signing in.</summary>
    public bool NeedsCode { get; init; }

    public static AuthResult Success { get; } = new(true, []);

    public static AuthResult Failed(params string[] errors) => new(false, errors);
}

/// <summary>
/// Tracks who is signed in. The API sets an HttpOnly cookie that this code
/// cannot read, so it asks GET /api/auth/me instead. Without a connection it
/// uses who was last signed in on this device, until they log out.
/// </summary>
public sealed class CookieAuthenticationStateProvider(HttpClient http, DeviceStore store) : AuthenticationStateProvider
{
    private static readonly AuthenticationState SignedOut = new(new ClaimsPrincipal(new ClaimsIdentity()));

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        try
        {
            using var response = await http.GetAsync("api/auth/me");
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                await ForgetAsync();
                return SignedOut;
            }

            if (!response.IsSuccessStatusCode)
            {
                return await RememberedAsync();
            }

            var user = await response.Content.ReadFromJsonAsync<CurrentUserResponse>();
            if (user is null)
            {
                return SignedOut;
            }

            // Another user's workout must not show for this one.
            if ((await store.GetAsync<CurrentUserResponse>(DeviceKeys.User))?.Id != user.Id)
            {
                await ForgetAsync();
            }

            await store.SetAsync(DeviceKeys.User, user);
            return SignedIn(user);
        }
        catch (HttpRequestException)
        {
            // Offline or the API is unreachable.
            return await RememberedAsync();
        }
    }

    private async Task<AuthenticationState> RememberedAsync() =>
        await store.GetAsync<CurrentUserResponse>(DeviceKeys.User) is { } user ? SignedIn(user) : SignedOut;

    /// <summary>Drops what's kept about the user. Sets still waiting to sync are kept, under their own ID.</summary>
    private async Task ForgetAsync()
    {
        await store.RemoveAsync(DeviceKeys.User);
        await store.RemoveAsync(DeviceKeys.Today);
        await store.RemoveAsync(DeviceKeys.Units);
    }

    public async Task<AuthResult> RegisterAsync(RegisterRequest request)
    {
        using var response = await http.PostAsJsonAsync("api/auth/register", request);
        if (response.IsSuccessStatusCode)
        {
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
            return AuthResult.Success;
        }

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return AuthResult.Failed("Too many attempts. Wait a minute and try again.");
        }

        var problem = await ReadProblemAsync(response);
        if (response.StatusCode == HttpStatusCode.Forbidden)
        {
            return AuthResult.Failed(problem?.Title ?? RegistrationStatusResponse.ClosedMessage);
        }

        var errors = problem?.Errors?.SelectMany(e => e.Value).ToArray();
        return errors is { Length: > 0 }
            ? AuthResult.Failed(errors)
            : AuthResult.Failed("Sign-up failed. Please try again.");
    }

    /// <summary>Whether new accounts can be created. Assumes open if the API can't be reached.</summary>
    public async Task<bool> IsRegistrationOpenAsync()
    {
        try
        {
            var status = await http.GetFromJsonAsync<RegistrationStatusResponse>("api/auth/registration");
            return status?.Open ?? true;
        }
        catch (HttpRequestException)
        {
            return true;
        }
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request)
    {
        using var response = await http.PostAsJsonAsync("api/auth/login", request);
        if (response.StatusCode == HttpStatusCode.Accepted)
        {
            return AuthResult.Failed() with { NeedsCode = true };
        }

        if (response.IsSuccessStatusCode)
        {
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
            return AuthResult.Success;
        }

        return response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => AuthResult.Failed("Invalid email or password."),
            HttpStatusCode.TooManyRequests => AuthResult.Failed("Too many attempts. Wait a minute and try again."),
            _ => AuthResult.Failed("Log-in failed. Please try again."),
        };
    }

    public async Task<AuthResult> LoginCodeAsync(LoginCodeRequest request)
    {
        using var response = await http.PostAsJsonAsync("api/auth/login/code", request);
        if (response.IsSuccessStatusCode)
        {
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
            return AuthResult.Success;
        }

        return AuthResult.Failed((await ReadProblemAsync(response))?.Title ?? "Log-in failed. Please try again.");
    }

    public Task<AuthResult> ChangePasswordAsync(ChangePasswordRequest request) =>
        SendPasswordAsync("api/auth/password", request, "Couldn't change your password. Please try again.");

    public Task<AuthResult> ForgotPasswordAsync(ForgotPasswordRequest request) =>
        SendPasswordAsync("api/auth/forgot-password", request, "Couldn't send the link. Please try again.");

    public Task<AuthResult> ResetPasswordAsync(ResetPasswordRequest request) =>
        SendPasswordAsync("api/auth/reset-password", request, "Couldn't change your password. Please try again.");

    /// <summary>Deletes the account, then drops everything this device keeps about it.</summary>
    public async Task<AuthResult> DeleteAccountAsync(DeleteAccountRequest request)
    {
        var user = await store.GetAsync<CurrentUserResponse>(DeviceKeys.User);
        var result = await SendPasswordAsync("api/auth/delete-account", request, "Couldn't delete your account. Please try again.");
        if (result.Succeeded)
        {
            if (user is not null)
            {
                await store.RemoveAsync(DeviceKeys.Queue(user.Id));
                await store.RemoveAsync(DeviceKeys.Swaps(user.Id));
            }

            await ForgetAsync();
            NotifyAuthenticationStateChanged(Task.FromResult(SignedOut));
        }

        return result;
    }

    public async Task<bool> IsForgotPasswordAvailableAsync()
    {
        try
        {
            var status = await http.GetFromJsonAsync<ForgotPasswordStatusResponse>("api/auth/forgot-password");
            return status?.Available ?? false;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }

    private async Task<AuthResult> SendPasswordAsync<T>(string path, T request, string failure)
    {
        try
        {
            using var response = await http.PostAsJsonAsync(path, request);
            if (response.IsSuccessStatusCode)
            {
                return AuthResult.Success;
            }

            var errors = (await ReadProblemAsync(response))?.Errors?.SelectMany(e => e.Value).ToArray();
            return errors is { Length: > 0 } ? AuthResult.Failed(errors) : AuthResult.Failed(failure);
        }
        catch (HttpRequestException)
        {
            return AuthResult.Failed("You're offline. Connect and try again.");
        }
    }

    public async Task LogoutAsync()
    {
        using var response = await http.PostAsync("api/auth/logout", content: null);
        await ForgetAsync();
        NotifyAuthenticationStateChanged(Task.FromResult(SignedOut));
    }

    // The admin role here only decides what the pages show. The API checks for itself.
    private static AuthenticationState SignedIn(CurrentUserResponse user) =>
        new(new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Email),
                new Claim(ClaimTypes.Email, user.Email),
                .. user.IsAdmin ? [new Claim(ClaimTypes.Role, "Admin")] : Array.Empty<Claim>(),
            ],
            authenticationType: "Cookie")));

    private static async Task<ProblemResponse?> ReadProblemAsync(HttpResponseMessage response)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ProblemResponse>();
        }
        catch (Exception exception) when (exception is System.Text.Json.JsonException or NotSupportedException)
        {
            return null;
        }
    }

    /// <summary>The parts of the API's validation problem response the UI shows.</summary>
    private sealed record ProblemResponse(string? Title, Dictionary<string, string[]>? Errors);
}
