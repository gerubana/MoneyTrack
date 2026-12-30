# MoneyTrack 會員驗證與授權

## 架構

```mermaid
flowchart LR
    B[瀏覽器或 HTTP Client] --> N[Nginx 同來源 API 代理]
    N --> A[AuthController]
    N --> J[JWT Authentication Middleware]
    J --> Z[Authorization]
    Z --> C[記帳 Controllers]
    A --> I[Identity UserManager / SignInManager]
    A --> T[TokenService]
    I --> D[(MySQL)]
    T --> D
    J --> D
    C --> D
```

本機由 localhost:9000 代理 /api/。直接 API 位址為 localhost:8080。AuthController、TokenService、JwtTokenOptions 與 Program.cs 位於 backend/MoneyTrack.Api。以下程式位置均相對此目錄。

## 1. 會員註冊、Identity、密碼 Hash 與 Salt

```mermaid
sequenceDiagram
    participant Client
    participant AuthController
    participant Identity
    participant DB as MySQL
    Client->>AuthController: POST /api/auth/register + email/password
    AuthController->>Identity: CreateAsync(user, password)
    Identity->>Identity: Password validation / random salt / PBKDF2
    Identity->>DB: INSERT AspNetUsers (PasswordHash)
    AuthController->>Identity: AddToRoleAsync Member
    Identity->>DB: INSERT AspNetUserRoles
    AuthController-->>Client: 201 ID, email, roles
```

Controllers/AuthController.cs Register 與 Contracts/AuthContracts.cs RegisterRequest、Models/ApplicationUser.cs 共同定義註冊流程。Identity 使用框架預設 PasswordHasher（Identity V3 格式以 PBKDF2、隨機 Salt、版本與工作因子記錄雜湊），同樣密碼也會產生不同 hash；資料庫只儲存 PasswordHash。Identity 在登入時自動驗證。密碼最低 12 字元並使用框架預設複雜度要求（大小寫、數字及特殊字元）。Email / UserName 正規化，使用唯一帳號索引；註冊和 Member 角色新增於同一 DB transaction，重複 Email 回 409。公開註冊不能指定管理員角色。Email 所有權驗證、忘記密碼及 MFA 不在此階段。

測試：test-auth-api.ps1 的 Registration、Duplicate email、weak password。HeidiSQL 查詢 AspNetUsers 僅檢查 PasswordHash 是否存在，避免輸出值到公開文件。

## 2. 登入與 Access Token

```mermaid
sequenceDiagram
    participant Client
    participant Auth as AuthController
    participant I as SignInManager
    participant T as TokenService
    participant DB as MySQL
    Client->>Auth: POST /api/auth/login
    Auth->>I: CheckPasswordSignInAsync
    I->>DB: 查詢會員與驗證密碼狀態
    I-->>Auth: 登入成功
    Auth->>T: CreateAsync
    T->>DB: 寫入 RefreshSession hash
    T-->>Auth: JWT + random refresh
    Auth-->>Client: 200 JWT JSON + Set-Cookie
```

AuthController.Login 呼叫 UserManager.FindByEmailAsync 與 SignInManager.CheckPasswordSignInAsync，啟用 5 次失敗後 5 分鐘鎖定，未知帳號與錯誤密碼回 401 通用訊息。同一 Cookie 重新登入會先撤銷先前 session，再建立新 session。

TokenService.AccessAsync 產生 15 分鐘 Access Token；Claims 包含 sub 會員 ID、jti token ID、sid session ID、role 角色。JwtSecurityToken 另含 issuer、audience、nbf、exp。JWT 三段為 Base64URL Header、Payload、Signature，使用 HS256（HMAC SHA-256）簽章。JWT payload 可讀，不能放敏感秘密。SigningKey 由 .env 的 JWT_SIGNING_KEY 注入，至少為 32 隨機 bytes Base64，禁止提交 Git。

測試：登入錯誤密碼回 401，成功回 accessToken 與 expiresAtUtc；會員資料 API 回傳 ID / email / roles；修改 JWT 簽章後回 401。

## 3. Refresh Token、HttpOnly Cookie、Rotation

```mermaid
sequenceDiagram
    participant Client
    participant Auth as AuthController
    participant T as TokenService
    participant DB as MySQL
    Client->>Auth: POST /api/auth/refresh + Cookie + CSRF header
    Auth->>T: RotateAsync(cookie)
    T->>DB: 查 TokenHash / 未撤銷 / 未到期
    T->>DB: 原子 UPDATE WHERE Id AND old hash
    alt 僅一請求更新成功
        T-->>Auth: 新 refresh 原文 + JWT
        Auth-->>Client: 200 JWT + 新 Set-Cookie
    else 舊 token 或已到期
        Auth-->>Client: 401
    end
```

