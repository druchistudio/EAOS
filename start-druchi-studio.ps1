<#
.SYNOPSIS
Starts and stops the DruChi Studio development environment.

.DESCRIPTION
Starts the EAOS development processes discovered in this repository: EAOS.Host,
the SaaS Management host when that project exists, DruChi Studio, the SMP
frontend, DruChi Commerce, and DruChi Academic. Each process is tracked on its
own. Use -Headless to hide the windows, -Status to print URLs and readiness,
and -Stop to stop only processes this script started.

The script reads ports and launch commands from launch settings, Vite config,
package scripts, and ProductDomains. It does not change application
configuration. Process ownership is stored under .runtime\druchi-studio.

Requires Windows PowerShell 5.1 or PowerShell 7, the .NET SDK, and pnpm.
Install repository dependencies with pnpm install before the first startup.

.PARAMETER Headless
Starts the API and the UI without visible console windows. The script returns
after the readiness checks. Output is written to the log files.

.PARAMETER Stop
Stops the processes started by this script, including their child processes,
then removes their tracking records. Already exited processes are reported and
their stale records are removed. -Stop takes precedence and does not start anything.

.PARAMETER Status
Prints each discovered service URL, readiness, the log directory, and any
application that has no development entry point. -Status does not start or
stop processes.

.EXAMPLE
.\start-druchi-studio.ps1

Start the backend and frontend, each in its own visible PowerShell window.

.EXAMPLE
.\start-druchi-studio.ps1 -Headless

Start both applications with no application windows, then return to the caller.

.EXAMPLE
.\start-druchi-studio.ps1 -Stop

Stop all applications started by this script.

.EXAMPLE
powershell.exe -NoProfile -File 'C:\Source\EAOS\DruChi-EAOS\start-druchi-studio.ps1' -Headless

Run the script by full path from any working directory. Quote the path when it
contains spaces. powershell.exe -File also returns the script's exit code.

.EXAMPLE
Get-Help .\start-druchi-studio.ps1 -Full

Display this help.

.NOTES
Logs:
  .runtime\druchi-studio\logs\backend.log
  .runtime\druchi-studio\logs\backend-error.log
  .runtime\druchi-studio\logs\frontend.log
  .runtime\druchi-studio\logs\frontend-error.log

Process records:
  .runtime\druchi-studio\backend.json
  .runtime\druchi-studio\frontend.json

Exit codes:
  0  Startup succeeded, or stop completed (including already stopped).
  1  Startup failed. Processes started by that attempt are stopped. Logs remain.
  2  A managed instance is already running. Nothing new was started.
  3  A configured port is held by a process this script does not own. It is not stopped.
  4  Stop could not terminate an owned process.

When the script is run inside an existing PowerShell session, it sets
$LASTEXITCODE and leaves that session open. Run it with powershell.exe -File
when the calling process must receive the exit code.

Troubleshooting:
  - Port in use: stop the program using that port, or run -Stop if this script
    owns it. The script never stops an unrelated process.
  - API not ready: read backend-error.log. The first dotnet run compiles the host.
  - UI not ready: read frontend-error.log. pnpm install must have been run.
  - Stale PID file: run -Stop. A reused PID is left alone and the record is removed.
#>
#Requires -Version 5.1

