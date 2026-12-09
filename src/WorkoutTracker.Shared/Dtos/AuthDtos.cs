using System.ComponentModel.DataAnnotations;

namespace WorkoutTracker.Shared.Dtos;

/// <summary>Password rules shared by the API and the sign-up form.</summary>
public static class PasswordRules
{
    public const int MinimumLength = 10;

    public const int MaximumLength = 128;
}

public sealed class RegisterRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(PasswordRules.MaximumLength, MinimumLength = PasswordRules.MinimumLength,
        ErrorMessage = "The password must be between {2} and {1} characters.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Only needed while sign-ups are closed.</summary>
    [MaxLength(32)]
    public string? InviteCode { get; set; }
}

public sealed class LoginRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(PasswordRules.MaximumLength)]
    public string Password { get; set; } = string.Empty;
}

public sealed class LoginCodeRequest
{
    [Required(ErrorMessage = "Enter a code.")]
    [MaxLength(32)]
    public string Code { get; set; } = string.Empty;
}

public sealed class ChangePasswordRequest
{
    [Required(ErrorMessage = "Enter your current password.")]
    [MaxLength(PasswordRules.MaximumLength)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a new password.")]
    [StringLength(PasswordRules.MaximumLength, MinimumLength = PasswordRules.MinimumLength,
        ErrorMessage = "The password must be between {2} and {1} characters.")]
    public string NewPassword { get; set; } = string.Empty;
}

public sealed class ForgotPasswordRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;
}

public sealed class ResetPasswordRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    /// <summary>From the emailed link.</summary>
    [Required]
    [MaxLength(2048)]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter a new password.")]
    [StringLength(PasswordRules.MaximumLength, MinimumLength = PasswordRules.MinimumLength,
        ErrorMessage = "The password must be between {2} and {1} characters.")]
    public string NewPassword { get; set; } = string.Empty;
}

/// <summary>Whether this site can email reset links.</summary>
public sealed record ForgotPasswordStatusResponse(bool Available);

/// <summary>The signed-in user, returned by GET /api/auth/me.</summary>
public sealed record CurrentUserResponse(Guid Id, string Email, bool IsAdmin = false);

/// <summary>Whether sign-ups are open, returned by GET /api/auth/registration.</summary>
public sealed record RegistrationStatusResponse(bool Open)
{
    public const string ClosedMessage = "Sign-ups are closed on this site.";

    public const string BadCodeMessage = "That invite code didn't work. Ask for a new one.";
}

/// <summary>The password again, to delete your own account.</summary>
public sealed class DeleteAccountRequest
{
    [Required(ErrorMessage = "Enter your password.")]
    [MaxLength(PasswordRules.MaximumLength)]
    public string Password { get; set; } = string.Empty;
}
