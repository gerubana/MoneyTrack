using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MoneyTrack.Api.Contracts;
using MoneyTrack.Api.Data;
using MoneyTrack.Api.Models;

namespace MoneyTrack.Api.Auth;

public sealed class TokenService(MoneyTrackDbContext db, UserManager<ApplicationUser> users, JwtTokenOptions options)
{
    public const string CookieName = "moneytrack_refresh";
    public const string GuestCookieName = "moneytrack_guest";
    public const string CookiePath = "/api/auth";

    public async Task<(TokenResponse Access, string Refresh, DateTime RefreshExpiry)> CreateAsync(
        ApplicationUser user, CancellationToken cancellationToken, IList<string>? knownRoles = null)
    {
        var refresh = NewRefreshToken();
        var session = new RefreshSession
        {
            Id = Guid.NewGuid().ToString("N"),
            UserId = user.Id,
            TokenHash = Hash(refresh),
            ExpiresAtUtc = DateTime.UtcNow.AddDays(user.IsGuest ? 365 : options.RefreshDays)
        };
        var access = await AccessAsync(user, session.Id, knownRoles);
        db.RefreshSessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
        return (access, refresh, session.ExpiresAtUtc);
    }

    public async Task<(TokenResponse Access, string Refresh, DateTime RefreshExpiry)?> RotateAsync(
        string refresh, CancellationToken cancellationToken)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            var hash = Hash(refresh);
            var now = DateTime.UtcNow;
            var session = await db.RefreshSessions.AsNoTracking()
                .Include(s => s.User).SingleOrDefaultAsync(s => s.TokenHash == hash && s.RevokedAtUtc == null && s.ExpiresAtUtc > now,
                    cancellationToken);
            if (session is null)
                return null;

            var user = session.User;
            if (user is null || await users.IsLockedOutAsync(user))
                return null;

            var next = NewRefreshToken();
            var expires = user.IsGuest ? now.AddDays(365) : session.ExpiresAtUtc;
            var access = await AccessAsync(user, session.Id);
            var updated = await db.RefreshSessions.Where(s => s.Id == session.Id && s.TokenHash == hash
                    && s.RevokedAtUtc == null && s.ExpiresAtUtc > now)
                .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.TokenHash, Hash(next)).SetProperty(s => s.ExpiresAtUtc, expires), cancellationToken);
            return updated == 1 ? (access, next, expires) : null;
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    public async Task RevokeAsync(string refresh, CancellationToken cancellationToken)
    {
        var hash = Hash(refresh);
        var now = DateTime.UtcNow;
        await db.RefreshSessions.Where(s => s.TokenHash == hash && s.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.RevokedAtUtc, now), cancellationToken);
    }

    private async Task<TokenResponse> AccessAsync(ApplicationUser user, string sessionId, IList<string>? knownRoles = null)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddMinutes(options.AccessMinutes);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(JwtTokenOptions.SessionClaim, sessionId)
        };
        var roles = knownRoles ?? await users.GetRolesAsync(user);
        claims.AddRange(roles.Select(role => new Claim("role", role)));
        var token = new JwtSecurityToken(options.Issuer, options.Audience, claims, now, expires,
            new SigningCredentials(options.GetSigningKey(), SecurityAlgorithms.HmacSha256));
        return new TokenResponse(new JwtSecurityTokenHandler().WriteToken(token), expires,
            new UserResponse(user.Id, user.IsGuest ? "" : user.Email!, roles, user.IsGuest, user.Locale));
    }

    private static string NewRefreshToken() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    internal static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}



