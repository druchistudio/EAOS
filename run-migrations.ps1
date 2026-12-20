<#
.SYNOPSIS
Safely lists or applies EAOS SaaS Management database EF Core migrations.

.DESCRIPTION
Targets the SaaSManagementDbContext in EAOS.Infrastructure. The default
connection string is read from the SaaS Management Host's
appsettings.Development.json. ConnectionStrings__SaaSManagementDB, when set,
takes precedence, matching SaaSManagementConnection.Resolve().

The script verifies that the target database already exists before invoking
EF Core. It does not create databases, drop databases, reset migration history,
or run tenant-database migrations.

By default, the script lists pending/applied migrations and then asks for
explicit confirmation before applying the latest migration. Use -ListOnly
for a read-only migration listing, -WhatIf for a dry run, or -Migration to
apply through a specific migration.

Run from any directory; repository root is resolved from this script's path.

.PARAMETER ListOnly
Only list migrations. Does not apply migrations.

.PARAMETER Migration
Optional migration target. Defaults to latest migration. Use "0" only if
you deliberately intend to roll back all migrations; this script rejects "0".

.PARAMETER WhatIf
Show the update command without applying it.

.PARAMETER Force
Skip the interactive confirmation. The target server and database are still
displayed and the database must already exist.

.EXAMPLE
.\run-migrations.ps1

.EXAMPLE
.\run-migrations.ps1 -ListOnly

.EXAMPLE
.\run-migrations.ps1 -Migration 20261219120000_CoreDatabaseProtections

.EXAMPLE
.\run-migrations.ps1 -WhatIf
#>
#Requires -Version 5.1

