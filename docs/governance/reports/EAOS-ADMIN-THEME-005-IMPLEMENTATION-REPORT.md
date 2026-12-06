# EAOS-ADMIN-THEME-005 Implementation Report

Status: Implementation Complete — Pending Owner Review. This is not owner acceptance. The Admin Theme workstream stays open until the owner accepts this task. No further Admin Theme task was started.

Date: 5 December 2026.
Branch: `feature/EAOS-PRODUCT-001`.
HEAD: `608cd1d21f935731c1464775a8e578d8105db046`.
No commit or push was made.

## 1. Executive summary

The global Admin Theme Catalogue now has a controlled Reactivate operation. Archive changes eligibility only. The published version payload and status stay as they were. Contrast checks name the profile and the color pair, stay non-blocking, and do not claim WCAG conformance. New themes still start from the readable Dark profile used by the designer. Tenant-owned themes and production authentication remain deferred.

## 2. Owner-approved decisions

1. Tenant-owned themes stay deferred until a trusted tenant execution context exists.
2. Production authentication will use the future EAOS identity system. Development platform identity stays Development-only.
3. Archive and Reactivate are implemented. Destructive unpublish is not.
4. New themes initialize an independent readable Dark profile through the existing designer entry point. Published history is not rewritten.
5. Typography scale stays 0.6–3.0. Shell geometry stays fixed. Overflow uses ellipsis and a title for the full text.
6. Visual Treatment data remains. The Admin shell is not painted by `data-vt-shell`.
7. Contrast warnings are measurements, not a WCAG claim.
8. Tenant context and production identity are recorded in `docs/planning/EAOS-IMPLEMENTATION-PHASES.md`.

## 3. Architecture

No second schema, provider, scale, or catalogue was added. The catalogue remains on `SaaSManagementDbContext`, schema `saas`, API host `EAOS.SaaSManagement.Host`. `CK_AppConfiguration_PlatformOwner` is unchanged. No new migration was required. Reactivation uses the existing theme lifecycle column.

`IPlatformExecutionContextAccessor` is the identity integration point. `DevelopmentIdentityPolicy.EnsureSafe` still confines development identity to Development. A browser tenant id, tenant owner, or tenant scope still returns 501.

## 4. Lifecycle

`Draft → Validated → Published → Archived`, then Reactivate returns the theme lifecycle to `Published`.

- Archive does not change a published version's status or payload.
- An archived theme cannot be edited or newly selected.
- If the archived theme was assigned, the assignment moves to another published Admin theme, or is cleared.
- Reactivate requires the existing published version. It does not modify that payload and does not restore the previous assignment by itself.
- The user selects the theme again in Admin Settings.
- Audit action `theme.reactivated` records the actor, theme key, and version number. The payload is not stored in the audit.
- `GET /api/v1/admin-themes/audit` returns the recent events for the current platform owner.

## 5. Light, Dark, typography, and contrast

- `editorTheme()` still applies `withReadableDarkProfile` to new drafts. The factory contract used by the token tests is unchanged, so historical published payloads are not regenerated.
- Settings remains the only Theme Mode control. The designer preview follows that mode and stays inside its own provider.
- Top bar, expanded sidebar, and footer were measured at 48px, 248px, and 28px at scale 1.0. Search remains 32px tall in CSS. Breadcrumbs, search text, and footer labels truncate with ellipsis and keep the full text in `title`.
- At scale 3.0 the 28px footer and 32px search can still clip vertically because those boxes are fixed and the scaled font is taller. The scale is not reduced to hide that.
- Server validation measures resolved `#RRGGBB` pairs for semantic, status, navigation, and input colors on both profiles. A pair below the checked minimum is a warning that names the pair and the minimum. Alpha colors and unresolved references are `CONTRAST_UNRESOLVED`. Hover, disabled, and overlay states are not measured. The result includes `CONTRAST_UNCLAIMED`.
- Status reference backgrounds are unchanged: `#117335`, `#FBBF24`, `#FB0404`, `#4D53CC`.

## 6. Files

Created:

- `docs/governance/reports/EAOS-ADMIN-THEME-005-IMPLEMENTATION-REPORT.md`

Modified for this task:

