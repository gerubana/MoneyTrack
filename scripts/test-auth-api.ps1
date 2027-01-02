param([string]$ApiBase = 'http://127.0.0.1:9000')
$ErrorActionPreference = 'Stop'
Import-Module Microsoft.PowerShell.Utility
$run = [Guid]::NewGuid().ToString('N')
$password = 'Test-' + [Guid]::NewGuid().ToString('N') + '!aA1'
$emailA = "phase03-a-$run@example.invalid"
$emailB = "phase03-b-$run@example.invalid"
$cookieA = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$cookieB = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$emptyCookie = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$checks = 0
$categoryId = $null
$categoryB = $null
$transactionId = $null
$tokenA = $null
$tokenB = $null

function Request($method, $path, $expected, $payload = $null, $token = $null, $session = $null, $csrf = $true) {
    $headers = @{}
    if ($csrf) { $headers['X-MoneyTrack-CSRF'] = '1' } elseif ($session) { $null = $session.Headers.Remove('X-MoneyTrack-CSRF') }
    if ($token) { $headers.Authorization = "Bearer $token" }
    $args = @{ Uri = "$ApiBase$path"; Method = $method; UseBasicParsing = $true; TimeoutSec = 20; Headers = $headers }
    if ($session) { $args.WebSession = $session }
    if ($null -ne $payload) { $args.ContentType = 'application/json'; $args.Body = $payload | ConvertTo-Json -Compress }
    try {
        $response = Invoke-WebRequest @args
        $status = [int]$response.StatusCode
    } catch {
        if ($null -eq $_.Exception.Response) { throw }
        $status = [int]$_.Exception.Response.StatusCode
        if ($status -ne $expected) { throw "Expected $expected but got $status from $method $path" }
        return
    }
    if ($status -ne $expected) { throw "Expected $expected but got $status from $method $path" }
    if ($response.Content -and $response.Headers['Content-Type'] -match 'json') { foreach ($item in (ConvertFrom-Json $response.Content)) { $item } }
}
function Pass($message) { $script:checks++; Write-Output "PASS: $message" }
function Assert($condition, $message) { if (!$condition) { throw "FAIL: $message" }; Pass $message }

