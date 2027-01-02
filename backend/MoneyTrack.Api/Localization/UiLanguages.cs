using MoneyTrack.Api.Contracts;
using MoneyTrack.Api.Models;

namespace MoneyTrack.Api.Localization;

public static class UiLanguages
{
    public const string DefaultLocale = "zh-TW";
    public static readonly LanguageOption[] Supported =
    [
        new("zh-TW", "繁體中文"),
        new("en-US", "English")
    ];

    public static string Resolve(string? explicitLocale, string? acceptLanguage = null)
    {
        var candidate = string.IsNullOrWhiteSpace(explicitLocale)
            ? acceptLanguage?.Split(',')[0].Split(';')[0].Trim()
            : explicitLocale;
        if (candidate?.StartsWith("zh", StringComparison.OrdinalIgnoreCase) == true) return "zh-TW";
        if (candidate?.StartsWith("en", StringComparison.OrdinalIgnoreCase) == true) return "en-US";
        return DefaultLocale;
    }

    public static IEnumerable<UiTranslation> Seed()
    {
        foreach (var (key, zh, en) in Entries)
        {
            yield return new UiTranslation { Locale = "zh-TW", Key = key, Value = zh };
            yield return new UiTranslation { Locale = "en-US", Key = key, Value = en };
        }
    }

