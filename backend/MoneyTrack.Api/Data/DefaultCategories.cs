using MoneyTrack.Api.Models;

namespace MoneyTrack.Api.Data;

public static class DefaultCategories
{
    private static readonly (TransactionType Type, string Zh, string En, string Icon)[] Entries =
    [
        (TransactionType.Expense, "餐飲", "Food & drinks", "restaurant"),
        (TransactionType.Expense, "衣物", "Clothing", "checkroom"),
        (TransactionType.Expense, "居住", "Housing", "home"),
        (TransactionType.Expense, "交通", "Transport", "directions_car"),
        (TransactionType.Expense, "日用品", "Groceries", "shopping_cart"),
        (TransactionType.Expense, "娛樂", "Entertainment", "movie"),
        (TransactionType.Expense, "醫療", "Healthcare", "medical_services"),
        (TransactionType.Expense, "教育", "Education", "school"),
        (TransactionType.Expense, "通訊", "Communications", "phone_android"),
        (TransactionType.Expense, "其他支出", "Other expenses", "category"),
        (TransactionType.Income, "薪資", "Salary", "work"),
        (TransactionType.Income, "獎金", "Bonus", "redeem"),
        (TransactionType.Income, "兼職", "Part-time work", "payments"),
        (TransactionType.Income, "投資收益", "Investment income", "account_balance"),
        (TransactionType.Income, "其他收入", "Other income", "attach_money")
    ];

    public static List<Category> Create(string userId, string locale) =>
        Entries.Select(entry => new Category
        {
            UserId = userId,
            Type = entry.Type,
            Name = locale == "en-US" ? entry.En : entry.Zh,
            Icon = entry.Icon
        }).ToList();
}
