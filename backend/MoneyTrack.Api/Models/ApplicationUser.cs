using Microsoft.AspNetCore.Identity;

namespace MoneyTrack.Api.Models;

public sealed class ApplicationUser : IdentityUser
{
    public bool IsGuest { get; set; }
    public string? Locale { get; set; }
}


