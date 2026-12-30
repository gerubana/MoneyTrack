param(
    [string]$ApiBase = 'http://localhost:8080',
    [string]$WebBase = 'http://localhost:9000'
)
$ErrorActionPreference = 'Stop'

$health = Invoke-WebRequest -UseBasicParsing "$ApiBase/health"
if ($health.StatusCode -ne 200 -or $health.Content -ne 'Healthy') {
    throw 'API health check failed'
}
foreach ($base in @($ApiBase, $WebBase)) {
    $status = Invoke-RestMethod "$base/api/status"
    if ($status.service -ne 'MoneyTrack' -or $status.status -ne 'ready') {
        throw "Unexpected API response from $base"
    }
}
$page = Invoke-WebRequest -UseBasicParsing "$WebBase/"
if ($page.StatusCode -ne 200 -or $page.Content -notmatch 'MoneyTrack') {
    throw 'Frontend index check failed'
}
Write-Output 'PASS: API health, direct API, frontend proxy and frontend index.'

