param([string]$ApiBase = 'http://127.0.0.1:8080')
$ErrorActionPreference = 'Stop'
Import-Module Microsoft.PowerShell.Utility
$categoryIds = [System.Collections.Generic.List[int]]::new()
$transactionIds = [System.Collections.Generic.List[int]]::new()
$token = [Guid]::NewGuid().ToString('N')
$day = '2026-12-27'
$checks = 0
$headers = @{ 'X-MoneyTrack-CSRF' = '1' }
$session = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$email = "phase02-regression-$token@example.invalid"
$password = 'Test-' + [Guid]::NewGuid().ToString('N') + '!aA1'
$account = @{ email = $email; password = $password } | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri "$ApiBase/api/auth/register" -Headers $headers -ContentType 'application/json' -Body $account | Out-Null
$login = Invoke-RestMethod -Method Post -Uri "$ApiBase/api/auth/login" -Headers $headers -ContentType 'application/json' -Body $account -WebSession $session
$headers.Authorization = "Bearer $($login.accessToken)"

function Request($method, $path, $expected, $payload = $null) {
    $options = @{
        Uri = "$ApiBase$path"
        Method = $method
        UseBasicParsing = $true
        TimeoutSec = 20
        Headers = $headers
    }
    if ($null -ne $payload) {
        $options.ContentType = 'application/json'
        $options.Body = $payload | ConvertTo-Json -Compress
    }
    try {
        $response = Invoke-WebRequest @options
        $code = [int]$response.StatusCode
    } catch {
        if ($null -eq $_.Exception.Response) { throw }
        $code = [int]$_.Exception.Response.StatusCode
        if ($code -ne $expected) { throw }
        return
    }
    if ($code -ne $expected) { throw "$method $path expected $expected, got $code" }
    if ($response.Content -and $response.Headers['Content-Type'] -match 'json') {
        foreach ($item in (ConvertFrom-Json $response.Content)) { $item }
    }
}

function Check($condition, $message) {
    if (-not $condition) { throw "FAIL: $message" }
    $script:checks++
    Write-Output "PASS: $message"
}

