using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Memory;
using MoneyTrack.Api.Contracts;
using MoneyTrack.Api.Data;

namespace MoneyTrack.Api.Demo;

public sealed record SandboxTokenResponse(string AccessToken, DateTimeOffset ExpiresAtUtc);

public sealed class SandboxLedger
{
    public SandboxLedger(string locale)
    {
        Categories = DefaultCategories.Create("sandbox", locale)
            .Select((category, index) => new CategoryResponse(index + 1, category.Name, category.Type, category.Icon)).ToList();
        NextCategoryId = Categories.Count + 1;
    }

    public List<CategoryResponse> Categories { get; }
    public List<TransactionResponse> Transactions { get; } = [];
    public int NextCategoryId { get; set; }
    public int NextTransactionId { get; set; } = 1;
}

public sealed class SandboxStore : IDisposable
{
    private readonly MemoryCache sessions = new(new MemoryCacheOptions { SizeLimit = 128 });

    public SandboxTokenResponse? Create(string locale)
    {
        var token = "sandbox_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var expiry = DateTimeOffset.UtcNow.AddMinutes(30);
        sessions.Set(token, new SandboxLedger(locale), new MemoryCacheEntryOptions
        {
            AbsoluteExpiration = expiry,
            Size = 1
        });
        return sessions.TryGetValue(token, out _) ? new SandboxTokenResponse(token, expiry) : null;
    }

    public SandboxLedger? Find(string token) => sessions.Get<SandboxLedger>(token);

    public void Dispose() => sessions.Dispose();
}
