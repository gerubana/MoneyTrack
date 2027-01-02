using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MoneyTrack.Api.Auth;
using MoneyTrack.Api.Contracts;
using MoneyTrack.Api.Data;
using MoneyTrack.Api.Models;
using MoneyTrack.Api.Localization;
using MySql.Data.MySqlClient;

namespace MoneyTrack.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
    TokenService tokens, MoneyTrackDbContext db, IWebHostEnvironment environment) : ControllerBase
{
    [HttpGet("password-policy")]
    [AllowAnonymous]
    public ActionResult<PasswordPolicyResponse> PasswordPolicy()
    {
        var policy = users.Options.Password;
        return new PasswordPolicyResponse(policy.RequiredLength, AccountPassword.MaximumLength,
            policy.RequireUppercase, policy.RequireLowercase, policy.RequireDigit,
            policy.RequireNonAlphanumeric, policy.RequiredUniqueChars);
    }

    [HttpPost("session")]
    [AllowAnonymous]
    public async Task<ActionResult<TokenResponse>> Session(CancellationToken cancellationToken)
    {
        var restored = await Refresh(cancellationToken);
        if (restored.Result is not UnauthorizedResult)
            return restored;
        return await Guest(cancellationToken);
    }

    [HttpPost("guest")]
    [AllowAnonymous]
    public async Task<ActionResult<TokenResponse>> Guest(CancellationToken cancellationToken)
    {
        if (!HasCsrfHeader())
            return BadRequest("Required request header is missing.");

        if (Request.Cookies.TryGetValue(TokenService.CookieName, out var memberRefresh))
        {
            await tokens.RevokeAsync(memberRefresh, cancellationToken);
            Response.Cookies.Delete(TokenService.CookieName, CookieSettings());
        }

        if (Request.Cookies.TryGetValue(TokenService.GuestCookieName, out var existing))
        {
            var restored = await tokens.RotateAsync(existing, cancellationToken);
            if (restored is not null)
            {
                WriteCookie(restored.Value.Refresh, restored.Value.RefreshExpiry, TokenService.GuestCookieName);
                return restored.Value.Access;
            }
        }

        var username = $"guest-{Guid.NewGuid():N}@guest.invalid";
        var visitor = new ApplicationUser { UserName = username, Email = username, IsGuest = true };
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await users.CreateAsync(visitor);
        if (!result.Succeeded)
            return IdentityError(result);

        var categories = DefaultCategories.Create(visitor.Id, UiLanguages.Resolve(null, Request.Headers.AcceptLanguage));
        db.Categories.AddRange(categories);
        var session = await tokens.CreateAsync(visitor, cancellationToken, []);
        await transaction.CommitAsync(cancellationToken);
        WriteCookie(session.Refresh, session.RefreshExpiry, TokenService.GuestCookieName);
        // This account has just been committed and has never been issued a token.
        return session.Access with
        {
            InitialLedger = new LedgerDashboard(categories.OrderBy(category => category.Type).ThenBy(category => category.Name)
                .Select(category => new CategoryResponse(category.Id, category.Name, category.Type, category.Icon)).ToList(),
                new TransactionPage([], false), new SummaryResponse(0m, 0m, 0m))
        };
    }

    [HttpPost("register")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [AllowAnonymous]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        if (!HasCsrfHeader())
            return BadRequest("Required request header is missing.");

        var email = request.Email.Trim();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var user = new ApplicationUser { UserName = email, Email = email };
        IdentityResult result;
        try
        {
            result = await users.CreateAsync(user, request.Password);
            if (!result.Succeeded)
                return IdentityError(result);

            result = await users.AddToRoleAsync(user, JwtTokenOptions.MemberRole);
            if (!result.Succeeded)
                return IdentityError(result);

            if (!await TransferGuestAsync(user, cancellationToken))
            {
                db.Categories.AddRange(DefaultCategories.Create(user.Id, UiLanguages.Resolve(null, Request.Headers.AcceptLanguage)));
                await db.SaveChangesAsync(cancellationToken);
            }
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is MySqlException { Number: 1062 })
        {
            return Conflict("Email is already registered.");
        }

        Response.Cookies.Delete(TokenService.GuestCookieName, CookieSettings());
        return StatusCode(StatusCodes.Status201Created, new UserResponse(user.Id, email, [JwtTokenOptions.MemberRole], false, user.Locale));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<TokenResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        if (!HasCsrfHeader())
            return BadRequest("Required request header is missing.");

        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || user.IsGuest)
            return Unauthorized("Invalid credentials.");

        var result = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
            return Unauthorized("Invalid credentials.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await AdoptGuestLocaleAsync(user, cancellationToken);
        if (Request.Cookies.TryGetValue(TokenService.CookieName, out var priorRefresh))
            await tokens.RevokeAsync(priorRefresh, cancellationToken);

        var session = await tokens.CreateAsync(user, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        WriteCookie(session.Refresh, session.RefreshExpiry);
        return session.Access;
    }

    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (!HasCsrfHeader()) return BadRequest("Required request header is missing.");
        var user = await users.FindByIdAsync(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
        if (user is null || user.IsGuest) return Forbid();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded) return IdentityError(result);
        var currentSession = User.FindFirstValue(JwtTokenOptions.SessionClaim);
        var now = DateTime.UtcNow;
        await db.RefreshSessions.Where(session => session.UserId == user.Id && session.Id != currentSession && session.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(session => session.RevokedAtUtc, now), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<TokenResponse>> Refresh(CancellationToken cancellationToken)
    {
        if (!HasCsrfHeader())
            return BadRequest("Required request header is missing.");

        var cookieName = Request.Cookies.ContainsKey(TokenService.CookieName) ? TokenService.CookieName : TokenService.GuestCookieName;
        if (!Request.Cookies.TryGetValue(cookieName, out var refresh))
            return Unauthorized();

        var rotated = await tokens.RotateAsync(refresh, cancellationToken);
        if (rotated is null)
            return Unauthorized();

        WriteCookie(rotated.Value.Refresh, rotated.Value.RefreshExpiry, cookieName);
        return rotated.Value.Access;
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (!HasCsrfHeader())
            return BadRequest("Required request header is missing.");

        if (Request.Cookies.TryGetValue(TokenService.CookieName, out var refresh))
            await tokens.RevokeAsync(refresh, cancellationToken);

        Response.Cookies.Delete(TokenService.CookieName, CookieSettings());
        Response.Headers.CacheControl = "no-store";
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<UserResponse>> Me()
    {
        var user = await users.FindByIdAsync(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
        if (user is null)
            return Unauthorized();

        return new UserResponse(user.Id, user.IsGuest ? "" : user.Email!, await users.GetRolesAsync(user), user.IsGuest, user.Locale);
    }

    [HttpGet("admin")]
    [Authorize(Roles = JwtTokenOptions.AdminRole)]
    public IActionResult Admin() => Ok(new { role = JwtTokenOptions.AdminRole });

    private async Task AdoptGuestLocaleAsync(ApplicationUser member, CancellationToken cancellationToken)
    {
        if (member.Locale is not null || !Request.Cookies.TryGetValue(TokenService.GuestCookieName, out var refresh))
            return;

        var hash = TokenService.Hash(refresh);
        var now = DateTime.UtcNow;
        member.Locale = await db.RefreshSessions.Where(session => session.TokenHash == hash &&
            session.User.IsGuest && session.RevokedAtUtc == null && session.ExpiresAtUtc > now)
            .Select(session => session.User.Locale).SingleOrDefaultAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<bool> TransferGuestAsync(ApplicationUser member, CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(TokenService.GuestCookieName, out var refresh))
            return false;

        var hash = TokenService.Hash(refresh);
        var now = DateTime.UtcNow;
        var guestSession = await db.RefreshSessions.Include(session => session.User)
            .SingleOrDefaultAsync(session => session.TokenHash == hash &&
                session.User.IsGuest && session.RevokedAtUtc == null && session.ExpiresAtUtc > now,
                cancellationToken);
        if (guestSession is null)
            return false;
        var claimed = await db.RefreshSessions.Where(session => session.Id == guestSession.Id &&
                session.TokenHash == hash && session.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(session => session.RevokedAtUtc, now), cancellationToken);
        if (claimed != 1)
            return false;

        var guestId = guestSession.UserId;
        await db.RefreshSessions.Where(session => session.UserId == guestId && session.RevokedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(session => session.RevokedAtUtc, now), cancellationToken);
        var guestCategories = await db.Categories.Where(category => category.UserId == guestId)
            .ToListAsync(cancellationToken);
        foreach (var category in guestCategories)
        {
            var existing = await db.Categories.SingleOrDefaultAsync(item => item.UserId == member.Id &&
                item.Type == category.Type && item.Name == category.Name, cancellationToken);
            if (existing is null)
            {
                category.UserId = member.Id;
                continue;
            }
            await db.Transactions.Where(transaction => transaction.CategoryId == category.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(transaction => transaction.CategoryId, existing.Id), cancellationToken);
            db.Categories.Remove(category);
        }
        member.Locale ??= guestSession.User.Locale;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private bool HasCsrfHeader() => Request.Headers["X-MoneyTrack-CSRF"] == "1";

    private CookieOptions CookieSettings() => new()
    {
        HttpOnly = true,
        Secure = !environment.IsDevelopment() || Request.IsHttps,
        SameSite = SameSiteMode.Strict,
        Path = TokenService.CookiePath,
        IsEssential = true
    };

    private void WriteCookie(string refresh, DateTime expires, string cookieName = TokenService.CookieName)
    {
        var settings = CookieSettings();
        settings.Expires = new DateTimeOffset(DateTime.SpecifyKind(expires, DateTimeKind.Utc));
        Response.Cookies.Append(cookieName, refresh, settings);
        Response.Headers.CacheControl = "no-store";
    }

    private ActionResult IdentityError(IdentityResult result)
    {
        if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
            return Conflict("Email is already registered.");

        return BadRequest(new { errors = result.Errors.Select(error => new { error.Code, error.Description }) });
    }
}
