using Microsoft.EntityFrameworkCore;
using MoneyTrack.Api.Data;
using MoneyTrack.Api.Models;

namespace MoneyTrack.Api.Demo;

public sealed class DemoLedger(MoneyTrackDbContext db)
{
    public void Seed(string ownerId)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var salary = new Category { UserId = ownerId, Name = "範例薪資 / Sample salary", Type = TransactionType.Income, Icon = "payments" };
        var food = new Category { UserId = ownerId, Name = "範例餐飲 / Sample food", Type = TransactionType.Expense, Icon = "restaurant" };
        var transport = new Category { UserId = ownerId, Name = "範例交通 / Sample transport", Type = TransactionType.Expense, Icon = "directions_bus" };
        db.Categories.AddRange(salary, food, transport);
        db.Transactions.AddRange(
            new Transaction { Category = salary, Amount = 3000, Date = today.AddDays(-2), Note = "Sample income" },
            new Transaction { Category = food, Amount = 120, Date = today, Note = "Sample lunch" },
            new Transaction { Category = transport, Amount = 30, Date = today, Note = "Sample bus" });
    }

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
        Seed(ownerId);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}