Models/RefreshSession.cs 代表登入工作階段。TokenService 以 RandomNumberGenerator 生成 32 bytes 隨機 refresh，SHA-256 計算摘要，僅在 RefreshSessions 保存 TokenHash、UserId、ExpiresAtUtc、RevokedAtUtc。7 天為固定 session 期限，每次 refresh 產生新 token，保留同一 session ID。ExecuteUpdateAsync 同時比對舊 hash、期限及撤銷狀態，防止併發重複消耗。舊 token 重播會回 401；已消耗 token 不會自動撤銷後續 token，前端需序列化 refresh 請求。簽章有效的舊 access token 在未過期且 session 活躍期間仍有效。

AuthController.CookieSettings 設定 HttpOnly、SameSite=Strict、Path=/api/auth、Expires；非 Development 強制 Secure，本機 HTTP 開發才允許非 Secure。Cookie 原文不在 JSON 回應中。Token 回應設定 Cache-Control: no-store。Refresh cookie 不供一般記帳 API 驗證。

測試：scripts/test-auth-api.ps1 驗證 HttpOnly、Cookie Path、成功 rotate、舊 token 重播 401、缺少 Cookie 401。可用瀏覽器 Network/Storage 檢查 SameSite 與到期時間。本階段提供本機 HTTP 驗證，正式 HTTPS Cookie 需部署階段實測。

## 4. Authentication Middleware、Authorization、Claims、Role

```mermaid
sequenceDiagram
    participant Client
    participant Middleware as JwtBearer
    participant DB as MySQL
    participant Policy as Authorization
    participant API
    Client->>Middleware: Authorization Bearer JWT
    Middleware->>Middleware: 驗證 sig / iss / aud / lifetime
    Middleware->>DB: sid + sub session 尚有效？
    alt 無效
        Middleware-->>Client: 401
    else 有效
        Middleware->>Policy: ClaimsPrincipal
        alt 角色允許
            Policy->>API: 執行 Action
            API-->>Client: 200
        else 角色不足
            Policy-->>Client: 403
        end
    end
```

Program.cs 以 AddAuthentication().AddJwtBearer() 設定 HS256 白名單、issuer、audience、lifetime 與 ClockSkew=0，MapInboundClaims=false，RoleClaimType=role。OnTokenValidated 查詢 session 是否有效及屬於 sub。UseAuthentication 解析身分，UseAuthorization 根據 [Authorize] 決定是否能執行 endpoint。

Member、Admin 角色由啟動程序透過 RoleManager 初始化。預設會員為 Member，[Authorize(Roles = "Admin")] 保護 GET /api/auth/admin。無預設管理員帳密，管理員指派須由可信任的管理流程，現階段不提供可由一般使用者修改角色的 API。角色 claims 在每次登入及 refresh 發行時更新；未過期的舊 token 仍含原角色，需要立即撤銷時應撤銷該 session。

測試：無 Token 401、JWT 篡改 401、Member 呼叫 admin 403。Role 限制與資料所有權是分別的授權條件。

## 5. 記帳與分類所有權

```mermaid
sequenceDiagram
    participant A as Member A
    participant API as Categories/Transactions Controller
    participant DB as MySQL
    A->>API: GET /api/transactions/{id}
    API->>API: OwnerId = JWT sub
    API->>DB: WHERE id AND Category.UserId = OwnerId
    alt 是自己的資料
        DB-->>API: Entity
        API-->>A: 200
    else 無對應資料
        DB-->>API: no row
        API-->>A: 404
    end
```

CategoriesController.OwnedCategories 與 TransactionsController.OwnedTransactions 套用 JWT sub 篩選。分類建立時寫入 UserId，交易透過分類唯一繼承所有權，Create / Update 亦限定可引用自己分類。List、Detail、Update、Delete、Summary 都使用所有權條件。不存在與其他人的 ID 一律回 404，免洩漏資源存在。Categories 的唯一索引為 UserId, Type, Name，容許不同會員建立同名分類。Migration 的 UserId 可為 NULL，以保留 早期無所有者資料；這些舊資料不會向新會員暴露，日後需由合法管理流程指定所有者。

測試：兩組獨立測試會員互讀/改/刪回 404；引用 其他會員的分類回 400；清單與統計互相隔離。

## 6. 登出、過期及撤銷

```mermaid
sequenceDiagram
    participant Client
    participant Auth as AuthController
    participant DB as RefreshSessions
    Client->>Auth: POST /api/auth/logout + Cookie + CSRF header
    Auth->>DB: SET RevokedAtUtc = now WHERE current hash
    Auth-->>Client: 204 + expired cookie
    Client->>Auth: GET /api/auth/me + old JWT
    Auth->>DB: 檢查 session
    Auth-->>Client: 401
```

