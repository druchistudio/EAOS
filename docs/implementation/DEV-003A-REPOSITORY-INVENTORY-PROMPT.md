# Cursor Task — DEV-003A Repository Inventory (READ-ONLY)

**Task ID:** EAOS-DEV-003A-PREP-001  
**Purpose:** Inspect the actual EAOS checkout to prepare the exact DEV-003A implementation manifest.  
**Status:** Authorized for read-only inspection and reporting only.  
**Implementation:** NOT authorized by this prompt.

## 1. Repository and baseline

Repository: `D:\GitHub\EAOS\DruChi-EAOS`  
Expected branch: `feature/EAOS-DEV-003`  
Baseline tag: `EAOS-BASELINE-2026-12-01-POST-DEV002`

Before inspection, report:
- `git status --short --branch`
- current branch
- `git rev-parse HEAD`
- baseline tag commit (`git rev-parse "EAOS-BASELINE-2026-12-01-POST-DEV002^{commit}"`)
- whether HEAD still equals the baseline commit
- latest commit summary

Do not switch branches, stash, commit, reset, clean, tag, merge, rebase or modify any file. If the working tree is not clean or branch/baseline is unexpected, stop and report.

## 2. Governing constraints

Read and follow:
- `docs/architecture/EAOS-v1-architecture-v1.1.md`
- `docs/architecture/EAOS-v1-architecture-v1.2.md`
- `docs/governance/EAOS-ENGINEERING-GOVERNANCE.md`
- `docs/governance/EAOS-DEV-003-OWNER-APPROVAL-REGISTER-v0.1.md`
- `docs/tasks/EAOS-DEV-003-SPECIFICATION-v0.3.md`
- `docs/tasks/EAOS-DEV-003-INCREMENT-PLAN-v0.1.md`
- `docs/specifications/druchi-elements/DTS-177-druchi-elements-public-component-api.md`
- `docs/specifications/druchi-elements/DTS-178-shadcn-radix-adapter-strategy.md`

If the repository uses different exact filenames or paths, locate the authoritative files already present and report their exact paths. Do not create or rename governance files.

Hard constraints:
- React + TypeScript; do not introduce Vue.
- Tauri 2 remains the desktop/mobile shell direction; do not introduce Electron or .NET MAUI.
- DruChi Elements is the only consumer-facing shared UI API.
- shadcn/ui and Radix are internal foundation adapters only.
- Do not expose Radix/shadcn types in public consumer contracts.
- Do not introduce new dependencies or frameworks.
- Do not expand into Web Studio registries, Blocks/Sections/Pages, renderer, Theme Designer persistence, server/database/SMP, or application business components.
- Do not implement DataTable or forms in this A-inventory task.

## 3. Inspect only the relevant existing repository areas

Find and report actual paths for:
- root workspace/package manifests and package manager/lockfile;
- shared frontend UI/DruChi Elements package(s);
- current public entry points and export barrels;
- existing base components and their tests;
- shadcn/ui/Radix dependency locations and imports;
- current architecture/lint rules enforcing import boundaries;
- SMP, DruChi Studio and tenant app imports of shared UI components;
- current TypeScript, unit/interaction, build and lint scripts;
- preview, Storybook, demo, test-app or existing component showcase tooling, if any;
- relevant CI checks.

Do not scan unrelated backend, database, trading, mobile shell or product business modules except where needed to identify consumer imports.

## 4. Required analysis

For each existing UI package/component:
- exact file path;
- public export path;
- implementation foundation used;
- public TypeScript prop types and whether they leak foundation types;
- variants/sizes/defaults;
- controlled/uncontrolled behavior and callback payloads;
- theme/token consumption;
- accessibility/keyboard/focus behavior;
- test coverage;
- known consumer dependencies.

Identify the smallest useful DEV-003A component slice that proves the public API and adapter boundary. Prefer retaining compliant existing components. Do not select the entire candidate catalogue automatically.

Identify whether an existing preview facility can show a working UI output after A. Do not invent a new app, framework, package or preview server. If no suitable facility exists, report the gap and ask for owner direction.

## 5. Output required

Produce a read-only inventory report with:
1. Git/baseline preflight result.
2. Actual repository structure limited to relevant paths.
3. Package/workspace/toolchain summary.
4. Existing component/export inventory.
5. Consumer import inventory.
6. Foundation dependency boundary findings.
7. Existing theme/token provider findings relevant to A only (no changes).
8. Test/build/lint commands copied exactly from existing package scripts.
9. Existing preview options and recommendation.
10. Proposed minimal DEV-003A component slice with rationale.
11. Proposed exact manifest split into:
   - files to create;
   - files to modify;
   - files explicitly not to touch.
12. Proposed verification matrix with exact commands.
13. Risks, blockers and decisions requiring owner approval.

The proposed manifest is a recommendation only. Do not edit code, tests, manifests, lockfiles, documentation or configuration.

## 6. Stop conditions

Stop and report without making changes if:
- expected branch or baseline is not confirmed;
- working tree is dirty;
- relevant architecture/governance files are missing or conflicting;
- package ownership cannot be determined;
- proposed changes appear to require more than 5 files for one atomic task;
- a new dependency/framework or broad refactor appears necessary;
- the public API cannot be designed without a deferred architecture decision.

## 7. Completion response

Return the inventory report and wait. Do not implement DEV-003A. Implementation begins only after the owner reviews and explicitly approves the exact DEV-003A manifest and verification plan.
