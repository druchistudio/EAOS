# EAOS Restore Point and Branch Safety Guide
## Baseline: accepted DEV-002, before DEV-003

**Guide date:** 1 December 2026  
**Repository:** `D:\GitHub\EAOS\DruChi-EAOS`  
**Suggested baseline tag:** `EAOS-BASELINE-2026-12-01-POST-DEV002`  
**Suggested working branch:** `feature/EAOS-DEV-003`

## 1. Purpose and safety boundary

This procedure preserves the accepted EAOS-DEV-002 source state before any DEV-003 implementation work. DEV-003 work must occur on a separate feature branch. The baseline tag is an immutable reference point; do not move, delete, or force-update it.

This is a Git source-control restore point. It does **not**, by itself, back up SQL Server databases, ignored files, local secrets, user uploads, external assets, or machine configuration. Back up those separately where applicable.

The scripts are deliberately conservative:
- They stop if the working tree is dirty.
- They do not automatically commit, stash, reset, clean, overwrite, or delete files.
- The restore script creates a new recovery branch; it does not reset an existing branch.
- Branch switching refuses a dirty tree by default. Stashing requires an explicit switch and typed confirmation.

## 2. Files in this package

| Script | Purpose |
|---|---|
| `New-EAOSRestorePoint-DEV003.ps1` | Checks Git state, captures evidence, creates and verifies an optional Git bundle, creates the annotated baseline tag, and creates/switches to the DEV-003 feature branch. |
| `New-EAOSRecoveryBranch.ps1` | Creates a new recovery branch from the baseline tag without altering existing branches. |
| `Switch-EAOSBranch-Safely.ps1` | Switches to an existing local or tracked remote branch with dirty-tree protection. |

## 3. Pre-flight checklist

Before running the restore-point script:

1. Close tools that may be writing generated files, if practical.
2. Open PowerShell in a normal user session with access to the repository.
3. Review all changes in the working tree, including untracked files.
4. Decide how legitimate changes should be preserved:
   - Commit them to the intended source branch, with an accurate commit message; or
   - Stop and arrange a separately verified backup/commit strategy.
5. Do not use `git reset --hard`, `git clean`, or a blind stash to make the tree appear clean.
6. Confirm the current branch is the intended DEV-002 accepted baseline branch.
7. Confirm no one is concurrently modifying the same working tree.

Useful inspection commands:

```powershell
Set-Location "D:\GitHub\EAOS\DruChi-EAOS"
git status --short --branch
git branch --show-current
git rev-parse HEAD
git log -1 --decorate --date=iso-strict --format=fuller
git diff
git diff --cached
git ls-files --others --exclude-standard
```

**Stop condition:** If `git status --porcelain` returns any entries, do not create the baseline tag yet. Review and preserve those changes first. A Git tag points to a commit; it does not include uncommitted working-tree changes.

## 4. Create the restore point and DEV-003 branch

Copy the three `.ps1` scripts to a safe local tools folder outside the repository, or run them from the package directory.

```powershell
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
& "C:\Path\To\New-EAOSRestorePoint-DEV003.ps1"
```

Optional parameters:

```powershell
& "C:\Path\To\New-EAOSRestorePoint-DEV003.ps1" `
  -RepoPath "D:\GitHub\EAOS\DruChi-EAOS" `
  -BaselineTag "EAOS-BASELINE-2026-12-01-POST-DEV002" `
  -FeatureBranch "feature/EAOS-DEV-003" `
  -BackupRoot "D:\EAOS-Backups"
```

The script:
1. Confirms repository identity and current branch/commit.
2. Stops if the working tree is dirty, detached, or the tag/branch already exists.
3. Captures Git status, last commit, remotes and Git version as evidence.
4. Creates and verifies a Git bundle (unless `-SkipGitBundle` is supplied).
5. Creates an annotated tag at the exact current commit.
6. Verifies that the tag resolves to that commit.
7. Creates and switches to `feature/EAOS-DEV-003` from the tag.
8. Writes a small evidence record to the backup folder.

Review the evidence directory printed by the script. Keep it outside the repository and copy it to a second storage location.

## 5. Verify the baseline and branch

Run:

```powershell
git status --short --branch
git branch --show-current
git show --no-patch --decorate EAOS-BASELINE-2026-12-01-POST-DEV002
git rev-parse EAOS-BASELINE-2026-12-01-POST-DEV002^{commit}
git rev-parse <baseline-tag>^{commit}
git bundle verify "D:\EAOS-Backups\<evidence-folder>\EAOS-DEV-002-baseline.bundle"
```

PowerShell treats some braces specially in unquoted arguments; quote the tag expression as shown:

```powershell
git rev-parse "EAOS-BASELINE-2026-12-01-POST-DEV002^{commit}"
```

