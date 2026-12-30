using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MoneyTrack.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class GuestAndLocalization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsGuest",
                table: "AspNetUsers",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Locale",
                table: "AspNetUsers",
                type: "varchar(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "UiTranslations",
                columns: table => new
                {
                    Locale = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    Key = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
                    Value = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UiTranslations", x => new { x.Locale, x.Key });
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.InsertData(
                table: "UiTranslations",
                columns: new[] { "Key", "Locale", "Value" },
                values: new object[,]
                {
                    { "app.description", "en-US", "Record income and expenses and keep your finances organized." },
                    { "app.name", "en-US", "Personal finance tracker" },
                    { "app.tagline", "en-US", "Keep track of every transaction." },
                    { "auth.continueGuest", "en-US", "Continue as guest" },
                    { "auth.create", "en-US", "Create an account" },
                    { "auth.email", "en-US", "Email" },
                    { "auth.emailRequired", "en-US", "Enter your email" },
                    { "auth.guest", "en-US", "Guest" },
                    { "auth.haveAccount", "en-US", "Already have an account?" },
                    { "auth.hint", "en-US", "Sign in to sync your personal records." },
                    { "auth.login", "en-US", "Sign in" },
                    { "auth.noAccount", "en-US", "New here?" },
                    { "auth.password", "en-US", "Password" },
                    { "auth.passwordHint", "en-US", "At least 8 characters, including uppercase and lowercase letters, a number and a symbol." },
                    { "auth.passwordRequired", "en-US", "Enter your password" },
                    { "auth.register", "en-US", "Sign up" },
                    { "auth.registerHint", "en-US", "Create an account to sync your records across devices." },
                    { "auth.registerLogin", "en-US", "Sign up and sign in" },
                    { "auth.signout", "en-US", "Sign out" },
                    { "auth.sync", "en-US", "Sign in / Sign up" },
                    { "auth.welcome", "en-US", "Welcome back" },
                    { "category.add", "en-US", "Add category" },
                    { "category.count", "en-US", "categories" },
                    { "category.create", "en-US", "Create category" },
                    { "category.delete", "en-US", "Delete category" },
                    { "category.edit", "en-US", "Edit category" },
                    { "category.empty", "en-US", "No categories yet." },
                    { "category.expense", "en-US", "Expense categories" },
                    { "category.income", "en-US", "Income categories" },
                    { "category.label", "en-US", "Category" },
                    { "category.name", "en-US", "Category name" },
                    { "category.nameRequired", "en-US", "Enter a category name" },
                    { "category.required", "en-US", "Select a category" },
                    { "category.subtitle", "en-US", "Organize income and expenses with your own categories." },
                    { "category.type", "en-US", "Type" },
                    { "common.actions", "en-US", "Actions" },
                    { "common.amountRequired", "en-US", "Enter a valid amount" },
                    { "common.cancel", "en-US", "Cancel" },
                    { "common.confirm", "en-US", "Delete this record?" },
                    { "common.confirmDelete", "en-US", "Confirm deletion" },
                    { "common.dateRequired", "en-US", "Enter a date" },
                    { "common.delete", "en-US", "Delete" },
                    { "common.edit", "en-US", "Edit" },
                    { "common.loading", "en-US", "Loading" },
                    { "common.save", "en-US", "Save" },
                    { "error.conflict", "en-US", "The record already exists or is in use." },
                    { "error.forbidden", "en-US", "You do not have permission." },
                    { "error.generic", "en-US", "Something went wrong. Please try again." },
                    { "error.invalid", "en-US", "Check the entered information." },
                    { "error.network", "en-US", "Cannot connect. Please try again." },
                    { "error.notFound", "en-US", "Record not found. Refresh the page." },
                    { "error.unauthorized", "en-US", "Invalid credentials or session. Please sign in again." },
                    { "ledger.add", "en-US", "Add transaction" },
                    { "ledger.all", "en-US", "All" },
                    { "ledger.allCategories", "en-US", "All categories" },
                    { "ledger.amount", "en-US", "Amount" },
                    { "ledger.balance", "en-US", "Balance" },
                    { "ledger.clear", "en-US", "Clear filters" },
                    { "ledger.count", "en-US", "records" },
                    { "ledger.date", "en-US", "Date" },
                    { "ledger.delete", "en-US", "Delete transaction" },
                    { "ledger.edit", "en-US", "Edit transaction" },
                    { "ledger.empty", "en-US", "No matching transactions." },
                    { "ledger.expense", "en-US", "Expense" },
                    { "ledger.filter", "en-US", "Filters" },
                    { "ledger.from", "en-US", "Start date" },
                    { "ledger.income", "en-US", "Income" },
                    { "ledger.note", "en-US", "Note" },
                    { "ledger.query", "en-US", "Search" },
                    { "ledger.records", "en-US", "Transactions" },
                    { "ledger.subtitle", "en-US", "View income, expenses and balance." },
                    { "ledger.to", "en-US", "End date" },
                    { "ledger.type", "en-US", "Type" },
                    { "nav.categories", "en-US", "Categories" },
                    { "nav.language", "en-US", "Language" },
                    { "nav.ledger", "en-US", "Transactions" },
                    { "nav.profile", "en-US", "Account" },
                    { "app.description", "zh-TW", "記錄收入與支出，隨時掌握個人帳務。" },
                    { "app.name", "zh-TW", "個人記帳管理系統" },
                    { "app.tagline", "zh-TW", "掌握每一筆收支。" },
                    { "auth.continueGuest", "zh-TW", "以訪客身分繼續" },
                    { "auth.create", "zh-TW", "建立帳號" },
                    { "auth.email", "zh-TW", "電子郵件" },
                    { "auth.emailRequired", "zh-TW", "請輸入電子郵件" },
                    { "auth.guest", "zh-TW", "訪客" },
                    { "auth.haveAccount", "zh-TW", "已有帳號？" },
                    { "auth.hint", "zh-TW", "登入以同步你的個人帳務。" },
                    { "auth.login", "zh-TW", "登入" },
                    { "auth.noAccount", "zh-TW", "還沒有帳號？" },
                    { "auth.password", "zh-TW", "密碼" },
                    { "auth.passwordHint", "zh-TW", "至少 8 字元，包含大小寫英文、數字及特殊符號。" },
                    { "auth.passwordRequired", "zh-TW", "請輸入密碼" },
                    { "auth.register", "zh-TW", "註冊" },
                    { "auth.registerHint", "zh-TW", "註冊後即可跨裝置同步個人帳務。" },
                    { "auth.registerLogin", "zh-TW", "註冊並登入" },
                    { "auth.signout", "zh-TW", "登出" },
                    { "auth.sync", "zh-TW", "登入 / 註冊" },
                    { "auth.welcome", "zh-TW", "歡迎回來" },
                    { "category.add", "zh-TW", "新增分類" },
                    { "category.count", "zh-TW", "個" },
                    { "category.create", "zh-TW", "建立分類" },
                    { "category.delete", "zh-TW", "刪除分類" },
                    { "category.edit", "zh-TW", "編輯分類" },
                    { "category.empty", "zh-TW", "尚未建立分類。" },
                    { "category.expense", "zh-TW", "支出分類" },
                    { "category.income", "zh-TW", "收入分類" },
                    { "category.label", "zh-TW", "分類" },
                    { "category.name", "zh-TW", "分類名稱" },
                    { "category.nameRequired", "zh-TW", "請輸入分類名稱" },
                    { "category.required", "zh-TW", "請選擇分類" },
                    { "category.subtitle", "zh-TW", "建立適合自己的收入與支出分類。" },
                    { "category.type", "zh-TW", "類型" },
                    { "common.actions", "zh-TW", "操作" },
                    { "common.amountRequired", "zh-TW", "請輸入有效金額" },
                    { "common.cancel", "zh-TW", "取消" },
                    { "common.confirm", "zh-TW", "確定刪除以下資料？" },
                    { "common.confirmDelete", "zh-TW", "確認刪除" },
                    { "common.dateRequired", "zh-TW", "請輸入日期" },
                    { "common.delete", "zh-TW", "刪除" },
                    { "common.edit", "zh-TW", "編輯" },
                    { "common.loading", "zh-TW", "載入中" },
                    { "common.save", "zh-TW", "儲存" },
                    { "error.conflict", "zh-TW", "資料重複或仍被使用，無法完成操作。" },
                    { "error.forbidden", "zh-TW", "你沒有操作權限。" },
                    { "error.generic", "zh-TW", "操作失敗，請稍後再試。" },
                    { "error.invalid", "zh-TW", "請確認輸入資料是否正確。" },
                    { "error.network", "zh-TW", "暫時無法連線，請稍後再試。" },
                    { "error.notFound", "zh-TW", "查無資料，請重新整理。" },
                    { "error.unauthorized", "zh-TW", "帳號、密碼或登入狀態無效，請重新登入。" },
                    { "ledger.add", "zh-TW", "新增記帳" },
                    { "ledger.all", "zh-TW", "全部" },
                    { "ledger.allCategories", "zh-TW", "所有分類" },
                    { "ledger.amount", "zh-TW", "金額" },
                    { "ledger.balance", "zh-TW", "結餘" },
                    { "ledger.clear", "zh-TW", "清除條件" },
                    { "ledger.count", "zh-TW", "筆" },
                    { "ledger.date", "zh-TW", "日期" },
                    { "ledger.delete", "zh-TW", "刪除記帳紀錄" },
                    { "ledger.edit", "zh-TW", "編輯記帳" },
                    { "ledger.empty", "zh-TW", "目前沒有符合條件的記帳紀錄。" },
                    { "ledger.expense", "zh-TW", "支出" },
                    { "ledger.filter", "zh-TW", "查詢條件" },
                    { "ledger.from", "zh-TW", "開始日期" },
                    { "ledger.income", "zh-TW", "收入" },
                    { "ledger.note", "zh-TW", "備註" },
                    { "ledger.query", "zh-TW", "查詢" },
                    { "ledger.records", "zh-TW", "記帳紀錄" },
                    { "ledger.subtitle", "zh-TW", "查看收入、支出與結餘。" },
                    { "ledger.to", "zh-TW", "結束日期" },
                    { "ledger.type", "zh-TW", "收支類型" },
                    { "nav.categories", "zh-TW", "分類管理" },
                    { "nav.language", "zh-TW", "語言" },
                    { "nav.ledger", "zh-TW", "收支記帳" },
                    { "nav.profile", "zh-TW", "帳戶" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UiTranslations");

            migrationBuilder.DropColumn(
                name: "IsGuest",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "Locale",
                table: "AspNetUsers");
        }
    }
}
