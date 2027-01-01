using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using MoneyTrack.Api.Contracts;
using MoneyTrack.Api.Data;
using MoneyTrack.Api.Localization;

namespace MoneyTrack.Api.Controllers;

[ApiController]
[Route("api/localization")]
public sealed class LocalizationController(MoneyTrackDbContext db, IMemoryCache cache) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<LocalizationResponse>> Get([FromQuery] string? locale, CancellationToken cancellationToken)
    {
        var selected = UiLanguages.Resolve(locale, Request.Headers.AcceptLanguage);
        if (cache.TryGetValue<LocalizationResponse>("ui-translations:" + selected, out var cached) && cached is not null)
            return cached;
        var rows = await db.UiTranslations.AsNoTracking()
            .Where(row => row.Locale == UiLanguages.DefaultLocale || row.Locale == selected)
            .ToListAsync(cancellationToken);
        var messages = rows.Where(row => row.Locale == UiLanguages.DefaultLocale)
            .ToDictionary(row => row.Key, row => row.Value);
        foreach (var row in rows.Where(row => row.Locale == selected))
            messages[row.Key] = row.Value;
        var response = new LocalizationResponse(selected, UiLanguages.Supported, messages);
        cache.Set("ui-translations:" + selected, response, TimeSpan.FromMinutes(10));
        return response;
    }

    [Authorize]
    [HttpPut("preference")]
    public async Task<IActionResult> Preference(LocaleRequest request, CancellationToken cancellationToken)
    {
        if (!UiLanguages.Supported.Any(language => language.Code == request.Locale))
            return BadRequest("Unsupported language.");
        var userId = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        var updated = await db.Users.Where(user => user.Id == userId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.Locale, request.Locale), cancellationToken);
        return updated == 1 ? NoContent() : NotFound();
    }
}
