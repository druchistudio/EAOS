<#
.SYNOPSIS
Restores NuGet packages and builds every .NET project included in EAOS.sln.

.DESCRIPTION
Repository-aware EAOS build script. It resolves the repository root from its
own location, verifies the solution and .NET SDK, restores the solution,
optionally restores local .NET tools when a tool manifest exists, optionally
cleans, and builds the complete solution.

The uploaded EAOS repository snapshot contains 17 C# project files, all
represented in EAOS.sln: application/host projects, Core/platform libraries,
GST, and test projects. Building the solution therefore builds all 17
projects and their project references.

The script does not run database migrations, start/stop processes, delete
databases, alter Git state, or change package/tool versions.

.PARAMETER Configuration
Build configuration. Defaults to Debug.

.PARAMETER Clean
Run dotnet clean after restore and before build. This is optional because
cleaning can invalidate output files used by a running application.

.PARAMETER RunTests
Run the solution test suite after a successful build.

.PARAMETER SkipToolRestore
Skip dotnet tool restore. By default, tools are restored only if a local
.config/dotnet-tools.json manifest exists.

.PARAMETER NoLogo
Suppress the script's banner.

.EXAMPLE
.\build-api.ps1

.EXAMPLE
.\build-api.ps1 -Configuration Release

.EXAMPLE
.\build-api.ps1 -Clean

.EXAMPLE
.\build-api.ps1 -RunTests

.EXAMPLE
.\build-api.ps1 -Clean -RunTests
#>
#Requires -Version 5.1

[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Debug',

    [switch]$Clean,

    [switch]$RunTests,

    [switch]$SkipToolRestore,

    [switch]$NoLogo
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Invoke-DotNetStep {
    param(
        [Parameter(Mandatory = $true)]
        [string]$Title,

        [Parameter(Mandatory = $true)]
        [string[]]$Arguments
    )

    Write-Host ''
    Write-Host ('=' * 78) -ForegroundColor DarkGray
    Write-Host " $Title" -ForegroundColor Cyan
    Write-Host ('=' * 78) -ForegroundColor DarkGray
    Write-Host ('dotnet ' + ($Arguments -join ' ')) -ForegroundColor DarkGray
    Write-Host ''

    & $script:DotNetPath @Arguments
    $exitCode = $LASTEXITCODE

    if ($exitCode -ne 0) {
        throw "$Title failed with exit code $exitCode. Review the output above."
    }

    Write-Host ''
    Write-Host "$Title completed successfully." -ForegroundColor Green
}

try {
    $repositoryRoot = (Resolve-Path -LiteralPath $PSScriptRoot).Path
    $solutionPath = Join-Path $repositoryRoot 'EAOS.sln'
    $toolManifestPath = Join-Path $repositoryRoot '.config\dotnet-tools.json'

    if (-not (Test-Path -LiteralPath $solutionPath -PathType Leaf)) {
        throw "EAOS.sln was not found beside this script. Place build-api.ps1 in the EAOS repository root. Expected: $solutionPath"
    }

    $dotnetCommand = Get-Command 'dotnet' -ErrorAction SilentlyContinue
    if ($null -eq $dotnetCommand) {
        throw '.NET SDK was not found on PATH. Install the .NET 10 SDK and reopen PowerShell.'
    }
    $script:DotNetPath = $dotnetCommand.Source

    if (-not $NoLogo) {
        Write-Host ''
        Write-Host 'EAOS - Restore NuGet Packages and Build .NET Solution' -ForegroundColor Cyan
        Write-Host "Repository   : $repositoryRoot"
        Write-Host "Solution     : $solutionPath"
        Write-Host "Configuration: $Configuration"
        Write-Host "Clean first  : $([bool]$Clean)"
        Write-Host "Run tests    : $([bool]$RunTests)"
        Write-Host ''
    }

    Push-Location $repositoryRoot
    try {
        Write-Host 'Checking installed .NET SDKs...' -ForegroundColor Cyan
        & $script:DotNetPath --list-sdks
        if ($LASTEXITCODE -ne 0) {
            throw 'Unable to query installed .NET SDKs.'
        }

        $sdkOutput = & $script:DotNetPath --list-sdks
        if (($sdkOutput -join "`n") -notmatch '(^|\r?\n)10\.') {
            Write-Warning 'No .NET 10 SDK was detected in dotnet --list-sdks. EAOS projects target net10.0; restore/build may fail unless the required SDK is installed.'
        }

        # Restore all NuGet dependencies for every project in the solution.
        Invoke-DotNetStep -Title 'Restore NuGet packages for EAOS.sln' -Arguments @(
            'restore',
            $solutionPath,
            '--verbosity', 'minimal'
        )

        # Restore repository-local tools only when the repository defines them.
        if (-not $SkipToolRestore -and (Test-Path -LiteralPath $toolManifestPath -PathType Leaf)) {
            Invoke-DotNetStep -Title 'Restore repository-local .NET tools' -Arguments @(
                'tool', 'restore',
                '--tool-manifest', $toolManifestPath
            )
        }
        elseif (-not $SkipToolRestore) {
            Write-Host 'No .config/dotnet-tools.json found; skipping local tool restore.' -ForegroundColor Yellow
        }

        if ($Clean) {
            Invoke-DotNetStep -Title "Clean EAOS.sln ($Configuration)" -Arguments @(
                'clean',
                $solutionPath,
                '--configuration', $Configuration,
                '--verbosity', 'minimal'
            )
        }

        # EAOS.sln includes all 17 C# projects in the supplied repository
        # snapshot, including GST and the test projects.
        Invoke-DotNetStep -Title "Build all EAOS .NET projects ($Configuration)" -Arguments @(
            'build',
            $solutionPath,
            '--configuration', $Configuration,
            '--no-restore',
            '--verbosity', 'minimal'
        )

        if ($RunTests) {
            Invoke-DotNetStep -Title "Run EAOS solution tests ($Configuration)" -Arguments @(
                'test',
                $solutionPath,
                '--configuration', $Configuration,
                '--no-build',
                '--no-restore',
                '--verbosity', 'minimal'
            )
        }
    }
    finally {
        Pop-Location
    }

    Write-Host ''
    Write-Host ('=' * 78) -ForegroundColor DarkGray
    Write-Host 'EAOS .NET restore and build completed successfully.' -ForegroundColor Green
    if ($RunTests) {
        Write-Host 'The requested solution test run also completed successfully.' -ForegroundColor Green
    }
    else {
        Write-Host 'Tests were compiled as part of the solution build but were not executed.' -ForegroundColor Yellow
        Write-Host 'To execute them, run: .\build-api.ps1 -RunTests' -ForegroundColor Yellow
    }
    Write-Host ('=' * 78) -ForegroundColor DarkGray
}
catch {
    Write-Host ''
    Write-Host 'EAOS build failed.' -ForegroundColor Red
    Write-Error $_
    exit 1
}
