# MoneyTrack

[![CI](https://github.com/gerubana/MoneyTrack/actions/workflows/ci.yml/badge.svg)](https://github.com/gerubana/MoneyTrack/actions/workflows/ci.yml)

MoneyTrack 是一套個人記帳管理系統，也是以 ASP.NET Core、Vue 3 與 MySQL 建構的全端作品集專案。提供訪客直接使用、會員跨裝置記帳、分類管理、收支統計以及繁體中文與英文介面，並以行動 App 風格設計響應式網頁。

## 公開體驗

- [MoneyTrack Demo](https://moneytrack-egv.pages.dev)
- [API 健康檢查](https://moneytrack-production-ac4049df.up.railway.app/health)
- [GitHub Actions](https://github.com/gerubana/MoneyTrack/actions)

訪客可直接體驗獨立的虛構記帳資料及帳本重置，無需註冊。公開環境閒置後可能需要等待後端喚醒。

## 功能

- 訪客帳本、會員註冊、登入、登出與資料所有權驗證。
- 收入與支出記錄、分類 CRUD、日期／類型／分類篩選、收支與結餘統計。
- JWT Access Token、HttpOnly Cookie、Refresh Token Rotation、自動續期與 Router Guard。
- 訪客註冊新會員時移轉記帳資料，登入既有會員時維持兩個帳本獨立。
- 系統語言偵測、資料庫語系設定與字典，預設繁體中文。
- OpenAPI、Swagger UI、TypeScript DTO 與 Axios API Client 自動生成。
- 修改會員密碼、CSV 記帳資料匯入與匯出、50 個分類圖示。
- 日期區間與快速查詢、收支比例圖、日期分組及無限滾動。

## 技術堆疊

| 層級 | 技術 |
|---|---|
| Frontend | Vue 3、TypeScript、Quasar、SCSS、Pinia、Vue Router、Axios |
| Backend | ASP.NET Core Web API、.NET 10、C#、EF Core、ASP.NET Core Identity |
| Database | MySQL 8.4、EF Core Migration |
| API contract | ASP.NET Core OpenAPI、Swagger UI、Hey API Code Generator |
| Infrastructure | Docker Compose、Nginx、Persistent Volume、Health Check |
| Tests | xUnit、PowerShell API integration tests、Playwright E2E、GitHub Actions |

## 系統架構

```mermaid
flowchart LR
    U[Browser] -->|HTTP :9000| W[Nginx / Vue SPA]
    W -->|/api reverse proxy| A[ASP.NET Core API]
    A --> I[Identity / JWT authorization]
    A --> E[EF Core DbContext]
    E --> D[(MySQL 8.4)]
    D --- V[(Persistent Volume)]
    S[Swagger UI :8080] --> A
```

前端呼叫同源 `/api`，Nginx 將請求轉發至 Docker 網路中的 `api` 容器。API 透過 EF Core 存取 `db`，MySQL 資料由 Docker Volume 持久化。

### 會員與訪客流程

```mermaid
sequenceDiagram
    participant B as Vue / Axios
    participant A as ASP.NET Core API
    participant D as MySQL
    B->>A: 訪客建立或註冊 / 登入
    A->>D: Identity 與 Refresh Session
    A-->>B: Access Token + HttpOnly Cookie
    B->>A: Bearer Token + 記帳 API
    A->>D: 依使用者身分查詢帳本
    A-->>B: DTO / JSON
    Note over B,A: Access Token 到期
    B->>A: Refresh (Cookie + CSRF Header)
    A->>D: 撤銷舊 Refresh Token 並建立新 Session
    A-->>B: 新 Access Token + Cookie
    B->>A: 重送原請求一次
```

## 本機啟動

需要 Docker Desktop（Linux containers）、Git、Windows PowerShell。若要在容器外生成前端 API 或執行 E2E，另需 Node.js、npm 與 Chrome。

```powershell
git clone https://github.com/gerubana/MoneyTrack.git
cd MoneyTrack
if (-not (Test-Path .env)) { Copy-Item .env.example .env }
```

請先在 `.env` 設定自己的 MySQL 密碼。首次啟動前產生 JWT 簽章金鑰，既有金鑰請保留。

```powershell
if (-not (Select-String -Path .env -Pattern '^JWT_SIGNING_KEY=.+$' -Quiet)) {
    $bytes = [byte[]]::new(32)
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    $lines = Get-Content .env | Where-Object { $_ -notmatch '^JWT_SIGNING_KEY=' }
    $lines + ('JWT_SIGNING_KEY=' + [Convert]::ToBase64String($bytes)) | Set-Content .env
}
docker compose up --build -d --wait
docker compose ps
```

| 服務 | 本機網址 |
|---|---|
| MoneyTrack | [http://localhost:9000](http://localhost:9000) |
| Swagger UI | [http://localhost:8080/swagger/index.html](http://localhost:8080/swagger/index.html) |
| OpenAPI JSON | [http://localhost:8080/openapi/v1.json](http://localhost:8080/openapi/v1.json) |
| API Health | [http://localhost:8080/health](http://localhost:8080/health) |
| MySQL / HeidiSQL | `127.0.0.1:13306`（使用 `.env` 的帳號密碼） |

Development 環境啟動 API 時會自動套用 Migration。停止本機服務可執行 `docker compose down`，資料仍保存在 `mysql-data` Volume。現有資料庫密碼如需變更，須同步更新 MySQL 帳號與 `.env`。

## Swagger UI 與前後端契約同步

Swagger UI 提供 API 端點、DTO Schema、HTTP 狀態與 Bearer 授權的互動測試。可先呼叫會員登入 API 取得 Access Token，再透過 Authorize 測試需要授權的端點。

```mermaid
flowchart LR
    D[C# Controller / DTO] --> O[OpenAPI JSON]
    O --> S[Swagger UI]
    O --> G[Hey API Code Generator]
    G --> T[TypeScript DTO + Axios SDK]
    T --> V[Vue Views / Stores]
    V --> B[TypeScript build]
```

後端修改 DTO 或 Controller 後，在專案根目錄執行以下指令。生成程式會重建 API、下載鎖定版本的 npm 依賴、重新生成 SDK 並驗證前端型別。

```powershell
powershell -ExecutionPolicy Bypass -File scripts/generate-api.ps1
docker compose up --build -d --wait
```

生成檔位於 `frontend/src/api/generated/`，請將 DTO、SDK 與後端契約變更一起提交。自訂 Axios Interceptor 位於 `frontend/src/api/http.ts`。

## 專案目錄

```text
MoneyTrack/
|-- backend/MoneyTrack.Api/   ASP.NET Core API、Identity、EF Core
|   |-- Auth/                Token 與驗證設定
|   |-- Contracts/           API DTO
|   |-- Controllers/         API endpoints
|   |-- Data/Migrations/     DB schema 版本
|   |-- Models/              資料模型
|   `-- Localization/       語系設定
|-- frontend/               Vue + Quasar SPA
|   |-- src/api/             Generated SDK、Axios Interceptor
|   |-- src/stores/          Pinia 狀態
|   |-- src/views/           記帳、分類、帳戶與登入畫面
|   |-- src/styles/          SCSS
|   `-- tests/               Playwright E2E
|-- scripts/                API 生成與整合測試
|-- docs/                   技術文件與階段教學
|-- compose.yaml            容器設定
`-- .env.example            環境變數範本
```

## CSV 資料交換

匯出使用 UTF-8 CSV，可用一般試算表開啟。匯入接受 `Date,Type,Category,Amount,Note` 欄位，或附上 `Time,Icon`。日期使用 `yyyy-MM-dd`，金額使用正數，Type 使用 `Income` 或 `Expense`。匯入會新增紀錄及必要的分類，每批最多 5,000 筆，請避免重複匯入。匯出包含目前帳本的交易及其分類資訊。

## 測試

單元測試可直接執行 `dotnet test MoneyTrack.slnx --configuration Release`。整合與瀏覽器測試需要啟動 Docker Compose。

```powershell
powershell -ExecutionPolicy Bypass -File scripts/smoke-test.ps1
powershell -ExecutionPolicy Bypass -File scripts/test-ledger-api.ps1
powershell -ExecutionPolicy Bypass -File scripts/test-auth-api.ps1
powershell -ExecutionPolicy Bypass -File scripts/test-auth-security.ps1
cd frontend
npm ci
npm run build
npm run test:e2e
```

測試涵蓋 .NET xUnit 25 項、記帳 API 17 組、會員 API 18 組、安全測試 5 組、Playwright E2E 6 項、Pages proxy 3 項及 Production Docker 防護 13 項。

GitHub Actions 於 main push 與 pull request 自動建置、啟動測試容器、執行 API 與瀏覽器測試，並檢查 OpenAPI 生成檔與 Git 版本是否一致。

## 技術文件

- [API 規格](docs/API.md)
- [會員驗證與安全流程](docs/AUTHENTICATION.md)
- [訪客、多語化與 App 介面](docs/GUEST_LOCALIZATION.md)

## 雲端部署與 CI/CD

```mermaid
flowchart LR
    U[Browser] -->|HTTPS| P[Cloudflare Pages / Vue SPA]
    P -->|Same-origin Pages Function| R[Railway / ASP.NET Core Docker]
    R -->|MySQL protocol / TLS| D[(TiDB Cloud)]
    G[GitHub main push] --> C[CI tests]
    C -->|Success| R
    C -->|Success| CD[CD / GitHub Actions]
    CD --> I[GHCR multi-arch image]
    CD -->|Railway revision and health verified| P
```

正式環境的 Vue SPA 透過 Cloudflare Pages Functions 同源代理存取 Railway API，後端透過 TLS 連線至 TiDB Cloud。GitHub Actions 在 CI 成功後發佈雙架構 Docker Image，確認 Railway 的版本與健康狀態，再部署 Pages 並測試公開網址。部署金鑰存放在雲端平台的環境變數與 Secrets 中。

本機使用 Docker Compose 與 MySQL 8.4。`compose.production.yaml` 提供自架部署參考，Production 關閉 Swagger UI。`scripts/test-production.ps1` 可使用 PowerShell 7 在獨立測試專案驗證正式環境，`node --test frontend/test-proxy.mjs` 驗證代理邏輯。
