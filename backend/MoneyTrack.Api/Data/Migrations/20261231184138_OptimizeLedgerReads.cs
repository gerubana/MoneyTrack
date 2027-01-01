using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MoneyTrack.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class OptimizeLedgerReads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Transactions_CategoryId_Date_Id",
                table: "Transactions",
                columns: new[] { "CategoryId", "Date", "Id" });

            migrationBuilder.DropIndex(
                name: "IX_Transactions_CategoryId",
                table: "Transactions");

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "demo.confirm", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "demo.reset", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "demo.resetDone", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "demo.confirm", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "demo.reset", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "demo.resetDone", "zh-TW" });

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Transactions_CategoryId",
                table: "Transactions",
                column: "CategoryId");

            migrationBuilder.DropIndex(
                name: "IX_Transactions_CategoryId_Date_Id",
                table: "Transactions");

            migrationBuilder.InsertData(
                table: "UiTranslations",
                columns: new[] { "Key", "Locale", "Value" },
                values: new object[,]
                {
                    { "demo.confirm", "en-US", "Clear all transactions and categories in this guest ledger?" },
                    { "demo.reset", "en-US", "Clear guest ledger" },
                    { "demo.resetDone", "en-US", "Guest ledger reset" },
                    { "demo.confirm", "zh-TW", "將清除目前訪客帳本的所有紀錄及分類。確定清空？" },
                    { "demo.reset", "zh-TW", "清空訪客帳本" },
                    { "demo.resetDone", "zh-TW", "已重置訪客帳本" }
                });

        }
    }
}
