[CmdletBinding()]
param(
    [string]$MigrationName = "InitialSaaSManagement"
)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$project = Join-Path $repoRoot "src\server\EAOS.Infrastructure\EAOS.Infrastructure.csproj"
$rootManifest = Join-Path $repoRoot "dotnet-tools.json"
$toolManifestDirectory = Join-Path $repoRoot ".config"
$discoveryManifest = Join-Path $toolManifestDirectory "dotnet-tools.json"
$createdDiscoveryManifest = $false
$migrationsDirectory = Join-Path $repoRoot "src\server\EAOS.Infrastructure\AppConfiguration\Migrations"
$backupDirectory = Join-Path ([System.IO.Path]::GetTempPath()) ("EAOS-SaaS-EF-Migrations-" + [guid]::NewGuid().ToString("N"))
$originalLocation = Get-Location
$pinnedEfVersion = $null

if (-not (Test-Path $project -PathType Leaf)) {
    throw "EAOS.Infrastructure project was not found. Run this script from a valid EAOS checkout."
}
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw ".NET SDK is required. No migration files were changed."
}

function Get-PinnedEfToolVersion {
    param([Parameter(Mandatory = $true)][string]$ManifestPath)

    $manifest = Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json
    $version = [string]$manifest.tools.'dotnet-ef'.version
    if ([string]::IsNullOrWhiteSpace($version)) {
        throw "The repository tool manifest does not pin a dotnet-ef version. Existing migrations were not changed."
    }
    return $version
}

function Get-DotNetEfResolverCacheFiles {
    $cacheRoots = New-Object System.Collections.Generic.List[string]
    $cacheRoots.Add((Join-Path $env:USERPROFILE ".dotnet\toolResolverCache"))
    if (-not [string]::IsNullOrWhiteSpace($env:DOTNET_CLI_HOME)) {
        $cacheRoots.Add((Join-Path $env:DOTNET_CLI_HOME ".dotnet\toolResolverCache"))
    }

    $files = @()
    foreach ($cacheRoot in ($cacheRoots | Select-Object -Unique)) {
        if (Test-Path -LiteralPath $cacheRoot -PathType Container) {
            $files += @(Get-ChildItem -LiteralPath $cacheRoot -Recurse -File -Filter "dotnet-ef" -ErrorAction SilentlyContinue)
        }
    }
    return $files
}

function Test-DotNetEfResolverCacheIsStale {
    foreach ($cacheFile in @(Get-DotNetEfResolverCacheFiles)) {
        try {
            $entries = @(Get-Content -LiteralPath $cacheFile.FullName -Raw | ConvertFrom-Json)
        } catch {
            return $true
        }

        foreach ($entry in $entries) {
            $executable = [string]$entry.PathToExecutable
            if ([string]::IsNullOrWhiteSpace($executable) -or -not (Test-Path -LiteralPath $executable -PathType Leaf)) {
                return $true
            }
        }
    }
    return $false
}

function Clear-StaleDotNetEfResolverCache {
    $cleared = @()
    foreach ($cacheFile in @(Get-DotNetEfResolverCacheFiles)) {
        $stale = $false
        try {
            $entries = @(Get-Content -LiteralPath $cacheFile.FullName -Raw | ConvertFrom-Json)
            foreach ($entry in $entries) {
                $executable = [string]$entry.PathToExecutable
                if ([string]::IsNullOrWhiteSpace($executable) -or -not (Test-Path -LiteralPath $executable -PathType Leaf)) {
                    $stale = $true
                    break
                }
            }
        } catch {
            $stale = $true
        }

        if ($stale) {
            Remove-Item -LiteralPath $cacheFile.FullName -Force
            $cleared += $cacheFile.FullName
        }
    }
    return $cleared
}

function Invoke-DotNetToolRestore {
    param([Parameter(Mandatory = $true)][string]$ManifestPath)

    Write-Host "Restoring repository .NET tools..."
    & dotnet tool restore --tool-manifest $ManifestPath
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet tool restore failed. Check the repository tool manifest and NuGet connectivity. Existing migrations were not changed."
    }
}

function Invoke-LocalDotNetEf {
    param([Parameter(Mandatory = $true)][string[]]$EfArguments)

    # `dotnet tool run` executes only a local manifest tool and never a global dotnet-ef.
    $output = & dotnet tool run dotnet-ef @EfArguments 2>&1
    return [pscustomobject]@{
        ExitCode = $LASTEXITCODE
        Output   = @($output | ForEach-Object { "$_" })
    }
}

