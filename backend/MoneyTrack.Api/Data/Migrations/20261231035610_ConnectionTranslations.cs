using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MoneyTrack.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ConnectionTranslations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "UiTranslations",
                columns: new[] { "Key", "Locale", "Value" },
                values: new object[,]
                {
                    { "connection.failed", "en-US", "Unable to connect to the server" },
                    { "connection.retry", "en-US", "Reconnect" },
                    { "connection.retryHint", "en-US", "Check your internet connection and try again." },
                    { "connection.starting", "en-US", "Connecting to MoneyTrack" },
                    { "connection.wait", "en-US", "The service may be starting. Please wait." },
                    { "connection.failed", "zh-TW", "無法連線至伺服器" },
                    { "connection.retry", "zh-TW", "重新連線" },
                    { "connection.retryHint", "zh-TW", "請確認網路連線，稍後重新連線。" },
                    { "connection.starting", "zh-TW", "正在連線至 MoneyTrack" },
                    { "connection.wait", "zh-TW", "服務可能正在啟動，請稍候。" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "connection.failed", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "connection.retry", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "connection.retryHint", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "connection.starting", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "connection.wait", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "connection.failed", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "connection.retry", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "connection.retryHint", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "connection.starting", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "connection.wait", "zh-TW" });
        }
    }
}
