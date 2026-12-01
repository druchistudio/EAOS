[CmdletBinding()]
param(
    [string]$RepoPath = "D:\GitHub\EAOS\DruChi-EAOS",
    [string]$BaselineTag = "EAOS-BASELINE-2026-12-01-POST-DEV002",
    [string]$RecoveryBranch = ""
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

if (-not (Test-Path -LiteralPath $RepoPath -PathType Container)) { throw "Repository not found: $RepoPath" }
$repo = (Resolve-Path -LiteralPath $RepoPath).Path
$tagCommit = (& git -C $repo rev-parse "$BaselineTag^{commit}" 2>$null)
if ($LASTEXITCODE -ne 0) { throw "Baseline tag not found: $BaselineTag" }
$tagCommit = $tagCommit.Trim()

if ([string]::IsNullOrWhiteSpace($RecoveryBranch)) {
    $RecoveryBranch = "recovery/EAOS-DEV-002-" + (Get-Date -Format "yyyyMMdd-HHmmss")
}
if ((& git -C $repo branch --list $RecoveryBranch).Trim()) {
    throw "Recovery branch already exists: $RecoveryBranch. Choose another name."
}

$status = @(& git -C $repo status --porcelain)
if ($LASTEXITCODE -ne 0) { throw "Unable to read Git status." }
if ($status.Count -gt 0) {
    Write-Host "Working tree has uncommitted changes:" -ForegroundColor Yellow
    $status | ForEach-Object { Write-Host $_ }
    throw "STOP: Do not overwrite working changes. Commit them or make a separate verified backup before proceeding. This script will not stash or discard anything."
}

Write-Host "Creating a NEW recovery branch from $BaselineTag ($tagCommit)." -ForegroundColor Cyan
& git -C $repo switch -c $RecoveryBranch $BaselineTag
if ($LASTEXITCODE -ne 0) { throw "Could not create recovery branch." }

$actual = (& git -C $repo rev-parse HEAD).Trim()
if ($actual -ne $tagCommit) { throw "Recovery verification failed: HEAD differs from baseline tag." }

Write-Host "`nRecovery branch is active: $RecoveryBranch" -ForegroundColor Green
Write-Host "HEAD: $actual"
Write-Host "No existing branch, tag, or commit was reset or deleted."
Write-Host "Inspect the recovered source and restore database backups separately if required."
