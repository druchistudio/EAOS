# EAOS-DEV-003A — Evidence review and parent reconciliation

| Field | Value |
|---|---|
| Review | EAOS-DEV-003A evidence review and DEV-003 parent reconciliation |
| Date | 2 December 2026 |
| Repository | `D:/GitHub/EAOS/DruChi-EAOS` |
| Branch | `feature/EAOS-DEV-003` |
| HEAD | `f78842ed9b35b5e071564c90c1f14cd33d492f44` |
| Mode | Inspection and reporting only |
| A acceptance | Not recorded by this review |
| Parent closeout | Not recorded by this review |

## 1. Working tree

The working tree was already dirty. Nothing was staged. This review did not reset, clean, stash, discard, commit, push, merge, rebase, or switch branches.

HEAD does not contain the DEV-003A, B, C, D, or F implementation. That source is uncommitted. `src/clients/web/druchi-studio/tsconfig.tsbuildinfo` was already modified and was left in place: 28,371 bytes, SHA-256 `E15B08BEC1055A3EF072BD0D55750B90088FB911435265D3C39417111A9E55F3`, both before and after the fresh test command below.

The increment plan sections 5 and 7 through 12, and the owner approval register section 2, still describe A as pending and several later increments as not started. The current-state, implementation register, and changelog record B, C, D, and F as owner accepted and E as closed with no implementation required. Those records disagree. This review does not repair them.

## 2. Records inspected

Present:

- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/EAOS-CHANGELOG.md`
- `docs/tasks/EAOS-DEV-003-INCREMENT-PLAN-v0.1.md`
- `docs/governance/EAOS-DEV-003-OWNER-APPROVAL-REGISTER-v0.1.md`
- `docs/tasks/EAOS-DEV-003-SPECIFICATION-v0.3.md`
- `docs/specifications/druchi-elements/DTS-177-druchi-elements-public-component-api.md`
- `docs/specifications/druchi-elements/DTS-178-shadcn-radix-adapter-strategy.md`
- `docs/implementation/DEV-003A-REPOSITORY-INVENTORY-PROMPT.md`
- `docs/governance/reports/EAOS-DEV-003A-2-REPOSITORY-INSPECTION.md`
- `docs/governance/reports/EAOS-RPT-20261201-001-DEV003A-2.md`
- `docs/governance/reports/EAOS-DEV-003B-IMPLEMENTATION-REPORT.md`
- `docs/governance/reports/EAOS-DEV-003B-REPOSITORY-INSPECTION.md`
- `docs/tasks/EAOS-DEV-003B-SPECIFICATION-v0.1.md`

Missing:

- No DEV-003A-1 implementation report.
- No DEV-003A owner-acceptance register.
- No record that DTS-177 or DTS-178 was approved. Both files still say “Draft for owner review.” The approval register still says owner review is required before A.

Current state and the implementation register both say DEV-003A source was the dependency for accepted B and that this does not open a separate A acceptance decision. That statement matches the absence of an A acceptance record.

## 3. A source inspected

A-1, as listed by the A-2 inspection, touched:

- `src/shared/frontend/ui/src/button.tsx`
- `src/shared/frontend/ui/src/index.ts`
- `src/shared/frontend/ui/package.json`
- `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx`
- `pnpm-lock.yaml`

A-2, as listed by `EAOS-RPT-20261201-001`, added:

- `src/clients/web/druchi-studio/src/elements/ButtonPreview.tsx`
- `src/clients/web/druchi-studio/src/elements/ButtonPreview.test.tsx`

and modified `App.tsx`, `App.test.tsx`, and `styles.css`.

Those paths still exist. Later increments edited the same UI entry, package manifest, lockfile, Button implementation, boundary test, preview, and stylesheet. The checkout no longer holds a separate A-only snapshot. Committed `index.ts` exports only `DruChiElementVariant`, `DruChiElementProps`, and `DRUCHI_ELEMENTS_PACKAGE`. Committed `package.json` has no `exports` map and no dependencies.

## 4. Public API and adapter boundary

`@eaos/ui` exposes one entry, `src/index.ts`, through `main`, `types`, and `exports["."]`. `Button` and `ButtonProps` are exported from that entry. `ButtonProps` extends native button attributes except `size`, and its variant is `DruChiElementVariant`: `default`, `secondary`, `outline`, or `ghost`. Defaults in `Button` are variant `default`, size `md`, and type `button`.

`button.tsx` renders a native `<button>`. It does not import Radix, shadcn, `clsx`, `tailwind-merge`, or class-variance-authority. A search of `src/shared/frontend/ui` found none of those names. `composeClassNames` is not a public export. The boundary test rejects the variant name `primary` and checks that `ButtonProps` stays on the native button contract.

The approved A scope also asks for an internal shadcn/ui and Radix adapter. No adapter module exists. The boundary that was implemented is the absence of those libraries, not a wrapper around them. DTS-178, which describes that adapter, remains a draft.

The public entry now also exports ThemeProvider, DataTable, forms, and compatibility records. Those exports belong to later increments. They do not by themselves prove the A adapter requirement.

## 5. Package and dependencies

Committed `@eaos/ui` has no dependency list. The working copy depends on `@eaos/design-tokens` and `@tanstack/react-table` `9.3.1`, and peers React `^19.0.0`. The design-token dependency and TanStack pin come from later accepted increments, not from an A-only manifest that can still be isolated.

`Button` does not import `@eaos/design-tokens`. It uses Tailwind utility classes. A-2 added `@source` and a temporary `@theme` block in `src/clients/web/druchi-studio/src/styles.css`. Those lines are still present. They are Studio preview styling, not a second token package. The token contract itself lives in `@eaos/design-tokens` and was delivered by B.

No Vue, Electron, or .NET MAUI dependency is present in `@eaos/ui`.

## 6. Consumers

The only package that depends on `@eaos/ui` is `@eaos/druchi-studio`. That dependency is already in the committed Studio manifest. Studio source imports `Button` from `@eaos/ui`. The inspected Studio files do not import `src/shared/frontend/ui/src/button.tsx`.

DEV-003B uses that public `Button` inside `ThemeProvider` in `ButtonPreview.tsx`. That shows B consumes the A export. It does not show that A itself supplied token resolution or Admin and CMS themes.

No SMP or tenant application imports `@eaos/ui`. Three-consumer compatibility was not compiled or tested. README and specification references to those consumers are not verification.

## 7. Tests and verification

Historical, from `EAOS-RPT-20261201-001`, not re-run as that suite:

- `pnpm --filter @eaos/druchi-studio test` exited 0: 5 files, 22 tests.
- Typecheck, lint, and production build exited 0.
- The report says the owner still needed to accept the visual preview.
- Browser keyboard activation was not observed in that pass. The Vitest user-event test covered Enter and Space.
- The reported Button heights were fixed `h-8`, `h-9`, and `h-10`. The current `button.tsx` uses `min-h-8`, `min-h-9`, and `min-h-10` and a font variable. The boundary test now expects the fixed `h-9` class to be absent. That change belongs to later typography work, so the A-2 visual measurements do not describe the current component.

Fresh command, 2 December 2026:

`pnpm --filter @eaos/druchi-studio exec vitest run --no-file-parallelism src/elements/druchi-elements-boundary.test.tsx src/elements/ButtonPreview.test.tsx`

Exit 0. 2 files, 11 tests. Started 04:03:43. Duration 17.32s. The build-info hash was unchanged.

This fresh run covers the current public Button and the current export list. `ButtonPreview.test.tsx` also covers the eight theme scales from B and C, so those 5 tests are not an A-only result. No production build was run. No full Studio suite was run for this review.

## 8. Requirement assessment

| Requirement | Evidence | Assessment |
|---|---|---|
| Public package entry for DruChi Elements | `package.json` `exports["."]`; `index.ts` | PASS for the current package. The committed entry had no `exports` map. |
| Consumers import the public package | Studio imports `@eaos/ui`. Boundary and preview tests do the same. | PASS for Studio. |
| Internal helpers stay off the public entry | Boundary test rejects `composeClassNames` and foundation table names. | PASS for the names that test checks. |
| EAOS-owned Button types and variants | `DruChiElementVariant`, `ButtonProps`, boundary type tests | PASS for the Button slice. |
| Small repository-selected component slice | A-1/A-2 selected Button. Later components are separate increments. | PASS for the A slice. |
| Import-boundary test | `druchi-elements-boundary.test.tsx`, fresh exit 0 | PASS for the current test. The file has since grown beyond A. |
| Consumer does not need shadcn or Radix types | No such dependency or import in `@eaos/ui` | PASS |
| Internal shadcn/Radix adapter | Approved A scope and draft DTS-178. No adapter file or dependency. | FAIL against the written scope. The implementation documents a native button instead, and DTS-178 was not approved. |
| DTS-177 and DTS-178 approved before implementation | Both files are drafts. Approval register still requires review before A. | FAIL as a readiness gate. |
| A-1 implementation report | Not present | NOT VERIFIED |
| Three-consumer compatibility | Only Studio depends on `@eaos/ui` | NOT VERIFIED |
| Existing consumers remain compatible | Studio tests pass now. No separate pre-A consumer fixture was re-run. | PARTIAL |
| A-2 preview and visual acceptance | Preview still exists and imports public `Button`. A-2 left visual acceptance open. Current Button geometry differs from that report. | PARTIAL |
| Token engine and Admin/CMS themes | Delivered and accepted under B, not A | NOT APPLICABLE to A |
| DataTable, forms, and virtualization | Later increments | NOT APPLICABLE to A |

## 9. Limitations and gaps

- There is no A-1 report and no A acceptance record.
- DTS-177 and DTS-178 remain unapproved drafts.
- The shadcn/Radix adapter named in the approved scope was not built.
- SMP and the tenant application were not compiled against `@eaos/ui`.
- A-1 and A-2 files were later edited, so current Button, export, dependency, and preview behavior is not an untouched A result.
- A-2 visual evidence does not match the current minimum heights and font variable.
- All of this source remains uncommitted. HEAD alone does not show the implementation.

## 10. A recommendation

**NOT READY FOR ACCEPTANCE**

The Studio Button export, native contract, and absence of Radix leakage are implemented and freshly tested. That is not enough to accept the written A scope. The readiness gate is still open: DTS-177 and DTS-178 are drafts, the required adapter was not implemented, the A-1 report is missing, and the three named consumers were not verified.

This review does not accept A and does not narrow the scope. An owner could later accept a narrowed native-Button boundary only by an explicit decision that records those gaps. This report is not that decision.

## 11. Parent recommendation

Do not mark DEV-003 complete.

| Increment | Review position |
|---|---|
| A | Source present. Separate acceptance is not recorded. Not ready for acceptance on the written scope. |
| B | Closed — owner accepted. Unchanged by this review. |
| C | Closed — owner accepted. Unchanged by this review. |
| D | Closed — owner accepted. Unchanged by this review. |
| E | Closed — no implementation required. That remains an evidence-based decision, not owner acceptance. |
| F | Closed — owner accepted. Unchanged by this review. |

Parent work that remains unresolved is the A acceptance decision, or an explicit owner narrowing of A, and the fact that the parent source is still uncommitted. E’s closeout is not converted into owner acceptance. No remediation task and no next increment is started.

## 12. Files changed by this review

| Action | Path |
|---|---|
| Created | `docs/governance/reports/EAOS-DEV-003A-PARENT-RECONCILIATION-REVIEW.md` |

No application source, test, package manifest, lockfile, or dependency was changed. No other governance file was changed. No commit and no push were made.
