<#
  Calls the running API like a client would and checks the answers.
  Usage:  .\scripts\smoke-test.ps1 -BaseUrl http://localhost:5100
  It creates test accounts with random e-mail addresses (smoke-...@example.com) in the database the API uses.
  Use a throw-away database if you do not want those rows.
#>
param([string]$BaseUrl = "http://localhost:5100")

$ErrorActionPreference = "Stop"
$script:failed = 0
$run = [Guid]::NewGuid().ToString("N").Substring(0, 8)
$password = "Sifre1234"

function Call($method, $path, $body = $null, $token = $null) {
    $headers = @{}
    if ($token) { $headers["Authorization"] = "Bearer $token" }
    $json = if ($body) { $body | ConvertTo-Json } else { $null }
    try {
        $r = Invoke-WebRequest -Uri "$BaseUrl$path" -Method $method -Headers $headers -Body $json `
            -ContentType "application/json" -UseBasicParsing
        $code = [int]$r.StatusCode; $text = $r.Content
    } catch {
        if (-not $_.Exception.Response) { throw }
        $code = [int]$_.Exception.Response.StatusCode
        $text = (New-Object IO.StreamReader($_.Exception.Response.GetResponseStream())).ReadToEnd()
    }
    $parsed = $null
    try { $parsed = $text | ConvertFrom-Json } catch { }
    [pscustomobject]@{ Code = $code; Body = $parsed }
}

function Check($name, $condition, $detail = "") {
    if ($condition) { Write-Host ("  ok    {0}" -f $name) -ForegroundColor Green }
    else { Write-Host ("  FAIL  {0} {1}" -f $name, $detail) -ForegroundColor Red; $script:failed++ }
}

function Register($email, $role) {
    Call POST "/api/v1/auth/register" @{ email = $email; password = $password; fullName = "Smoke Test"; role = $role }
}

Write-Host "Public endpoints"
Check "GET /health" ((Call GET "/health").Code -eq 200)
Check "GET /cities returns 81 provinces" ((Call GET "/api/v1/cities").Body.Count -eq 81)

Write-Host "Registration"
$owner = "smoke-owner-$run@example.com"
$reg = Register $owner "Owner"
Check "register Owner -> 201" ($reg.Code -eq 201) "got $($reg.Code)"
Check "register returns tokens and the Owner role" ($reg.Body.accessToken -and $reg.Body.refreshToken -and $reg.Body.user.roles -contains "Owner")
Check "same e-mail again (other case) -> 409 email_taken" ((Register $owner.ToUpper() "Owner").Body.code -eq "email_taken")
Check "choosing Admin -> 400 invalid_role" ((Register "smoke-admin-$run@example.com" "Admin").Body.code -eq "invalid_role")
Check "short password -> 400" ((Call POST "/api/v1/auth/register" @{ email = "smoke-x-$run@example.com"; password = "abc1"; fullName = "X"; role = "Customer" }).Code -eq 400)
Check "bad e-mail -> 400" ((Call POST "/api/v1/auth/register" @{ email = "not-an-email"; password = $password; fullName = "X"; role = "Customer" }).Code -eq 400)
Check "password without digit -> 400" ((Call POST "/api/v1/auth/register" @{ email = "smoke-y-$run@example.com"; password = "nodigitshere"; fullName = "X"; role = "Customer" }).Code -eq 400)

Write-Host "Protected endpoint"
Check "GET /me without token -> 401" ((Call GET "/api/v1/me").Code -eq 401)
Check "GET /me with garbage token -> 401" ((Call GET "/api/v1/me" $null "abc.def.ghi").Code -eq 401)
$me = Call GET "/api/v1/me" $null $reg.Body.accessToken
Check "GET /me with token -> 200 and the right user" ($me.Code -eq 200 -and $me.Body.email -eq $owner -and $me.Body.roles -contains "Owner")

Write-Host "Login"
Check "wrong password -> 401 invalid_credentials" ((Call POST "/api/v1/auth/login" @{ email = $owner; password = "Yanlis1234" }).Body.code -eq "invalid_credentials")
Check "unknown e-mail gives the same answer" ((Call POST "/api/v1/auth/login" @{ email = "nobody-$run@example.com"; password = $password }).Body.code -eq "invalid_credentials")
$login = Call POST "/api/v1/auth/login" @{ email = $owner; password = $password }
Check "right password -> 200" ($login.Code -eq 200)

Write-Host "Refresh tokens"
$first = $login.Body.refreshToken
$second = Call POST "/api/v1/auth/refresh" @{ refreshToken = $first }
Check "refresh -> 200 with a different refresh token" ($second.Code -eq 200 -and $second.Body.refreshToken -ne $first)
$replay = Call POST "/api/v1/auth/refresh" @{ refreshToken = $first }
Check "reusing the old refresh token -> 401" ($replay.Code -eq 401 -and $replay.Body.code -eq "invalid_refresh_token")
Check "...and the newer one is revoked too (theft protection)" ((Call POST "/api/v1/auth/refresh" @{ refreshToken = $second.Body.refreshToken }).Code -eq 401)

Write-Host "Logout"
$again = Call POST "/api/v1/auth/login" @{ email = $owner; password = $password }
Check "logout -> 204" ((Call POST "/api/v1/auth/logout" @{ refreshToken = $again.Body.refreshToken }).Code -eq 204)
Check "refresh after logout -> 401" ((Call POST "/api/v1/auth/refresh" @{ refreshToken = $again.Body.refreshToken }).Code -eq 401)

Write-Host "Lockout"
$victim = "smoke-lock-$run@example.com"
Register $victim "Customer" | Out-Null
$last = $null
1..5 | ForEach-Object { $last = Call POST "/api/v1/auth/login" @{ email = $victim; password = "Yanlis1234" } }
Check "5th wrong password -> 423 account_locked" ($last.Code -eq 423 -and $last.Body.code -eq "account_locked") "got $($last.Code)"
Check "right password while locked -> 423" ((Call POST "/api/v1/auth/login" @{ email = $victim; password = $password }).Code -eq 423)

Write-Host ""
if ($script:failed -eq 0) { Write-Host "All checks passed." -ForegroundColor Green; exit 0 }
Write-Host "$script:failed check(s) failed." -ForegroundColor Red; exit 1
