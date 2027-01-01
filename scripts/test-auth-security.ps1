param([string]$ApiBase = 'http://127.0.0.1:8080')
$ErrorActionPreference = 'Stop'
Import-Module Microsoft.PowerShell.Utility
$run = [Guid]::NewGuid().ToString('N')
$email = "phase03-security-$run@example.invalid"
$password = 'Test-' + [Guid]::NewGuid().ToString('N') + '!aA1'
$headers = @{ 'X-MoneyTrack-CSRF' = '1' }
$session = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
$account = @{email=$email;password=$password} | ConvertTo-Json
$user = Invoke-RestMethod "$ApiBase/api/auth/register" -Method Post -Headers $headers -Body $account -ContentType 'application/json'
$id = [Guid]::Parse($user.id).ToString()
function ExecuteSql([string]$sql) {
    $sql | docker compose exec -T db sh -c 'MYSQL_PWD="$MYSQL_PASSWORD" mysql -N -u "$MYSQL_USER" "$MYSQL_DATABASE"'
    if ($LASTEXITCODE -ne 0) { throw 'SQL test operation failed' }
}
function Status($method, $path, $expected, $token = $null, $webSession = $null, $body = $null) {
    $h = @{ 'X-MoneyTrack-CSRF' = '1' }
    if ($token) { $h.Authorization = "Bearer $token" }
    $args = @{Uri="$ApiBase$path";Method=$method;Headers=$h;UseBasicParsing=$true;TimeoutSec=20}
    if ($webSession) { $args.WebSession=$webSession }
    if ($body) { $args.Body=$body; $args.ContentType='application/json' }
    try { $r=Invoke-WebRequest @args; $code=[int]$r.StatusCode } catch {
        if (!$_.Exception.Response) {throw}
        $code=[int]$_.Exception.Response.StatusCode
    }
    if ($code -ne $expected) {throw "Expected $expected but received $code from $path"}
    if ($code -eq 200 -and $r.Content) { ConvertFrom-Json $r.Content }
}
function Decode64([string]$value) {
    $value=$value.Replace('-','+').Replace('_','/')
    $value=$value.PadRight([int]([Math]::Ceiling($value.Length/4.0)*4),'=')
    return [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($value))
}
function Encode64([byte[]]$value) { [Convert]::ToBase64String($value).TrimEnd('=').Replace('+','-').Replace('/','_') }

try {
    $login=Status POST '/api/auth/login' 200 $null $session $account
    $jwt=$login.accessToken
    $parts=$jwt.Split('.')
    $claims=Decode64 $parts[1] | ConvertFrom-Json
    $now=[DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $claims.exp=$now-1
    $claims.nbf=$now-120
    $payload=Encode64 ([Text.Encoding]::UTF8.GetBytes(($claims | ConvertTo-Json -Compress)))
    $unsigned="$($parts[0]).$payload"
    $line=Get-Content .env | Where-Object {$_ -match '^JWT_SIGNING_KEY='} | Select-Object -First 1
    $key=[Convert]::FromBase64String(($line -split '=',2)[1].Trim())
    $hmac=[Security.Cryptography.HMACSHA256]::new($key)
    try {$signature=Encode64 ($hmac.ComputeHash([Text.Encoding]::UTF8.GetBytes($unsigned)))} finally {$hmac.Dispose()}
    Status GET '/api/auth/me' 401 "$unsigned.$signature"
    Status GET '/api/auth/me' 200 $jwt | Out-Null
    'PASS: Correctly signed expired JWT rejected while live JWT accepted'

    ExecuteSql "INSERT INTO AspNetUserRoles (UserId, RoleId) SELECT '$id', Id FROM AspNetRoles WHERE NormalizedName = 'ADMIN';"
    $next=Status POST '/api/auth/refresh' 200 $null $session
    Status GET '/api/auth/admin' 200 $next.accessToken | Out-Null
    'PASS: Admin role positively authorized after refresh'

    ExecuteSql "DELETE ur FROM AspNetUserRoles ur JOIN AspNetRoles r ON r.Id = ur.RoleId WHERE ur.UserId='$id' AND r.NormalizedName='ADMIN';"
    $next=Status POST '/api/auth/refresh' 200 $null $session
    Status GET '/api/auth/admin' 403 $next.accessToken
    'PASS: New JWT reflects removed Admin role'

    $sid=([Guid]::Parse($claims.sid)).ToString('N')
    ExecuteSql "UPDATE RefreshSessions SET ExpiresAtUtc=UTC_TIMESTAMP() - INTERVAL 1 SECOND WHERE UserId='$id' AND Id='$sid';"
    Status POST '/api/auth/refresh' 401 $null $session
    Status GET '/api/auth/me' 401 $next.accessToken
    'PASS: Expired Refresh Session rejects refresh and access'

    $bad=@{email=$email;password='wrong-password'} | ConvertTo-Json
    for($i=0;$i -lt 5;$i++){Status POST '/api/auth/login' 401 $null $null $bad}
    Status POST '/api/auth/login' 401 $null $null $account
    'PASS: Identity locks account after five failed attempts'
}
finally {
    ExecuteSql @"
START TRANSACTION;
DELETE c FROM Categories c
JOIN AspNetUsers u ON u.Id = c.UserId
WHERE u.Id = '$id' AND u.Email = '$email';
DELETE FROM AspNetUsers WHERE Id = '$id' AND Email = '$email';
COMMIT;
"@
}
'PASS: 5 supplemental security checks; synthetic security user removed.'
