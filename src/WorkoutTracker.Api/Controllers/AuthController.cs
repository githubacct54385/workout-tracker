using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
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
    public async Task<ActionResult<CurrentUserResponse>> Register(RegisterRequest request)
    {
        if (!registration.Value.Open)
        {
            return Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: RegistrationStatusResponse.ClosedMessage);
        }

        var user = new IdentityUser<Guid> { UserName = request.Email, Email = request.Email };

        // Identity hashes the password; the plain text is never stored or logged.
        var result = await userManager.CreateAsync(user, request.Password);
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

    /// <summary>Signs in with email and password. Five failures lock the account for 15 minutes.</summary>
    [HttpPost("login")]
    public async Task<ActionResult<CurrentUserResponse>> Login(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            return InvalidLogin();
        }

        var result = await signInManager.PasswordSignInAsync(
            user, request.Password, isPersistent: true, lockoutOnFailure: true);

        // The same answer for a wrong password, an unknown email and a locked
        // account, so responses don't reveal which accounts exist.
        return result.Succeeded
            ? new CurrentUserResponse(user.Id, user.Email!)
            : InvalidLogin();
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
            : new CurrentUserResponse(user.Id, user.Email!);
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

    private UnauthorizedObjectResult InvalidLogin() =>
        Unauthorized(new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Invalid email or password.",
        });
}