- `src/server/EAOS.SaaSManagement/Themes/ThemeCatalogueService.cs`
- `src/server/EAOS.SaaSManagement/Themes/ThemeCatalogueModels.cs`
- `src/server/EAOS.SaaSManagement/Themes/ThemeDefinitionValidator.cs`
- `src/server/EAOS.SaaSManagement/Themes/MemoryThemeCatalogueStore.cs`
- `src/server/EAOS.Infrastructure/Themes/EfThemeCatalogueStore.cs`
- `src/server/EAOS.SaaSManagement.Host/Themes/ThemeCatalogueApi.cs`
- `src/clients/web/druchi-studio/src/theme-builder/ThemeBuilder.tsx`
- `src/clients/web/druchi-studio/src/theme-builder/theme-catalogue-state.ts`
- `src/clients/web/druchi-studio/src/layout/admin-layout.css`
- `src/clients/web/druchi-studio/src/layout/AdminTopBar.tsx`
- `src/clients/web/druchi-studio/src/layout/AdminStatusBar.tsx`
- `tests/server/EAOS.AppConfiguration.UnitTests/ThemeCatalogueServiceTests.cs`
- `tests/integration/EAOS.SaaSManagement.ApiTests/ApiSqlFixture.cs`
- `tests/integration/EAOS.AppConfiguration.PersistenceTests/SqlExpressFixture.cs`
- `docs/architecture/ui/admin-theme/EAOS-THEME-CATALOGUE.md`
- `docs/planning/EAOS-IMPLEMENTATION-PHASES.md`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-CHANGELOG.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`

No accepted historical report was rewritten. No file was deleted.

## 7. Verification

Executed:

- `dotnet test tests/server/EAOS.AppConfiguration.UnitTests/EAOS.AppConfiguration.UnitTests.csproj`: 42 passed, 0 failed. This includes reactivation without payload change, archived selection 409, audit read, and contrast warnings on both profiles.
- Studio `vitest run`: 38 files, 266 passed, 0 failed.
- Studio `tsc -b` and `vite build`: succeeded. `dist/assets/index-sb_5_5bo.css` 69.66 kB, `dist/assets/index-BalkUeYq.js` 528.92 kB. The existing chunk-size warning remains.
- `dotnet build src/server/EAOS.SaaSManagement.Host/EAOS.SaaSManagement.Host.csproj`: succeeded, 0 warnings, after the previous catalogue host was stopped.
- `dotnet build src/server/EAOS.Infrastructure/EAOS.Infrastructure.csproj`: succeeded, 0 warnings.
- `dotnet test tests/integration/EAOS.AppConfiguration.PersistenceTests/EAOS.AppConfiguration.PersistenceTests.csproj`: 7 passed, 0 failed. The fixture migrated the catalogue tables into `SaaSManagementDB_DEV002_PersistenceTests`.
- Live API on `http://localhost:5088` against `SaaSManagementDB`: cloned `eaos-admin-default` to `eaos-admin-default-copy-2`, validated (4 warnings), published, archived with version status still `Published`, selection returned 409, reactivated with the same version name and status, audit actor `dev-platform-administrator`, and SQL read `Published/Published/v1`. A browser `tenantId` returned 501. The assignment was restored to `eaos-admin-default`. The verification clone was archived again so it is not selectable.
- Browser at `http://127.0.0.1:5173/`, viewport about 1620px wide: Theme Designer loaded Version 1 Published and Version 2 Draft. Settings listed only the published EAOS Admin Default. The archived clone showed Reactivate enabled, the editor disabled, and the sentence "This theme is archived." The server warning "ring on surface is 2.83:1" was visible. Dark mode changed the preview text to "Draft dark preview." Light was restored. Measured shell: top bar 48px, expanded sidebar 248px, footer 28px, workbench `36-64`, two `[data-theme=admin]` roots. A screenshot was captured.

Process action: `EAOS.SaaSManagement.Host` process 36252 was the catalogue host started for the previous verification. It was stopped so the host could be rebuilt with Reactivate, then started again on port 5088. `EAOS.Host` process 22580 was not stopped.

Not passed:

- `dotnet test tests/integration/EAOS.SaaSManagement.ApiTests/EAOS.SaaSManagement.ApiTests.csproj`: BLOCKED. The build could not copy `EAOS.Contracts.dll` and `EAOS.PluginPlatform.dll` into `EAOS.Host` because process 22580 holds those files. The tests did not run.
- `dotnet build EAOS.sln`: FAILED, 4 errors, 20 warnings. The errors are the same file lock on `EAOS.Host` process 22580. `EAOS.SaaSManagement.Host`, `EAOS.Infrastructure`, and the unit and persistence test projects compiled.
- Typography scale 3.0 was not remeasured in the browser in this session. The fixed-geometry clip is the documented limitation above.
- System mode was not toggled again in this browser pass. The existing Studio test covers it.
- The Reactivate button was shown enabled and the editor was locked. The button itself was not clicked. The same transition was executed through the live API and confirmed in SQL.

## 8. Limitations

- Tenant-owned themes, tenant clones, and cross-tenant isolation are not implemented. The API returns 501.
- There is no production authentication middleware. The actor is the development platform identity.
- Destructive unpublish is not implemented.
- Contrast does not cover hover, disabled, or alpha overlay states, and it is not a WCAG conformance claim.
- The 28px footer and 32px search can clip a scale-3.0 font vertically.
- `data-vt-shell` rules remain in CSS and do not apply, because AdminLayout does not set that attribute. Legacy `theme.admin`, `eaos.admin.visualTreatment.v1`, and `eaos.studio.themeTokens.prototype.v1` data are not deleted.
- Local `SaaSManagementDB` contains the verification theme `eaos-admin-default-copy-2` in the Archived lifecycle, plus earlier catalogue rows from EAOS-ADMIN-THEME-004. The active assignment is `eaos-admin-default`.

## 9. Owner review

- Confirm Reactivate should return the lifecycle to Published rather than store a separate Reactivated value.
- Confirm an archived assignment should move to another published theme, and that reactivation does not put that assignment back automatically.
- Confirm tenant themes and production authentication stay on the platform roadmap.
- Accept or return this task. Acceptance closes the Admin Theme workstream. No follow-up Admin Theme task should start unless the owner reopens the scope.

## 10. Git

Branch `feature/EAOS-PRODUCT-001`. HEAD `608cd1d21f935731c1464775a8e578d8105db046`. Existing uncommitted work was left in place. No commit or push was made.