    private static readonly (string Key, string Zh, string En)[] Entries =
    [
        ("nav.ledger", "收支記帳", "Transactions"),
        ("nav.categories", "分類管理", "Categories"),
        ("nav.profile", "帳戶", "Account"),
        ("nav.language", "語言", "Language"),
        ("auth.login", "登入", "Sign in"),
        ("auth.register", "註冊", "Sign up"),
        ("auth.registerLogin", "註冊並登入", "Sign up and sign in"),
        ("auth.email", "電子郵件", "Email"),
        ("auth.password", "密碼", "Password"),
        ("auth.passwordHint", "至少 8 字元，包含大小寫英文、數字及特殊符號。", "At least 8 characters, including uppercase and lowercase letters, a number and a symbol."),
        ("auth.passwordRequired", "請輸入密碼", "Enter your password"),
        ("auth.passwordMin", "密碼至少需要 {count} 個字元。", "Password must contain at least {count} characters."),
        ("auth.passwordMax", "密碼最多可有 {count} 個字元。", "Password must contain at most {count} characters."),
        ("auth.passwordUpper", "密碼至少需要一個大寫英文字母（A-Z）。", "Password must contain at least one uppercase letter (A-Z)."),
        ("auth.passwordLower", "密碼至少需要一個小寫英文字母（a-z）。", "Password must contain at least one lowercase letter (a-z)."),
        ("auth.passwordDigit", "密碼至少需要一個數字（0-9）。", "Password must contain at least one digit (0-9)."),
        ("auth.passwordSymbol", "密碼至少需要一個特殊字元。", "Password must contain at least one non-alphanumeric character."),
        ("auth.passwordUnique", "密碼至少需要 {count} 個不同的字元。", "Password must contain at least {count} distinct characters."),
        ("auth.passwordShow", "顯示密碼", "Show password"),
        ("auth.passwordHide", "隱藏密碼", "Hide password"),
        ("auth.passwordPolicyUnavailable", "無法取得密碼規則，請重試。", "Unable to load password requirements. Please retry."),
        ("auth.currentPasswordWrong", "目前密碼不正確。", "The current password is incorrect."),
        ("auth.invalidCredentials", "電子郵件或密碼不正確。", "Incorrect email or password."),
        ("auth.emailDuplicate", "此電子郵件已註冊。", "This email address is already registered."),
        ("auth.emailRequired", "請輸入電子郵件", "Enter your email"),
        ("auth.emailInvalid", "請輸入有效的電子郵件格式（例如 name@example.com）。", "Enter a valid email address (for example, name@example.com)."),
        ("auth.welcome", "歡迎回來", "Welcome back"),
        ("auth.create", "建立帳號", "Create an account"),
        ("auth.hint", "登入以同步你的個人帳務。", "Sign in to sync your personal records."),
        ("auth.registerHint", "註冊後即可跨裝置同步個人帳務。", "Create an account to sync your records across devices."),
        ("auth.haveAccount", "已有帳號？", "Already have an account?"),
        ("auth.noAccount", "還沒有帳號？", "New here?"),
        ("auth.guest", "訪客", "Guest"),
        ("auth.continueGuest", "以訪客身分繼續", "Continue as guest"),
        ("auth.sync", "登入 / 註冊", "Sign in / Sign up"),
        ("auth.signout", "登出", "Sign out"),
        ("app.tagline", "掌握每一筆收支。", "Keep track of every transaction."),
        ("app.description", "記錄收入與支出，隨時掌握個人帳務。", "Record income and expenses and keep your finances organized."),
        ("app.name", "個人記帳管理系統", "Personal finance tracker"),
        ("ledger.subtitle", "查看收入、支出與結餘。", "View income, expenses and balance."),
        ("ledger.add", "新增記帳", "Add transaction"),
        ("ledger.edit", "編輯記帳", "Edit transaction"),
        ("ledger.records", "記帳紀錄", "Transactions"),
        ("ledger.empty", "目前沒有符合條件的記帳紀錄。", "No matching transactions."),
        ("ledger.delete", "刪除記帳紀錄", "Delete transaction"),
        ("ledger.amount", "金額", "Amount"),
        ("ledger.date", "日期", "Date"),
        ("ledger.note", "備註", "Note"),
        ("ledger.balance", "結餘", "Balance"),
        ("ledger.income", "收入", "Income"),
        ("ledger.expense", "支出", "Expense"),
        ("ledger.filter", "查詢條件", "Filters"),
        ("ledger.from", "開始日期", "Start date"),
        ("ledger.to", "結束日期", "End date"),
        ("ledger.type", "收支類型", "Type"),
        ("ledger.all", "全部", "All"),
        ("ledger.allCategories", "所有分類", "All categories"),
        ("ledger.query", "查詢", "Search"),
        ("ledger.clear", "清除條件", "Clear filters"),
        ("ledger.count", "筆", "records"),
        ("category.subtitle", "建立適合自己的收入與支出分類。", "Organize income and expenses with your own categories."),
        ("category.add", "新增分類", "Add category"),
        ("category.edit", "編輯分類", "Edit category"),
        ("category.name", "分類名稱", "Category name"),
        ("category.label", "分類", "Category"),
        ("category.type", "類型", "Type"),
        ("category.income", "收入分類", "Income categories"),
        ("category.expense", "支出分類", "Expense categories"),
        ("category.empty", "尚未建立分類。", "No categories yet."),
        ("category.create", "建立分類", "Create category"),
        ("category.delete", "刪除分類", "Delete category"),
        ("category.required", "請選擇分類", "Select a category"),
        ("category.nameRequired", "請輸入分類名稱", "Enter a category name"),
        ("category.count", "個", "categories"),
        ("common.save", "儲存", "Save"),
        ("common.cancel", "取消", "Cancel"),
        ("common.edit", "編輯", "Edit"),
        ("common.delete", "刪除", "Delete"),
        ("common.confirmDelete", "確認刪除", "Confirm deletion"),
        ("common.confirm", "確定刪除以下資料？", "Delete this record?"),
        ("common.loading", "載入中", "Loading"),
        ("connection.starting", "正在連線至 MoneyTrack", "Connecting to MoneyTrack"),
        ("connection.wait", "服務可能正在啟動，請稍候。", "The service may be starting. Please wait."),
        ("connection.failed", "無法連線至伺服器", "Unable to connect to the server"),
        ("connection.retryHint", "請確認網路連線，稍後重新連線。", "Check your internet connection and try again."),
        ("connection.retry", "重新連線", "Reconnect"),
        ("common.actions", "操作", "Actions"),
        ("common.dateRequired", "請輸入日期", "Enter a date"),
        ("common.amountRequired", "請輸入有效金額", "Enter a valid amount"),
        ("error.unauthorized", "帳號、密碼或登入狀態無效，請重新登入。", "Invalid credentials or session. Please sign in again."),
        ("error.forbidden", "你沒有操作權限。", "You do not have permission."),
        ("error.notFound", "查無資料，請重新整理。", "Record not found. Refresh the page."),
        ("error.conflict", "資料重複或仍被使用，無法完成操作。", "The record already exists or is in use."),
        ("error.invalid", "請確認輸入資料是否正確。", "Check the entered information."),
        ("error.rateLimit", "操作過於頻繁，請稍候再試。", "Too many requests. Please try again later."),
        ("error.csrf", "缺少安全驗證標頭，請重新整理後再試。", "The required security header is missing. Refresh and try again."),
        ("error.categoryDuplicate", "相同類型已存在此分類名稱。", "A category with the same name and type already exists."),
        ("error.categoryTypeImmutable", "分類類型無法修改，請新增另一種類型的分類。", "The category type cannot be changed. Create another category."),
        ("error.categoryInUse", "此分類仍有記帳紀錄，無法刪除。", "This category is used by transactions and cannot be deleted."),
        ("error.categoryMissing", "選擇的分類不存在，請重新選擇。", "The selected category does not exist. Select another category."),
        ("error.amountPrecision", "金額最多只能有兩位小數。", "Amount must have at most two decimal places."),
        ("error.amountRange", "金額須介於 0.01 至 999999999999.99。", "Amount must be between 0.01 and 999999999999.99."),
        ("error.dateRange", "日期須介於 1000-01-01 至 9999-12-31。", "Date must be between 1000-01-01 and 9999-12-31."),
        ("error.dateOrder", "開始日期不得晚於結束日期。", "Start date must be on or before the end date."),
        ("error.csvHeader", "CSV 欄位格式不正確，請依照匯入範例。", "The CSV columns are incorrect. Follow the import example."),
        ("error.csvRows", "CSV 資料列無效或超過 5000 筆。", "Invalid CSV rows or more than 5000 records."),
        ("error.csvRow", "CSV 第 {count} 列資料格式不正確。", "Invalid CSV data on row {count}."),
        ("error.csvTime", "CSV 時間格式不正確。", "Invalid CSV time."),
        ("error.csvQuoting", "CSV 引號格式不正確。", "Invalid CSV quoting."),
        ("error.csvConflict", "匯入失敗，未新增任何紀錄。", "Import failed. No records were imported."),
        ("error.unsupportedLanguage", "不支援選擇的語言。", "The selected language is unsupported."),
        ("error.fieldRequired", "{field}為必填欄位。", "{field} is required."),
        ("error.fieldMax", "{field}最多可有 {count} 個字元。", "{field} may contain at most {count} characters."),
        ("error.fieldInvalid", "{field}格式或數值不正確。", "{field} has an invalid format or value."),
        ("error.network", "暫時無法連線，請稍後再試。", "Cannot connect. Please try again."),
        ("ledger.range", "日期區間", "Date range"),
        ("ledger.today", "今日", "Today"),
        ("ledger.days7", "7 天", "7 days"),
        ("ledger.days30", "30 天", "30 days"),
        ("ledger.days180", "180 天", "180 days"),
        ("ledger.time", "時間", "Time"),
        ("ledger.top", "回到頂部", "Back to top"),
        ("category.icon", "分類圖示", "Category icon"),
        ("account.changePassword", "修改密碼", "Change password"),
        ("account.currentPassword", "目前密碼", "Current password"),
        ("account.newPassword", "新密碼", "New password"),
        ("account.passwordChanged", "密碼已更新", "Password updated"),
        ("account.export", "匯出 CSV", "Export CSV"),
        ("account.import", "匯入 CSV", "Import CSV"),
        ("account.importHint", "匯入會新增紀錄，請確認欄位與資料，避免重複匯入。", "Import appends records. Check columns and avoid importing duplicates."),
        ("account.imported", "匯入完成", "Import complete"),
        ("error.generic", "操作失敗，請稍後再試。", "Something went wrong. Please try again.")
    ];
}
