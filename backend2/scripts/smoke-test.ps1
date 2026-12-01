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
    $json = if ($body) { $body | ConvertTo-Json -Depth 6 } else { $null }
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

Write-Host "Shop management (owner)"
$cities = (Call GET "/api/v1/cities").Body
$istanbul = $cities | Where-Object { $_.name -like "*stanbul" } | Select-Object -First 1
$umraniye = (Call GET "/api/v1/cities/$($istanbul.id)/districts").Body | Where-Object { $_.name -like "*mraniye" } | Select-Object -First 1
$barber = (Call GET "/api/v1/categories").Body | Where-Object { $_.slug -eq "berber" }
$ownerToken = $reg.Body.accessToken
$shopName = "Smoke Berber $run"
$details = @{ name = $shopName; categoryId = $barber.id; districtId = $umraniye.id; description = "test"; address = "Test Mah."; phone = "05321234567"; whatsAppNumber = $null }

$customerToken = (Register "smoke-cust-$run@example.com" "Customer").Body.accessToken
Check "creating a shop without a token -> 401" ((Call POST "/api/v1/owner/shops" $details).Code -eq 401)
Check "creating a shop as Customer -> 403" ((Call POST "/api/v1/owner/shops" $details $customerToken).Code -eq 403)

$created = Call POST "/api/v1/owner/shops" $details $ownerToken
Check "owner creates a shop -> 201 draft with a slug" ($created.Code -eq 201 -and $created.Body.status -eq "Draft" -and $created.Body.slug -eq "smoke-berber-$run") "got $($created.Code)"
$shopId = $created.Body.id
$slug = $created.Body.slug

$second = Call POST "/api/v1/owner/shops" $details $ownerToken
Check "same name again -> slug gets -2" ($second.Body.slug -eq "$slug-2")

$noName = $details.Clone(); $noName.name = ""
Check "empty name -> 400" ((Call POST "/api/v1/owner/shops" $noName $ownerToken).Code -eq 400)
$badPhone = $details.Clone(); $badPhone.phone = "abc"
Check "bad phone -> 400" ((Call POST "/api/v1/owner/shops" $badPhone $ownerToken).Code -eq 400)
$badCategory = $details.Clone(); $badCategory.categoryId = 99999
Check "unknown category -> 400 category_invalid" ((Call POST "/api/v1/owner/shops" $badCategory $ownerToken).Body.code -eq "category_invalid")

Check "draft is not on the public page -> 404" ((Call GET "/api/v1/shops/$slug").Code -eq 404)

$week = @(
    @{ day = "Monday"; isClosed = $false; opensAt = "09:00:00"; closesAt = "18:00:00" },
    @{ day = "Tuesday"; isClosed = $false; opensAt = "09:00:00"; closesAt = "18:00:00" },
    @{ day = "Wednesday"; isClosed = $false; opensAt = "09:00:00"; closesAt = "18:00:00" },
    @{ day = "Thursday"; isClosed = $false; opensAt = "09:00:00"; closesAt = "18:00:00" },
    @{ day = "Friday"; isClosed = $false; opensAt = "09:00:00"; closesAt = "18:00:00" },
    @{ day = "Saturday"; isClosed = $false; opensAt = "10:00:00"; closesAt = "16:30:00" },
    @{ day = "Sunday"; isClosed = $true; opensAt = $null; closesAt = $null }
)
$hours = Call PUT "/api/v1/owner/shops/$shopId/working-hours" @{ days = $week } $ownerToken
Check "set working hours -> 200 with seven days, Monday first" ($hours.Code -eq 200 -and $hours.Body.workingHours.Count -eq 7 -and $hours.Body.workingHours[0].day -eq "Monday") "got $($hours.Code)"
$week[5].opensAt = "10:00:00"; $week[5].closesAt = "10:00:00"
Check "closing before opening -> 400 working_hours_invalid" ((Call PUT "/api/v1/owner/shops/$shopId/working-hours" @{ days = $week } $ownerToken).Body.code -eq "working_hours_invalid")
$week[5].closesAt = "17:00:00"
Check "working hours can be replaced -> 200" ((Call PUT "/api/v1/owner/shops/$shopId/working-hours" @{ days = $week } $ownerToken).Code -eq 200)

