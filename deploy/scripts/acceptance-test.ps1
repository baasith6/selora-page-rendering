param(
    [string]$ApiUrl = "http://localhost:5253",
    [string]$AdminEmail = "admin@selora.local",
    [string]$AdminPassword = "ChangeMe123!",
    [string]$ShopSlug = "acceptance-test"
)

$ErrorActionPreference = "Stop"
$passed = 0
$failed = 0

function Test-Step {
    param([string]$Name, [scriptblock]$Action)
    Write-Host "  $Name..." -NoNewline
    try {
        & $Action
        Write-Host " PASS" -ForegroundColor Green
        $script:passed++
    }
    catch {
        Write-Host " FAIL" -ForegroundColor Red
        Write-Host "    $($_.Exception.Message)" -ForegroundColor Red
        $script:failed++
    }
}

Write-Host "`nSelora MVP Acceptance Test" -ForegroundColor Cyan
Write-Host "API: $ApiUrl`n"

$token = $null
$shopId = $null
$deploymentId = $null

Test-Step "Health check" {
    $health = Invoke-RestMethod -Uri "$ApiUrl/health" -Method GET
    if ($health.status -ne 'healthy') { throw "Health endpoint returned unexpected response" }
}

Test-Step "Admin login" {
    $login = Invoke-RestMethod -Uri "$ApiUrl/api/admin/auth/login" -Method POST `
        -ContentType "application/json" `
        -Body (@{ email = $AdminEmail; password = $AdminPassword } | ConvertTo-Json)
    $script:token = $login.token
    if (-not $token) { throw "No token returned" }
}

$headers = @{ Authorization = "Bearer $token" }

Test-Step "Platform settings" {
    $settings = Invoke-RestMethod -Uri "$ApiUrl/api/admin/settings" -Headers $headers
    if (-not $settings.platformDomain) { throw "Missing platformDomain" }
}

Test-Step "List themes (3 available)" {
    $themes = Invoke-RestMethod -Uri "$ApiUrl/api/admin/themes" -Headers $headers
    if ($themes.Count -lt 3) { throw "Expected 3 themes, got $($themes.Count)" }
}

Test-Step "Dashboard stats" {
    $stats = Invoke-RestMethod -Uri "$ApiUrl/api/admin/dashboard/stats" -Headers $headers
    if ($null -eq $stats.totalShops) { throw "Missing totalShops" }
}

Test-Step "Create acceptance shop" {
    $themes = Invoke-RestMethod -Uri "$ApiUrl/api/admin/themes" -Headers $headers
    $themeId = ($themes | Where-Object { $_.themeKey -eq 'modern-retail' } | Select-Object -First 1).id
    if (-not $themeId) { $themeId = $themes[0].id }

    $existing = Invoke-RestMethod -Uri "$ApiUrl/api/admin/shops" -Headers $headers
    $found = $existing | Where-Object { $_.slug -eq $ShopSlug } | Select-Object -First 1
    if ($found) {
        $script:shopId = $found.id
    }
    else {
        $shop = Invoke-RestMethod -Uri "$ApiUrl/api/admin/shops" -Method POST -Headers $headers `
            -ContentType "application/json" `
            -Body (@{ shopName = "Acceptance Test Shop"; slug = $ShopSlug; themeId = $themeId } | ConvertTo-Json)
        $script:shopId = $shop.id
    }
    if (-not $shopId) { throw "Failed to create or find shop" }
}

Test-Step "Generate preview" {
    $dep = Invoke-RestMethod -Uri "$ApiUrl/api/admin/shops/$shopId/deployments/generate-preview" `
        -Method POST -Headers $headers
    $script:deploymentId = $dep.id

    $ready = $false
    for ($i = 0; $i -lt 15; $i++) {
        Start-Sleep -Seconds 2
        $list = Invoke-RestMethod -Uri "$ApiUrl/api/admin/shops/$shopId/deployments" -Headers $headers
        $latest = $list[0]
        if ($latest.status -eq 1) { $ready = $true; break }
        if ($latest.status -eq 5) { throw $latest.errorMessage }
    }
    if (-not $ready) { throw "Preview did not become ready in time" }
}

Test-Step "Approve deployment" {
    Invoke-RestMethod -Uri "$ApiUrl/api/admin/shops/$shopId/deployments/$deploymentId/approve" `
        -Method POST -Headers $headers | Out-Null
}

Test-Step "Publish deployment" {
    Invoke-RestMethod -Uri "$ApiUrl/api/admin/shops/$shopId/deployments/$deploymentId/publish" `
        -Method POST -Headers $headers | Out-Null

    $live = $false
    for ($i = 0; $i -lt 15; $i++) {
        Start-Sleep -Seconds 2
        $list = Invoke-RestMethod -Uri "$ApiUrl/api/admin/shops/$shopId/deployments" -Headers $headers
        if ($list[0].status -eq 4) { $live = $true; break }
        if ($list[0].status -eq 5) { throw $list[0].errorMessage }
    }
    if (-not $live) { throw "Publish did not complete in time" }
}

Test-Step "Preview URL accessible" {
    $list = Invoke-RestMethod -Uri "$ApiUrl/api/admin/shops/$shopId/deployments" -Headers $headers
    $previewUrl = $list[0].previewUrl
    if (-not $previewUrl) { throw "No preview URL" }
    $resp = Invoke-WebRequest -Uri $previewUrl -UseBasicParsing
    if ($resp.StatusCode -ne 200) { throw "Preview returned $($resp.StatusCode)" }
    if ($resp.Content -notmatch "Acceptance Test Shop|Test Shop|<!DOCTYPE html>") {
        throw "Preview HTML missing expected content"
    }
}

Write-Host "`nResults: $passed passed, $failed failed" -ForegroundColor $(if ($failed -eq 0) { "Green" } else { "Red" })
if ($failed -gt 0) { exit 1 }
