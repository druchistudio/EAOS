# Admin Experience: Repository Audit (Phase 0)

Date: 2026-12-17. Branch: `feature/EAOS-PLUGIN-DEVELOPMENT-PHASE1` at `67c49e7`.
Scope: what the repository already provides for Admin Templates, Themes, Visual Treatments, typography and tenant configuration, and how the implementation reuses it.
Governing documents: `AdminTemplateGovernance.md` and `AdminTemplateImplementation.md` in this folder.

## 1. Working tree at the start

The working tree was not clean when work began. These changes belong to the user and were not touched:

- `EAOS.sln`, `docs/governance/plugins/GST/*.md`
- `application/src/engines/MenuList.tsx`, `list-view.test.tsx`, `application/src/styles.css`
- Studio: `data-table.test.tsx`, `admin-layout.css`, `styles.css`, `tsconfig.tsbuildinfo`
- `EAOS.Host.csproj`, `PlatformFoundation/{AuthorizationModel,CatalogueDatabase,CatalogueSeed,OnboardingService,RuntimePluginMetadata}.cs`
- `entity-workspace/src/ui/shell.tsx`, `ui/data-table-pagination.tsx`, `ui/data-table.tsx`, `ui/universal-admin-shell.css`
- Untracked: `docs/architecture/admin-experience/` (the two governing documents), `src/EAOS.Plugins/`, `shared-typography.test.tsx`, `GstRuntimeMetadataTests.cs`, `EAOS.Plugins.GST.Tests/`

Nothing was reset, cleaned, stashed, committed, or pushed.

## 2. Baseline (before any change, on top of the user's uncommitted changes)

| Suite | Result |
|---|---|
| Studio vitest | 4 failures in 3 theme-builder test files. Pre-existing. |
| Application vitest | 90/90 |
| `EAOS.AppConfiguration.UnitTests` | 42/42 |
| `EAOS.SaaSManagement.ApiTests` | 11/11 |
| `EAOS.AppConfiguration.PersistenceTests` | 7/7 |
| `EAOS.Host.Tests` | 103/103 |

Baseline logs are in `.runtime/admin-experience/`.

## 3. What already exists and was reused

| Capability | Location | Use in this work |
|---|---|---|
| Platform persistence, schema `saas`, history table `saas.__SaaSManagementMigrations` | `EAOS.Infrastructure` (`SaaSManagementDbContext`) | New `AdminExperience*` tables added by one additive migration. |
| SMP minimal API host | `EAOS.SaaSManagement.Host` | New route group `/api/v1/admin-experience`. |
| Rowversion ETag helper | `RowVersionCodec` | Reused for If-Match on the platform side. |
| Per-tenant, per-instance SQL database and `[platform].[AppConfiguration]` | `EAOS.Host/PlatformFoundation` | Tenant selection is stored under the key `admin.experience.selection`. No new tenant table. |
| Host reads SaaSManagementDB directly | `SaaSManagementConnection.Resolve()` | The Host reads the published catalogue read-only. No HTTP hop. |
| Instance authorization (`DemandInstance`) and audit (`Audit`) | `OnboardingService` | Reused for tenant reads, writes and audit. |
| Layout templates and IDs | `@eaos/ui/layout` (`ADMIN_LAYOUT_TEMPLATES`) | Admin Templates reference these ids. No id changed. |
| Theme definition, validation, typography helpers | `@eaos/design-tokens` (`validateThemeDefinition`, `isTypographyScale`, `resolveRoleStyle`) | Server and client validation reuse the same rules. |
| Visual Treatment schema, validator, renderer | `@eaos/ui/treatment` (`validateTreatment`, `parseTreatmentDocument`) | Treatments are validated and applied with the existing code. |
| Theme seam | `ApplicationThemeRoot({ document, layoutTemplate })` | The adapter feeds this seam. |
| Runtime resolver | `resolveApplicationRuntime`, `PLATFORM_DEFAULT_THEME_ID` | Unchanged. The adapter produces the values it already accepts. |
| Shared controls | `@eaos/ui` `Button`, `DataTable`, `Select`, `Input`, `Textarea`, `Switch` | All new screens use these. No new control was created. |

