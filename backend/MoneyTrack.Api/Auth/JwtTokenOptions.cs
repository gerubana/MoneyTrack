using Microsoft.IdentityModel.Tokens;

namespace MoneyTrack.Api.Auth;

public sealed class JwtTokenOptions
{
    public const string MemberRole = "Member";
    public const string AdminRole = "Admin";
    public const string SessionClaim = "sid";
    public string Issuer { get; init; } = "MoneyTrack";
    public string Audience { get; init; } = "MoneyTrack.Client";
    public string SigningKey { get; init; } = string.Empty;
    public int AccessMinutes { get; init; } = 15;
    public int RefreshDays { get; init; } = 7;

    public SymmetricSecurityKey GetSigningKey()
    {
        var bytes = Convert.FromBase64String(SigningKey);
        if (bytes.Length < 32)
            throw new InvalidOperationException("Auth signing key must be at least 32 random bytes in Base64.");
        return new SymmetricSecurityKey(bytes);
    }
}

