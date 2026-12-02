# EAOS-DEV-003A — Scope amendment report

| Field | Value |
|---|---|
| Report | EAOS-DEV-003A scope amendment |
| Date | 2 December 2026 |
| Branch | `feature/EAOS-DEV-003` |
| HEAD | `f78842ed9b35b5e071564c90c1f14cd33d492f44` |
| Decision | Narrow DEV-003A to the native Button public API boundary |
| Acceptance | Not recorded |
| Parent closeout | Not recorded |

## 1. Owner decision

The owner approved Option 1 from `docs/governance/reports/EAOS-DEV-003A-PARENT-RECONCILIATION-REVIEW.md`.

Amendment identity: `EAOS-DEV-003A-SCOPE-AMENDMENT-20261202-001`, version 0.1, in `docs/governance/EAOS-DEV-003A-SCOPE-AMENDMENT-v0.1.md`.

This decision is not implementation acceptance. It does not close parent DEV-003.

No standalone DEV-003A specification file exists. The historical scope remains in the increment plan section 2 and `docs/tasks/EAOS-DEV-003-SPECIFICATION-v0.3.md`. That parent specification was not rewritten.

## 2. Original scope and narrowed scope

The original approved scope was the public package boundary, explicit exports, EAOS-owned types, a small component slice, an internal shadcn/Radix adapter, and import-boundary tests. Its acceptance evidence also named a consumer fixture that does not require shadcn or Radix types, confinement of foundation imports, and compatibility of existing consumers.

The narrowed acceptance boundary is:

- `@eaos/ui` is the single public package entry.
- `Button` and `ButtonProps` are the public Button API.
- The element contract is a native HTML `<button>`.
- Variants are `default`, `secondary`, `outline`, and `ghost`.
- Consumers are not required to import Radix or shadcn types.
- DruChi Studio is the only currently verified consumer.
- Evidence is the existing Button boundary tests and the fresh verification in the parent reconciliation review.

## 3. Deferred requirements

These stay in the historical record and are excluded from the narrowed A acceptance boundary:

1. Internal shadcn/Radix adapter implementation.
2. Approval and implementation of the adapter requirements in draft DTS-177 and DTS-178.
3. SMP consumer compilation.
4. Tenant application consumer compilation.
5. Any claim of three-consumer compatibility.

## 4. Files changed

Created:

- `docs/governance/EAOS-DEV-003A-SCOPE-AMENDMENT-v0.1.md`
- `docs/governance/reports/EAOS-DEV-003A-SCOPE-AMENDMENT-REPORT.md`

Updated by appending the amendment, without rewriting earlier B, C, D, E, or F decisions:

- `docs/tasks/EAOS-DEV-003-INCREMENT-PLAN-v0.1.md`
- `docs/governance/EAOS-DEV-003-OWNER-APPROVAL-REGISTER-v0.1.md`
- `docs/specifications/druchi-elements/DTS-177-druchi-elements-public-component-api.md`
- `docs/specifications/druchi-elements/DTS-178-shadcn-radix-adapter-strategy.md`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/EAOS-CHANGELOG.md`

`docs/tasks/EAOS-DEV-003-SPECIFICATION-v0.3.md` was left unchanged so its original A wording remains historical.

## 5. Readiness under the narrowed scope

No new tests were run. The assessment uses the parent reconciliation review.

| Narrowed requirement | Evidence | Assessment |
|---|---|---|
| `@eaos/ui` is the single public entry | Inspected `package.json` `exports["."]` and `src/index.ts` | PASS |
| `Button` and `ButtonProps` are the public Button API | Inspected exports and the boundary type tests | PASS |
| Native `<button>` contract | Boundary test expects a native button and native button attributes except `size` | PASS |
| Variants `default`, `secondary`, `outline`, `ghost` | Boundary test covers those four and rejects `primary` | PASS |
| Consumers need no Radix or shadcn types | No such import or dependency in `@eaos/ui` | PASS |
| Studio is the verified consumer | Studio imports `Button` from `@eaos/ui` | PASS |
| Boundary tests and fresh review evidence | Fresh command below. Historical A-2 suite was not re-run | PASS for the fresh 11 tests. PARTIAL as a complete historical replay |
| Current visual acceptance of fixed heights | A-2 reported fixed heights. Current Button uses minimum heights and a font variable | NOT VERIFIED. That historical visual result is not current acceptance |
| SMP and tenant compilation | Deferred | NOT APPLICABLE under the narrowed boundary |
| shadcn/Radix adapter | Deferred | NOT APPLICABLE under the narrowed boundary |

## 6. Evidence and limitations

Fresh evidence, recorded by the parent reconciliation review and not repeated here:

`pnpm --filter @eaos/druchi-studio exec vitest run --no-file-parallelism src/elements/druchi-elements-boundary.test.tsx src/elements/ButtonPreview.test.tsx`

Exit 0. 2 files, 11 tests. Started 04:03:43 on 2 December 2026. Duration 17.32s. `tsconfig.tsbuildinfo` stayed 28,371 bytes, SHA-256 `E15B08BEC1055A3EF072BD0D55750B90088FB911435265D3C39417111A9E55F3`.

The historical A-2 command reported 22 tests and was not re-run. Its fixed-height visual observations are not current visual acceptance. The fresh preview file also covers later theme-scale behavior, so those preview tests are not an A-only result. Later increments edited the same Button and entry files. The source remains uncommitted.

## 7. Remaining gaps

- DEV-003A is not accepted.
- Parent DEV-003 is not complete.
- No current visual acceptance of the Button is recorded for this narrowed boundary.
- The historical 22-test A-2 run was not repeated.
- The implementation is uncommitted, and HEAD does not contain it.
- DTS-177 and DTS-178 remain unapproved drafts. Their adapter portions are deferred, not approved.

## 8. Next owner decision

The narrowed scope is ready for a separate owner decision on whether to accept the existing native Button implementation. This report does not make that decision. Acceptance, if granted, should record the evidence limitations above and should not close parent DEV-003 by itself.

## 9. Preservation

No application source, test, package manifest, lockfile, or dependency was changed. No production build was run. No commit and no push were made.

Branch `feature/EAOS-DEV-003`. HEAD `f78842ed9b35b5e071564c90c1f14cd33d492f44`. The working tree was already dirty and remains dirty.
