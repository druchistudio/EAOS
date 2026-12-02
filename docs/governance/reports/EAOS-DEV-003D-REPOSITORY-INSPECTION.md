# EAOS-DEV-003D — Repository Inspection

| Field | Value |
|---|---|
| Report | EAOS-DEV-003D repository inspection |
| Increment | EAOS-DEV-003D — DataTable API and advanced behavior |
| Date | 1 December 2026 |
| Branch | `feature/EAOS-DEV-003` |
| HEAD | `f78842ed9b35b5e071564c90c1f14cd33d492f44` |
| Upstream | `origin/feature/EAOS-DEV-003` |
| Ahead of origin | 1 commit (`f78842e` "dev-003 start") |
| Inspection mode | Read-only against the existing working tree |
| Implementation | Not started |

This inspection did not reset, stash, clean, discard, switch branches, commit, or push. It did not install or remove a package.

## 1. Checkout

`git status -sb` at inspection:

`## feature/EAOS-DEV-003...origin/feature/EAOS-DEV-003 [ahead 1]`

No paths were staged. The first column of `git status -sb` was blank for every modified file.

Recent history:

- `f78842e` dev-003 start
- `509ba28` dev-002 restore point
- `2859c97` dev-002 restore point
- `34ded7a` initial commit

HEAD does not contain the DEV-003A, B, or C implementation. That work is uncommitted in the working tree. Governance that says the source is present and uncommitted matches this checkout. A reader who looks only at HEAD will not see Button, ThemeProvider, or the C tests.

### Modified before this preparation

- `docs/governance/EAOS-CHANGELOG.md`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-DEV-003-OWNER-APPROVAL-REGISTER-v0.1.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/tasks/EAOS-DEV-003-INCREMENT-PLAN-v0.1.md`
- `pnpm-lock.yaml`
- `src/clients/web/druchi-studio/src/App.test.tsx`
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/styles.css`
- `src/clients/web/druchi-studio/tsconfig.tsbuildinfo`
- `src/shared/frontend/design-tokens/package.json`
- `src/shared/frontend/design-tokens/src/index.ts`
- `src/shared/frontend/ui/package.json`
- `src/shared/frontend/ui/src/index.ts`

### Untracked before this preparation

- `docs/governance/DEV-003B-OWNER-APPROVAL-REGISTER-v0.1.md`
- `docs/governance/DEV-003C-OWNER-APPROVAL-REGISTER-v0.1.md`
- `docs/governance/reports/EAOS-DEV-003A-2-REPOSITORY-INSPECTION.md`
- `docs/governance/reports/EAOS-DEV-003B-IMPLEMENTATION-REPORT.md`
- `docs/governance/reports/EAOS-DEV-003B-REPOSITORY-INSPECTION.md`
- `docs/governance/reports/EAOS-DEV-003C-IMPLEMENTATION-REPORT.md`
- `docs/governance/reports/EAOS-DEV-003C-PREPARATION-REPORT.md`
- `docs/governance/reports/EAOS-DEV-003C-REPOSITORY-INSPECTION.md`
- `docs/governance/reports/EAOS-RPT-20261201-001-DEV003A-2.md`
- `docs/specifications/druchi-elements/DTS-179-design-tokens-and-theme-engine-v0.1.md`
- `docs/specifications/druchi-elements/DTS-180-admin-and-cms-theme-isolation-v0.1.md`
- `docs/tasks/DEV-003B-REPOSITORY-INSPECTION-PROMPT.md`
- `docs/tasks/EAOS-DEV-003B-SPECIFICATION-v0.1.md`
- `docs/tasks/EAOS-DEV-003C-IMPLEMENTATION-PLAN-v0.1.md`
- `docs/tasks/EAOS-DEV-003C-SPECIFICATION-v0.1.md`
- `docs/tasks/README-DEV-003B-PACKAGE-v0.1.md.md`
- `src/clients/web/druchi-studio/src/elements/` (Button preview, boundary test, theme and token tests, compatibility test)
- `src/shared/frontend/design-tokens/src/contract.ts`
- `src/shared/frontend/design-tokens/src/resolve.ts`
- `src/shared/frontend/design-tokens/src/validate.ts`
- `src/shared/frontend/ui/src/button-compatibility.ts`
- `src/shared/frontend/ui/src/button.tsx`
- `src/shared/frontend/ui/src/theme-context.tsx`