[CmdletBinding()]
param(
    [switch]$Headless,
    [switch]$Stop,
    [switch]$Status
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

function Get-LaunchAuthority {
    param([string]$Path, [string]$ProfileName)
    $launch = Get-Content -LiteralPath $Path -Raw | ConvertFrom-Json
    $profile = $launch.profiles.$ProfileName
    if ($null -eq $profile -or [string]::IsNullOrWhiteSpace([string]$profile.applicationUrl)) {
        throw "$ProfileName launch profile has no applicationUrl."
    }
    $urls = @([string]$profile.applicationUrl -split ';' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    $selected = $urls | Where-Object { $_ -match '^https?://' } | Select-Object -First 1
    if ([string]::IsNullOrWhiteSpace($selected)) {
        throw "$ProfileName applicationUrl is not an http(s) address: $($profile.applicationUrl)"
    }
    return ([Uri]$selected.TrimEnd('/')).GetLeftPart([UriPartial]::Authority)
}

function Get-VitePort {
    param([string]$Path)
    $match = [regex]::Match((Get-Content -LiteralPath $Path -Raw), 'port:\s*(\d+)')
    if (-not $match.Success) {
        throw "Could not read the Vite server port from $Path"
    }
    return [int]$match.Groups[1].Value
}

function Get-ProductPort {
    param([string]$Path, [string]$Code)
    $match = [regex]::Match((Get-Content -LiteralPath $Path -Raw), "(?m)^\s*(\d+)\s*=>\s*`"$Code`"")
    if (-not $match.Success) {
        return $null
    }
    return [int]$match.Groups[1].Value
}

function Get-ScriptPort {
    param($PackageJson, [string]$ScriptName)
    $scripts = $PackageJson.scripts
    if ($null -eq $scripts -or -not ($scripts.PSObject.Properties.Name -contains $ScriptName)) {
        return $null
    }
    $script = [string]$scripts.$ScriptName
    if ([string]::IsNullOrWhiteSpace($script)) {
        return $null
    }
    $match = [regex]::Match($script, '--port(?:=|\s+)(\d+)')
    if ($match.Success) {
        return [int]$match.Groups[1].Value
    }
    return $null
}

function New-DevService {
    param(
        [string]$Id, [string]$Label, [string]$Kind, [string]$Url, [int]$Port, [string]$HealthUrl, [string]$HealthMarker,
        [string]$FilePath, [string]$Arguments, [string]$WorkingDirectory, [string]$CommandMarker, [string]$Title,
        [int]$Timeout, [string]$EntryNote, [string]$LogDirectory
    )
    return [pscustomobject]@{
        Id               = $Id
        Label            = $Label
        Kind             = $Kind
        Url              = $Url
        Port             = $Port
        HealthUrl        = $HealthUrl
        HealthMarker     = $HealthMarker
        FilePath         = $FilePath
        Arguments        = $Arguments
        WorkingDirectory = $WorkingDirectory
        StartupCommand   = ("{0} {1}" -f $FilePath, $Arguments)
        CommandMarker    = $CommandMarker
        Title            = $Title
        Timeout          = $Timeout
        EntryNote        = $EntryNote
        StdOutLog        = (Join-Path $LogDirectory "$Id.log")
        StdErrLog        = (Join-Path $LogDirectory "$Id-error.log")
    }
}

function Get-RepositoryConfiguration {
    $root = $PSScriptRoot
    if ([string]::IsNullOrWhiteSpace($root)) {
        throw "Cannot resolve the repository root from PSScriptRoot."
    }

    $hostProject = Join-Path $root "src\server\EAOS.Host\EAOS.Host.csproj"
    $hostLaunch = Join-Path $root "src\server\EAOS.Host\Properties\launchSettings.json"
    $saasProject = Join-Path $root "src\server\EAOS.SaaSManagement.Host\EAOS.SaaSManagement.Host.csproj"
    $saasLaunch = Join-Path $root "src\server\EAOS.SaaSManagement.Host\Properties\launchSettings.json"
    $studioVite = Join-Path $root "src\clients\web\druchi-studio\vite.config.ts"
    $studioPackage = Join-Path $root "src\clients\web\druchi-studio\package.json"
    $applicationVite = Join-Path $root "src\clients\web\application\vite.config.ts"
    $applicationPackage = Join-Path $root "src\clients\web\application\package.json"
    $productDomains = Join-Path $root "src\server\EAOS.Host\PlatformFoundation\ProductDomains.cs"
    $rootPackage = Join-Path $root "package.json"
    foreach ($required in @($hostProject, $hostLaunch, $studioVite, $studioPackage, $applicationVite, $applicationPackage, $productDomains, $rootPackage)) {
        if (-not (Test-Path -LiteralPath $required)) {
            throw "Required repository file was not found: $required"
        }
    }

    $dotnet = Get-Command -Name dotnet -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    $pnpm = Get-Command -Name pnpm.cmd -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($null -eq $pnpm) {
        $pnpm = Get-Command -Name pnpm -ErrorAction SilentlyContinue | Select-Object -First 1
    }
    $dotnetPath = $(if ($null -eq $dotnet) { "" } else { $dotnet.Source })
    $pnpmPath = $(if ($null -eq $pnpm) { "" } else { $pnpm.Source })
    $runtime = Join-Path $root ".runtime\druchi-studio"
    $logs = Join-Path $runtime "logs"
    $studioPackageJson = Get-Content -LiteralPath $studioPackage -Raw | ConvertFrom-Json
    $applicationPackageJson = Get-Content -LiteralPath $applicationPackage -Raw | ConvertFrom-Json
    $studioName = [string]$studioPackageJson.name
    $applicationName = [string]$applicationPackageJson.name
    $hostAuthority = Get-LaunchAuthority -Path $hostLaunch -ProfileName "EAOS.Host"
    $hostUri = [Uri]$hostAuthority
    $studioPort = Get-VitePort -Path $studioVite
    $commercePort = Get-VitePort -Path $applicationVite
    $mappedCommerce = Get-ProductPort -Path $productDomains -Code "commerce"
    if ($null -ne $mappedCommerce -and $commercePort -ne $mappedCommerce) {
        throw "Commerce Vite port $commercePort does not match ProductDomains port $mappedCommerce."
    }
    $academicPort = Get-ScriptPort -PackageJson $applicationPackageJson -ScriptName "dev:academic"
    $mappedAcademic = Get-ProductPort -Path $productDomains -Code "academy"
    $smpPort = Get-ScriptPort -PackageJson $studioPackageJson -ScriptName "dev:smp"
    $services = @()
    $unavailable = @()

    $services += New-DevService -Id "eaos-host" -Label "EAOS Host API" -Kind "api" -Url $hostAuthority -Port $hostUri.Port -HealthUrl ($hostAuthority + "/health") -HealthMarker "EAOS.Host" -FilePath $dotnetPath -Arguments ("run --project {0} --launch-profile {1}" -f (Format-CommandArgument $hostProject), (Format-CommandArgument "EAOS.Host")) -WorkingDirectory $root -CommandMarker $hostProject -Title "EAOS Host API" -Timeout 300 -EntryNote "Shared backend API" -LogDirectory $logs

    if ((Test-Path -LiteralPath $saasProject) -and (Test-Path -LiteralPath $saasLaunch)) {
        $saasAuthority = Get-LaunchAuthority -Path $saasLaunch -ProfileName "EAOS.SaaSManagement.Host"
        $saasUri = [Uri]$saasAuthority
        $services += New-DevService -Id "saas-management" -Label "SMP API" -Kind "api" -Url $saasAuthority -Port $saasUri.Port -HealthUrl ($saasAuthority + "/health") -HealthMarker "EAOS.SaaSManagement.Host" -FilePath $dotnetPath -Arguments ("run --project {0} --launch-profile {1}" -f (Format-CommandArgument $saasProject), (Format-CommandArgument "EAOS.SaaSManagement.Host")) -WorkingDirectory $root -CommandMarker $saasProject -Title "SMP API" -Timeout 300 -EntryNote "Separate SaaS Management host" -LogDirectory $logs
    }
    else {
        $unavailable += "EAOS.SaaSManagement.Host was not found. The SMP API was not started."
    }

    if ($null -eq $smpPort) {
        $unavailable += "$studioName has no dev:smp script. The SMP frontend was not started."
    }
    else {
        $services += New-DevService -Id "smp" -Label "SMP frontend" -Kind "ui" -Url "http://127.0.0.1:$smpPort/" -Port $smpPort -HealthUrl "http://127.0.0.1:$smpPort/" -HealthMarker "" -FilePath $pnpmPath -Arguments "--filter $studioName dev:smp" -WorkingDirectory $root -CommandMarker "--filter $studioName dev:smp" -Title "SMP frontend" -Timeout 120 -EntryNote "SMP sign-in" -LogDirectory $logs
    }

    $services += New-DevService -Id "studio" -Label "DruChi Studio" -Kind "ui" -Url "http://127.0.0.1:$studioPort/" -Port $studioPort -HealthUrl "http://127.0.0.1:$studioPort/" -HealthMarker "" -FilePath $pnpmPath -Arguments "--filter $studioName dev" -WorkingDirectory $root -CommandMarker "--filter $studioName dev" -Title "DruChi Studio" -Timeout 120 -EntryNote "Main Studio entry point" -LogDirectory $logs
    $services += New-DevService -Id "commerce" -Label "DruChi Commerce" -Kind "ui" -Url "http://127.0.0.1:$commercePort/" -Port $commercePort -HealthUrl "http://127.0.0.1:$commercePort/" -HealthMarker "" -FilePath $pnpmPath -Arguments "--filter $applicationName dev" -WorkingDirectory $root -CommandMarker "--filter $applicationName dev" -Title "DruChi Commerce" -Timeout 120 -EntryNote "Commerce application" -LogDirectory $logs

    if ($null -eq $academicPort -or $null -eq $mappedAcademic) {
        $unavailable += "DruChi Academic has no dev:academic script mapped to the academy development port. It was not started."
    }
    elseif ($academicPort -ne $mappedAcademic) {
        throw "Academic script port $academicPort does not match ProductDomains port $mappedAcademic."
    }
    else {
        $services += New-DevService -Id "academic" -Label "DruChi Academic" -Kind "ui" -Url "http://127.0.0.1:$academicPort/" -Port $academicPort -HealthUrl "http://127.0.0.1:$academicPort/" -HealthMarker "" -FilePath $pnpmPath -Arguments "--filter $applicationName dev:academic" -WorkingDirectory $root -CommandMarker "--filter $applicationName dev:academic" -Title "DruChi Academic" -Timeout 120 -EntryNote "Academic application" -LogDirectory $logs
    }

    foreach ($code in @("resort", "crm")) {
        $port = Get-ProductPort -Path $productDomains -Code $code
        $scriptName = "dev:$code"
        $scriptPort = Get-ScriptPort -PackageJson $applicationPackageJson -ScriptName $scriptName
        if ($null -ne $port -and $null -eq $scriptPort) {
            $unavailable += "Product '$code' is mapped to development port $port and has no $scriptName package script. It was not started."
        }
    }

    return [pscustomobject]@{
        RepositoryRoot   = $root
        RuntimeDirectory = $runtime
        LogDirectory     = $logs
        Services         = @($services)
        Unavailable      = @($unavailable)
        DotNetPath       = $dotnetPath
        PnpmPath         = $pnpmPath
    }
}

function Initialize-RuntimeDirectory {
    param($Config)
    New-Item -ItemType Directory -Force -Path $Config.LogDirectory | Out-Null
    $runner = Join-Path $Config.RuntimeDirectory "visible-runner.ps1"
    @(
        'param('
        '    [Parameter(Mandatory = $true)][string]$Spec'
        ')'
        '$ErrorActionPreference = "Continue"'
        '$launch = Get-Content -LiteralPath $Spec -Raw | ConvertFrom-Json'
        'try { $Host.UI.RawUI.WindowTitle = [string]$launch.Title } catch {}'
        'Set-Location -LiteralPath ([string]$launch.WorkingDirectory)'
        'Write-Host ([string]$launch.Title)'
        'Write-Host ("Command: {0} {1}" -f $launch.FilePath, $launch.Arguments)'
        'Write-Host ("Stdout log: {0}" -f $launch.StdOutLog)'
        'Write-Host ("Stderr log: {0}" -f $launch.StdErrLog)'
        'Write-Host ""'
        '$startInfo = New-Object System.Diagnostics.ProcessStartInfo'
        '$startInfo.FileName = [string]$launch.FilePath'
        '$startInfo.Arguments = [string]$launch.Arguments'
        '$startInfo.WorkingDirectory = [string]$launch.WorkingDirectory'
        '$startInfo.UseShellExecute = $false'
        '$startInfo.RedirectStandardOutput = $true'
        '$startInfo.RedirectStandardError = $true'
        '$startInfo.CreateNoWindow = $true'
        '$child = New-Object System.Diagnostics.Process'
        '$child.StartInfo = $startInfo'
        '$stdoutAction = {'
        '    if ($null -ne $Event.SourceEventArgs.Data) {'
        '        Write-Host $Event.SourceEventArgs.Data'
        '        Add-Content -LiteralPath $Event.MessageData -Value $Event.SourceEventArgs.Data -Encoding UTF8'
        '    }'
        '}'
        '$stderrAction = {'
        '    if ($null -ne $Event.SourceEventArgs.Data) {'
        '        Write-Host $Event.SourceEventArgs.Data -ForegroundColor Yellow'
        '        Add-Content -LiteralPath $Event.MessageData -Value $Event.SourceEventArgs.Data -Encoding UTF8'
        '    }'
        '}'
        'Register-ObjectEvent -InputObject $child -EventName OutputDataReceived -Action $stdoutAction -MessageData ([string]$launch.StdOutLog) | Out-Null'
        'Register-ObjectEvent -InputObject $child -EventName ErrorDataReceived -Action $stderrAction -MessageData ([string]$launch.StdErrLog) | Out-Null'
        '[void]$child.Start()'
        '$child.BeginOutputReadLine()'
        '$child.BeginErrorReadLine()'
        'Write-Host "Child process id: $($child.Id)"'
        'while (-not $child.HasExited) { Start-Sleep -Milliseconds 200 }'
        'Start-Sleep -Milliseconds 400'
        'Write-Host ""'
        'Write-Host "Process exited with code $($child.ExitCode). This window can be closed."'
    ) | Set-Content -LiteralPath $runner -Encoding UTF8
    return $runner
}

function Get-RecordPath {
    param($Config, [string]$Application)
    return (Join-Path $Config.RuntimeDirectory "$Application.json")
}

function Save-ProcessRecord {
    param($Config, [string]$Application, $Record)
    $path = Get-RecordPath -Config $Config -Application $Application
    $Record | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $path -Encoding UTF8
}

function Read-ProcessRecord {
    param($Config, [string]$Application)
    $path = Get-RecordPath -Config $Config -Application $Application
    if (-not (Test-Path -LiteralPath $path)) {
        return $null
    }
    return (Get-Content -LiteralPath $path -Raw | ConvertFrom-Json)
}

function Remove-ProcessRecord {
    param($Config, [string]$Application)
    $path = Get-RecordPath -Config $Config -Application $Application
    if (Test-Path -LiteralPath $path) {
        Remove-Item -LiteralPath $path -Force
    }
}

function Get-ProcessDetails {
    param([int]$ProcessId)
    return (Get-CimInstance -ClassName Win32_Process -Filter "ProcessId=$ProcessId" -ErrorAction SilentlyContinue)
}

function Test-ManagedProcess {
    param($Record)
    $processId = [int]$Record.ProcessId
    $details = Get-ProcessDetails -ProcessId $processId
    if ($null -eq $details) {
        return "Exited"
    }
    $commandLine = [string]$details.CommandLine
    $marker = [string]$Record.CommandMarker
    $recordedLine = ""
    if ($Record.PSObject.Properties.Name -contains "CommandLine") {
        $recordedLine = [string]$Record.CommandLine
    }
    $nameMatches = [string]$details.Name -eq [string]$Record.ProcessName
    $markerMatches = Test-CommandMarker -CommandLine $commandLine -Marker $marker
    $lineMatches = -not [string]::IsNullOrWhiteSpace($recordedLine) -and $commandLine -eq $recordedLine
    if ($nameMatches -and ($markerMatches -or $lineMatches)) {
        return "Running"
    }
    return "Reused"
}

function Test-CommandMarker {
    param([string]$CommandLine, [string]$Marker)
    if ([string]::IsNullOrWhiteSpace($Marker)) {
        return $false
    }
    $index = $CommandLine.IndexOf($Marker, [StringComparison]::OrdinalIgnoreCase)
    if ($index -lt 0) {
        return $false
    }
    $after = $index + $Marker.Length
    if ($after -ge $CommandLine.Length) {
        return $true
    }
    return ([string]$CommandLine[$after]) -notmatch '^[A-Za-z0-9:_]$'
}

function Get-ManagedProcesses {
    param($Config)
    $items = @()
    $names = @($Config.Services | ForEach-Object { [string]$_.Id }) + @("backend", "frontend")
    $seen = @{}
    foreach ($application in $names) {
        if ($seen.ContainsKey($application)) {
            continue
        }
        $seen[$application] = $true
        $record = Read-ProcessRecord -Config $Config -Application $application
        if ($null -ne $record) {
            $items += [pscustomobject]@{
                Application = $application
                Record      = $record
                State       = (Test-ManagedProcess -Record $record)
            }
        }
    }
    return $items
}

function Get-DescendantProcessIds {
    param([int]$RootProcessId)
    $processes = @(Get-CimInstance -ClassName Win32_Process | Select-Object ProcessId, ParentProcessId)
    $children = @{}
    foreach ($proc in $processes) {
        $parent = [int]$proc.ParentProcessId
        if (-not $children.ContainsKey($parent)) {
            $children[$parent] = New-Object System.Collections.Generic.List[int]
        }
        $children[$parent].Add([int]$proc.ProcessId)
    }
    $result = New-Object System.Collections.Generic.List[int]
    $pending = New-Object System.Collections.Generic.Stack[int]
    $pending.Push($RootProcessId)
    while ($pending.Count -gt 0) {
        $current = $pending.Pop()
        if ($children.ContainsKey($current)) {
            foreach ($child in @($children[$current])) {
                $result.Add($child)
                $pending.Push($child)
            }
        }
    }
    return @($result)
}

function Test-PidInProcessTree {
    param([int]$ProcessId, [int]$RootProcessId)
    $current = $ProcessId
    for ($hop = 0; $hop -lt 40; $hop++) {
        if ($current -eq $RootProcessId) {
            return $true
        }
        $details = Get-ProcessDetails -ProcessId $current
        if ($null -eq $details) {
            return $false
        }
        $parent = [int]$details.ParentProcessId
        if ($parent -le 0 -or $parent -eq $current) {
            return $false
        }
        $current = $parent
    }
    return $false
}

function Get-PortListener {
    param([int]$Port)
    $pattern = "^\s*TCP\s+\S+:$Port\s+\S+\s+LISTENING\s+(\d+)\s*$"
    foreach ($line in @(& netstat.exe -ano -p tcp)) {
        $match = [regex]::Match([string]$line, $pattern)
        if ($match.Success) {
            return [int]$match.Groups[1].Value
        }
    }
    return $null
}

function Test-PortAvailability {
    param($Config, [int]$Port, [string]$Label, $Managed)
    $listener = Get-PortListener -Port $Port
    if ($null -eq $listener) {
        return [pscustomobject]@{ Status = "Free"; ProcessId = $null; Label = $Label; Port = $Port }
    }
    foreach ($item in @($Managed)) {
        if ($item.State -eq "Running" -and (Test-PidInProcessTree -ProcessId $listener -RootProcessId ([int]$item.Record.ProcessId))) {
            return [pscustomobject]@{ Status = "Managed"; ProcessId = $listener; Label = $Label; Port = $Port }
        }
    }
    $details = Get-ProcessDetails -ProcessId $listener
    $name = if ($null -eq $details) { "unknown" } else { [string]$details.Name }
    return [pscustomobject]@{ Status = "Unmanaged"; ProcessId = $listener; Name = $name; Label = $Label; Port = $Port }
}

function Format-CommandArgument {
    param([string]$Value)
    if ($Value -match '[\s"]') {
        return '"' + ($Value.Replace('"', '\"')) + '"'
    }
    return $Value
}

function Start-TrackedApplication {
    param($Config, $Service, [bool]$Hidden, [string]$RunnerPath)
    $Application = [string]$Service.Id
    $launch = $Service
    foreach ($log in @($launch.StdOutLog, $launch.StdErrLog)) {
        if (Test-Path -LiteralPath $log) {
            Remove-Item -LiteralPath $log -Force
        }
        New-Item -ItemType File -Path $log -Force | Out-Null
    }

    if ($Hidden) {
        # Windows PowerShell 5.1 splits an argument array on spaces. One quoted string keeps the project path intact.
        $process = Start-Process -FilePath $launch.FilePath -ArgumentList $launch.Arguments -WorkingDirectory $launch.WorkingDirectory -WindowStyle Hidden -RedirectStandardOutput $launch.StdOutLog -RedirectStandardError $launch.StdErrLog -PassThru
        $marker = $launch.CommandMarker
    }
    else {
        $specPath = Join-Path $Config.RuntimeDirectory "$Application-launch.json"
        $spec = [ordered]@{
            FilePath         = $launch.FilePath
            Arguments        = $launch.Arguments
            WorkingDirectory = $launch.WorkingDirectory
            StdOutLog        = $launch.StdOutLog
            StdErrLog        = $launch.StdErrLog
            Title            = $launch.Title
        }
        $spec | ConvertTo-Json | Set-Content -LiteralPath $specPath -Encoding UTF8
        $process = Start-Process -FilePath "powershell.exe" -ArgumentList @(
            "-NoExit", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", $RunnerPath, "-Spec", $specPath
        ) -WorkingDirectory $launch.WorkingDirectory -WindowStyle Normal -PassThru
        $marker = $specPath
    }

    $details = $null
    $detailDeadline = (Get-Date).AddSeconds(5)
    do {
        $details = Get-ProcessDetails -ProcessId $process.Id
        if ($null -ne $details -and -not [string]::IsNullOrWhiteSpace([string]$details.CommandLine)) {
            break
        }
        Start-Sleep -Milliseconds 200
    } while ((Get-Date) -lt $detailDeadline)
    $record = [ordered]@{
        Application      = $Application
        ProcessId        = $process.Id
        ProcessName      = if ($null -eq $details) { $process.ProcessName + ".exe" } else { [string]$details.Name }
        ExecutablePath   = if ($null -eq $details) { "" } else { [string]$details.ExecutablePath }
        CommandLine      = if ($null -eq $details) { "" } else { [string]$details.CommandLine }
        WorkingDirectory = $launch.WorkingDirectory
        StartupCommand   = $launch.StartupCommand
        StartedAt        = (Get-Date).ToString("o")
        Headless         = $Hidden
        CommandMarker    = $marker
        OwnerScript      = (Join-Path $PSScriptRoot "start-druchi-studio.ps1")
    }
    Save-ProcessRecord -Config $Config -Application $Application -Record $record
    Write-Host ("Started {0} process {1}." -f $Application, $process.Id)
    return $record
}

function Wait-ForHttpReady {
    param([string]$Url, [string]$Label, [string]$BodyMarker, [int]$TimeoutSeconds)
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    $nextReport = (Get-Date).AddSeconds(5)
    while ((Get-Date) -lt $deadline) {
        try {
            $response = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 5
            $status = [int]$response.StatusCode
            $bodyOk = [string]::IsNullOrWhiteSpace($BodyMarker) -or ([string]$response.Content).IndexOf($BodyMarker, [StringComparison]::Ordinal) -ge 0
            if ($status -ge 200 -and $status -lt 300 -and $bodyOk) {
                Write-Host "$Label ready at $Url"
                return $true
            }
        }
        catch {
            # The process can be alive before the socket accepts connections.
        }
        if ((Get-Date) -ge $nextReport) {
            Write-Host "Waiting for $Label at $Url"
            $nextReport = (Get-Date).AddSeconds(10)
        }
        Start-Sleep -Seconds 1
    }
    Write-Host "$Label did not become ready at $Url within $TimeoutSeconds seconds."
    return $false
}

function Get-RunningOwner {
    param($Managed, $Service)
    foreach ($item in @($Managed)) {
        if ($item.State -ne "Running") {
            continue
        }
        if ($item.Application -eq $Service.Id) {
            return $item
        }
        if ($Service.Id -eq "eaos-host" -and $item.Application -eq "backend") {
            return $item
        }
        if ($Service.Id -eq "studio" -and $item.Application -eq "frontend") {
            return $item
        }
    }
    return $null
}

function Test-ServiceReadiness {
    param($Service)
    try {
        $response = Invoke-WebRequest -Uri $Service.HealthUrl -UseBasicParsing -TimeoutSec 5
        $status = [int]$response.StatusCode
        $bodyOk = [string]::IsNullOrWhiteSpace([string]$Service.HealthMarker) -or ([string]$response.Content).IndexOf([string]$Service.HealthMarker, [StringComparison]::Ordinal) -ge 0
        return ($status -ge 200 -and $status -lt 300 -and $bodyOk)
    }
    catch {
        return $false
    }
}

function Stop-ManagedProcess {
    param($Config, $Record)
    $application = [string]$Record.Application
    $state = Test-ManagedProcess -Record $Record
    $processId = [int]$Record.ProcessId
    if ($state -eq "Exited") {
        Remove-ProcessRecord -Config $Config -Application $application
        Write-Host "$application was already stopped (process $processId is not running). Removed its tracking record."
        return $true
    }
    if ($state -eq "Reused") {
        Remove-ProcessRecord -Config $Config -Application $application
        Write-Host "$application tracking record pointed at process $processId, which is not the process started by this script. It was not stopped. Removed the stale record."
        return $true
    }

    Write-Host "Stopping $application process tree $processId."
    $descendants = @(Get-DescendantProcessIds -RootProcessId $processId)
    $previousPreference = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    & cmd.exe /c "taskkill /PID $processId /T >nul 2>&1"
    $deadline = (Get-Date).AddSeconds(3)
    while ((Get-Date) -lt $deadline -and $null -ne (Get-Process -Id $processId -ErrorAction SilentlyContinue)) {
        Start-Sleep -Milliseconds 300
    }
    & cmd.exe /c "taskkill /PID $processId /T /F >nul 2>&1"
    foreach ($descendant in $descendants) {
        if ($null -ne (Get-Process -Id $descendant -ErrorAction SilentlyContinue)) {
            & cmd.exe /c "taskkill /PID $descendant /T /F >nul 2>&1"
        }
    }
    $ErrorActionPreference = $previousPreference

    $verifyDeadline = (Get-Date).AddSeconds(15)
    do {
        $stillRunning = Test-ManagedProcess -Record $Record
        if ($stillRunning -ne "Running") {
            break
        }
        Start-Sleep -Milliseconds 400
    } while ((Get-Date) -lt $verifyDeadline)

    if ((Test-ManagedProcess -Record $Record) -eq "Running") {
        Write-Host "Failed to stop owned $application process $processId."
        return $false
    }
    Remove-ProcessRecord -Config $Config -Application $application
    Write-Host "Stopped $application."
    return $true
}

function Stop-AllApplications {
    param($Config)
    $managed = @(Get-ManagedProcesses -Config $Config)
    if ($managed.Count -eq 0) {
        Write-Host "No managed DruChi Studio processes are recorded. Nothing was stopped."
        return 0
    }
    $ok = $true
    foreach ($item in $managed) {
        if (-not (Stop-ManagedProcess -Config $Config -Record $item.Record)) {
            $ok = $false
        }
    }
    if ($ok) { return 0 }
    return 4
}

function Stop-CurrentAttempt {
    param($Config, [string[]]$Applications)
    foreach ($application in $Applications) {
        $record = Read-ProcessRecord -Config $Config -Application $application
        if ($null -ne $record) {
            [void](Stop-ManagedProcess -Config $Config -Record $record)
        }
    }
}

function Write-StartupSummary {
    param($Config, [bool]$Hidden)
    $managed = @(Get-ManagedProcesses -Config $Config)
    Write-Host ""
    Write-Host "EAOS development environment"
    Write-Host ("Mode: {0}" -f $(if ($Hidden) { "headless" } else { "visible windows" }))
    Write-Host ("Logs: {0}" -f $Config.LogDirectory)
    foreach ($service in @($Config.Services)) {
        $owner = Get-RunningOwner -Managed $managed -Service $service
        $ready = $false
        if ($null -ne $owner) {
            $ready = Test-ServiceReadiness -Service $service
        }
        $state = if ($ready) { "running" } elseif ($null -ne $owner) { "process started, readiness failed" } else { "not running" }
        Write-Host ("{0} — {1} — {2}" -f $service.Label, $service.Url, $state)
        if ($service.Kind -eq "api") {
            Write-Host ("  health {0}" -f $service.HealthUrl)
        }
        else {
            Write-Host ("  {0}" -f $service.EntryNote)
        }
    }
    foreach ($note in @($Config.Unavailable)) {
        Write-Host ("Unavailable: {0}" -f $note)
    }
    $studio = @($Config.Services) | Where-Object { $_.Id -eq "studio" } | Select-Object -First 1
    if ($null -ne $studio) {
        Write-Host ("Main Studio entry point: {0}" -f $studio.Url)
    }
}

function Import-LocalIdentityTokenLifetimes {
    $names = @("IdentityTokens__AccessMinutes", "IdentityTokens__RefreshMinutes")
    $missing = @($names | Where-Object { [string]::IsNullOrWhiteSpace([Environment]::GetEnvironmentVariable($_)) })
    if ($missing.Count -eq 0) {
        return
    }

    $local = Join-Path $PSScriptRoot ".runtime\druchi-studio\identity-token-lifetimes.json"
    if (-not (Test-Path -LiteralPath $local)) {
        Write-Host "Identity token lifetimes are not configured. SMP sign-in stays unavailable until IdentityTokens__AccessMinutes and IdentityTokens__RefreshMinutes are set."
        return
    }

    $document = Get-Content -LiteralPath $local -Raw | ConvertFrom-Json
    foreach ($name in $missing) {
        $value = [string]$document.$name
        if ($value -match '^[1-9][0-9]*$') {
            [Environment]::SetEnvironmentVariable($name, $value, "Process")
        }
    }

    $stillMissing = @($names | Where-Object { [string]::IsNullOrWhiteSpace([Environment]::GetEnvironmentVariable($_)) })
    if ($stillMissing.Count -gt 0) {
        Write-Host "Identity token lifetimes are incomplete. SMP sign-in stays unavailable until both lifetimes are positive whole numbers."
    }
}

function Start-Studio {
    param($Config, [bool]$Hidden, [string]$RunnerPath)
    if ([string]::IsNullOrWhiteSpace($Config.DotNetPath)) {
        throw "dotnet was not found on PATH. Install the .NET SDK used by EAOS.Host."
    }
    if ([string]::IsNullOrWhiteSpace($Config.PnpmPath)) {
        throw "pnpm was not found on PATH. Install pnpm and run pnpm install from the repository root."
    }
    $managed = @(Get-ManagedProcesses -Config $Config)
    foreach ($item in @($managed | Where-Object { $_.State -ne "Running" })) {
        [void](Stop-ManagedProcess -Config $Config -Record $item.Record)
    }
    $managed = @(Get-ManagedProcesses -Config $Config)
    $pending = @()
    foreach ($service in @($Config.Services)) {
        $owner = Get-RunningOwner -Managed $managed -Service $service
        if ($null -ne $owner) {
            Write-Host ("{0} is already running as process {1}. No duplicate was started." -f $service.Label, $owner.Record.ProcessId)
            continue
        }
        $pending += $service
    }
    if ($pending.Count -eq 0) {
        Write-Host "Every discovered service is already running. No duplicate was started."
        Write-StartupSummary -Config $Config -Hidden $Hidden
        return 2
    }

    $blocked = @()
    foreach ($service in @($pending)) {
        $port = Test-PortAvailability -Config $Config -Port $service.Port -Label $service.Label -Managed $managed
        if ($port.Status -eq "Unmanaged") {
            $blocked += $port
        }
    }
    if ($blocked.Count -gt 0) {
        Write-Host "A configured port is already in use by a process this script does not own. Nothing new was started or stopped."
        foreach ($item in $blocked) {
            Write-Host ("  {0} port {1} is held by {2} process {3}." -f $item.Label, $item.Port, $item.Name, $item.ProcessId)
        }
        return 3
    }

    $started = New-Object System.Collections.Generic.List[string]
    try {
        foreach ($service in @($pending)) {
            $port = Test-PortAvailability -Config $Config -Port $service.Port -Label $service.Label -Managed @(Get-ManagedProcesses -Config $Config)
            if ($port.Status -eq "Unmanaged") {
                Write-Host ("{0} port {1} became occupied by unmanaged {2} process {3}. It was not stopped." -f $service.Label, $port.Port, $port.Name, $port.ProcessId)
                Stop-CurrentAttempt -Config $Config -Applications @($started)
                return 3
            }
            [void](Start-TrackedApplication -Config $Config -Service $service -Hidden $Hidden -RunnerPath $RunnerPath)
            $started.Add([string]$service.Id)
            $ready = Wait-ForHttpReady -Url $service.HealthUrl -Label $service.Label -BodyMarker ([string]$service.HealthMarker) -TimeoutSeconds ([int]$service.Timeout)
            if (-not $ready) {
                Write-Host ("{0} did not become ready. Stopping only the processes started by this attempt. Logs were kept." -f $service.Label)
                Stop-CurrentAttempt -Config $Config -Applications @($started)
                Write-StartupSummary -Config $Config -Hidden $Hidden
                return 1
            }
        }
        Write-StartupSummary -Config $Config -Hidden $Hidden
        return 0
    }
    catch {
        Write-Host "Startup failed: $($_.Exception.Message)"
        Write-Host "Stopping only the processes started by this attempt. Logs were kept."
        Stop-CurrentAttempt -Config $Config -Applications @($started)
        return 1
    }
}

function Complete-Script {
    param([int]$Code)
    $global:LASTEXITCODE = $Code
    $commandLine = [string](Get-ProcessDetails -ProcessId $PID).CommandLine
    if ($commandLine -match '(^|\s)-File(\s|$)') {
        exit $Code
    }
    if ($Code -ne 0) {
        Write-Host "Exit code: $Code"
    }
}

$config = Get-RepositoryConfiguration
[void](Initialize-RuntimeDirectory -Config $config)

if ($Stop) {
    Complete-Script -Code (Stop-AllApplications -Config $config)
}
elseif ($Status) {
    Write-StartupSummary -Config $config -Hidden $false
    Complete-Script -Code 0
}
else {
    Import-LocalIdentityTokenLifetimes
    Complete-Script -Code (Start-Studio -Config $config -Hidden ([bool]$Headless) -RunnerPath (Join-Path $config.RuntimeDirectory "visible-runner.ps1"))
}
