[CmdletBinding()]
param(
    [string]$RepoPath = "D:\GitHub\EAOS\DruChi-EAOS",
    [Parameter(Mandatory = $true)]
    [string]$TargetBranch,
    [switch]$AllowStash
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

if (-not (Test-Path -LiteralPath $RepoPath -PathType Container)) { throw "Repository not found: $RepoPath" }
$repo = (Resolve-Path -LiteralPath $RepoPath).Path

$current = (& git -C $repo branch --show-current).Trim()
if ($LASTEXITCODE -ne 0) { throw "Unable to determine current branch." }
if ($current -eq $TargetBranch) {
    Write-Host "Already on branch: $TargetBranch" -ForegroundColor Green
    exit 0
}

$status = @(& git -C $repo status --porcelain)
if ($LASTEXITCODE -ne 0) { throw "Unable to read Git status." }

if ($status.Count -gt 0) {
    Write-Host "Working tree is not clean:" -ForegroundColor Yellow
    $status | ForEach-Object { Write-Host $_ }

    if (-not $AllowStash) {
        throw "Switch cancelled. Commit changes or rerun with -AllowStash only after reviewing the changes."
    }

    $answer = Read-Host "Create a named stash including untracked files, then switch? Type STASH to confirm"
    if ($answer -cne "STASH") { throw "User cancelled branch switch." }

    $stashMessage = "EAOS pre-switch $current to $TargetBranch $(Get-Date -Format 'yyyyMMdd-HHmmss')"
    & git -C $repo stash push --include-untracked -m $stashMessage
    if ($LASTEXITCODE -ne 0) { throw "Stash operation failed. Branch switch cancelled." }
    Write-Host "Changes stashed. Do not forget to inspect and apply the stash when appropriate." -ForegroundColor Yellow
}

$localExists = (& git -C $repo branch --list $TargetBranch).Trim()
if ($localExists) {
    & git -C $repo switch $TargetBranch
} else {
    $remoteRef = "origin/$TargetBranch"
    & git -C $repo show-ref --verify --quiet "refs/remotes/$remoteRef"
    if ($LASTEXITCODE -eq 0) {
        & git -C $repo switch --track -c $TargetBranch $remoteRef
    } else {
        throw "Branch '$TargetBranch' does not exist locally or as origin/$TargetBranch. No branch was created."
    }
}
if ($LASTEXITCODE -ne 0) { throw "Branch switch failed." }

$newBranch = (& git -C $repo branch --show-current).Trim()
Write-Host "`nNow on: $newBranch" -ForegroundColor Green
& git -C $repo status --short --branch
if ($AllowStash) {
    Write-Host "`nIf a stash was created, inspect it with: git stash list" -ForegroundColor Yellow
    Write-Host "Apply deliberately with: git stash apply stash@{0}" -ForegroundColor Yellow
    Write-Host "Do not use 'stash pop' until the applied changes have been checked."
}
