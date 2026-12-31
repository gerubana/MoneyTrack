using Microsoft.EntityFrameworkCore;
using MoneyTrack.Api.Data;

namespace MoneyTrack.Api.Demo;

public sealed class DemoLedger(MoneyTrackDbContext db)
{
    public async Task ResetAsync(string ownerId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var stamp = Guid.NewGuid().ToString();
        var guest = await db.Users.Where(user => user.Id == ownerId && user.IsGuest)
            .ExecuteUpdateAsync(setters => setters.SetProperty(user => user.ConcurrencyStamp, stamp), cancellationToken);
        if (guest != 1) throw new InvalidOperationException("Demo reset requires a guest account.");
        var categoryIds = await db.Categories.Where(row => row.UserId == ownerId).Select(row => row.Id).ToListAsync(cancellationToken);
        await db.Transactions.Where(row => categoryIds.Contains(row.CategoryId)).ExecuteDeleteAsync(cancellationToken);
        await db.Categories.Where(row => row.UserId == ownerId).ExecuteDeleteAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}