The tag commit and the commit recorded in `restore-point.txt` must match. The feature branch should initially point to the same commit. Confirm with:

```powershell
git rev-parse HEAD
git rev-parse "EAOS-BASELINE-2026-12-01-POST-DEV002^{commit}"
```

## 6. Rollback strategy

### Preferred: non-destructive recovery branch

If DEV-003 work must be abandoned, preserve the current work for diagnosis and create a separate recovery branch from the baseline:

```powershell
& "C:\Path\To\New-EAOSRecoveryBranch.ps1"
```

Or:

```powershell
& "C:\Path\To\New-EAOSRecoveryBranch.ps1" `
  -RepoPath "D:\GitHub\EAOS\DruChi-EAOS" `
  -BaselineTag "EAOS-BASELINE-2026-12-01-POST-DEV002"
```

This creates a new branch such as `recovery/EAOS-DEV-002-20261201-...`. It does not delete or reset `feature/EAOS-DEV-003`.

### Alternative: inspect the baseline in a separate worktree

This is useful when you want to compare or run the baseline without changing the current working directory:

```powershell
git worktree add "..\DruChi-EAOS-DEV002-restore" "EAOS-BASELINE-2026-12-01-POST-DEV002"
```

Remove the worktree only after confirming it contains no needed work:

```powershell
git worktree remove "..\DruChi-EAOS-DEV002-restore"
```

### Avoid destructive rollback

Do not use `git reset --hard <tag>` or `git clean -fdx` as the normal rollback procedure. These can permanently discard uncommitted or ignored work. Do not force-move the baseline tag. If the owner later explicitly requests moving the main development line back to the baseline, first preserve all current work in a branch or bundle and obtain explicit approval for the exact destructive operation.

## 7. Switching branches safely

Default (recommended):

```powershell
& "C:\Path\To\Switch-EAOSBranch-Safely.ps1" -TargetBranch "main"
```

Switch back to DEV-003:

```powershell
& "C:\Path\To\Switch-EAOSBranch-Safely.ps1" -TargetBranch "feature/EAOS-DEV-003"
```

The script refuses to switch if there are uncommitted changes. Commit changes first, or deliberately use its optional stash path:

```powershell
& "C:\Path\To\Switch-EAOSBranch-Safely.ps1" `
  -TargetBranch "main" `
  -AllowStash
```

If `-AllowStash` is supplied, the script displays the changes and requires you to type `STASH`. It stashes tracked and untracked changes with a descriptive message. After switching, inspect:

```powershell
git stash list
git stash show --stat "stash@{0}"
```

Apply only the correct stash, on the intended branch:

```powershell
git stash apply "stash@{0}"
```

Review the result and tests before dropping the stash. Prefer `apply` over `pop`; `apply` leaves the stash available for recovery.

## 8. SQL Server and non-Git data

If `SaaSManagementDB` or any other local database contains state needed to reproduce the accepted DEV-002 result, take a SQL Server native backup before implementation. The backup should be created using an approved SQL Server tool or DBA-reviewed command, stored outside the repository, and verified.

Record:
- Database name and SQL Server instance/version.
- Backup timestamp and exact `.bak` path.
- Backup operation success and verification result (`RESTORE VERIFYONLY` or equivalent).
- Whether a test restore was performed and where.

Do not place credentials, connection strings, certificates, API keys, or other secrets in this guide, Git, script output, or the evidence directory. Back up secrets/configuration only through the organization's approved secure process.

A Git rollback does not roll back database migrations or external service state. If a task changes persistent data, its task specification must define a separate database rollback/forward-recovery procedure before implementation.

## 9. Development controls after the snapshot

- Do not begin implementation merely because the branch exists.
- DEV-003 specification and each atomic increment require owner approval under EAOS governance.
- Inspect the actual repository before finalizing file paths or manifests.
- Approve exact, small file manifests and verification commands for each increment.
- Capture build/test results and screenshots or other visible output at agreed checkpoints.
- Review the first usable UI output before authorizing subsequent increments.
- Do not merge the feature branch until the owner accepts the implementation and verification evidence.
- Keep DEV-002 accepted source state and its restore point unchanged.

## 10. Recovery validation record

Complete this record after running the scripts:

| Check | Result / evidence |
|---|---|
| Source branch and commit confirmed | |
| Working tree clean before tagging | |
| Baseline tag created | |
| Tag resolves to recorded commit | |
| Git bundle created and verified | |
| DEV-003 branch created from baseline | |
| Evidence directory copied to secondary storage | |
| SQL Server backup completed (if applicable) | |
| Recovery branch or worktree procedure tested | |
| Build/test baseline results recorded | |

**Do not mark any check complete until it has actually been executed and verified.**
