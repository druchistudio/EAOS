# Cursor Prompt — EAOS-DEV-003B Repository Inspection

**Task:** EAOS-DEV-003B — Tokens and Theme Context  
**Mode:** READ-ONLY INSPECTION  
**Authorization:** Only after owner approves B-APP-03.  
**Implementation:** NOT AUTHORIZED.

## 1. Objective
Inspect the actual EAOS checkout to establish current design-token and Admin/CMS theme implementation. Produce an evidence-based inventory and exact proposed implementation manifest.

Follow the approved EAOS v1.1/v1.2 architecture, DEV-003 v0.3, approved DEV-003B specification, DTS-179/DTS-180 and owner approval-register decisions. Do not invent paths, package names, APIs or commands.

## 2. Absolute restrictions
Do not create/edit/delete/rename/move/format files; install/remove/update packages; modify manifests/lockfiles; run generators/formatters; run build/test commands that can rewrite tracked files; commit/push/stash/reset/clean/checkout/rebase/merge/discard; start DEV-003C; or change Theme Designer persistence/API, AppConfiguration, server/database, SMP, provisioning or Web Studio.

Preserve all uncommitted DEV-003A-1 and A-2 work exactly.

## 3. Git preflight
Record repository root, branch, HEAD, `git status --short --branch`, `git diff --stat`, untracked paths and any unexpected changes. Compare actual state with the prior A-1/A-2 reports. Do not assume the known path list is exhaustive.

Known paths include:
- `src/shared/frontend/ui/src/button.tsx`
- `src/shared/frontend/ui/src/index.ts`
- `src/shared/frontend/ui/package.json`
- `pnpm-lock.yaml`
- `src/clients/web/druchi-studio/src/elements/`
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/App.test.tsx`
- `src/clients/web/druchi-studio/src/styles.css`
- Existing DEV-003A governance reports.

If unexpected changes exist, report and stop before deeper inspection. Do not clean or alter them.

## 4. Workspace/package inventory
Inspect root workspace/package-manager configuration; `src/shared/frontend/`; actual `@eaos/design-tokens` and `@eaos/ui` packages; exports, scripts, TypeScript config, tests, architecture tests, docs/report conventions and actual consumers. Do not assume SMP or tenant applications exist.

## 5. Design-token inventory
Inspect source, exports, package manifests, token values/types/groups, CSS custom properties, generated CSS, versioning, validation/resolution, tests and imports. Identify duplicate/overlapping definitions.

Produce a table: key, layer, type, owner/path, consumers, collision/deprecation risk, recommendation.

Compare against Button dependencies:
- `bg-primary`
- `text-primary-foreground`
- `bg-secondary`
- `text-secondary-foreground`
- `border-input`
- `bg-background`
- `hover:bg-accent`
- `hover:text-accent-foreground`
- focus ring
- radius, shadow, dimensions and typography utilities.

Do not mistake Tailwind utility names for a canonical token dictionary.

## 6. Theme inventory
Inspect Admin/CMS Theme Designer implementations, providers, React contexts/hooks/adapters, stores, localStorage, CSS scopes/custom properties, preview/apply behavior, validation and persistence/API if present.

Classify each as production/runtime, prototype, local-only preview, unused/dead, or unknown with evidence. Determine whether Admin/CMS contexts are separate, partially separate or absent. Do not change persistence or UI.

## 7. Consumers and Button
Identify actual consumers of `@eaos/ui` and `@eaos/design-tokens`; record paths, imports, context, Tailwind source scanning, scripts and ability to render Button in Admin/CMS contexts.

Inspect Button public props/exports, utility dependencies, class composition and non-breaking context integration. Recommend Button-only first integration unless evidence supports another existing component. Do not add components.

## 8. Decision feasibility
For B-APP-01 through B-APP-21, report repository evidence, feasibility and conflicts. Focus on token ownership/version, precedence, required/optional fallback, explicit React context, namespace representation, multiple roots, preview/applied values and temporary A-2 Studio theme.

Do not silently revise approved decisions. Report conflicts for owner review.

## 9. Tailwind/CSS
Inspect Tailwind version/integration, shared source scanning, CSS variable ownership, generated utility behavior, context-scoped variables and coexistence of multiple roots. Do not edit CSS or run a build that dirties tracked/generated files.

## 10. Tests and verification
Identify existing frameworks and exact scripts. Propose tests for dictionary/version, value validation, reference resolution/cycles, required/optional tokens, Admin/CMS isolation, no cross-fallback, multiple contexts, preview/runtime parity, Button compatibility and public import boundaries.

Do not install dependencies or claim tests passed unless safely run and evidenced.

## 11. Exact manifest proposal
Propose atomic tasks, normally 3–5 changed files each. For each list exact create/modify/do-not-touch paths, purpose, dependencies, tests, exact verification commands, generated-file risks and public API impact. Do not invent paths. If larger, justify a split or expanded manifest; do not implement.

## 12. Required report
Use the repository's existing governance-report convention, first verified by inspection. Suggested title: `EAOS-DEV-003B-REPOSITORY-INSPECTION.md`.

Include:
1. PASS/BLOCKED inspection status.
2. Git preflight and exact working-tree status.
3. Exact files inspected.
4. Package graph and actual consumers.
5. Token inventory/gaps.
6. Admin/CMS theme inventory.
7. Button compatibility.
8. Tailwind/CSS findings.
9. B-APP feasibility matrix.
10. Proposed implementation sequence and exact per-task manifests.
11. Test/verification plan.
12. Risks/conflicts/open decisions.
13. Confirmation no repository files modified.
14. Confirmation no packages installed and no Git state changed.

## 13. Stop
After producing the report, stop. No implementation, no source/document edits in repository, no commit/push. Wait for owner review and separate implementation authorization.