[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [switch]$ListOnly,
    [ValidateNotNullOrEmpty()]
    [string]$Migration,
    [switch]$Force
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Read-ConnectionString {
    param([string]$RepositoryRoot)

    $environmentValue = [Environment]::GetEnvironmentVariable(
        'ConnectionStrings__SaaSManagementDB', 'Process'
    )
    if (-not [string]::IsNullOrWhiteSpace($environmentValue)) {
        return $environmentValue
    }

    $settingsPath = Join-Path $RepositoryRoot `
        'src\server\EAOS.SaaSManagement.Host\appsettings.Development.json'

    if (-not (Test-Path -LiteralPath $settingsPath -PathType Leaf)) {
        throw "Development settings file was not found: $settingsPath"
    }

    $settings = Get-Content -LiteralPath $settingsPath -Raw |
        ConvertFrom-Json

    $value = [string]$settings.ConnectionStrings.SaaSManagementDB
    if ([string]::IsNullOrWhiteSpace($value)) {
        throw "ConnectionStrings:SaaSManagementDB is empty in $settingsPath"
    }

    return $value
}

function Test-DatabaseExists {
    param(
        [string]$Server,
        [string]$Database,
        [string]$ConnectionString
    )

    # Prefer sqlcmd, which is commonly installed with SQL Server tooling.
    $sqlcmd = Get-Command 'sqlcmd' -ErrorAction SilentlyContinue
    if ($null -ne $sqlcmd) {
        $query = "SET NOCOUNT ON; SELECT CASE WHEN DB_ID(N'$($Database.Replace("'", "''"))') IS NULL THEN 0 ELSE 1 END;"
        $arguments = @('-S', $Server, '-d', 'master', '-Q', $query, '-h', '-1', '-W')
        if ($ConnectionString -match '(?i)Trusted_Connection\s*=\s*true|Integrated Security\s*=\s*true') {
            $arguments += '-E'
        }
        else {
            throw 'The configured connection is not using Windows integrated security. Install/use the SqlServer PowerShell module or adapt this preflight for SQL authentication; the script will not skip the database-existence check.'
        }

        $output = & $sqlcmd.Source @arguments 2>&1
        if ($LASTEXITCODE -ne 0) {
            throw "Could not verify database existence using sqlcmd. $($output -join ' ')"
        }

        $answer = (($output | ForEach-Object { "$_".Trim() }) -join '').Trim()
        if ($answer -notmatch '1') {
            throw "Database '$Database' does not exist on '$Server'. Migration was not started."
        }
        return
    }

    # Fallback to Invoke-Sqlcmd when the SqlServer module is installed.
    $invokeSqlcmd = Get-Command 'Invoke-Sqlcmd' -ErrorAction SilentlyContinue
    if ($null -ne $invokeSqlcmd) {
        if ($ConnectionString -notmatch '(?i)Trusted_Connection\s*=\s*true|Integrated Security\s*=\s*true') {
            throw 'Invoke-Sqlcmd fallback currently requires Windows integrated security.'
        }
        $safeDatabase = $Database.Replace("'", "''")
        $result = Invoke-Sqlcmd -ServerInstance $Server -Database master `
            -Query "SELECT CASE WHEN DB_ID(N'$safeDatabase') IS NULL THEN 0 ELSE 1 END AS DatabaseExists;" `
            -ErrorAction Stop
        if ([int]$result.DatabaseExists -ne 1) {
            throw "Database '$Database' does not exist on '$Server'. Migration was not started."
        }
        return
    }

    throw 'Cannot verify the target database because neither sqlcmd nor Invoke-Sqlcmd is available. Install SQL Server command-line tools or the SqlServer PowerShell module. No migration was run.'
}

try {
    $repositoryRoot = (Resolve-Path -LiteralPath $PSScriptRoot).Path
    $infrastructureProject = Join-Path $repositoryRoot `
        'src\server\EAOS.Infrastructure\EAOS.Infrastructure.csproj'
    $startupProject = Join-Path $repositoryRoot `
        'src\server\EAOS.SaaSManagement.Host\EAOS.SaaSManagement.Host.csproj'

    foreach ($path in @($infrastructureProject, $startupProject)) {
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
            throw "Expected EAOS project file not found: $path"
        }
    }

    if ($Migration -eq '0') {
        throw 'Migration target "0" is blocked because it would roll back all migrations.'
    }

    $dotnet = Get-Command 'dotnet' -ErrorAction SilentlyContinue
    if ($null -eq $dotnet) {
        throw '.NET SDK was not found. Install the .NET 10 SDK and retry.'
    }

    $connectionString = Read-ConnectionString -RepositoryRoot $repositoryRoot
    # Parse connection-string key/value pairs without depending on SqlClient.
    # Normalize aliases because SQL connection strings accept Server/Data Source
    # and Database/Initial Catalog as equivalent names.
    $connectionValues = @{}
    foreach ($part in ($connectionString -split ';')) {
        if ([string]::IsNullOrWhiteSpace($part)) { continue }
        $separator = $part.IndexOf('=')
        if ($separator -lt 1) { continue }
        $key = ($part.Substring(0, $separator) -replace '[^A-Za-z0-9]', '').ToLowerInvariant()
        $value = $part.Substring($separator + 1).Trim().Trim('"').Trim("'")
        $connectionValues[$key] = $value
    }

    $server = ''
    foreach ($key in @('server', 'datasource', 'address', 'addr', 'networkaddress')) {
        if ($connectionValues.ContainsKey($key) -and -not [string]::IsNullOrWhiteSpace($connectionValues[$key])) {
            $server = [string]$connectionValues[$key]
            break
        }
    }

    $database = ''
    foreach ($key in @('database', 'initialcatalog')) {
        if ($connectionValues.ContainsKey($key) -and -not [string]::IsNullOrWhiteSpace($connectionValues[$key])) {
            $database = [string]$connectionValues[$key]
            break
        }
    }

    if ([string]::IsNullOrWhiteSpace($server) -or [string]::IsNullOrWhiteSpace($database)) {
        throw 'The SaaSManagementDB connection string must specify both Server/Data Source and Database/Initial Catalog.'
    }

    Write-Host ''
    Write-Host 'EAOS SaaS Management database migration' -ForegroundColor Cyan
    Write-Host "Repository : $repositoryRoot"
    Write-Host "Context    : EAOS.Infrastructure.AppConfiguration.SaaSManagementDbContext"
    Write-Host "Server     : $server"
    Write-Host "Database   : $database"
    Write-Host "Target     : $(if ([string]::IsNullOrWhiteSpace($Migration)) { 'Latest migration' } else { $Migration })"
    Write-Host ''

    # EF design-time factory reads this exact environment variable first.
    # Preserve and restore the caller's value after this script exits.
    $environmentName = 'ConnectionStrings__SaaSManagementDB'
    $oldEnvironmentValue = [Environment]::GetEnvironmentVariable($environmentName, 'Process')
    [Environment]::SetEnvironmentVariable($environmentName, $connectionString, 'Process')

    Push-Location $repositoryRoot
    try {
        Write-Host 'Checking that the configured target database already exists...'
        Test-DatabaseExists -Server $server -Database $database -ConnectionString $connectionString
        Write-Host "Database exists: $database" -ForegroundColor Green

        $efBaseArguments = @(
            'ef',
            'migrations',
            'list',
            '--project', $infrastructureProject,
            '--startup-project', $startupProject,
            '--context', 'EAOS.Infrastructure.AppConfiguration.SaaSManagementDbContext',
            '--no-color'
        )

        Write-Host ''
        Write-Host 'Migration history:' -ForegroundColor Cyan
        & $dotnet.Source @efBaseArguments
        if ($LASTEXITCODE -ne 0) {
            throw "EF Core migration listing failed with exit code $LASTEXITCODE."
        }

        if ($ListOnly) {
            Write-Host ''
            Write-Host 'List-only mode: no database changes were made.' -ForegroundColor Green
            return
        }

        $updateArguments = @(
            'ef',
            'database',
            'update'
        )
        if (-not [string]::IsNullOrWhiteSpace($Migration)) {
            $updateArguments += $Migration
        }
        $updateArguments += @(
            '--project', $infrastructureProject,
            '--startup-project', $startupProject,
            '--context', 'EAOS.Infrastructure.AppConfiguration.SaaSManagementDbContext',
            '--no-color'
        )

        $targetDescription = if ([string]::IsNullOrWhiteSpace($Migration)) {
            'latest available migration'
        } else {
            "migration '$Migration'"
        }
        $action = "Apply $targetDescription to $server / $database"

        if ($WhatIfPreference) {
            Write-Host ''
            Write-Host 'WhatIf: the following command would be executed; no migration was applied:' -ForegroundColor Yellow
            Write-Host ('dotnet ' + ($updateArguments -join ' '))
            return
        }

        if (-not $Force) {
            $typedDatabase = Read-Host "To authorize migration, type the exact database name '$database'"
            if ($typedDatabase -cne $database) {
                throw 'Database confirmation did not match. No migration was applied.'
            }
        }

        if ($PSCmdlet.ShouldProcess("$server / $database", $action)) {
            Write-Host ''
            Write-Host "Applying $targetDescription..." -ForegroundColor Cyan
            & $dotnet.Source @updateArguments
            if ($LASTEXITCODE -ne 0) {
                throw "EF Core database update failed with exit code $LASTEXITCODE. Review the EF output before retrying."
            }
            Write-Host ''
            Write-Host 'Migration command completed successfully.' -ForegroundColor Green
        }
    }
    finally {
        Pop-Location
        [Environment]::SetEnvironmentVariable($environmentName, $oldEnvironmentValue, 'Process')
    }
}
catch {
    Write-Error $_
    exit 1
}
