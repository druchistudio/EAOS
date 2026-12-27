[CmdletBinding()]
param(
    [string]$MigrationName = "InitialSaaSManagement"
)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$project = Join-Path $repoRoot "src\server\EAOS.Infrastructure\EAOS.Infrastructure.csproj"
$toolManifest = Join-Path $repoRoot "dotnet-tools.json"
$migrationsDirectory = Join-Path $repoRoot "src\server\EAOS.Infrastructure\AppConfiguration\Migrations"
$backupDirectory = Join-Path ([System.IO.Path]::GetTempPath()) ("EAOS-SaaS-EF-Migrations-" + [guid]::NewGuid().ToString("N"))

if (-not (Test-Path $project -PathType Leaf)) {
    throw "EAOS.Infrastructure project was not found. Run this script from a valid EAOS checkout."
}
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw ".NET SDK is required. No migration files were changed."
}

Push-Location $repoRoot
try {
    # Restore the repository-pinned local tool manifest before checking EF availability.
    Write-Host "Restoring repository .NET tools..."
    & dotnet tool restore --tool-manifest $toolManifest
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet tool restore failed. Check the repository tool manifest and NuGet connectivity. Existing migrations were not changed."
    }

    & dotnet tool run --tool-manifest $toolManifest dotnet-ef --version
    if ($LASTEXITCODE -ne 0) {
        throw "The restored dotnet-ef local tool could not be invoked with dotnet tool run. Existing migrations were not changed."
    }

    # Back up the current chain so a failed generation can be rolled back safely.
    New-Item -ItemType Directory -Path $backupDirectory -Force | Out-Null
    if (Test-Path $migrationsDirectory) {
        Get-ChildItem $migrationsDirectory -File -Filter "*.cs" | Copy-Item -Destination $backupDirectory
        Get-ChildItem $migrationsDirectory -File -Filter "*.cs" | Remove-Item -Force
    } else {
        New-Item -ItemType Directory -Path $migrationsDirectory -Force | Out-Null
    }

    try {
        & dotnet tool run --tool-manifest $toolManifest dotnet-ef migrations add $MigrationName --project $project --startup-project $project --context EAOS.Infrastructure.AppConfiguration.SaaSManagementDbContext --output-dir AppConfiguration\Migrations
        if ($LASTEXITCODE -ne 0) {
            throw "EF Core migration generation failed."
        }
        $generated = @(Get-ChildItem $migrationsDirectory -File -Filter "*.cs")
        if ($generated.Count -lt 3) {
            throw "EF Core did not generate the expected migration, designer, and model snapshot files."
        }
    } catch {
        Get-ChildItem $migrationsDirectory -File -Filter "*.cs" -ErrorAction SilentlyContinue | Remove-Item -Force
        Get-ChildItem $backupDirectory -File -ErrorAction SilentlyContinue | Copy-Item -Destination $migrationsDirectory
        throw "Migration regeneration failed; the previous EF migration files were restored. $($_.Exception.Message)"
    }

    Write-Host ""
    Write-Host "Generated EF Core migration files from the current SaaSManagementDbContext model:"
    $generated | Sort-Object Name | Select-Object -ExpandProperty Name
    Write-Host ""
    Write-Host "Embedded platform/plugin SQL migrations and tenant migration chains were not changed."
} finally {
    Pop-Location
    if (Test-Path $backupDirectory) { Remove-Item $backupDirectory -Recurse -Force }
}
