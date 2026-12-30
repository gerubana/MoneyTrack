# MoneyTrack API

本機 API Base URL 為 http://localhost:8080，亦可經由 http://localhost:9000 的 Nginx /api/ 代理呼叫。分類、記帳及統計 API 需要 Bearer Access Token，各會員只能存取自己的資料。

## 分類

| HTTP | 路徑 | 成功 |
|---|---|---|
| GET | /api/categories | 200，分類清單 |
| GET | /api/categories/{id} | 200，單筆 |
| POST | /api/categories | 201，帶 Location |
| PUT | /api/categories/{id} | 200，更新單筆 |
| DELETE | /api/categories/{id} | 204 |

建立或更新分類的 JSON：

```json
{
  "name": "餐飲",
  "type": "Expense"
}
```

type 為 Income 或 Expense，同類型名稱不可重複，名稱前後空白會移除，長度最多 80 字元。分類類型建立後固定，避免改變歷史收支的意義。已有記帳紀錄引用的分類不可直接刪除（409）。

## 記帳

| HTTP | 路徑 | 成功 |
|---|---|---|
| GET | /api/transactions | 200，清單 |
| GET | /api/transactions/{id} | 200，單筆 |
| POST | /api/transactions | 201，帶 Location |
| PUT | /api/transactions/{id} | 200，更新單筆 |
| DELETE | /api/transactions/{id} | 204 |
| GET | /api/transactions/summary | 200，收支及餘額 |

建立或更新時的 JSON，categoryId 使用已存在分類的 ID：

```json
{
  "categoryId": 1,
  "amount": 150.25,
  "date": "2026-12-27",
  "note": "午餐"
}
```

amount 為 0.01 至 999999999999.99，最多兩位小數。date 為 YYYY-MM-DD，範圍 1000-01-01 至 9999-12-31。note 選填，最多 500 字元。收支類型由分類決定。

回應：

```json
{
  "id": 1,
  "categoryId": 1,
  "categoryName": "餐飲",
  "type": "Expense",
  "amount": 150.25,
  "date": "2026-12-27",
  "note": "午餐"
}
```

清單由日期及 ID 降冪排序。兩個查詢 API 可共用以下選填條件，條件同時成立才回傳資料。

| 參數 | 範例 | 意義 |
|---|---|---|
| from | 2026-12-01 | 起始日期（含） |
| to | 2026-12-31 | 結束日期（含） |
| categoryId | 1 | 分類 |
| type | Expense | Income / Expense |

`GET /api/transactions?from=2026-12-01&to=2026-12-31&type=Expense`

`GET /api/transactions/summary?from=2026-12-01&to=2026-12-31` 回應範例：

```json
{
  "income": 30000,
  "expense": 150.25,
  "balance": 29849.75
}
```

## HTTP 錯誤

400 表示 DTO、參數或分類 ID 不合法；404 表示指定資源不存在；409 表示分類重複、分類類型變更或已有資料引用；500 表示未預期的伺服器錯誤。ASP.NET Core 自動處理的欄位驗證結果包含 errors；其他業務錯誤會回傳對應訊息。

## 健康檢查

GET /health 會確認 MySQL 連線，健康時 HTTP 200，無法連線時 HTTP 503。GET /api/status 提供 服務狀態。

## API 測試

```powershell
./scripts/test-ledger-api.ps1
```

自動建立帶唯一名稱的測試資料，驗證完畢清除本次建立的資料。

## 會員 API

所有 POST /api/auth/* 請求必須帶 Header X-MoneyTrack-CSRF: 1。

| 方法 | 路徑 | 成功 |
|---|---|---|
| POST | /api/auth/register | 201，會員 ID、Email、Member 角色 |
| POST | /api/auth/login | 200，Access Token、到期時間及 Refresh Cookie |
| POST | /api/auth/refresh | 200，更新 Access Token 與 Refresh Cookie |
| POST | /api/auth/logout | 204，撤銷 session 與刪除 Cookie |
| GET | /api/auth/me | 200，會員資料（Bearer） |
| GET | /api/auth/admin | 200，僅 Admin 角色（Bearer） |

Register / Login JSON：

```json
{
  "email": "sample@example.invalid",
  "password": "Example-Only-Password1!"
}
```

Login / Refresh 成功 JSON：

```json
{
  "accessToken": "(JWT)",
  "expiresAtUtc": "2026-12-29T12:15:00Z"
}
```

Refresh Token 只經由 HttpOnly SameSite Strict Cookie 傳送，refresh/logout 無需 JSON body。相同 Cookie 只可成功 refresh 一次。每次請求記帳或會員資料時帶 Authorization: Bearer <accessToken>。缺少或無效 Token 回 401，角色不足回 403。所有權不符的個別資源回 404。

分類與交易 API 維持既有欄位與 CRUD 契約，所有資料依 JWT sub 隔離。分類唯一鍵為會員、類型與名稱。

參考 [AUTHENTICATION.md](AUTHENTICATION.md)。

## OpenAPI 與 Swagger UI

- 契約 http://localhost:8080/openapi/v1.json；Swagger http://localhost:8080/swagger/index.html（Development）。
- 重新生成 TypeScript DTO 與 Axios SDK：在 frontend 執行 npm run gen:api，npm run build 驗證相容性。
- Auth POST 的 X-MoneyTrack-CSRF Header 必須為 1，登入取得 Access Token 後使用 Swagger Authorize。

## 訪客與多語化

POST /api/auth/guest（CSRF Header 值 1）建立或恢復訪客並回傳 Access JWT 與 moneytrack_guest Cookie；GET /api/localization?locale=en-US 回傳語系字典及選單；PUT /api/localization/preference 需 Bearer 並帶 JSON locale。GET /api/auth/me 新增 isGuest、locale 欄位。註冊密碼最低 8 字元。詳見 [訪客與語系](GUEST_LOCALIZATION.md)。