function Assert-LocalEfToolInvocation {
    param([Parameter(Mandatory = $true)][string]$ExpectedVersion)

    $result = Invoke-LocalDotNetEf -EfArguments @("--version")
    $text = ($result.Output -join [Environment]::NewLine).Trim()
    if ($result.ExitCode -ne 0 -or $text -notmatch [regex]::Escape($ExpectedVersion)) {
        if ($text) { Write-Host $text }
        return $false
    }

    Write-Host $text
    return $true
}

function Restore-MigrationBackup {
    Get-ChildItem $migrationsDirectory -File -Filter "*.cs" -ErrorAction SilentlyContinue | Remove-Item -Force
    Get-ChildItem $backupDirectory -File -ErrorAction SilentlyContinue | Copy-Item -Destination $migrationsDirectory
}

function Add-SaaSManagementDatabaseProtections {
    param([Parameter(Mandatory = $true)][string]$MigrationFile)

    $text = Get-Content -LiteralPath $MigrationFile -Raw
    if ($text -match 'CREATE TRIGGER \[saas\]\.\[TR_AppConfigurationHistory_AppendOnly\]' -and
        $text -match 'CREATE TRIGGER \[saas\]\.\[TR_AdminExperienceVersion_Immutable\]') {
        return
    }

    $upTriggers = @'

            migrationBuilder.Sql(
                """
                CREATE TRIGGER [saas].[TR_AppConfigurationHistory_AppendOnly]
                ON [saas].[AppConfigurationHistory]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    THROW 50001, N'AppConfiguration history is append-only.', 1;
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER [saas].[TR_ThemeAudit_AppendOnly]
                ON [saas].[ThemeAudit]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    THROW 50002, N'Theme audit is append-only.', 1;
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER [saas].[TR_ThemeVersion_ImmutablePublished]
                ON [saas].[ThemeVersion]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (
                        SELECT 1
                        FROM inserted AS i
                        INNER JOIN deleted AS d ON i.Id = d.Id
                        WHERE d.Status IN (N'Published', N'Archived')
                          AND (
                            i.Payload <> d.Payload
                            OR i.VersionNumber <> d.VersionNumber
                            OR i.ThemeDefinitionId <> d.ThemeDefinitionId
                            OR (d.Status = N'Archived' AND i.Status <> N'Archived')
                            OR (d.Status = N'Published' AND i.Status NOT IN (N'Published', N'Archived'))
                          )
                    )
                    OR EXISTS (SELECT 1 FROM deleted AS d WHERE d.Status IN (N'Published', N'Archived') AND NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.Id = d.Id))
                        THROW 50003, N'Published theme versions are immutable.', 1;
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER [saas].[TR_AdminExperienceAudit_AppendOnly]
                ON [saas].[AdminExperienceAudit]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    THROW 50002, N'Admin Experience audit is append-only.', 1;
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER [saas].[TR_AdminExperienceVersion_Immutable]
                ON [saas].[AdminExperienceVersion]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (
                        SELECT 1
                        FROM deleted AS d
                        WHERE d.[Status] IN (N'Published', N'Deprecated', N'Retired')
                          AND NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.[Id] = d.[Id])
                    )
                        THROW 50003, N'Published Admin Experience versions cannot be deleted.', 1;
                    IF EXISTS (
                        SELECT 1
                        FROM inserted AS i
                        INNER JOIN deleted AS d ON i.[Id] = d.[Id]
                        WHERE d.[Status] IN (N'Published', N'Deprecated', N'Retired')
                          AND (
                              i.[AssetId] <> d.[AssetId]
                              OR i.[Major] <> d.[Major] OR i.[Minor] <> d.[Minor] OR i.[Patch] <> d.[Patch]
                              OR i.[Document] <> d.[Document]
                              OR i.[Checksum] <> d.[Checksum]
                              OR i.[Name] <> d.[Name]
                              OR i.[Description] <> d.[Description]
                              OR i.[ReferencesJson] <> d.[ReferencesJson]
                              OR i.[RuntimeMin] <> d.[RuntimeMin]
                              OR i.[RuntimeMaxMajor] <> d.[RuntimeMaxMajor]
                              OR ISNULL(i.[ScopeKind], N'') <> ISNULL(d.[ScopeKind], N'')
                              OR ISNULL(i.[ScopeValuesJson], N'') <> ISNULL(d.[ScopeValuesJson], N'')
                              OR i.[Status] NOT IN (N'Published', N'Deprecated', N'Retired')
                              OR (d.[Status] = N'Retired' AND i.[Status] <> N'Retired')
                              OR (d.[Status] = N'Deprecated' AND i.[Status] = N'Published')
                          )
                    )
                        THROW 50003, N'Published Admin Experience versions are immutable.', 1;
                END;
                """);
'@

    $downTriggers = @'
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [saas].[TR_AdminExperienceVersion_Immutable];");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [saas].[TR_AdminExperienceAudit_AppendOnly];");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [saas].[TR_ThemeVersion_ImmutablePublished];");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [saas].[TR_ThemeAudit_AppendOnly];");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [saas].[TR_AppConfigurationHistory_AppendOnly];");