The DEV-003C inspection report describes Button classes from before C-3 (`h-9`, `whitespace-nowrap`, five runtime exports). The current Button file uses `min-h-9`, wraps text, and the boundary test expects six runtime exports including `BUTTON_COMPATIBILITY`. The C inspection is a historical pre-implementation record. This report uses the current files.

## 2. DEV-003A, B, and C governance

| Increment | Recorded state | Evidence |
|---|---|---|
| DEV-003A | Source is in the working tree. No separate owner-acceptance register was found. Current state says this closeout does not open a new A decision. | `button` boundary and Studio elements tests exist as untracked or modified files. |
| DEV-003B | **Complete — owner accepted 2026-12-01.** | `docs/governance/DEV-003B-OWNER-APPROVAL-REGISTER-v0.1.md` and the B implementation report. |
| DEV-003C | **Closed — owner accepted 2026-12-01.** C-APP-06 accepted. Visual acceptance passed. | `docs/governance/DEV-003C-OWNER-APPROVAL-REGISTER-v0.1.md`. |
| DEV-003D | Scope was approved on 1 December 2026. Implementation was blocked on DTS-182, DTS-183, inspection, and an exact manifest. | Increment plan §DEV-003D and parent register §2. |
| DEV-003E | Not started. Blocked on D, DTS-184, and measured evidence. | No DTS-184 file. |
| DEV-003F | Not started. Blocked on DTS-185. | No DTS-185 file. |

No discrepancy was found between the post-acceptance sections of the current-state document and the working tree. The original increment-plan status table in section 5 still says A, B, and C are pending. Sections 7 and 8 of that plan already say those rows are historical. This inspection does not rewrite section 5.

## 3. Authoritative documents found

| Document | Location | Finding |
|---|---|---|
| Architecture v1.1 and v1.2 | `docs/architecture/EAOS-v1-architecture-v1.1.md`, `docs/architecture/EAOS-v1-architecture-v1.2.md` | Present. §12.3 names TanStack Table with shadcn/ui, and TanStack Virtual where required. |
| Architecture decision register | `docs/architecture/EAOS-ARCHITECTURE-DECISION-REGISTER.md` | DTS-109 direction present. Detailed specification was pending at the time of that register. |
| DTS approval record | `docs/governance/EAOS-DTS-APPROVAL-RECORD.md` | DTS-109 approved as direction. It cites `specifications/clients/DRUCHI-ELEMENTS-TECHNICAL-DESIGN.md`. That file is not in the checkout. |
| Master Plan v1.5 | `docs/governance/EAOS-COMPLETE-SPECIFICATION-MASTER-PLAN-v1.5.md` | Batch I proposes `DTS-182-druchi-elements-datatable-api.md` and `DTS-183-advanced-datatable-behavior.md`. |
| Parent specification v0.3 | `docs/tasks/EAOS-DEV-003-SPECIFICATION-v0.3.md` | §10.1 requires detailed DTS-182 and DTS-183. Virtualization is E. |
| Increment plan v0.1 | `docs/tasks/EAOS-DEV-003-INCREMENT-PLAN-v0.1.md` | D readiness is approved DTS-182/183, accepted A/B/C, inspection, and an exact manifest. |
| Parent owner register | `docs/governance/EAOS-DEV-003-OWNER-APPROVAL-REGISTER-v0.1.md` | D implementation blocked pending those gates. |
| DTS-177, DTS-178, DTS-186 | `docs/specifications/druchi-elements/` | Present. Public API, adapter boundary, accessibility, and compatibility policy. |
| DTS-179 v0.1, DTS-180 v0.1 | Same directory, versioned filenames | Accepted for B. |
| DTS-181, DTS-186 | Unversioned filenames | Confirmed for C. The version is inside the file. |
| DTS-182–185 status note | `docs/specifications/druchi-elements/DTS-182-185-SPECIFICATION-STATUS.md` | Said the detailed files were absent. This preparation adds DTS-182 and DTS-183 and records that update in the status note. DTS-184 and DTS-185 remain absent. |
| Web Studio compatibility matrix | `docs/specifications/druchi-elements/DEV-003-WEB-STUDIO-COMPATIBILITY-MATRIX.md` | Present. Responsive ranges and the compatibility record. |
| B and C reports | `docs/governance/reports/EAOS-DEV-003B-IMPLEMENTATION-REPORT.md`, `docs/governance/reports/EAOS-DEV-003C-IMPLEMENTATION-REPORT.md` | Accepted. |

