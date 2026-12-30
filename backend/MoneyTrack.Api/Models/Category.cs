namespace MoneyTrack.Api.Models;

public enum TransactionType
{
    Income = 1,
    Expense = 2
}

public sealed class Category
{
    public int Id { get; set; }
    public string? UserId { get; set; }
    public required string Name { get; set; }
    public TransactionType Type { get; set; }
    public string Icon { get; set; } = "category";
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}