## 4. Gaps found

1. No platform catalogue of Admin Templates, Themes, or Visual Treatments existed. Layout template choice was a per-instance value only.
2. No versioning, publication, deprecation, or retirement lifecycle.
3. Studio drafts were local to the browser.
4. No application default or tenant availability policy.
5. No tenant customization with upgrade control.
6. No offline copy of governed documents.

## 5. Design decisions that follow from the audit

- The catalogue is global. It is not placed in Commerce or Academy tables.
- Published versions are immutable. This is enforced in the service, in the EF `SaveChanges` guard, and by SQL triggers.
- Audit rows are append-only (service, guard, trigger).
- The Host's control plane creates its own schema by raw SQL. The `AdminExperience*` tables exist only after the EF migration is applied to SaaSManagementDB. If they are missing, the Host answers 503 `CATALOGUE_UNAVAILABLE` and the runtime keeps the platform fallback. It does not crash.
- Typography stays in the canonical system. See section 7.

## 6. Shell geometry

`ADMIN_SHELL_GEOMETRY` in the repository is `topbarHeight 48`, `sidebarExpanded 200`, `sidebarCollapsed 76`, `footerHeight 28`, `rightPanelReference 320`.
The prompt states a sidebar of 264 expanded. The repository has 200. This is reported and was not changed. See owner decision D-05.

## 7. Typography audit

The canonical system is `@eaos/design-tokens` (roles, `typographyScale`, `resolveRoleStyle`). Findings:

- `typographyScale` already exists as a single global multiplier with range 0.6 to 3.0 and step 0.1. It was reused. No second scale exists.
- Density does not change font-size tokens (tested).
- Known design-system gaps that were found and not changed:
  - `universal-admin-shell.css` has literal `font-size` values (`0.875rem` twice, `16px`, `9px`).
  - `dialog.tsx` has `.eaos-dialog-title h2 { font-size: 1rem }`.
  - `button.tsx` uses `--eaos-button-text-*` fallbacks.
  - These files are protected or user-modified. The gap is recorded by a test so it stays visible. It is not fixed here.

## 8. Protected areas

No change was made to `UniversalAdminShell`, `resolveApplicationRuntime`, `AdminTopbar`, `AdminSidebar`, `AdminWorkspace`, `AdminRightPanel`, `AdminFooter`, layout template ids, the navigation engine, `ThemeProvider`, design tokens, the Visual Treatment schema/renderer/registry/preset ids, the form engine, the List View Engine, or the shared `DataTable`.
`OWNER_APPROVAL_REQUIRED.md` contains no protected-file change request. The decisions in it are about permissions, defaults, and environment.

## Addendum 2026-12-17: findings that changed while implementing D-01 to D-10

- SMP operator identity is split. Sign-in (opaque session tokens, roles `USER` and `ADMIN`, schema `smp_identity` in `SaaSManagementDB`) is served by EAOS.Host. The SaaS Management host had no production authentication, only the development identity accessor. The Admin Experience identity bridge therefore verifies the bearer token with the existing EAOS Host `smp/session` endpoint, which now also returns the operator's roles.
- The Host user-preference mechanism is `ListPreferenceStore`, a JSON file for list-view column preferences. It has no generic key, no tenant database storage, and no concurrency token. It is not suitable for Admin Experience overrides (D-07).
- `saas.__SaaSManagementMigrations` in the development database also holds `20261208193000_ControlPlane` and `20261210120000_PlatformCatalogue`. These come from another component that shares the history table. EF ignores migrations it does not know.
- The development database `SaaSManagementDB` (`SUJAN\SQLEXPRESS2019`) has no recorded backup in `msdb` and does not contain the Admin Experience tables.
- The permission catalogue (`PermissionCatalogue.All`) is the single source of tenant permissions. New permissions need no change to `CatalogueSeed.cs`.