'@

    $upPattern = '(?s)(protected override void Up\(MigrationBuilder migrationBuilder\)\s*\{.*?)(\r?\n        \}\r?\n\r?\n        /// <inheritdoc />\r?\n        protected override void Down\(MigrationBuilder migrationBuilder\)\s*\{)'
    $match = [regex]::Match($text, $upPattern)
    if (-not $match.Success) {
        throw "The generated migration file did not contain the expected Up/Down structure, so database protection SQL could not be retained."
    }

    $text = $text.Substring(0, $match.Index) + $match.Groups[1].Value + [Environment]::NewLine + $upTriggers.TrimStart() + $match.Groups[2].Value + [Environment]::NewLine + $downTriggers + $text.Substring($match.Index + $match.Length)
    if ($text -notmatch 'CREATE TRIGGER \[saas\]\.\[TR_AppConfigurationHistory_AppendOnly\]' -or
        $text -notmatch 'DROP TRIGGER IF EXISTS \[saas\]\.\[TR_AppConfigurationHistory_AppendOnly\]') {
        throw "Database protection SQL was not retained in the regenerated migration."
    }

    $utf8 = New-Object System.Text.UTF8Encoding $false
    [System.IO.File]::WriteAllText($MigrationFile, $text, $utf8)
}

Push-Location $repoRoot
try {
    if (-not (Test-Path $rootManifest -PathType Leaf)) {
        throw "The repository dotnet-tools.json manifest was not found. Existing migrations were not changed."
    }

    $pinnedEfVersion = Get-PinnedEfToolVersion -ManifestPath $rootManifest
    $activeManifest = $rootManifest

    # Some SDKs discover local tools only from .config/dotnet-tools.json. Mirror the
    # root-pinned manifest there only when that discovery file is absent, and never
    # overwrite an existing .config/dotnet-tools.json.
    if (Test-Path $discoveryManifest -PathType Leaf) {
        $rootManifestText = (Get-Content $rootManifest -Raw).Trim()
        $discoveryManifestText = (Get-Content $discoveryManifest -Raw).Trim()
        if ($rootManifestText -ne $discoveryManifestText) {
            throw "A different .config/dotnet-tools.json already exists. Refusing to overwrite it; existing migrations were not changed."
        }
        $activeManifest = $discoveryManifest
    } else {
        New-Item -ItemType Directory -Path $toolManifestDirectory -Force | Out-Null
        Copy-Item $rootManifest $discoveryManifest
        $createdDiscoveryManifest = $true
        $activeManifest = $discoveryManifest
    }

    Invoke-DotNetToolRestore -ManifestPath $activeManifest

    if (Test-DotNetEfResolverCacheIsStale) {
        $cleared = @(Clear-StaleDotNetEfResolverCache)
        if ($cleared.Count -gt 0) {
            Write-Host "Removed stale dotnet-ef tool resolver cache entries that pointed at missing executables:"
            $cleared | ForEach-Object { Write-Host "  $_" }
        }
        Invoke-DotNetToolRestore -ManifestPath $activeManifest
    }

    if (-not (Assert-LocalEfToolInvocation -ExpectedVersion $pinnedEfVersion)) {
        $cleared = @(Clear-StaleDotNetEfResolverCache)
        if ($cleared.Count -gt 0) {
            Write-Host "Retrying local EF tool restore after clearing a stale resolver cache."
            Invoke-DotNetToolRestore -ManifestPath $activeManifest
        }
        if (-not (Assert-LocalEfToolInvocation -ExpectedVersion $pinnedEfVersion)) {
            throw "The restored local dotnet-ef $pinnedEfVersion tool could not be invoked with 'dotnet tool run'. A global dotnet-ef executable is not used as a fallback. Existing migrations were not changed."
        }
    }

    New-Item -ItemType Directory -Path $backupDirectory -Force | Out-Null
    if (Test-Path $migrationsDirectory) {
        Get-ChildItem $migrationsDirectory -File -Filter "*.cs" | Copy-Item -Destination $backupDirectory
        Get-ChildItem $migrationsDirectory -File -Filter "*.cs" | Remove-Item -Force
    } else {
        New-Item -ItemType Directory -Path $migrationsDirectory -Force | Out-Null
    }

    try {
        $generation = Invoke-LocalDotNetEf -EfArguments @(
            "migrations", "add", $MigrationName,
            "--project", $project,
            "--startup-project", $project,
            "--context", "EAOS.Infrastructure.AppConfiguration.SaaSManagementDbContext",
            "--output-dir", "AppConfiguration\Migrations"
        )
        $generation.Output | ForEach-Object { Write-Host $_ }
        if ($generation.ExitCode -ne 0) {
            throw "EF Core migration generation failed."
        }

        $generated = @(Get-ChildItem $migrationsDirectory -File -Filter "*.cs")
        $migrationFile = $generated | Where-Object { $_.Name -like "*_$MigrationName.cs" -and $_.Name -notlike "*.Designer.cs" } | Select-Object -First 1
        $designerFile = $generated | Where-Object { $_.Name -like "*_$MigrationName.Designer.cs" } | Select-Object -First 1
        $snapshotFile = $generated | Where-Object { $_.Name -eq "SaaSManagementDbContextModelSnapshot.cs" } | Select-Object -First 1
        if (-not $migrationFile -or -not $designerFile -or -not $snapshotFile -or $generated.Count -lt 3) {
            throw "EF Core did not generate the expected migration, designer, and model snapshot files."
        }

        Add-SaaSManagementDatabaseProtections -MigrationFile $migrationFile.FullName

        $protectedText = Get-Content -LiteralPath $migrationFile.FullName -Raw
        foreach ($required in @(
            "CK_AppConfiguration_PlatformOwner",
            "CK_AppConfiguration_SecretShape",
            "CK_ThemeDefinition_Owner",
            "CK_ThemeVersion_Status",
            "CK_AdminExperienceVersion_Json",
            "UX_AppConfiguration_Identity",
            "FK_AppConfigurationHistory_AppConfiguration",
            "CREATE TRIGGER [saas].[TR_AppConfigurationHistory_AppendOnly]",
            "CREATE TRIGGER [saas].[TR_ThemeAudit_AppendOnly]",
            "CREATE TRIGGER [saas].[TR_ThemeVersion_ImmutablePublished]",
            "CREATE TRIGGER [saas].[TR_AdminExperienceAudit_AppendOnly]",
            "CREATE TRIGGER [saas].[TR_AdminExperienceVersion_Immutable]"
        )) {
            if (-not $protectedText.Contains($required)) {
                throw "The regenerated migration is missing required database protection '$required'."
            }
        }
    } catch {
        Restore-MigrationBackup
        throw "Migration regeneration failed; the previous EF migration files were restored. $($_.Exception.Message)"
    }

    Write-Host ""
    Write-Host "Generated EF Core migration files from the current SaaSManagementDbContext model:"
    Get-ChildItem $migrationsDirectory -File -Filter "*.cs" | Sort-Object Name | Select-Object -ExpandProperty Name
    Write-Host ""
    Write-Host "Embedded platform/plugin SQL migrations and tenant migration chains were not changed."
} finally {
    Pop-Location
    if ((Get-Location).Path -ne $originalLocation.Path) {
        Set-Location -LiteralPath $originalLocation.Path
    }
    if (Test-Path $backupDirectory) { Remove-Item $backupDirectory -Recurse -Force }
    if ($createdDiscoveryManifest -and (Test-Path $discoveryManifest)) {
        Remove-Item $discoveryManifest -Force
        if ((Test-Path $toolManifestDirectory) -and -not (Get-ChildItem $toolManifestDirectory -Force | Select-Object -First 1)) {
            Remove-Item $toolManifestDirectory -Force
        }
    }
}
