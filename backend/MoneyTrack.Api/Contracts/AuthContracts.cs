using System.ComponentModel.DataAnnotations;

namespace MoneyTrack.Api.Contracts;

public sealed class RegisterRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(128, MinimumLength = 8)]
    public string Password { get; init; } = string.Empty;
}

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(128)]
    public string Password { get; init; } = string.Empty;
}

public sealed record TokenResponse(string AccessToken, DateTime ExpiresAtUtc, UserResponse User, LedgerDashboard? InitialLedger = null);
public sealed record UserResponse(string Id, string Email, IList<string> Roles, bool IsGuest, string? Locale);


public sealed class ChangePasswordRequest
{
    [Required, StringLength(128)]
    public string CurrentPassword { get; init; } = string.Empty;
    [Required, StringLength(128, MinimumLength = 8)]
    public string NewPassword { get; init; } = string.Empty;
}
