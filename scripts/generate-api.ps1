param([switch]$SkipApiBuild)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    if (-not $SkipApiBuild) {
        docker compose up --build -d --wait api
        if ($LASTEXITCODE -ne 0) { throw 'API build failed' }
    }
    Push-Location frontend
    try {
        npm ci
        if ($LASTEXITCODE -ne 0) { throw 'npm ci failed' }
        npm run gen:api
        if ($LASTEXITCODE -ne 0) { throw 'API code generation failed' }
        npm run build
        if ($LASTEXITCODE -ne 0) { throw 'Frontend compatibility check failed' }
    } finally { Pop-Location }
} finally { Pop-Location }
