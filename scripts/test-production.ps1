param([int]$Port = 18080)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
$project = 'moneytrack-prod-check-' + [Guid]::NewGuid().ToString('N').Substring(0, 8)
$envFile = Join-Path $root ".env.$project"
$origin = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$jwt = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$config = @(
    'MYSQL_DATABASE=moneytrack', 'MYSQL_USER=moneytrack',
    ('MYSQL_PASSWORD=' + [Guid]::NewGuid().ToString('N')),
    ('MYSQL_ROOT_PASSWORD=' + [Guid]::NewGuid().ToString('N')),
    "JWT_SIGNING_KEY=$jwt", "PUBLIC_API_ORIGIN_KEY=$origin",
    "MONEYTRACK_API_IMAGE=${project}:test", "PROD_TEST_PORT=$Port", 'COMPOSE_PROFILES='
)
Set-Content -LiteralPath $envFile -Value $config -Encoding ascii
$compose = @('compose','-p',$project,'--env-file',$envFile,'-f','compose.production.yaml','-f','deploy/compose.verify.yaml')
$base = "http://127.0.0.1:$Port"
function Check($condition, $message) { if (!$condition) { throw "FAIL: $message" }; Write-Output "PASS: $message" }
function Call($path, $method = 'GET', $headers = @{}, $body = $null) {
    $arguments = @{Uri="$base$path"; Method=$method;Headers=$headers;SkipHttpErrorCheck=$true;TimeoutSec=20}
    if ($null -ne $body) { $arguments.Body = ($body | ConvertTo-Json -Compress); $arguments.ContentType = 'application/json' }
    Invoke-WebRequest @arguments
}
try {
    docker @compose config --quiet
    if ($LASTEXITCODE -ne 0) { throw 'Compose configuration invalid' }
    docker @compose up --build -d --wait api
    if ($LASTEXITCODE -ne 0) { throw 'Production build failed' }
    Check ((Call '/health').StatusCode -eq 200) 'Production DB and API healthy'
    Check ((Call '/api/status').StatusCode -eq 403) 'Direct API access rejected'
    Check ((Call '/swagger/index.html').StatusCode -eq 404) 'Swagger disabled in Production'
    $a = @{'X-MoneyTrack-Origin'=$origin;'X-MoneyTrack-Client-IP'='192.0.2.1';'X-MoneyTrack-CSRF'='1'}
    $b = @{'X-MoneyTrack-Origin'=$origin;'X-MoneyTrack-Client-IP'='192.0.2.2';'X-MoneyTrack-CSRF'='1'}
    $aGuest = Call '/api/auth/guest' POST $a
    $bGuest = Call '/api/auth/guest' POST $b
    Check ($aGuest.StatusCode -eq 200 -and $bGuest.StatusCode -eq 200) 'Independent demo guests created'
    Check (($aGuest.Headers['Set-Cookie'] -join ';') -match '(?i)secure' -and ($aGuest.Headers['Set-Cookie'] -join ';') -match '(?i)httponly') 'Secure HttpOnly guest cookie'
    $a.Authorization = 'Bearer ' + ($aGuest.Content | ConvertFrom-Json).accessToken
    $b.Authorization = 'Bearer ' + ($bGuest.Content | ConvertFrom-Json).accessToken
    $aRows = (Call '/api/transactions' GET $a).Content | ConvertFrom-Json
    $bRows = (Call '/api/transactions' GET $b).Content | ConvertFrom-Json
    Check ($aRows.Count -eq 3 -and $bRows.Count -eq 3) 'Each visitor receives three sample transactions'
    Check ((Call "/api/transactions/$($bRows[0].id)" GET $a).StatusCode -eq 404) 'Guests cannot access each other'
    Check ((Call "/api/transactions/$($aRows[0].id)" DELETE $a).StatusCode -eq 204) 'Guest can edit own book'
    $reset = Call '/api/demo/reset' POST $a
    Check ($reset.StatusCode -eq 204) "Guest reset endpoint ($($reset.StatusCode))"
    Check ((((Call '/api/transactions' GET $a).Content | ConvertFrom-Json).Count -eq 3) -and (((Call '/api/transactions' GET $b).Content | ConvertFrom-Json)[0].id -eq $bRows[0].id)) 'Reset restores own samples and preserves other guest'
    $memberHeaders = @{'X-MoneyTrack-Origin'=$origin;'X-MoneyTrack-Client-IP'='192.0.2.3';'X-MoneyTrack-CSRF'='1'}
    $account = @{email=('demo-check-'+[Guid]::NewGuid().ToString('N')+'@example.invalid');password=('Test!aA1-'+[Guid]::NewGuid().ToString('N'))}
    Check ((Call '/api/auth/register' POST $memberHeaders $account).StatusCode -eq 201) 'Synthetic member registration'
    $memberLogin = Call '/api/auth/login' POST $memberHeaders $account
    $memberHeaders.Authorization = 'Bearer ' + ($memberLogin.Content | ConvertFrom-Json).accessToken
    Check ((Call '/api/demo/reset' POST $memberHeaders).StatusCode -eq 403) 'Member cannot use guest reset'
    $limit = 0
    for ($i=0; $i -lt 12; $i++) { if ((Call '/api/demo/reset' POST $a).StatusCode -eq 429) { $limit++ } }
    Check ($limit -gt 0) 'Public abuse throttling returns 429'
} catch {
    docker @compose logs api --tail=30
    throw
} finally {
    docker @compose down
    Remove-Item -LiteralPath $envFile -Force
    Pop-Location
}


