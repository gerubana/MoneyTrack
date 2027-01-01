using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace MoneyTrack.Api.Demo;

public static class PublicApiProtection
{
    public static void AddPublicRateLimits(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.GlobalLimiter = PartitionedRateLimiter.CreateChained(
                PartitionedRateLimiter.Create<HttpContext, string>(context => context.Request.Path.StartsWithSegments("/api")
                    ? RateLimitPartition.GetFixedWindowLimiter("global", _ => Window(600, TimeSpan.FromMinutes(1)))
                    : RateLimitPartition.GetNoLimiter("health")),
                PartitionedRateLimiter.Create<HttpContext, string>(context =>
                {
                    if (!context.Request.Path.StartsWithSegments("/api")) return RateLimitPartition.GetNoLimiter("health");
                    var ip = context.Items["MoneyTrack.ClientIp"] as string ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                    var path = context.Request.Path.Value?.TrimEnd('/').ToLowerInvariant();
                    var sensitive = HttpMethods.IsPost(context.Request.Method) && (path is "/api/auth/session" or "/api/auth/guest" or "/api/auth/register" or "/api/auth/login" or "/api/ledger-data/import" or "/api/sandbox/session");
                    return RateLimitPartition.GetFixedWindowLimiter(ip + (sensitive ? ":sensitive" : ":api"), _ => Window(sensitive ? 10 : 120, TimeSpan.FromMinutes(1)));
                }));
        });
    }

    public static void UsePublicOrigin(this WebApplication app, string secret)
    {
        if (secret.Length < 32) throw new InvalidOperationException("Public API origin key must contain at least 32 characters.");
        var expected = SHA256.HashData(Encoding.UTF8.GetBytes(secret));
        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.Headers.CacheControl = "no-store";
                var actual = SHA256.HashData(Encoding.UTF8.GetBytes(context.Request.Headers["X-MoneyTrack-Origin"].ToString()));
                if (!CryptographicOperations.FixedTimeEquals(expected, actual))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return;
                }
                if (IPAddress.TryParse(context.Request.Headers["X-MoneyTrack-Client-IP"].ToString(), out var ip)) context.Items["MoneyTrack.ClientIp"] = ip.ToString();
            }
            await next(context);
        });
        app.UseRateLimiter();
    }

    private static FixedWindowRateLimiterOptions Window(int permits, TimeSpan window) => new()
    {
        PermitLimit = permits, Window = window, QueueLimit = 0, AutoReplenishment = true
    };
}

