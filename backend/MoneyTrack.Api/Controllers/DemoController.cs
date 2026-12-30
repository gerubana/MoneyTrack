using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MoneyTrack.Api.Data;
using MoneyTrack.Api.Demo;

namespace MoneyTrack.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/demo")]
public sealed class DemoController(MoneyTrackDbContext db, DemoLedger demo) : ControllerBase
{
    [HttpPost("reset")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reset(CancellationToken cancellationToken)
    {
        var ownerId = User.FindFirstValue(JwtRegisteredClaimNames.Sub)!;
        if (!await db.Users.AnyAsync(user => user.Id == ownerId && user.IsGuest, cancellationToken)) return Forbid();
        await demo.ResetAsync(ownerId, cancellationToken);
        return NoContent();
    }
}