TokenService.RevokeAsync 使用目前 refresh hash 標記 session 撤銷。AuthController.Logout 清除同 Path / SameSite / Secure 屬性的 cookie。Access Token 即使尚未到期，Middleware 查詢 session 未撤銷條件也會拒絕。無 Cookie 的 logout 仍可清除瀏覽器 Cookie 並回 204。Token 過期獨立由 JWT lifetime 與 session ExpiresAtUtc 檢查。

測試：logout 後舊 JWT 及 refresh 失效，另一會員 session 仍可使用。需要測試真正到期時可在隔離環境設定 Auth__AccessMinutes=1 並等待期限，不能透過修改 JWT payload 假裝驗證時間行為。

## 7. CORS、CSRF、XSS 及前端規劃

```mermaid
sequenceDiagram
    participant B as Browser
    participant N as Same-origin Nginx
    participant API as Auth Controller
    B->>N: POST /api/auth/refresh + X-MoneyTrack-CSRF
    N->>API: cookie + custom header
    API->>API: require header and session
    API-->>B: fresh access JWT
    Note over B,API: 未授權跨來源腳本需 CORS preflight
```

CORS 是瀏覽器跨來源存取控制。現階段 frontend/nginx.conf 與 vite.config.ts 提供同來源 /api/ 代理，後端未開放任意 CORS origins。若未來部署分離網域，需明確允許可信任 origins、credentials 與 required headers，禁止 wildcard 搭配 cookie。

CSRF 是攻擊網站利用瀏覽器自動帶上 Cookie。AuthController.HasCsrfHeader 要求 X-MoneyTrack-CSRF: 1，套用 register/login/refresh/logout；跨來源自訂 Header 需要 preflight，且 SameSite Strict 限制跨站 Cookie。一般資料 API 僅接受 Authorization Header。缺少 Header 測試回 400。若未來更改 CORS、SameSite 或同站多子網域拓樸，必須重新評估 CSRF。

XSS 是攻擊者在受害網站執行 JavaScript，HttpOnly 限制直接讀取 Cookie，但有 XSS 時仍可能代替使用者呼叫 API。後續 Vue 原則避免 v-html 未信任內容、不要把 access token 存 localStorage、使用 CSP 與依賴安全更新。

### Router Guard / Axios Interceptor

```mermaid
sequenceDiagram
    participant R as Vue Router Guard
    participant S as Pinia Auth Store
    participant X as Axios Interceptor
    participant API
    R->>S: 檢查登入狀態
    S->>X: memory access token 或 refresh
    X->>API: Authorization Bearer
    alt 401 且允許重試
        X->>API: POST refresh + CSRF header
        API-->>X: access token
        X->>API: 單次重試原請求
    else refresh 失敗
        X->>S: 清除登入狀態
        S-->>R: 導向登入
    end
```

前端包含前端 Auth Store、Router Guard 及 Axios Interceptor。前端設計使用記憶體 Access Token、refresh Cookie、single-flight refresh，避免 refresh 無限重試與重複 consume，403 不應自動 refresh。Guard 只控制 UI 導航，API 仍驗證每次請求。Playwright 測試覆蓋前端流程，HTTP 整合測試腳本 覆蓋後端契約。

## 8. 本機測試

```powershell
docker compose up --build -d --wait
./scripts/test-auth-api.ps1
./scripts/test-ledger-api.ps1
./scripts/smoke-test.ps1
```

[API 文件](API.md) 記錄 endpoint 及 payload。參考 [JWT bearer 驗證](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0) 與 [Identity 設定](https://learn.microsoft.com/aspnet/core/security/authentication/identity-configuration?view=aspnetcore-10.0)。


## 9. 補充安全驗證

執行 scripts/test-auth-security.ps1（需本機 Docker 及 .env）。在專用隨機會員上建立正確簽章但已過期的 JWT、暫時授予 Admin 再移除、令其 Refresh Session 到期及驗證 Identity 鎖定，均已通過。結束時只刪除本次建立的獨立會員，不改動其他會員資料。正式 HTTPS Cookie 與跨來源部署須待部署階段驗證。

## 前端驗證

實際路由守衛在 frontend/src/router.ts；Pinia 會員狀態位於 frontend/src/stores/auth.ts；Axios interceptor 位於 frontend/src/api/http.ts，generated SDK 位於 frontend/src/api/generated。Access Token 只在記憶體，reload 時透過 Refresh Cookie 恢復，refreshPromise 合併併發更新且每個 401 只重試一次。Auth Client 獨立，防止刷新遞迴；403 保留權限錯誤。Logout 等待進行中的刷新並呼叫後端撤銷 session。


## 訪客驗證與語系

會員密碼最短已從 12 調整為 8 字元，其餘複雜度維持。訪客使用獨立 moneytrack_guest Cookie，固定會員資料不與訪客混合，註冊新會員時則移轉訪客資料及偏好。詳細流程見 [訪客與語系](GUEST_LOCALIZATION.md)。
