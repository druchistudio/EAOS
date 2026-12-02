# EAOS-DEV-003A — Acceptance closeout report

| Field | Value |
|---|---|
| Report | EAOS-DEV-003A acceptance closeout |
| Date | 2 December 2026 |
| Branch | `feature/EAOS-DEV-003` |
| HEAD | `f78842ed9b35b5e071564c90c1f14cd33d492f44` |
| Decision | ACCEPT |
| Status | CLOSED — OWNER ACCEPTED (AMENDED SCOPE) |
| Parent DEV-003 | In progress / open |

## 1. Owner decision

Decision authority: Product Owner.

Decision date: 2 December 2026.

Decision: ACCEPT.

Owner comments, verbatim:

> Accept DEV-003A against the approved narrowed scope amendment. Retain all deferred requirements as outstanding; do not close the DEV-003 parent yet.

Governing scope: `docs/governance/EAOS-DEV-003A-SCOPE-AMENDMENT-v0.1.md`.

Evidence basis: `docs/governance/reports/EAOS-DEV-003A-SCOPE-AMENDMENT-REPORT.md` and `docs/governance/reports/EAOS-DEV-003A-PARENT-RECONCILIATION-REVIEW.md`.

This closeout records acceptance of the amended DEV-003A scope only.

## 2. Accepted amended scope

1. `@eaos/ui` exposes a single public entry point.
2. Public `Button` and `ButtonProps` exports are available.
3. Button uses native HTML `<button>` semantics.
4. Supported variants are `default`, `secondary`, `outline`, and `ghost`.
5. Consumers do not need to import Radix or shadcn types to use the public Button API.
6. DruChi Studio is the verified consumer.

Evidence limits retained with this acceptance:

- The fresh review passed 11 tests across 2 files. The historical 22-test run was not repeated.
- Current Button uses minimum heights and a font variable. Historical fixed-height visual evidence is not current visual acceptance.
- No new tests and no production build were run for this closeout.

## 3. Deferred requirements

These remain outstanding. They are not implemented, not accepted, and not verified by this closeout:

1. Internal shadcn/Radix adapter implementation.
2. Approval and implementation of adapter-related portions of DTS-177 and DTS-178.
3. SMP compilation against `@eaos/ui`.
4. Tenant application compilation against `@eaos/ui`.
5. Three-consumer compatibility verification.

DTS-177 and DTS-178 were inspected and left unchanged. Both remain unapproved drafts. Their 2 December amendment notes still describe the earlier scope decision. This acceptance does not approve them.

## 4. Governance files modified

Updated:

- `docs/governance/EAOS-DEV-003-OWNER-APPROVAL-REGISTER-v0.1.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-CHANGELOG.md`
- `docs/tasks/EAOS-DEV-003-INCREMENT-PLAN-v0.1.md`
- `docs/governance/EAOS-DEV-003A-SCOPE-AMENDMENT-v0.1.md`

Created:

- `docs/governance/reports/EAOS-DEV-003A-ACCEPTANCE-CLOSEOUT-REPORT.md`

Preserved without edits:

- `docs/governance/reports/EAOS-DEV-003A-SCOPE-AMENDMENT-REPORT.md`
- `docs/governance/reports/EAOS-DEV-003A-PARENT-RECONCILIATION-REVIEW.md`
- `docs/specifications/druchi-elements/DTS-177-druchi-elements-public-component-api.md`
- `docs/specifications/druchi-elements/DTS-178-shadcn-radix-adapter-strategy.md`
- `docs/tasks/EAOS-DEV-003-SPECIFICATION-v0.3.md`

## 5. Summary of each change

