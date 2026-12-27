[CmdletBinding()]
param(
    [string]$MigrationName = "InitialSaaSManagement"
)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$project = Join-Path $repoRoot "src\server\EAOS.Infrastructure\EAOS.Infrastructure.csproj"
$toolManifest = Join-Path $repoRoot "dotnet-tools.json"
$toolManifestDirectory = Join-Path $repoRoot ".config"
$discoveryManifest = Join-Path $toolManifestDirectory "dotnet-tools.json"
$createdDiscoveryManifest = $false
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
    # dotnet tool run discovers manifests only at .config/dotnet-tools.json.
    # Mirror the root-pinned manifest there temporarily so restore and run use the same tool version.
    if (-not (Test-Path $toolManifest -PathType Leaf)) {
        throw "The repository dotnet-tools.json manifest was not found. Existing migrations were not changed."
    }
    New-Item -ItemType Directory -Path $toolManifestDirectory -Force | Out-Null
    if (Test-Path $discoveryManifest -PathType Leaf) {
        $rootManifestText = (Get-Content $toolManifest -Raw).Trim()
        $discoveryManifestText = (Get-Content $discoveryManifest -Raw).Trim()
        if ($rootManifestText -ne $discoveryManifestText) {
            throw "A different .config/dotnet-tools.json already exists. Refusing to overwrite it; existing migrations were not changed."
        }
    } else {
        Copy-Item $toolManifest $discoveryManifest
        $createdDiscoveryManifest = $true
    }

    Write-Host "Restoring repository .NET tools..."
    & dotnet tool restore --tool-manifest $discoveryManifest
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet tool restore failed. Check the repository tool manifest and NuGet connectivity. Existing migrations were not changed."
    }

    & dotnet tool run dotnet-ef --version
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
        & dotnet tool run dotnet-ef migrations add $MigrationName --project $project --startup-project $project --context EAOS.Infrastructure.AppConfiguration.SaaSManagementDbContext --output-dir AppConfiguration\Migrations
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
    if ($createdDiscoveryManifest -and (Test-Path $discoveryManifest)) {
        Remove-Item $discoveryManifest -Force
        if ((Test-Path $toolManifestDirectory) -and -not (Get-ChildItem $toolManifestDirectory -Force | Select-Object -First 1)) {
            Remove-Item $toolManifestDirectory -Force
        }
    }
}
