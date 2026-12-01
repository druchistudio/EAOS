[CmdletBinding()]
param(
    [string]$RepoPath = "D:\GitHub\EAOS\DruChi-EAOS",
    [string]$BaselineTag = "EAOS-BASELINE-2026-12-01-POST-DEV002",
    [string]$FeatureBranch = "feature/EAOS-DEV-003",
    [string]$BackupRoot = "",
    [switch]$SkipGitBundle
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

function Invoke-Git {
    param([string[]]$GitArgs)
    & git -C $RepoPath @GitArgs
    if ($LASTEXITCODE -ne 0) {
        throw "Git command failed: git $($GitArgs -join ' ')"
    }
}

if (-not (Test-Path -LiteralPath $RepoPath -PathType Container)) {
    throw "Repository directory not found: $RepoPath"
}
if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    throw "Git is not installed or is not available on PATH."
}

$repo = (Resolve-Path -LiteralPath $RepoPath).Path
$gitRoot = (& git -C $repo rev-parse --show-toplevel 2>$null)
if ($LASTEXITCODE -ne 0) { throw "The selected directory is not a Git repository." }
$gitRoot = (Resolve-Path -LiteralPath $gitRoot.Trim()).Path

Write-Host "`nEAOS repository: $gitRoot" -ForegroundColor Cyan
$branch = (& git -C $gitRoot branch --show-current).Trim()
$head = (& git -C $gitRoot rev-parse HEAD).Trim()
$status = @(& git -C $gitRoot status --porcelain)
if ($LASTEXITCODE -ne 0) { throw "Unable to read Git status." }

Write-Host "Current branch : $branch"
Write-Host "Current commit : $head"

if ($status.Count -gt 0) {
    Write-Host "`nWorking tree is NOT clean. No tag or branch will be created." -ForegroundColor Yellow
    $status | ForEach-Object { Write-Host $_ }
    throw "STOP: Review, commit, or otherwise safely preserve all changes, then rerun this script. This script will not stash, reset, checkout, or discard changes."
}
if ([string]::IsNullOrWhiteSpace($branch)) {
    throw "Detached HEAD detected. Switch to the intended source branch before creating the restore point."
}

# Check whether the baseline tag already exists.
& git -C $gitRoot show-ref --verify --quiet "refs/tags/$BaselineTag"

if ($LASTEXITCODE -eq 0) {
    throw "Tag already exists: $BaselineTag. Choose a new unique tag."
}

# Check whether the feature branch already exists.
& git -C $gitRoot show-ref --verify --quiet "refs/heads/$FeatureBranch"

if ($LASTEXITCODE -eq 0) {
    throw "Local branch already exists: $FeatureBranch. Inspect it before proceeding."
}


if ([string]::IsNullOrWhiteSpace($BackupRoot)) {
    $BackupRoot = Join-Path (Split-Path -Parent $gitRoot) "EAOS-RestorePoints"
}
New-Item -ItemType Directory -Path $BackupRoot -Force | Out-Null
$stamp = Get-Date -Format "yyyyMMdd-HHmmss"
$evidenceDir = Join-Path $BackupRoot "DEV-002-$stamp"
New-Item -ItemType Directory -Path $evidenceDir -Force | Out-Null

# Capture evidence before changing the branch.
@"
EAOS DEV-002 restore point
Created local time: $(Get-Date -Format o)
Repository: $gitRoot
Source branch: $branch
Baseline commit: $head
Baseline tag: $BaselineTag
Feature branch: $FeatureBranch
"@ | Set-Content -LiteralPath (Join-Path $evidenceDir "restore-point.txt") -Encoding UTF8

& git -C $gitRoot status --short --branch | Set-Content -LiteralPath (Join-Path $evidenceDir "git-status.txt") -Encoding UTF8
& git -C $gitRoot log -1 --decorate --date=iso-strict --format=fuller | Set-Content -LiteralPath (Join-Path $evidenceDir "git-last-commit.txt") -Encoding UTF8
& git -C $gitRoot remote -v | Set-Content -LiteralPath (Join-Path $evidenceDir "git-remotes.txt") -Encoding UTF8
& git --version | Set-Content -LiteralPath (Join-Path $evidenceDir "git-version.txt") -Encoding UTF8

if (-not $SkipGitBundle) {
    $bundlePath = Join-Path $evidenceDir "EAOS-DEV-002-baseline.bundle"
    & git -C $gitRoot bundle create $bundlePath --all
    if ($LASTEXITCODE -ne 0) { throw "Git bundle creation failed. Tag and branch have not yet been created." }
    & git -C $gitRoot bundle verify $bundlePath
    if ($LASTEXITCODE -ne 0) { throw "Git bundle verification failed. Do not treat this as a verified backup." }
}

# Annotated tag records the exact committed state. Do not force-move it.
Invoke-Git @("tag", "-a", $BaselineTag, $head, "-m", "EAOS restore point after accepted DEV-002; before DEV-003")
$tagCommit = (& git -C $gitRoot rev-parse "$BaselineTag^{commit}").Trim()
if ($tagCommit -ne $head) { throw "Tag verification failed: tag does not resolve to the captured HEAD." }

# Create feature branch from the tagged baseline, then switch to it.
Invoke-Git @("switch", "-c", $FeatureBranch, $BaselineTag)
$current = (& git -C $gitRoot branch --show-current).Trim()
if ($current -ne $FeatureBranch) { throw "Feature branch verification failed." }

@"
Feature branch created: $current
Baseline tag: $BaselineTag
Baseline commit: $head
Current commit: $((& git -C $gitRoot rev-parse HEAD).Trim())
"@ | Set-Content -LiteralPath (Join-Path $evidenceDir "branch-created.txt") -Encoding UTF8

Write-Host "`nRestore point and feature branch created." -ForegroundColor Green
Write-Host "Tag          : $BaselineTag"
Write-Host "Feature      : $FeatureBranch"
Write-Host "Commit       : $head"
Write-Host "Evidence     : $evidenceDir"
Write-Host "`nIMPORTANT: This Git restore point does not back up SQL Server databases, ignored files, secrets, or external assets."
