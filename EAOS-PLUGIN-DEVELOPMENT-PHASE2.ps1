
$ErrorActionPreference = "Stop"

$BranchName = "feature/EAOS-PLUGIN-DEVELOPMENT-PHASE2"

Write-Host "`n=== EAOS Plugin Development - Phase 2 ===" -ForegroundColor Cyan

# 1. Verify Git repository
git rev-parse --show-toplevel | Out-Null

if ($LASTEXITCODE -ne 0) {
    throw "Current directory is not a Git repository. Run this script from DruChi-EAOS root."
}

# 2. Verify clean working tree
$Status = git status --porcelain

if ($Status) {
    Write-Host $Status -ForegroundColor Yellow
    throw "Working tree is not clean. Commit or stash changes before proceeding."
}

# 3. Identify current branch
$CurrentBranch = git branch --show-current
Write-Host "Current branch: $CurrentBranch" -ForegroundColor Gray

# 4. Fetch latest remote changes
Write-Host "`nFetching origin..." -ForegroundColor Cyan
git fetch origin

if ($LASTEXITCODE -ne 0) {
    throw "Git fetch failed."
}

# 5. Ensure target branch does not already exist
git show-ref --verify --quiet "refs/heads/$BranchName"

if ($LASTEXITCODE -eq 0) {
    throw "Local branch '$BranchName' already exists. No changes made."
}

git show-ref --verify --quiet "refs/remotes/origin/$BranchName"

if ($LASTEXITCODE -eq 0) {
    throw "Remote branch '$BranchName' already exists. No changes made."
}

# 6. Create branch from latest remote base
$RemoteBase = "origin/$CurrentBranch"

git show-ref --verify --quiet "refs/remotes/$RemoteBase"

if ($LASTEXITCODE -ne 0) {
    throw "Remote tracking branch '$RemoteBase' not found."
}

Write-Host "`nCreating branch: $BranchName" -ForegroundColor Cyan

git switch -c $BranchName $RemoteBase

if ($LASTEXITCODE -ne 0) {
    throw "Branch creation or checkout failed."
}

# 7. Push branch and configure upstream
Write-Host "`nPushing new branch to origin..." -ForegroundColor Cyan

git push -u origin $BranchName

if ($LASTEXITCODE -ne 0) {
    throw "Push failed. Local branch remains available."
}

# 8. Verify
Write-Host "`n=== Branch Setup Successful ===" -ForegroundColor Green

git status
git branch -vv

Write-Host "`nActive branch: $BranchName" -ForegroundColor Green
Write-Host "Remote tracking: origin/$BranchName" -ForegroundColor Green
