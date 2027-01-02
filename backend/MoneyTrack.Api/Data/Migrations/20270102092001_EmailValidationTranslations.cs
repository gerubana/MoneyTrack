using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MoneyTrack.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class EmailValidationTranslations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "UiTranslations",
                columns: new[] { "Key", "Locale", "Value" },
                values: new object[,]
                {
                    { "auth.emailInvalid", "en-US", "Enter a valid email address (for example, name@example.com)." },
                    { "auth.emailInvalid", "zh-TW", "請輸入有效的電子郵件格式（例如 name@example.com）。" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.emailInvalid", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.emailInvalid", "zh-TW" });
        }
    }
}
