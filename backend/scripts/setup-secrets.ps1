# Secure local setup script for ASP.NET Core User Secrets (Development only)
# Never commit real database passwords, JWT signing keys, or SuperAdmin passwords to Git!

$ErrorActionPreference = "Stop"
$apiProject = Join-Path $PSScriptRoot "..\src\CyberPortal.Api\CyberPortal.Api.csproj"

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Error "dotnet SDK is not installed or not in PATH. Install it first: winget install Microsoft.DotNet.SDK.8"
    exit 1
}

Write-Host "=== CyberPortal Phase 2: Secure Secrets Setup ===" -ForegroundColor Cyan

# 1. PostgreSQL (Supabase) connection string
$conn = Read-Host "Paste your PostgreSQL (Supabase) Connection String (or press Enter to skip)"
if (-not [string]::IsNullOrWhiteSpace($conn)) {
    dotnet user-secrets set "ConnectionStrings:DefaultConnection" $conn --project $apiProject
}

# 2. Generate cryptographically strong JWT signing key (64 random bytes Base64)
$bytes = New-Object byte[] 64
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$jwtKey = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "Jwt:SigningKey" $jwtKey --project $apiProject
Write-Host "Generated and saved strong Jwt:SigningKey (64 random bytes)." -ForegroundColor Green

# 3. Optional SuperAdmin (Site Owner) seed account
$ownerEmail = Read-Host "SuperAdmin email for initial seed (or press Enter to skip)"
if (-not [string]::IsNullOrWhiteSpace($ownerEmail)) {
    $ownerUser = Read-Host "SuperAdmin username (default: @owner)"
    if ([string]::IsNullOrWhiteSpace($ownerUser)) { $ownerUser = "@owner" }
    $ownerPwd = Read-Host "SuperAdmin password (strong, 8+ chars with upper/lower/digit/symbol)"
    if (-not [string]::IsNullOrWhiteSpace($ownerPwd)) {
        dotnet user-secrets set "Seed:SuperAdminEmail" $ownerEmail --project $apiProject
        dotnet user-secrets set "Seed:SuperAdminUsername" $ownerUser --project $apiProject
        dotnet user-secrets set "Seed:SuperAdminPassword" $ownerPwd --project $apiProject
        Write-Host "Saved SuperAdmin seed credentials in user-secrets." -ForegroundColor Green
    }
}

Write-Host "`nDone! All secrets are stored securely outside Git via dotnet user-secrets." -ForegroundColor Green
Write-Host "Run the API with:" -ForegroundColor Yellow
Write-Host "  dotnet run --project `"$apiProject`""
