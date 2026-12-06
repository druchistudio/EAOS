<#
.SYNOPSIS
Starts and stops the DruChi Studio development environment.

.DESCRIPTION
Starts the EAOS.Host API and the DruChi Studio Vite UI, then waits until each
one responds. Use -Headless to run both without console windows. Use -Stop to
stop only the processes this script started.

The script reads ports and launch commands from the repository. It does not
change application configuration. Process ownership is stored under
.runtime\druchi-studio and is ignored by git.

SaaS Management (EAOS.SaaSManagement.Host on port 5088) is not started. Studio
can boot without it. Theme Designer and App Configuration call that host only
when those screens are used.

Requires Windows PowerShell 5.1 or PowerShell 7, the .NET SDK, and pnpm.
Install repository dependencies with pnpm install before the first startup.

.PARAMETER Headless
Starts the API and the UI without visible console windows. The script returns
after the readiness checks. Output is written to the log files.

.PARAMETER Stop
Stops the API and UI processes started by this script, including their child
processes, then removes their tracking records. Already exited processes are
reported and their stale records are removed. -Stop takes precedence over
-Headless and does not start anything.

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
    [switch]$Stop
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

function Get-RepositoryConfiguration {
    $root = $PSScriptRoot
    if ([string]::IsNullOrWhiteSpace($root)) {
        throw "Cannot resolve the repository root from PSScriptRoot."
    }

    $hostProject = Join-Path $root "src\server\EAOS.Host\EAOS.Host.csproj"
    $launchSettings = Join-Path $root "src\server\EAOS.Host\Properties\launchSettings.json"
    $viteConfig = Join-Path $root "src\clients\web\druchi-studio\vite.config.ts"
    $rootPackage = Join-Path $root "package.json"
    foreach ($required in @($hostProject, $launchSettings, $viteConfig, $rootPackage)) {
        if (-not (Test-Path -LiteralPath $required)) {
            throw "Required repository file was not found: $required"
        }
    }

    $launch = Get-Content -LiteralPath $launchSettings -Raw | ConvertFrom-Json
    $profile = $launch.profiles.'EAOS.Host'
    if ($null -eq $profile -or [string]::IsNullOrWhiteSpace([string]$profile.applicationUrl)) {
        throw "EAOS.Host launch profile has no applicationUrl."
    }

    $urls = @([string]$profile.applicationUrl -split ';' | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    $backendUrl = $urls | Where-Object { $_ -match '^https?://' } | Select-Object -First 1
    if ([string]::IsNullOrWhiteSpace($backendUrl)) {
        throw "EAOS.Host applicationUrl is not an http(s) address: $($profile.applicationUrl)"
    }
    $backendUri = [Uri]$backendUrl.TrimEnd('/')

    $viteText = Get-Content -LiteralPath $viteConfig -Raw
    $portMatch = [regex]::Match($viteText, 'port:\s*(\d+)')
    if (-not $portMatch.Success) {
        throw "Could not read the Vite server port from $viteConfig"
    }
    $frontendPort = [int]$portMatch.Groups[1].Value
    $frontendUrl = "http://localhost:$frontendPort/"

    $dotnet = Get-Command -Name dotnet -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    $pnpm = Get-Command -Name pnpm.cmd -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($null -eq $pnpm) {
        $pnpm = Get-Command -Name pnpm -ErrorAction SilentlyContinue | Select-Object -First 1
    }

    $runtime = Join-Path $root ".runtime\druchi-studio"
    return [pscustomobject]@{
        RepositoryRoot     = $root
        RuntimeDirectory   = $runtime
        LogDirectory       = (Join-Path $runtime "logs")
        HostProject        = $hostProject
        BackendUrl         = $backendUri.GetLeftPart([UriPartial]::Authority)
        BackendPort        = $backendUri.Port
        BackendHealthUrl   = ($backendUri.GetLeftPart([UriPartial]::Authority) + "/health")
        FrontendUrl        = $frontendUrl
        FrontendPort       = $frontendPort
        DotNetPath         = $(if ($null -eq $dotnet) { "" } else { $dotnet.Source })
        PnpmPath           = $(if ($null -eq $pnpm) { "" } else { $pnpm.Source })
        LaunchProfile      = "EAOS.Host"
        EnvironmentName    = [string]$profile.environmentVariables.ASPNETCORE_ENVIRONMENT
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
    $markerMatches = -not [string]::IsNullOrWhiteSpace($marker) -and $commandLine.IndexOf($marker, [StringComparison]::OrdinalIgnoreCase) -ge 0
    $lineMatches = -not [string]::IsNullOrWhiteSpace($recordedLine) -and $commandLine -eq $recordedLine
    if ($nameMatches -and ($markerMatches -or $lineMatches)) {
        return "Running"
    }
    return "Reused"
}

function Get-ManagedProcesses {
    param($Config)
    $items = @()
    foreach ($application in @("backend", "frontend")) {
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

function Get-ApplicationLaunch {
    param($Config, [string]$Application)
    if ($Application -eq "backend") {
        $arguments = "run --project {0} --launch-profile {1}" -f (Format-CommandArgument $Config.HostProject), (Format-CommandArgument $Config.LaunchProfile)
        return [pscustomobject]@{
            FilePath         = $Config.DotNetPath
            Arguments        = $arguments
            ArgumentList     = @("run", "--project", $Config.HostProject, "--launch-profile", $Config.LaunchProfile)
            WorkingDirectory = $Config.RepositoryRoot
            StartupCommand   = ("{0} {1}" -f $Config.DotNetPath, $arguments)
            CommandMarker    = $Config.HostProject
            Title            = "DruChi Studio backend"
            StdOutLog        = (Join-Path $Config.LogDirectory "backend.log")
            StdErrLog        = (Join-Path $Config.LogDirectory "backend-error.log")
        }
    }

    return [pscustomobject]@{
        FilePath         = $Config.PnpmPath
        Arguments        = "dev"
        ArgumentList     = @("dev")
        WorkingDirectory = $Config.RepositoryRoot
        StartupCommand   = ("{0} dev" -f $Config.PnpmPath)
        CommandMarker    = $Config.PnpmPath
        Title            = "DruChi Studio frontend"
        StdOutLog        = (Join-Path $Config.LogDirectory "frontend.log")
        StdErrLog        = (Join-Path $Config.LogDirectory "frontend-error.log")
    }
}

function Start-TrackedApplication {
    param($Config, [string]$Application, [bool]$Hidden, [string]$RunnerPath)
    $launch = Get-ApplicationLaunch -Config $Config -Application $Application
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

function Wait-ForBackendReady {
    param($Config)
    return (Wait-ForHttpReady -Url $Config.BackendHealthUrl -Label "API" -BodyMarker "EAOS.Host" -TimeoutSeconds 180)
}

function Wait-ForFrontendReady {
    param($Config)
    return (Wait-ForHttpReady -Url $Config.FrontendUrl -Label "Frontend" -BodyMarker "" -TimeoutSeconds 90)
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
    param($Config, [bool]$Hidden, [bool]$BackendReady, [bool]$FrontendReady)
    Write-Host ""
    Write-Host "DruChi Studio"
    Write-Host ("Backend:  {0}  (health {1})" -f $Config.BackendUrl, $Config.BackendHealthUrl)
    Write-Host ("Frontend: {0}" -f $Config.FrontendUrl)
    Write-Host ("Mode:     {0}" -f $(if ($Hidden) { "headless" } else { "visible windows" }))
    Write-Host ("API:      {0}" -f $(if ($BackendReady) { "ready" } else { "failed" }))
    Write-Host ("Frontend: {0}" -f $(if ($FrontendReady) { "ready" } else { "failed" }))
    Write-Host ("Logs:     {0}" -f $Config.LogDirectory)
    foreach ($application in @("backend", "frontend")) {
        $record = Read-ProcessRecord -Config $Config -Application $application
        if ($null -ne $record) {
            Write-Host ("{0} process {1} is recorded." -f $application, $record.ProcessId)
        }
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
    $running = @($managed | Where-Object { $_.State -eq "Running" })
    foreach ($item in @($managed | Where-Object { $_.State -ne "Running" })) {
        [void](Stop-ManagedProcess -Config $Config -Record $item.Record)
    }
    if ($running.Count -gt 0) {
        Write-Host "Managed DruChi Studio processes are already running. No duplicate was started. Run -Stop before starting again."
        foreach ($item in $running) {
            Write-Host ("  {0} process {1}" -f $item.Application, $item.Record.ProcessId)
        }
        return 2
    }

    $ports = @(
        (Test-PortAvailability -Config $Config -Port $Config.BackendPort -Label "API" -Managed @()),
        (Test-PortAvailability -Config $Config -Port $Config.FrontendPort -Label "Frontend" -Managed @())
    )
    $blocked = @($ports | Where-Object { $_.Status -eq "Unmanaged" })
    if ($blocked.Count -gt 0) {
        Write-Host "A configured port is already in use by a process this script does not own. Nothing was started or stopped."
        foreach ($item in $blocked) {
            Write-Host ("  {0} port {1} is held by {2} process {3}." -f $item.Label, $item.Port, $item.Name, $item.ProcessId)
        }
        return 3
    }

    $started = New-Object System.Collections.Generic.List[string]
    try {
        [void](Start-TrackedApplication -Config $Config -Application "backend" -Hidden $Hidden -RunnerPath $RunnerPath)
        $started.Add("backend")
        $backendReady = Wait-ForBackendReady -Config $Config
        if (-not $backendReady) {
            Write-Host "Backend startup failed. Stopping only the process started by this attempt. Logs were kept."
            Stop-CurrentAttempt -Config $Config -Applications @($started)
            Write-StartupSummary -Config $Config -Hidden $Hidden -BackendReady $false -FrontendReady $false
            return 1
        }

        $frontendPort = Test-PortAvailability -Config $Config -Port $Config.FrontendPort -Label "Frontend" -Managed @()
        if ($frontendPort.Status -eq "Unmanaged") {
            Write-Host ("Frontend port {0} became occupied by unmanaged {1} process {2}. It was not stopped. Rolling back only this attempt." -f $frontendPort.Port, $frontendPort.Name, $frontendPort.ProcessId)
            Stop-CurrentAttempt -Config $Config -Applications @($started)
            return 3
        }

        [void](Start-TrackedApplication -Config $Config -Application "frontend" -Hidden $Hidden -RunnerPath $RunnerPath)
        $started.Add("frontend")
        $frontendReady = Wait-ForFrontendReady -Config $Config
        if (-not $frontendReady) {
            Write-Host "Frontend startup failed. Stopping only the processes started by this attempt. Logs were kept."
            Stop-CurrentAttempt -Config $Config -Applications @($started)
            Write-StartupSummary -Config $Config -Hidden $Hidden -BackendReady $true -FrontendReady $false
            return 1
        }

        Write-StartupSummary -Config $Config -Hidden $Hidden -BackendReady $true -FrontendReady $true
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
else {
    Complete-Script -Code (Start-Studio -Config $config -Hidden ([bool]$Headless) -RunnerPath (Join-Path $config.RuntimeDirectory "visible-runner.ps1"))
}