$noContact = $details.Clone(); $noContact.phone = $null; $noContact.name = "Smoke Kontaksiz $run"
$draftOnly = (Call POST "/api/v1/owner/shops" $noContact $ownerToken).Body
Check "publishing without phone or WhatsApp -> 400 shop_incomplete" ((Call POST "/api/v1/owner/shops/$($draftOnly.id)/publish" $null $ownerToken).Body.code -eq "shop_incomplete")

$otherOwnerToken = (Register "smoke-owner2-$run@example.com" "Owner").Body.accessToken
Check "other owner GET -> 404" ((Call GET "/api/v1/owner/shops/$shopId" $null $otherOwnerToken).Code -eq 404)
Check "other owner PUT -> 404" ((Call PUT "/api/v1/owner/shops/$shopId" $details $otherOwnerToken).Code -eq 404)
Check "other owner publish -> 404" ((Call POST "/api/v1/owner/shops/$shopId/publish" $null $otherOwnerToken).Code -eq 404)
Check "other owner DELETE -> 404" ((Call DELETE "/api/v1/owner/shops/$shopId" $null $otherOwnerToken).Code -eq 404)
Check "other owner sees none of these shops" ((Call GET "/api/v1/owner/shops" $null $otherOwnerToken).Body.Count -eq 0)

$edit = $details.Clone(); $edit.name = "Smoke Yeni Ad $run"; $edit.address = "Yeni Mah."
$edited = Call PUT "/api/v1/owner/shops/$shopId" $edit $ownerToken
Check "owner edits the shop -> 200, new name, same slug" ($edited.Code -eq 200 -and $edited.Body.name -eq $edit.name -and $edited.Body.slug -eq $slug)

Check "owner publishes -> 200 Published" ((Call POST "/api/v1/owner/shops/$shopId/publish" $null $ownerToken).Body.status -eq "Published")
$page = Call GET "/api/v1/shops/$slug"
Check "public page by slug -> 200 with hours and names" ($page.Code -eq 200 -and $page.Body.workingHours.Count -eq 7 -and $page.Body.districtName -like "*mraniye")
$listed = (Call GET "/api/v1/shops?districtId=$($umraniye.id)&categoryId=$($barber.id)&pageSize=50").Body.items | Where-Object { $_.slug -eq $slug }
Check "published shop appears in the district list" ($null -ne $listed)
Check "owner list has both of this owner's shops" ((Call GET "/api/v1/owner/shops" $null $ownerToken).Body.Count -ge 3)

Check "owner unpublishes -> draft again" ((Call POST "/api/v1/owner/shops/$shopId/unpublish" $null $ownerToken).Body.status -eq "Draft")
Check "unpublished shop is gone from the public page -> 404" ((Call GET "/api/v1/shops/$slug").Code -eq 404)

Check "owner deletes -> 204" ((Call DELETE "/api/v1/owner/shops/$shopId" $null $ownerToken).Code -eq 204)
Check "deleted shop -> 404 for the owner" ((Call GET "/api/v1/owner/shops/$shopId" $null $ownerToken).Code -eq 404)
$reuse = Call POST "/api/v1/owner/shops" $details $ownerToken
Check "slug of a deleted shop is not reused" ($reuse.Body.slug -ne $slug -and $reuse.Body.slug -like "$slug-*") "got $($reuse.Body.slug)"

Write-Host ""
if ($script:failed -eq 0) { Write-Host "All checks passed." -ForegroundColor Green; exit 0 }
Write-Host "$script:failed check(s) failed." -ForegroundColor Red; exit 1