### Filename deviation

The preparation prompt asked for:

- `docs/specifications/druchi-elements/DTS-182-datatable-api-and-public-contract.md`
- `docs/specifications/druchi-elements/DTS-183-datatable-advanced-behavior.md`

The master plan and the existing DTS-177 through DTS-186 filenames are the repository convention. This preparation publishes:

- `docs/specifications/druchi-elements/DTS-182-druchi-elements-datatable-api.md`
- `docs/specifications/druchi-elements/DTS-183-advanced-datatable-behavior.md`

No second copy is created under the prompt's names.

## 4. DruChi Elements package

| Fact | Evidence |
|---|---|
| Package name `@eaos/ui` | `src/shared/frontend/ui/package.json` |
| Version `0.1.0`, private, ESM | Same file |
| Entry | `src/index.ts` only. No subpath exports. |
| Dependency | `@eaos/design-tokens` workspace only |
| Peer | `react` `^19.0.0` |
| Dev dependency | `@types/react` `^19.0.0` |
| Scripts | None. No local test or typecheck script. |
| Source files | `src/index.ts`, `src/button.tsx`, `src/button-compatibility.ts`, `src/theme-context.tsx` |

Runtime exports from `src/shared/frontend/ui/src/index.ts`, confirmed by the boundary test's expected list:

`BUTTON_COMPATIBILITY`, `BUTTON_TOKEN_REQUIREMENTS`, `Button`, `DRUCHI_ELEMENTS_PACKAGE`, `ThemeProvider`, `useTheme`.

Also exported as types: `DruChiElementVariant`, `DruChiElementProps`, `ButtonProps`, `ThemeContextValue`.

Button conventions that a DataTable has to follow:

- Named function component and an exported props interface.
- `className` appended, not replaced.
- `data-variant` and `data-size` for Button. DataTable would use its own `data-*` markers rather than reuse Button's variant union.
- Native element. Button is a `button`. A table should be a `table`.
- No `useTheme()` call inside Button. Theme colors arrive as CSS variables from `ThemeProvider`.
- Static compatibility object with no functions.
- Text size uses `var(--eaos-font-body, 1rem)` so the typography scale applies.

`ThemeProvider` requires an explicit `admin` or `cms` context, throws from `useTheme()` when the provider is missing, and does not fall back to the other theme. It writes color variables only when the value matches a hex color or a `px`/`rem` length. The scale uses a separate path. Token contract version is `"1"`.

Styling is Tailwind utility classes in the component, compiled by the Studio Tailwind 4 plugin. There is no shadcn source tree and no `@radix-ui` dependency under `src/shared/frontend`.

Tests live in Studio, not in `@eaos/ui`: Vitest 3.2.7, jsdom, Testing Library React 16.3.3, user-event. Setup is `src/clients/web/druchi-studio/src/test/setup.ts` via `vite.config.ts`. No axe package and no `browserslist` file were found. No performance or benchmark script exists.

Resolved versions in `pnpm-lock.yaml`: React 19.3.1, TypeScript 7.0.2, Tailwind CSS 4.3.5.

## 5. DataTable search