- Approval register: section 12 records ACCEPT, the verbatim owner comments, the 2 December 2026 date, the amended scope, the five deferred requirements, and status CLOSED — OWNER ACCEPTED (AMENDED SCOPE). Sections 1 through 11 remain historical.
- Implementation register: the DEV-003A row is CLOSED — OWNER ACCEPTED (AMENDED SCOPE). The parent row stays in progress / open. B, C, D, and F stay owner accepted. E stays closed by the evidence decision and is not an owner acceptance. A new acceptance-evidence section and the authorization boundary record the deferred items.
- Current state: the state line and a new DEV-003A section record the amended-scope acceptance. Deferred requirements stay outstanding. Parent DEV-003 stays in progress and open, with reconciliation and owner acceptance pending.
- Changelog: a 2026-12-02 acceptance entry is appended after the earlier scope-amendment entry. That earlier entry is unchanged.
- Increment plan: section 14 records the A status and acceptance reference. Sections 2, 5, and 13 remain the original scope and the amendment.
- Scope amendment: section 6 points at this later acceptance. Sections 1 through 5 were not rewritten. The amendment decision itself remains the scope narrowing, and section 5 still says that narrowing was not the acceptance.

## 6. Verification

No application tests were run. No production build was run.

Command:

`git diff --check -- docs/governance/EAOS-CHANGELOG.md docs/governance/EAOS-CURRENT-STATE.md docs/governance/EAOS-DEV-003-OWNER-APPROVAL-REGISTER-v0.1.md docs/governance/EAOS-IMPLEMENTATION-REGISTER.md docs/governance/EAOS-DEV-003A-SCOPE-AMENDMENT-v0.1.md docs/tasks/EAOS-DEV-003-INCREMENT-PLAN-v0.1.md`

Result: exit 0. Git printed existing LF-to-CRLF warnings for the five tracked files. The scope amendment is untracked, so this command did not check it. No conflict markers or whitespace errors were reported.

`git diff --check --no-index` against the untracked scope amendment and against this report printed the same LF-to-CRLF warning and exited 1. That exit means the untracked file differs from an empty file. No conflict-marker or whitespace-error lines were printed.

`git diff --name-only` for `src/shared`, `src/clients`, `pnpm-lock.yaml`, and `package.json` lists only files that were already modified before this closeout:

- `pnpm-lock.yaml`
- `src/clients/web/druchi-studio/src/App.test.tsx`
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/styles.css`
- `src/clients/web/druchi-studio/tsconfig.tsbuildinfo`
- `src/shared/frontend/design-tokens/package.json`
- `src/shared/frontend/design-tokens/src/index.ts`
- `src/shared/frontend/ui/package.json`
- `src/shared/frontend/ui/src/index.ts`

## 7. Git status

Before this closeout the branch was `feature/EAOS-DEV-003` and HEAD was `f78842ed9b35b5e071564c90c1f14cd33d492f44`. The working tree was already dirty. Tracked modifications included the five governance records above, DTS-177, DTS-178, `DTS-182-185-SPECIFICATION-STATUS.md`, the increment plan, `pnpm-lock.yaml`, Studio `App.tsx`, `App.test.tsx`, `styles.css`, `tsconfig.tsbuildinfo`, and the design-tokens and `@eaos/ui` package files. Many DEV-003B through DEV-003F governance files and UI sources were already untracked.

After this closeout the branch and HEAD are unchanged. The same pre-existing modifications remain. This closeout added `docs/governance/reports/EAOS-DEV-003A-ACCEPTANCE-CLOSEOUT-REPORT.md` as an untracked file and appended acceptance text to the governance records listed in section 4.

## 8. Branch and HEAD

Branch: `feature/EAOS-DEV-003`.

HEAD: `f78842ed9b35b5e071564c90c1f14cd33d492f44`.

## 9. Source confirmation

No application source, test, package manifest, lockfile, or dependency was modified by this closeout. `tsconfig.tsbuildinfo` was already dirty and was left unchanged.

## 10. Commit and push

No commit was created. No push was made.

## 11. Parent DEV-003

DEV-003 remains in progress and open. Closure of A, B, C, D, and F, together with the evidence-based closure of E, is not parent acceptance. Parent reconciliation and a separate Product Owner decision are still required. No parent acceptance record was created. DEV-004 was not started.
