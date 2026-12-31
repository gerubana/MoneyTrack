using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoneyTrack.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class EmptyGuestLedgerTranslations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "demo.confirm", "en-US" },
                column: "Value",
                value: "Clear all transactions and categories in this guest ledger?");

            migrationBuilder.UpdateData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "demo.reset", "en-US" },
                column: "Value",
                value: "Clear guest ledger");

            migrationBuilder.UpdateData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "demo.confirm", "zh-TW" },
                column: "Value",
                value: "將清除目前訪客帳本的所有紀錄及分類。確定清空？");

            migrationBuilder.UpdateData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "demo.reset", "zh-TW" },
                column: "Value",
                value: "清空訪客帳本");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "demo.confirm", "en-US" },
                column: "Value",
                value: "Replace this guest ledger with fictional sample data?");

            migrationBuilder.UpdateData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "demo.reset", "en-US" },
                column: "Value",
                value: "Reset sample guest ledger");

            migrationBuilder.UpdateData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "demo.confirm", "zh-TW" },
                column: "Value",
                value: "將清除目前訪客帳本並載入虛構範例資料。確定重置？");

            migrationBuilder.UpdateData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "demo.reset", "zh-TW" },
                column: "Value",
                value: "重置訪客範例帳本");
        }
    }
}