| Search | Result | Classification |
|---|---|---|
| File names matching `DataTable` | None | Not present |
| `@tanstack` in `pnpm-lock.yaml` and package manifests | None | Dependency absent |
| `src/shared/frontend/ui` table component | None | Production code absent |
| shadcn or Radix packages | None in shared frontend package manifests | Dependency absent |
| Native `<table>` | `src/clients/web/druchi-studio/src/app-configuration/AppConfigurationScreen.tsx` | Studio application code, not `@eaos/ui` |
| Sort, filter, pagination in that screen | Local `page` state, `pageSize` constant 25, search box, scope and status selects, Previous and Next | Application behavior. Server paging is performed by the screen's API call. |
| Column definitions, visibility, expansion, grouping | None in `@eaos/ui` | Absent |
| Loading, empty, error for a shared table | The configuration screen has its own empty, loading, and notice markup | Application code |
| Responsive table wrapper | `table-panel` class on that screen | Studio CSS, not a shared component |
| Virtualization | None | Absent |
| Examples and prototypes of DataTable | None | Absent |
| Tests of a shared DataTable | None | Absent |
| DTS-182 and DTS-183 before this preparation | Status note only | Documentation gap, now filled by the drafts this preparation adds |

The configuration screen is useful evidence for page size 25 and 1-based `page`. It is not a component to wrap, move, or replace in DEV-003D.

## 6. Consumer inventory

| Consumer | Path | What exists |
|---|---|---|
| DruChi Studio | `src/clients/web/druchi-studio` | Implemented React application. Depends on `@eaos/ui`. Components section renders `ButtonPreview`. |
| SaaS Management Platform | `src/clients/web/saas-management/README.md` | README only. No `package.json`. Cannot compile. |
| Tenant application | `src/clients/web/application/README.md` | README only. No `package.json`. Cannot compile. |
| Other `@eaos/ui` dependents | Workspace packages | Studio is the only `package.json` that depends on `@eaos/ui`. |

`pnpm-workspace.yaml` includes `src/clients/web/*` and `src/shared/frontend/*`. The wildcard does not create the missing applications.

Desktop and mobile shells are README boundaries under `src/clients/desktop/tauri-shell` and `src/clients/mobile/tauri-capacitor-shell`. They are not DataTable consumers.

A three-consumer compile cannot be run. This inspection does not add placeholder applications.

## 7. Dependency and performance evidence

| Question | Finding |
|---|---|
| Is TanStack Table installed or imported? | No. |
| Is a new dependency necessary? | DTS-109 makes TanStack Table the internal engine. The package is absent, so implementation needs one new direct dependency of `@eaos/ui`. That still requires owner approval. The version is not chosen in this inspection. |
| Can DEV-003D avoid a new dependency? | Only by rejecting the DTS-109 engine. A replacement engine is a different architecture decision, not a silent fallback. |
| Browser and React constraints | React 19 peer. No browserslist. No second UI toolkit is installed. |
| Accessibility test support | Testing Library role and keyboard tests. No axe. |
| Performance test support | None. |
| Does virtualization belong in DEV-003D? | No. The parent plan places it in DEV-003E, DTS-184 is absent, and nothing in the tree measures a threshold. |

## 8. Recommended DEV-003D scope

Required, if the owner approves the drafts:

- Public `DataTable` and EAOS-owned types.
- Client and server single-column sort, global filter, and pagination.
- Current-page row selection.
- Empty, loading, and error states.
- Native table accessibility.
- Existing theme variables and the typography scale variable.
- Studio preview beside Button Preview.
- Internal TanStack adapter after the dependency approval.

Not in the recommended implementation:

- Virtualization.
- The optional and deferred behaviors listed in DTS-183 §2.
- Token dictionary changes.
- App Configuration migration.

## 9. What preparation may edit

Documentation named in the DEV-003D preparation request, plus the parent governance files that would otherwise still say DTS-182 and DTS-183 do not exist and that D preparation has not been recorded.

No file under `src/` is modified by the inspection or by the documents that follow it.
