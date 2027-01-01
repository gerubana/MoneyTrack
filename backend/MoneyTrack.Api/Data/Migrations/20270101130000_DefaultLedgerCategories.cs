using Microsoft.EntityFrameworkCore.Migrations;

namespace MoneyTrack.Api.Data.Migrations;

public partial class DefaultLedgerCategories : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            INSERT INTO Categories (UserId, Type, Name, Icon)
            SELECT u.Id, d.Type, CASE WHEN u.Locale = 'en-US' THEN d.En ELSE d.Zh END, d.Icon
            FROM AspNetUsers u
            CROSS JOIN (
                SELECT 2 AS Type, '餐飲' AS Zh, 'Food & drinks' AS En, 'restaurant' AS Icon
                UNION ALL SELECT 2, '衣物', 'Clothing', 'checkroom'
                UNION ALL SELECT 2, '居住', 'Housing', 'home'
                UNION ALL SELECT 2, '交通', 'Transport', 'directions_car'
                UNION ALL SELECT 2, '日用品', 'Groceries', 'shopping_cart'
                UNION ALL SELECT 2, '娛樂', 'Entertainment', 'movie'
                UNION ALL SELECT 2, '醫療', 'Healthcare', 'medical_services'
                UNION ALL SELECT 2, '教育', 'Education', 'school'
                UNION ALL SELECT 2, '通訊', 'Communications', 'phone_android'
                UNION ALL SELECT 2, '其他支出', 'Other expenses', 'category'
                UNION ALL SELECT 1, '薪資', 'Salary', 'work'
                UNION ALL SELECT 1, '獎金', 'Bonus', 'redeem'
                UNION ALL SELECT 1, '兼職', 'Part-time work', 'payments'
                UNION ALL SELECT 1, '投資收益', 'Investment income', 'account_balance'
                UNION ALL SELECT 1, '其他收入', 'Other income', 'attach_money'
            ) d
            LEFT JOIN Categories c ON c.UserId = u.Id
            WHERE c.Id IS NULL;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Categories may have been edited or referenced by transactions.
        // Preserve user data when reverting this data-only migration.
    }
}
