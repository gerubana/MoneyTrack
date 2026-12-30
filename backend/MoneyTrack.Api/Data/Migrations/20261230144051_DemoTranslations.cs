using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MoneyTrack.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class DemoTranslations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "UiTranslations",
                columns: new[] { "Key", "Locale", "Value" },
                values: new object[,]
                {
                    { "demo.confirm", "en-US", "Replace this guest ledger with fictional sample data?" },
                    { "demo.reset", "en-US", "Reset sample guest ledger" },
                    { "demo.resetDone", "en-US", "Guest ledger reset" },
                    { "demo.confirm", "zh-TW", "將清除目前訪客帳本並載入虛構範例資料。確定重置？" },
                    { "demo.reset", "zh-TW", "重置訪客範例帳本" },
                    { "demo.resetDone", "zh-TW", "已重置訪客帳本" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
    }
}
