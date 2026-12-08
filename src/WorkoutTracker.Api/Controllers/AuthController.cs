using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using WorkoutTracker.Api.Email;
using WorkoutTracker.Api.Services;
using WorkoutTracker.Shared.Dtos;

namespace WorkoutTracker.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    UserManager<IdentityUser<Guid>> userManager,
    SignInManager<IdentityUser<Guid>> signInManager,
    ICurrentUser currentUser,
    IOptions<RegistrationOptions> registration) : ControllerBase
{
    /// <summary>Whether new accounts can be created right now.</summary>
    [HttpGet("registration")]
    public RegistrationStatusResponse RegistrationStatus() => new(registration.Value.Open);

    /// <summary>Creates an account and signs the new user in.</summary>
    [HttpPost("register")]
    [EnableRateLimiting(SignInRateLimit.Policy)]
    public async Task<ActionResult<CurrentUserResponse>> Register(
        RegisterRequest request, [FromServices] InviteService invites, CancellationToken cancellationToken)
    {
        var open = registration.Value.Open;
        if (!open && string.IsNullOrWhiteSpace(request.InviteCode))
        {
            return Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: RegistrationStatusResponse.ClosedMessage);
        }

        var user = new IdentityUser<Guid> { UserName = request.Email, Email = request.Email };

        // Identity hashes the password; the plain text is never stored or logged.
        var result = open
            ? await userManager.CreateAsync(user, request.Password)
            : await invites.RegisterAsync(user, request.Password, request.InviteCode!, cancellationToken);
        if (result is null)
        {
            return Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: RegistrationStatusResponse.BadCodeMessage);
        }

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(error.Code, error.Description);
            }

            return ValidationProblem(ModelState);
        }

        await signInManager.SignInAsync(user, isPersistent: true);
        return new CurrentUserResponse(user.Id, user.Email);
    }

    /// <summary>
    /// Signs in with email and password. Five failures lock the account for 15 minutes.
    /// Answers 202 when a code is needed too.
    /// </summary>
    [HttpPost("login")]
    [EnableRateLimiting(SignInRateLimit.Policy)]
    public async Task<ActionResult<CurrentUserResponse>> Login(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return InvalidLogin();
        }

        var result = await signInManager.PasswordSignInAsync(
            user, request.Password, isPersistent: true, lockoutOnFailure: true);

        if (result.RequiresTwoFactor)
        {
            return Accepted();
        }

        // The same answer for a wrong password, an unknown email and a locked
        // account, so responses don't reveal which accounts exist.
        return result.Succeeded
            ? new CurrentUserResponse(user.Id, user.Email!)
            : InvalidLogin();
    }

    /// <summary>The second step: a code from the authenticator app, or a recovery code.</summary>
    [HttpPost("login/code")]
    [EnableRateLimiting(SignInRateLimit.Policy)]
    public async Task<ActionResult<CurrentUserResponse>> LoginCode(LoginCodeRequest request)
    {
        var user = await signInManager.GetTwoFactorAuthenticationUserAsync();
        if (user is null || await userManager.IsLockedOutAsync(user))
        {
            return InvalidCode();
        }

        var code = request.Code.Replace(" ", string.Empty, StringComparison.Ordinal);
        if (code.Length == 6 && code.All(char.IsAsciiDigit))
        {
            // Counts a wrong code toward the lockout itself.
            var result = await signInManager.TwoFactorAuthenticatorSignInAsync(code, isPersistent: false, rememberClient: false);
            return result.Succeeded ? new CurrentUserResponse(user.Id, user.Email!) : InvalidCode();
        }

        // Identity doesn't count wrong recovery codes, so do it here.
        if (!(await signInManager.TwoFactorRecoveryCodeSignInAsync(code.ToUpperInvariant())).Succeeded)
        {
            await userManager.AccessFailedAsync(user);
            return InvalidCode();
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return new CurrentUserResponse(user.Id, user.Email!);
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<CurrentUserResponse>> Me()
    {
        var user = await userManager.FindByIdAsync(currentUser.Id.ToString());
        return user is null
            ? Unauthorized()
            : new CurrentUserResponse(user.Id, user.Email!, AdminAccess.IsAdmin(User));
    }

    /// <summary>Changes the signed-in user's own password.</summary>
    [Authorize]
    [HttpPost("password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, [FromServices] PasswordService passwords)
    {
        var user = await userManager.FindByIdAsync(currentUser.Id.ToString());
        if (user is null)
        {
            return Unauthorized();
        }

        var result = await passwords.ChangeAsync(user, request.CurrentPassword, request.NewPassword);
        if (result.Succeeded)
        {
            return NoContent();
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Code, error.Description);
        }

        return ValidationProblem(ModelState);
    }

    /// <summary>Deletes the signed-in user's account and everything in it (#88).</summary>
    [Authorize]
    [HttpPost("delete-account")]
    [EnableRateLimiting(SignInRateLimit.Policy)]
    public async Task<IActionResult> DeleteAccount(
        DeleteAccountRequest request, [FromServices] AccountService accounts, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(currentUser.Id.ToString());
        if (user is null)
        {
            return Unauthorized();
        }

        var result = await accounts.DeleteAsync(user, request.Password, cancellationToken);
        if (result.Succeeded)
        {
            await signInManager.SignOutAsync();
            return NoContent();
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Code, error.Description);
        }

        return ValidationProblem(ModelState);
    }

    /// <summary>Whether "forgot password" works here (it needs a mail server).</summary>
    [HttpGet("forgot-password")]
    public ForgotPasswordStatusResponse ForgotPasswordStatus([FromServices] IOptions<EmailOptions> email) =>
        new(email.Value.IsConfigured);

    /// <summary>Emails a reset link. The answer is the same whether or not the account exists.</summary>
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(
        ForgotPasswordRequest request,
        [FromServices] IOptions<EmailOptions> email,
        [FromServices] PasswordResetService resets)
    {
        if (!email.Value.IsConfigured)
        {
            return NotFound();
        }

        await resets.RequestAsync(request.Email);
        return Accepted();
    }

    /// <summary>Sets a new password using the token from an emailed link.</summary>
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, [FromServices] PasswordResetService resets)
    {
        var result = await resets.ResetAsync(request.Email, request.Token, request.NewPassword);
        if (result.Succeeded)
        {
            return NoContent();
        }

        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(
                error.Code,
                error.Code == "InvalidToken" ? "This reset link has expired or was already used." : error.Description);
        }

        return ValidationProblem(ModelState);
    }

    private UnauthorizedObjectResult InvalidCode() =>
        Unauthorized(new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "That code didn't work.",
        });

    private UnauthorizedObjectResult InvalidLogin() =>
        Unauthorized(new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Invalid email or password.",
        });
}
