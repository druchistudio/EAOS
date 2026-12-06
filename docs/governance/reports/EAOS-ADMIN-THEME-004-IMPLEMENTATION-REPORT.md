# EAOS-ADMIN-THEME-004 Implementation Report

Status: Implementation Complete — Pending Owner Review. This is not owner acceptance.

Date: 5 December 2026.
Branch: `feature/EAOS-PRODUCT-001`.
HEAD: `608cd1d21f935731c1464775a8e578d8105db046`.
No commit or push was made.

EAOS-ADMIN-THEME-003 is recorded as Accepted — 5 December 2026. Its report was not rewritten.

## 1. Infrastructure inspection

The Theme Catalogue uses the existing SaaS Management boundary.

| Capability | What exists | Decision |
| --- | --- | --- |
| API host | `EAOS.SaaSManagement.Host`, `/api/v1/app-configurations` | Catalogue routes live on this host. |
| Database | `SaaSManagementDbContext`, schema `saas`, SQL Server | New catalogue tables. Not AppConfiguration rows. |
| Identity | Development-only `PlatformExecutionContext` from server configuration | Reused. A missing context returns 401. |
| Tenant context | Not present. Tenant AppConfiguration returns 501. | Tenant catalogue operations return 501. No tenant resolver was added. |
| Concurrency | Rowversion, `If-Match`, 412, 428 | Reused for drafts and publish. |
| Audit | Append-only AppConfiguration history | New append-only `ThemeAudit` table. Payloads are not copied into the audit. |
| Theme validation | TypeScript `validateThemeDefinition` | Server structural validator aligned to those blocking rules. |
| File authoring | `EAOS.Host` file stores | Not used. |

`CK_AppConfiguration_PlatformOwner` is unchanged.

## 2. Architecture

- One Theme Definition schema and one ThemeProvider remain.
- A theme row is the logical identity. A version row holds the complete definition, including Light and Dark.
- Published and archived payloads cannot be updated or deleted. Saving a published theme creates the next draft.
- Validate stores the result on the version. Publish requires that version's ETag. A later edit invalidates it.
- Archive keeps the payload readable and blocks new selection. Unpublish and reactivation are not available.
- Draft deletion requires `confirm: true` and is refused when a published or archived version exists, or when the theme is the current assignment.
- Admin Settings remains the only Theme Mode and Admin Theme control. The shell applies a published definition through the existing ThemeProvider. A draft is not applied. The Theme Designer preview stays inside its own provider.
- When the catalogue has no eligible published theme, the shell uses the built-in EAOS Admin Default. That fallback is not a second catalogue.

## 3. Database

Migration `20261205031520_AdminThemeCatalogue` was applied to local `SaaSManagementDB`.

Tables in schema `saas`: `ThemeDefinition`, `ThemeVersion`, `ThemeAssignment`, `ThemeAudit`.

Constraints include EAOS-only ownership, Global-only scope, unique owner plus theme key, unique theme plus version number, and foreign keys from versions and assignments. Triggers `TR_ThemeVersion_ImmutablePublished` and `TR_ThemeAudit_AppendOnly` enforce immutability in the database. The context save guard enforces the same rules.

## 4. API

Collection: `/api/v1/admin-themes` on `EAOS.SaaSManagement.Host`.

List, get, create, update draft, clone, delete draft, validate, publish, archive, get assignment, and set assignment are implemented. Successful documents use `kind: "admin-theme-catalogue"`. Errors use the existing problem document.

A browser `tenantId`, tenant owner, tenant scope, or `X-Tenant-Id` returns 501. Another platform owner receives 404. The response does not describe another owner's themes.

## 5. Files

Created:

- `src/server/EAOS.SaaSManagement/Themes/ThemeCatalogueModels.cs`
- `src/server/EAOS.SaaSManagement/Themes/ThemeDefinitionValidator.cs`
- `src/server/EAOS.SaaSManagement/Themes/ThemeCatalogueService.cs`
- `src/server/EAOS.SaaSManagement/Themes/MemoryThemeCatalogueStore.cs`
- `src/server/EAOS.Infrastructure/Themes/ThemeCatalogueEntityConfiguration.cs`
- `src/server/EAOS.Infrastructure/Themes/EfThemeCatalogueStore.cs`
- `src/server/EAOS.SaaSManagement.Host/Themes/ThemeCatalogueApi.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/Migrations/20261205031520_AdminThemeCatalogue.cs`
- `src/clients/web/druchi-studio/src/theme-builder/theme-catalogue.ts`
- `src/clients/web/druchi-studio/src/theme-builder/theme-catalogue-state.ts`
- `src/clients/web/druchi-studio/src/theme-builder/theme-catalogue.test.ts`
- `src/clients/web/druchi-studio/src/theme-builder/theme-catalogue-ui.test.tsx`
- `docs/architecture/ui/admin-theme/EAOS-THEME-CATALOGUE.md`

Modified for the catalogue: `SaaSManagementDbContext.cs`, `Program.cs`, `ThemeBuilder.tsx`, `theme-builder.css`, `AdminLayout.tsx`, `AdminInfoPanel.tsx`, `admin-layout-context.tsx`, `EAOS-THEME-OWNERSHIP.md`, and the governance records named below.

The 003 report was not modified.

## 6. Tests and builds

Executed:

- `ThemeCatalogueServiceTests` and the existing AppConfiguration unit tests: 41 passed, 0 failed.
- Studio Vitest, full suite before the final Settings fallback and assignment sync: 38 files, 266 passed, 0 failed.
- Follow-up Studio tests after that sync: catalogue document 2, catalogue UI 2, admin layout 13, all passed.
- Studio `tsc -b` and `vite build` succeeded. Output: `dist/index.html` 0.45 kB, `dist/assets/index-BgIRrvRF.css` 69.51 kB, `dist/assets/index-DdywfFDa.js` 525.70 kB. The existing chunk-size warning remains.
- `dotnet ef database update` applied `20261205031520_AdminThemeCatalogue`.
- `EAOS.SaaSManagement.Host` and `EAOS.Infrastructure` built successfully.

Not executed:

- `EAOS.sln` did not finish. Copying into `EAOS.Host` failed because `EAOS.Host` process 22580 had the output files locked. That host was left running.
- The SQL persistence and API integration test projects were not run.
- No screenshot was captured. Browser evidence below is from the live page.

## 7. Browser verification

The Studio dev server was `http://127.0.0.1:5173/`. `EAOS.SaaSManagement.Host` was started on `http://localhost:5088` in Development.

Observed on the live page:

- Save draft created `eaos-admin-default` and the page said "Draft saved in the theme catalogue." The server returned 201.
- Validate stored warnings, including the contrast warning, and did not treat them as blocking. Version history showed "Version 1 Validated." Publish became enabled.
- Publish left version history on "Version 1 Published." The server returned the published catalogue. Archive became enabled. Delete stayed disabled.
- After reload, Settings listed "EAOS Admin Default" as a published catalogue theme, and Theme Designer restored "Version 1 Published."
- Save draft from that published version created "Version 2 Draft" and left "Version 1 Published" in the history. The draft update returned 200.
- The workbench remained `36-64`. Two `[data-theme=admin]` roots were present. The shell background stayed `rgb(245, 247, 251)`.
- The assignment update returned 200.

## 8. Limitations

- Tenant-owned themes, tenant clones, and cross-tenant isolation against a real tenant resolver are blocked. The API returns 501. This is not a simulated tenant.
- There is no production authentication middleware. The actor is the development platform identity. If that identity is disabled, the API returns 401.
- Unpublish and reactivation are not implemented. Archived history stays readable and cannot be selected.
- The server validator checks structure, references, the locked radii, the typography scale, and the six Admin treatment presets. It records contrast as a warning. It does not claim WCAG conformance.
- While the SaaS Management API is unreachable, Theme Designer keeps the session draft and the shell uses the built-in EAOS Admin Default.
- The full solution build was not completed because `EAOS.Host` was already running.

## 9. Git

Branch `feature/EAOS-PRODUCT-001`. HEAD `608cd1d21f935731c1464775a8e578d8105db046`. Existing uncommitted work was left in place. No commit or push was made. EAOS-ADMIN-THEME-005 was not started.
