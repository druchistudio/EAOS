[CmdletBinding()]
param(
    [string]$MigrationName = "InitialSaaSManagement"
)

$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$project = Join-Path $repoRoot "src\server\EAOS.Infrastructure\EAOS.Infrastructure.csproj"
$migrationsDirectory = Join-Path $repoRoot "src\server\EAOS.Infrastructure\AppConfiguration\Migrations"

if (-not (Test-Path $project -PathType Leaf)) {
    throw "EAOS.Infrastructure project was not found. Run this script from a valid EAOS checkout."
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw ".NET SDK is required. No migration files were changed."
}

# Verify EF tooling before deleting the old migration chain.
$efVersion = & dotnet ef --version 2>&1
if ($LASTEXITCODE -ne 0) {
    throw "The .NET EF tool is unavailable. Install a .NET 10-compatible dotnet-ef tool, then rerun. No migration files were changed. $efVersion"
}

if (Test-Path $migrationsDirectory) {
    Get-ChildItem $migrationsDirectory -File -Filter "*.cs" | Remove-Item -Force
} else {
    New-Item -ItemType Directory -Path $migrationsDirectory -Force | Out-Null
}

Push-Location $repoRoot
try {
    & dotnet ef migrations add $MigrationName --project $project --startup-project $project --context EAOS.Infrastructure.AppConfiguration.SaaSManagementDbContext --output-dir AppConfiguration\Migrations
    if ($LASTEXITCODE -ne 0) {
        throw "EF Core migration generation failed. Review the error output and restore/recover the migration folder before proceeding."
    }
    Write-Host ""
    Write-Host "Generated a fresh EF Core migration from the current SaaSManagementDbContext model:"
    Get-ChildItem $migrationsDirectory -File | Sort-Object Name | Select-Object -ExpandProperty Name
    Write-Host ""
    Write-Host "Only EF Core migration source files in AppConfiguration\Migrations were reset."
    Write-Host "Embedded platform/plugin SQL migrations and tenant migration chains were not changed."
} finally {
    Pop-Location
}
