using System.ComponentModel.DataAnnotations;

namespace MoneyTrack.Api.Contracts;

public static class AccountEmail
{
    public const string Pattern = @"^(?=[^@]{1,64}@)[A-Za-z0-9_+\-]+(?:\.[A-Za-z0-9_+\-]+)*@(?:[A-Za-z0-9](?:[A-Za-z0-9\-]{0,61}[A-Za-z0-9])?\.)+(?:[A-Za-z]{2,63}|[xX][nN]--[A-Za-z0-9](?:[A-Za-z0-9\-]{0,57}[A-Za-z0-9])?)$";
}

public static class AccountPassword
{
    public const int MinimumLength = 8;
    public const int MaximumLength = 128;
}

public sealed record PasswordPolicyResponse(int MinimumLength, int MaximumLength,
    bool RequireUppercase, bool RequireLowercase, bool RequireDigit, bool RequireNonAlphanumeric,
    int RequiredUniqueChars);

public sealed class RegisterRequest
{
    [Required, EmailAddress, StringLength(254), RegularExpression(AccountEmail.Pattern, ErrorMessage = "Enter a valid email address.")]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(AccountPassword.MaximumLength, MinimumLength = AccountPassword.MinimumLength)]
    public string Password { get; init; } = string.Empty;
}

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(254), RegularExpression(AccountEmail.Pattern, ErrorMessage = "Enter a valid email address.")]
    public string Email { get; init; } = string.Empty;

    [Required, StringLength(AccountPassword.MaximumLength)]
    public string Password { get; init; } = string.Empty;
}

public sealed record TokenResponse(string AccessToken, DateTime ExpiresAtUtc, UserResponse User, LedgerDashboard? InitialLedger = null);
public sealed record UserResponse(string Id, string Email, IList<string> Roles, bool IsGuest, string? Locale);


public sealed class ChangePasswordRequest
{
    [Required, StringLength(AccountPassword.MaximumLength)]
    public string CurrentPassword { get; init; } = string.Empty;
    [Required, StringLength(AccountPassword.MaximumLength, MinimumLength = AccountPassword.MinimumLength)]
    public string NewPassword { get; init; } = string.Empty;
}
