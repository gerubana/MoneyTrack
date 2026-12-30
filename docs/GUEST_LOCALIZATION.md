# 訪客、語系與 App 介面

## 設計規格

- 密碼最低 8 字元，維持大小寫、數字、特殊符號要求。
- 訪客可直接使用分類、記帳及統計。
- 訪客註冊新會員時，將原本訪客的資料與自訂語系同步至新會員。
- 已有會員登入時，訪客與會員各自保留資料；不合併訪客記帳。
- 語言支援繁體中文、英文，預設繁體中文；先依裝置／瀏覽器語言決定，再以會員或訪客儲存在資料庫的偏好優先。
- 保持網頁部署，以 Quasar + SCSS 製作行動 App 風格頂部工具列、底部導覽與帳戶畫面。

## 訪客識別與資料隔離

```mermaid
flowchart TD
    A[開啟網站] --> B{會員或訪客 Refresh Cookie 有效？}
    B -->|有效| C[刷新 Access JWT]
    B -->|無效| D[POST /api/auth/guest]
    D --> E[建立訪客 IdentityUser]
    E --> F[guest Refresh Cookie]
    C --> G[GET /api/auth/me]
    F --> G
    G --> H[記帳及分類 API]
    H --> I[JWT sub 控制資料所有權]
```

ApplicationUser 增加 IsGuest 和 Locale，訪客使用框架使用者資料與現有 Category.UserId 所有權模型，沒有設定密碼，不加入 Member/Admin 角色，透過隨機 Refresh Token 登入。

Cookie 分為：

| 名稱 | 使用者 | Session 期限 |
|---|---|---|
| moneytrack_refresh | 正式會員 | 7 天固定 |
| moneytrack_guest | 訪客 | 每次成功刷新延長 365 天 |

兩者均為 HttpOnly、SameSite Strict、Path=/api/auth；正式環境要求 Secure。Token 原文只經 Cookie 傳送，RefreshSessions 保存 SHA256 摘要。Access JWT 仍是 15 分鐘。會員 Cookie 優先，登出後刪除會員 Cookie，前端可透過訪客 endpoint 恢復同一訪客 Cookie。

```mermaid
sequenceDiagram
    participant Client
    participant API as AuthController
    participant DB as MySQL
    Client->>API: 訪客記帳
    API->>DB: Guest UserId 所有權隔離
    Client->>API: 登入既有會員
    API->>DB: 驗證會員帳密
    API-->>Client: 新會員 JWT + Member Cookie
    Note over Client,DB: 訪客資料及 Cookie 保留
    Client->>API: 登出會員
    API-->>Client: 刪除會員 Cookie
    Client->>API: guest（訪客 Cookie）
    API-->>Client: 同一訪客 Session
```

登入已存在會員不移動訪客分類或交易。會員本身沒有儲存語系偏好時，可繼承有效訪客的偏好；既有會員偏好優先。

```mermaid
sequenceDiagram
    participant Client
    participant API as AuthController.Register
    participant DB as MySQL
    Client->>API: 新會員註冊（訪客 Cookie）
    API->>DB: 建立 User + Member role
    API->>DB: 原子撤銷 guest session
    API->>DB: 交易中移轉訪客分類、偏好及交易關聯
    API-->>Client: 201、刪除 guest Cookie
    Client->>API: 登入新會員
    API-->>Client: 會員 Token
```

註冊與資料移轉同一 DB transaction，重複分類以同會員同類型同名稱分類作對應，保留交易資料。原訪客非會員 session 撤銷，測試驗證舊 JWT 失效。

## 裝置切換及清除資料

| 情境 | 行為 |
|---|---|
| 同一瀏覽器仍保有訪客 Cookie | 恢復原訪客資料及語系 |
| 清除網站 Cookie、換瀏覽器或無痕環境 | 建立獨立訪客 |
| 會員換裝置登入 | 依會員 ID 載入會員資料與 DB 語系 |
| 登出會員 | 保留未移轉的原訪客資料 |
| 訪客轉為新會員 | 正式會員可跨裝置登入取得資料 |

清除 Cookie 不會立即刪除伺服器中的資料，但原訪客憑證遺失後不能再讀取該訪客帳本。訪客資料保留期限及正式公開 Demo 的清理政策尚待公開部署前規劃。未來原生 App 可由伺服器簽發高熵憑證並放於 Keychain/Keystore 等安全儲存區，App 安裝 ID 可作輔助識別，不能直接當作登入秘密。此階段沒有使用手機硬體機碼或實作原生 App。

## 多語化資料庫及 API

```mermaid
erDiagram
    AspNetUsers {
        string Id PK
        bool IsGuest
        string Locale
    }
    UiTranslations {
        string Locale PK
        string Key PK
        string Value
    }
```

| API | 說明 |
|---|---|
| GET /api/localization?locale=en-US | 回傳選定語系、可用語系及字典 |
| PUT /api/localization/preference | JWT 驗證後保存目前使用者 Locale |
| POST /api/auth/guest | 取得或恢復訪客 Session |
| GET /api/auth/me | 回傳 IsGuest 及 Locale |

UiTranslations 使用 Locale+Key 複合主鍵。Migration 20261230085417_GuestAndLocalization 新增欄位及 UiTranslations，初始 77 筆繁中、77 筆英文，無刪除既有資料表。UiLanguages.Seed 中的版本化種子資料於 Migration 灌入 MySQL。前端以 GET API 載入字典，並使用 locale.t(key) 顯示文字，例如：

```typescript
const locale = useLocaleStore()
const t = locale.t
```

```vue
<q-btn :label="t('common.save')" />
```

語言選擇使用 Pinia locale store；初次開啟依 navigator.language，使用者有 DB Locale 時改用該偏好。未支援的 locale 回傳 zh-TW；某個英文 key 缺少時，API 使用繁中 key 的值補齊。Category 名稱及 Note 為使用者原始內容，沒有自動翻譯。

## 程式結構

- [AuthController](../backend/MoneyTrack.Api/Controllers/AuthController.cs) — 訪客、註冊轉移及登入分流。
- [UiLanguages](../backend/MoneyTrack.Api/Localization/UiLanguages.cs) — 語系匹配與初始字典。
- [LocalizationController](../backend/MoneyTrack.Api/Controllers/LocalizationController.cs) — 讀取字典與更新偏好。
- [locale store](../frontend/src/stores/locale.ts) — 語系、字典與變更。
- [auth store](../frontend/src/stores/auth.ts) — 自動建立訪客、登入同步。
- [MainLayout](../frontend/src/layouts/MainLayout.vue) — 網頁 App 頂部與底部導覽。
- [AccountView](../frontend/src/views/AccountView.vue) — 登入、註冊、登出及語系設定。
- [Playwright](../frontend/tests/moneytrack.spec.ts) — 訪客隔離、跨裝置會員同步、新會員轉移、語系切換與 reload。

在 HeidiSQL 執行：

```sql
SELECT Locale, COUNT(*) FROM UiTranslations GROUP BY Locale;
SELECT IsGuest, Locale, COUNT(*) FROM AspNetUsers GROUP BY IsGuest, Locale;
```

在 frontend 執行 npm run test:e2e；後端既有 scripts/test-ledger-api.ps1、test-auth-api.ps1、test-auth-security.ps1 可重新驗證。
