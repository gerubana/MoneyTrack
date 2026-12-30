using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MoneyTrack.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class LedgerExperience : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeOnly>(
                name: "Time",
                table: "Transactions",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Icon",
                table: "Categories",
                type: "varchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "category");

            migrationBuilder.InsertData(
                table: "UiTranslations",
                columns: new[] { "Key", "Locale", "Value" },
                values: new object[,]
                {
                    { "account.changePassword", "en-US", "Change password" },
                    { "account.currentPassword", "en-US", "Current password" },
                    { "account.export", "en-US", "Export CSV" },
                    { "account.import", "en-US", "Import CSV" },
                    { "account.imported", "en-US", "Import complete" },
                    { "account.importHint", "en-US", "Import appends records. Check columns and avoid importing duplicates." },
                    { "account.newPassword", "en-US", "New password" },
                    { "account.passwordChanged", "en-US", "Password updated" },
                    { "category.icon", "en-US", "Category icon" },
                    { "ledger.days180", "en-US", "180 days" },
                    { "ledger.days30", "en-US", "30 days" },
                    { "ledger.days7", "en-US", "7 days" },
                    { "ledger.range", "en-US", "Date range" },
                    { "ledger.time", "en-US", "Time" },
                    { "ledger.today", "en-US", "Today" },
                    { "ledger.top", "en-US", "Back to top" },
                    { "account.changePassword", "zh-TW", "修改密碼" },
                    { "account.currentPassword", "zh-TW", "目前密碼" },
                    { "account.export", "zh-TW", "匯出 CSV" },
                    { "account.import", "zh-TW", "匯入 CSV" },
                    { "account.imported", "zh-TW", "匯入完成" },
                    { "account.importHint", "zh-TW", "匯入會新增紀錄，請確認欄位與資料，避免重複匯入。" },
                    { "account.newPassword", "zh-TW", "新密碼" },
                    { "account.passwordChanged", "zh-TW", "密碼已更新" },
                    { "category.icon", "zh-TW", "分類圖示" },
                    { "ledger.days180", "zh-TW", "180 天" },
                    { "ledger.days30", "zh-TW", "30 天" },
                    { "ledger.days7", "zh-TW", "7 天" },
                    { "ledger.range", "zh-TW", "日期區間" },
                    { "ledger.time", "zh-TW", "時間" },
                    { "ledger.today", "zh-TW", "今日" },
                    { "ledger.top", "zh-TW", "回到頂部" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "account.changePassword", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "account.currentPassword", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "account.export", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "account.import", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "account.imported", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "account.importHint", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "account.newPassword", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "account.passwordChanged", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "category.icon", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "ledger.days180", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "ledger.days30", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "ledger.days7", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "ledger.range", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "ledger.time", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "ledger.today", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "ledger.top", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "account.changePassword", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "account.currentPassword", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "account.export", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "account.import", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "account.imported", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "account.importHint", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "account.newPassword", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "account.passwordChanged", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "category.icon", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "ledger.days180", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "ledger.days30", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "ledger.days7", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "ledger.range", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "ledger.time", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "ledger.today", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "ledger.top", "zh-TW" });

            migrationBuilder.DropColumn(
                name: "Time",
                table: "Transactions");

            migrationBuilder.DropColumn(
                name: "Icon",
                table: "Categories");
        }
    }
}
