using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MoneyTrack.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class PasswordPolicyAndErrorTranslations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "UiTranslations",
                columns: new[] { "Key", "Locale", "Value" },
                values: new object[,]
                {
                    { "auth.currentPasswordWrong", "en-US", "The current password is incorrect." },
                    { "auth.emailDuplicate", "en-US", "This email address is already registered." },
                    { "auth.invalidCredentials", "en-US", "Incorrect email or password." },
                    { "auth.passwordDigit", "en-US", "Password must contain at least one digit (0-9)." },
                    { "auth.passwordHide", "en-US", "Hide password" },
                    { "auth.passwordLower", "en-US", "Password must contain at least one lowercase letter (a-z)." },
                    { "auth.passwordMax", "en-US", "Password must contain at most {count} characters." },
                    { "auth.passwordMin", "en-US", "Password must contain at least {count} characters." },
                    { "auth.passwordPolicyUnavailable", "en-US", "Unable to load password requirements. Please retry." },
                    { "auth.passwordShow", "en-US", "Show password" },
                    { "auth.passwordSymbol", "en-US", "Password must contain at least one non-alphanumeric character." },
                    { "auth.passwordUnique", "en-US", "Password must contain at least {count} distinct characters." },
                    { "auth.passwordUpper", "en-US", "Password must contain at least one uppercase letter (A-Z)." },
                    { "error.amountPrecision", "en-US", "Amount must have at most two decimal places." },
                    { "error.amountRange", "en-US", "Amount must be between 0.01 and 999999999999.99." },
                    { "error.categoryDuplicate", "en-US", "A category with the same name and type already exists." },
                    { "error.categoryInUse", "en-US", "This category is used by transactions and cannot be deleted." },
                    { "error.categoryMissing", "en-US", "The selected category does not exist. Select another category." },
                    { "error.categoryTypeImmutable", "en-US", "The category type cannot be changed. Create another category." },
                    { "error.csrf", "en-US", "The required security header is missing. Refresh and try again." },
                    { "error.csvConflict", "en-US", "Import failed. No records were imported." },
                    { "error.csvHeader", "en-US", "The CSV columns are incorrect. Follow the import example." },
                    { "error.csvQuoting", "en-US", "Invalid CSV quoting." },
                    { "error.csvRow", "en-US", "Invalid CSV data on row {count}." },
                    { "error.csvRows", "en-US", "Invalid CSV rows or more than 5000 records." },
                    { "error.csvTime", "en-US", "Invalid CSV time." },
                    { "error.dateOrder", "en-US", "Start date must be on or before the end date." },
                    { "error.dateRange", "en-US", "Date must be between 1000-01-01 and 9999-12-31." },
                    { "error.fieldInvalid", "en-US", "{field} has an invalid format or value." },
                    { "error.fieldMax", "en-US", "{field} may contain at most {count} characters." },
                    { "error.fieldRequired", "en-US", "{field} is required." },
                    { "error.rateLimit", "en-US", "Too many requests. Please try again later." },
                    { "error.unsupportedLanguage", "en-US", "The selected language is unsupported." },
                    { "auth.currentPasswordWrong", "zh-TW", "目前密碼不正確。" },
                    { "auth.emailDuplicate", "zh-TW", "此電子郵件已註冊。" },
                    { "auth.invalidCredentials", "zh-TW", "電子郵件或密碼不正確。" },
                    { "auth.passwordDigit", "zh-TW", "密碼至少需要一個數字（0-9）。" },
                    { "auth.passwordHide", "zh-TW", "隱藏密碼" },
                    { "auth.passwordLower", "zh-TW", "密碼至少需要一個小寫英文字母（a-z）。" },
                    { "auth.passwordMax", "zh-TW", "密碼最多可有 {count} 個字元。" },
                    { "auth.passwordMin", "zh-TW", "密碼至少需要 {count} 個字元。" },
                    { "auth.passwordPolicyUnavailable", "zh-TW", "無法取得密碼規則，請重試。" },
                    { "auth.passwordShow", "zh-TW", "顯示密碼" },
                    { "auth.passwordSymbol", "zh-TW", "密碼至少需要一個特殊字元。" },
                    { "auth.passwordUnique", "zh-TW", "密碼至少需要 {count} 個不同的字元。" },
                    { "auth.passwordUpper", "zh-TW", "密碼至少需要一個大寫英文字母（A-Z）。" },
                    { "error.amountPrecision", "zh-TW", "金額最多只能有兩位小數。" },
                    { "error.amountRange", "zh-TW", "金額須介於 0.01 至 999999999999.99。" },
                    { "error.categoryDuplicate", "zh-TW", "相同類型已存在此分類名稱。" },
                    { "error.categoryInUse", "zh-TW", "此分類仍有記帳紀錄，無法刪除。" },
                    { "error.categoryMissing", "zh-TW", "選擇的分類不存在，請重新選擇。" },
                    { "error.categoryTypeImmutable", "zh-TW", "分類類型無法修改，請新增另一種類型的分類。" },
                    { "error.csrf", "zh-TW", "缺少安全驗證標頭，請重新整理後再試。" },
                    { "error.csvConflict", "zh-TW", "匯入失敗，未新增任何紀錄。" },
                    { "error.csvHeader", "zh-TW", "CSV 欄位格式不正確，請依照匯入範例。" },
                    { "error.csvQuoting", "zh-TW", "CSV 引號格式不正確。" },
                    { "error.csvRow", "zh-TW", "CSV 第 {count} 列資料格式不正確。" },
                    { "error.csvRows", "zh-TW", "CSV 資料列無效或超過 5000 筆。" },
                    { "error.csvTime", "zh-TW", "CSV 時間格式不正確。" },
                    { "error.dateOrder", "zh-TW", "開始日期不得晚於結束日期。" },
                    { "error.dateRange", "zh-TW", "日期須介於 1000-01-01 至 9999-12-31。" },
                    { "error.fieldInvalid", "zh-TW", "{field}格式或數值不正確。" },
                    { "error.fieldMax", "zh-TW", "{field}最多可有 {count} 個字元。" },
                    { "error.fieldRequired", "zh-TW", "{field}為必填欄位。" },
                    { "error.rateLimit", "zh-TW", "操作過於頻繁，請稍候再試。" },
                    { "error.unsupportedLanguage", "zh-TW", "不支援選擇的語言。" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.currentPasswordWrong", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.emailDuplicate", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.invalidCredentials", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordDigit", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordHide", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordLower", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordMax", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordMin", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordPolicyUnavailable", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordShow", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordSymbol", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordUnique", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordUpper", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.amountPrecision", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.amountRange", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.categoryDuplicate", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.categoryInUse", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.categoryMissing", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.categoryTypeImmutable", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.csrf", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.csvConflict", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.csvHeader", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.csvQuoting", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.csvRow", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.csvRows", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.csvTime", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.dateOrder", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.dateRange", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.fieldInvalid", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.fieldMax", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.fieldRequired", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.rateLimit", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.unsupportedLanguage", "en-US" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.currentPasswordWrong", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.emailDuplicate", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.invalidCredentials", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordDigit", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordHide", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordLower", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordMax", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordMin", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordPolicyUnavailable", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordShow", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordSymbol", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordUnique", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "auth.passwordUpper", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.amountPrecision", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.amountRange", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.categoryDuplicate", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.categoryInUse", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.categoryMissing", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.categoryTypeImmutable", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.csrf", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.csvConflict", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.csvHeader", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.csvQuoting", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.csvRow", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.csvRows", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.csvTime", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.dateOrder", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.dateRange", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.fieldInvalid", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.fieldMax", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.fieldRequired", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.rateLimit", "zh-TW" });

            migrationBuilder.DeleteData(
                table: "UiTranslations",
                keyColumns: new[] { "Key", "Locale" },
                keyValues: new object[] { "error.unsupportedLanguage", "zh-TW" });
        }
    }
}
