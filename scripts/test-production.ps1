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
    Check ((Call '/swagger/index.html').StatusCode -eq 404) 'Unproxied Swagger route disabled in Production'
    Check ((Call '/api/swagger/index.html').StatusCode -eq 403) 'Direct Swagger access rejected'
    Check ((Call '/api/openapi/public.json').StatusCode -eq 403) 'Direct OpenAPI access rejected'
    $a = @{'X-MoneyTrack-Origin'=$origin;'X-MoneyTrack-Client-IP'='192.0.2.1';'X-MoneyTrack-CSRF'='1'}
    $b = @{'X-MoneyTrack-Origin'=$origin;'X-MoneyTrack-Client-IP'='192.0.2.2';'X-MoneyTrack-CSRF'='1'}
    $swagger = Call '/api/swagger/index.html' GET $a
    Check ($swagger.StatusCode -eq 200 -and $swagger.Content -match 'Swagger UI') 'Public Swagger UI available through trusted proxy'
    Check ((Call '/api/swagger/swagger-ui-bundle.js' GET $a).StatusCode -eq 200) 'Swagger assets available through trusted proxy'
    $openApi = Call '/api/openapi/public.json' GET $a
    $document = $openApi.Content | ConvertFrom-Json -AsHashtable
    Check ($openApi.StatusCode -eq 200 -and $document.servers[0].url -eq '/' -and $document.paths['/api/sandbox/transactions'].post.security[0].Contains('Bearer')) 'OpenAPI advertises same-origin authenticated sandbox requests'
    Check (@($document.paths.Keys | Where-Object { $_ -notlike '/api/sandbox/*' }).Count -eq 0) 'Public documentation includes sandbox endpoints only'
    Check ((Call '/api/sandbox/categories' GET $a).StatusCode -eq 401) 'Sandbox requires its own token'
    Check ((Call '/api/categories' GET $a).StatusCode -eq 401) 'Swagger exposure preserves API authentication'
    $aGuest = Call '/api/auth/session' POST $a
    $bGuest = Call '/api/auth/guest' POST $b
    Check ($aGuest.StatusCode -eq 200 -and $bGuest.StatusCode -eq 200) 'Independent demo guests created'
    Check (($aGuest.Headers['Set-Cookie'] -join ';') -match '(?i)secure' -and ($aGuest.Headers['Set-Cookie'] -join ';') -match '(?i)httponly') 'Secure HttpOnly guest cookie'
    $initial = ($aGuest.Content | ConvertFrom-Json).initialLedger
    Check ($null -ne $initial -and $initial.categories.Count -eq 15 -and $initial.page.items.Count -eq 0 -and $initial.summary.balance -eq 0) 'New guest response confirms committed categories and empty transaction history'
    $a.Authorization = 'Bearer ' + ($aGuest.Content | ConvertFrom-Json).accessToken
    $b.Authorization = 'Bearer ' + ($bGuest.Content | ConvertFrom-Json).accessToken
    Check ((Call '/api/sandbox/categories' GET $a).StatusCode -eq 401) 'Live account token cannot access sandbox'
    $sandboxHeaders = @{'X-MoneyTrack-Origin'=$origin;'X-MoneyTrack-Client-IP'='192.0.2.4';'Cookie'='moneytrack_guest=unrelated'}
    $sandboxA = Call '/api/sandbox/session' POST $sandboxHeaders
    $sandboxB = Call '/api/sandbox/session' POST $sandboxHeaders
    Check ($sandboxA.StatusCode -eq 200 -and $sandboxB.StatusCode -eq 200 -and !$sandboxA.Headers.ContainsKey('Set-Cookie')) 'Sandbox sessions issue no application cookies'
    $sandboxHeaders.Authorization = 'Bearer ' + ($sandboxA.Content | ConvertFrom-Json).accessToken
    $sandboxOther = $sandboxHeaders.Clone()
    $sandboxOther.Authorization = 'Bearer ' + ($sandboxB.Content | ConvertFrom-Json).accessToken
    Check ((Call '/api/categories' GET $sandboxHeaders).StatusCode -eq 401) 'Sandbox token cannot access live API'
    $sandboxCategory = Call '/api/sandbox/categories' POST $sandboxHeaders @{name='Sandbox food';type='Expense';icon='restaurant'}
    Check ($sandboxCategory.StatusCode -eq 201) 'Sandbox category create'
    $sandboxCategoryId = ($sandboxCategory.Content | ConvertFrom-Json).id
    $sandboxRow = Call '/api/sandbox/transactions' POST $sandboxHeaders @{categoryId=$sandboxCategoryId;amount=10;date='2027-01-01'}
    Check ($sandboxRow.StatusCode -eq 201) 'Sandbox transaction create'
    $sandboxRowId = ($sandboxRow.Content | ConvertFrom-Json).id
    Check ((Call "/api/sandbox/transactions/$sandboxRowId" GET $sandboxOther).StatusCode -eq 404) 'Sandbox sessions cannot access each other'
    Check ((Call "/api/sandbox/transactions/$sandboxRowId" PUT $sandboxHeaders @{categoryId=$sandboxCategoryId;amount=30;date='2027-01-01'}).StatusCode -eq 200) 'Sandbox transaction update'
    Check (((Call '/api/sandbox/transactions/summary' GET $sandboxHeaders).Content | ConvertFrom-Json).expense -eq 30) 'Sandbox summary reflects sandbox data'
    Check ((Call "/api/sandbox/categories/$sandboxCategoryId" DELETE $sandboxHeaders).StatusCode -eq 409) 'Sandbox preserves category reference constraints'
    Check ((Call "/api/sandbox/transactions/$sandboxRowId" DELETE $sandboxHeaders).StatusCode -eq 204) 'Sandbox transaction delete'
    Check ((Call "/api/sandbox/categories/$sandboxCategoryId" DELETE $sandboxHeaders).StatusCode -eq 204) 'Sandbox category delete'
    $aRows = (Call '/api/transactions' GET $a).Content | ConvertFrom-Json
    $bRows = (Call '/api/transactions' GET $b).Content | ConvertFrom-Json
    Check ($aRows.Count -eq 0 -and $bRows.Count -eq 0) 'New visitors start with empty ledgers'
    $aCategory = (Call '/api/categories' POST $a @{name='Visitor A';type='Expense';icon='restaurant'}).Content | ConvertFrom-Json
    $bCategory = (Call '/api/categories' POST $b @{name='Visitor B';type='Expense';icon='restaurant'}).Content | ConvertFrom-Json
    $aRow = (Call '/api/transactions' POST $a @{categoryId=$aCategory.id;amount=10;date='2026-12-27'}).Content | ConvertFrom-Json
    $bRow = (Call '/api/transactions' POST $b @{categoryId=$bCategory.id;amount=20;date='2026-12-27'}).Content | ConvertFrom-Json
    Check ((Call "/api/transactions/$($bRow.id)" GET $a).StatusCode -eq 404) 'Guests cannot access each other'
    $dashboard = (Call '/api/transactions/dashboard' GET $a).Content | ConvertFrom-Json
    Check ($dashboard.page.items.Count -eq 1 -and $dashboard.page.items[0].id -eq $aRow.id -and $dashboard.summary.expense -eq 10 -and $dashboard.categories.Count -eq 16) 'Dashboard returns only owned categories, page and summary'
    Check ((Call "/api/transactions/$($aRow.id)" DELETE $a).StatusCode -eq 204) 'Visitor can delete their own transaction'
    Check ((Call '/api/demo/reset' POST $a).StatusCode -eq 404) 'Removed reset endpoint is unavailable'
    $memberHeaders = @{'X-MoneyTrack-Origin'=$origin;'X-MoneyTrack-Client-IP'='192.0.2.3';'X-MoneyTrack-CSRF'='1'}
    $account = @{email=('demo-check-'+[Guid]::NewGuid().ToString('N')+'@example.invalid');password=('Test!aA1-'+[Guid]::NewGuid().ToString('N'))}
    Check ((Call '/api/auth/register' POST $memberHeaders $account).StatusCode -eq 201) 'Synthetic member registration'
    $memberLogin = Call '/api/auth/login' POST $memberHeaders $account
    $memberHeaders.Authorization = 'Bearer ' + ($memberLogin.Content | ConvertFrom-Json).accessToken
    Check ((Call '/api/demo/reset' POST $memberHeaders).StatusCode -eq 404) 'Removed reset endpoint unavailable to members'
    $rateHeaders = $a.Clone()
    $rateHeaders.Remove('X-MoneyTrack-CSRF')
    $limit = 0
    for ($i=0; $i -lt 12; $i++) { if ((Call '/api/auth/session' POST $rateHeaders).StatusCode -eq 429) { $limit++ } }
    Check ($limit -gt 0) 'Public abuse throttling returns 429'
} catch {
    docker @compose logs api --tail=30
    throw
} finally {
    docker @compose down
    Remove-Item -LiteralPath $envFile -Force
    Pop-Location
}