try {
    Request GET '/health' 200
    Check $true 'Database health endpoint'
    $baseline = Request GET "/api/transactions/summary?from=$day&to=$day" 200
    $income = Request POST '/api/categories' 201 @{ name = "test-income-$token"; type = 'Income' }
    $categoryIds.Add($income.id)
    $expense = Request POST '/api/categories' 201 @{ name = "test-expense-$token"; type = 'Expense' }
    $categoryIds.Add($expense.id)
    Check ($income.type -eq 'Income' -and $expense.type -eq 'Expense') 'Category create'
    $list = @(Request GET '/api/categories' 200)
    Check ($list.id -contains $income.id -and $list.id -contains $expense.id) 'Category list'
    $found = Request GET "/api/categories/$($expense.id)" 200
    Check ($found.id -eq $expense.id) 'Category detail'
    $renamed = Request PUT "/api/categories/$($expense.id)" 200 @{ name = "test-renamed-$token"; type = 'Expense' }
    Check ($renamed.name -eq "test-renamed-$token") 'Category rename'
    Request POST '/api/categories' 409 @{ name = $renamed.name; type = 'Expense' }
    Request POST '/api/categories' 400 @{ name = ' '; type = 'Expense' }
    Request POST '/api/categories' 400 @{ name = 'invalid'; type = 'Unknown' }
    Request PUT "/api/categories/$($expense.id)" 409 @{ name = $renamed.name; type = 'Income' }
    Check $true 'Category validation and conflicts'

    $credit = Request POST '/api/transactions' 201 @{ categoryId = $income.id; amount = 1000.25; date = $day; note = 'test income' }
    $transactionIds.Add($credit.id)
    $debit = Request POST '/api/transactions' 201 @{ categoryId = $expense.id; amount = 150.10; date = $day; note = 'test expense' }
    $transactionIds.Add($debit.id)
    Check ($credit.amount -eq 1000.25 -and $debit.type -eq 'Expense') 'Transaction create'
    $detail = Request GET "/api/transactions/$($debit.id)" 200
    Check ($detail.id -eq $debit.id -and $detail.categoryId -eq $expense.id) 'Transaction detail'
    $filtered = @(Request GET "/api/transactions?from=$day&to=$day&type=Expense&categoryId=$($expense.id)" 200)
    Check ($filtered.Count -eq 1 -and $filtered[0].id -eq $debit.id) 'Combined filters'
    $empty = @(Request GET "/api/transactions?from=2026-12-26&to=2026-12-26&categoryId=$($expense.id)" 200 | Where-Object { $null -ne $_ })
    Check ($empty.Count -eq 0) 'Date filter excludes other dates'
    $total = Request GET "/api/transactions/summary?from=$day&to=$day" 200
    Check ([decimal]$total.income -eq ([decimal]$baseline.income + 1000.25) -and [decimal]$total.expense -eq ([decimal]$baseline.expense + 150.10) -and [decimal]$total.balance -eq ([decimal]$baseline.balance + 850.15)) 'Income, expense, balance'
    $categoryTotal = Request GET "/api/transactions/summary?categoryId=$($expense.id)&type=Expense" 200
    Check ($categoryTotal.income -eq 0 -and [decimal]$categoryTotal.expense -eq 150.10) 'Filtered summary'
    $overview = Request GET "/api/transactions/dashboard?from=$day&to=$day&size=1" 200
    Check ($overview.page.hasMore -and $overview.page.items.Count -eq 1 -and $overview.summary.income -eq $total.income -and $overview.summary.expense -eq $total.expense) 'Dashboard totals cover all matching records across pages'
    $complete = Request GET "/api/transactions/dashboard?from=$day&to=$day&size=100" 200
    Check (-not $complete.page.hasMore -and $complete.summary.income -eq $total.income -and $complete.summary.expense -eq $total.expense) 'Dashboard totals match complete page'
    $updated = Request PUT "/api/transactions/$($debit.id)" 200 @{ categoryId = $expense.id; amount = 200.50; date = $day; note = 'updated' }
    Check ([decimal]$updated.amount -eq 200.50 -and $updated.note -eq 'updated') 'Transaction update'
    Request POST '/api/transactions' 400 @{ categoryId = $expense.id; amount = 0; date = $day }
    Request POST '/api/transactions' 400 @{ categoryId = $expense.id; amount = 1.234; date = $day }
    Request POST '/api/transactions' 400 @{ categoryId = 2147483647; amount = 20; date = $day }
    Request POST '/api/transactions' 400 @{ categoryId = $expense.id; amount = 20; date = 'invalid' }
    Request GET '/api/transactions?from=2026-12-28&to=2026-12-27' 400
    Request GET '/api/transactions?type=Unknown' 400
    Check $true 'Invalid transaction and filters return 400'
    Request DELETE "/api/categories/$($expense.id)" 409
    Check $true 'Foreign key prevents deleting used category'
    Request DELETE "/api/transactions/$($debit.id)" 204
    $null = $transactionIds.Remove($debit.id)
    Request GET "/api/transactions/$($debit.id)" 404
    Request DELETE "/api/transactions/$($debit.id)" 404
    Check $true 'Transaction deleted and missing returns 404'
    Request DELETE "/api/categories/$($expense.id)" 204
    $null = $categoryIds.Remove($expense.id)
    Request GET "/api/categories/$($expense.id)" 404
    Check $true 'Category deleted and missing returns 404'
}
finally {
    foreach ($id in $transactionIds) { Request DELETE "/api/transactions/$id" 204 }
    foreach ($id in $categoryIds) { Request DELETE "/api/categories/$id" 204 }
    Invoke-RestMethod -Method Post -Uri "$ApiBase/api/auth/logout" -Headers $headers -WebSession $session | Out-Null
}
Write-Output "PASS: $checks Phase 02 integration checks. Test records removed."