try {
    Request GET '/api/categories' 401
    Request GET '/api/transactions' 401
    Pass 'Unauthenticated ledger access denied'
    $policy = Request GET '/api/auth/password-policy' 200
    Assert ($policy.minimumLength -eq 8 -and $policy.maximumLength -eq 128 -and $policy.requireUppercase -and $policy.requireLowercase -and $policy.requireDigit -and $policy.requireNonAlphanumeric -and $policy.requiredUniqueChars -eq 1) 'Password policy matches the configured Identity rules'
    Request POST '/api/auth/register' 400 @{email=$emailA;password=$password} $null $null $false
    Request POST '/api/auth/register' 400 @{email=$emailA;password='weak'}
    foreach ($invalidPassword in @('lowercase123!', 'UPPERCASE123!', 'LettersOnly!', 'Letters1234')) {
        Request POST '/api/auth/register' 400 @{email=$emailA;password=$invalidPassword}
    }
    Pass 'Identity rejects each missing password character class'
    foreach ($invalidEmail in @('test@gmai', 'person@@example.com', 'person@example..com', 'person@-example.com')) {
        Request POST '/api/auth/register' 400 @{email=$invalidEmail;password=$password}
        Request POST '/api/auth/login' 400 @{email=$invalidEmail;password=$password}
    }
    Pass 'Registration and login reject malformed email addresses'
    $a = Request POST '/api/auth/register' 201 @{email=$emailA;password=$password}
    $b = Request POST '/api/auth/register' 201 @{email=$emailB;password=$password}
    Assert ($a.roles -contains 'Member' -and $a.id -ne $b.id) 'Registration and default role'
    Request POST '/api/auth/register' 409 @{email=$emailA;password=$password}
    Pass 'Duplicate email rejected'
    Request POST '/api/auth/login' 401 @{email=$emailA;password='wrong'}
    Request POST '/api/auth/login' 400 @{email=$emailA;password=$password} $null $null $false
    Pass 'Wrong password and missing CSRF header rejected'
    $loginA = Request POST '/api/auth/login' 200 @{email=$emailA;password=$password} $null $cookieA
    $loginB = Request POST '/api/auth/login' 200 @{email=$emailB;password=$password} $null $cookieB
    $tokenA = $loginA.accessToken
    $tokenB = $loginB.accessToken
    $refreshUri = [Uri]"$ApiBase/api/auth/refresh"
    $old = $cookieA.Cookies.GetCookies($refreshUri)['moneytrack_refresh']
    Assert ($old.HttpOnly -and $old.Path -eq '/api/auth' -and $null -ne $tokenA) 'JWT access and HttpOnly refresh cookie'
    $me = Request GET '/api/auth/me' 200 $null $tokenA
    Assert ($me.id -eq $a.id -and $me.roles -contains 'Member') 'Claims and profile'
    Request GET '/api/auth/admin' 403 $null $tokenA
    Pass 'Member blocked by admin role policy'
    $parts = $tokenA.Split('.')
    $first = if ($parts[2][0] -eq 'A') {'B'} else {'A'}
    $parts[2] = $first + $parts[2].Substring(1)
    Request GET '/api/auth/me' 401 $null ($parts -join '.')
    Pass 'Tampered JWT rejected'
    $cat = Request POST '/api/categories' 201 @{name="phase03-$run";type='Expense'} $tokenA
    $categoryId = $cat.id
    $catB = Request POST '/api/categories' 201 @{name="phase03-$run";type='Expense'} $tokenB
    $categoryB = $catB.id
    Assert ($categoryId -ne $categoryB) 'Same category name allowed for independent users'
    $entry = Request POST '/api/transactions' 201 @{categoryId=$categoryId;amount=15.25;date='2026-12-27';note='phase03'} $tokenA
    $transactionId = $entry.id
    $aList = @(Request GET '/api/categories' 200 $null $tokenA)
    $bList = @(Request GET '/api/categories' 200 $null $tokenB)
    Assert ($aList.id -contains $categoryId -and $aList.id -notcontains $categoryB -and $bList.id -notcontains $categoryId) 'Category lists isolated'
    Request GET "/api/categories/$categoryId" 404 $null $tokenB
    Request PUT "/api/categories/$categoryId" 404 @{name='forbidden';type='Expense'} $tokenB
    Request DELETE "/api/categories/$categoryId" 404 $null $tokenB
    Pass 'Other member category read/update/delete denied'
    Request GET "/api/transactions/$transactionId" 404 $null $tokenB
    Request PUT "/api/transactions/$transactionId" 404 @{categoryId=$categoryB;amount=1;date='2026-12-27'} $tokenB
    Request DELETE "/api/transactions/$transactionId" 404 $null $tokenB
    Request POST '/api/transactions' 400 @{categoryId=$categoryId;amount=1;date='2026-12-27'} $tokenB
    Request PUT "/api/transactions/$transactionId" 400 @{categoryId=$categoryB;amount=1;date='2026-12-27'} $tokenA
    Pass 'Transaction access and cross-owner category reference denied'
    $summaryA = Request GET '/api/transactions/summary' 200 $null $tokenA
    $summaryB = Request GET '/api/transactions/summary' 200 $null $tokenB
    $bEntries = @(Request GET '/api/transactions' 200 $null $tokenB | Where-Object { $null -ne $_ })
    Assert ($summaryA.expense -eq 15.25 -and $summaryB.expense -eq 0 -and $bEntries.Count -eq 0) 'Transaction lists and totals isolated'
    Request POST '/api/auth/refresh' 400 $null $null $cookieA $false
    Request POST '/api/auth/refresh' 401 $null $null $emptyCookie
    Pass 'Refresh requires cookie and CSRF header'
    $replay = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
    $replay.Cookies.Add($refreshUri, [System.Net.Cookie]::new('moneytrack_refresh', $old.Value, '/api/auth'))
    $next = Request POST '/api/auth/refresh' 200 $null $null $cookieA
    $newRefresh = $cookieA.Cookies.GetCookies($refreshUri)['moneytrack_refresh']
    Assert ($newRefresh.Value -ne $old.Value -and $next.accessToken -ne $tokenA) 'Refresh rotation issues new tokens'
    Request POST '/api/auth/refresh' 401 $null $null $replay
    Pass 'Consumed refresh token cannot be replayed'
    $tokenA = $next.accessToken
    Request GET '/api/auth/me' 200 $null $tokenA | Out-Null
    Request DELETE "/api/transactions/$transactionId" 204 $null $tokenA
    $transactionId = $null
    Request DELETE "/api/categories/$categoryId" 204 $null $tokenA
    $categoryId = $null
    Request DELETE "/api/categories/$categoryB" 204 $null $tokenB
    $categoryB = $null
    Request POST '/api/auth/logout' 400 $null $null $cookieA $false
    Request POST '/api/auth/logout' 204 $null $null $cookieA
    Request GET '/api/auth/me' 401 $null $tokenA
    Request POST '/api/auth/refresh' 401 $null $null $cookieA
    Pass 'Logout revokes session and clears cookie'
    Request GET '/api/auth/me' 200 $null $tokenB | Out-Null
    Pass 'Independent session remains authorized'
}
finally {
    if ($transactionId -and $tokenA) { Request DELETE "/api/transactions/$transactionId" 204 $null $tokenA }
    if ($categoryId -and $tokenA) { Request DELETE "/api/categories/$categoryId" 204 $null $tokenA }
    if ($categoryB -and $tokenB) { Request DELETE "/api/categories/$categoryB" 204 $null $tokenB }
    if ($tokenA) { Request POST '/api/auth/logout' 204 $null $null $cookieA }
    if ($tokenB) { Request POST '/api/auth/logout' 204 $null $null $cookieB }
}
Write-Output "PASS: $checks Phase 03 integration checks. Synthetic users retained for inspection; ledger test rows removed."

