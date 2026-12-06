# EAOS-VISUAL-TREATMENT-002 — Implementation Report

**Status:** Implementation Complete — Pending Owner Review  
**Date:** 4 December 2026  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD:** `608cd1d21f935731c1464775a8e578d8105db046` (`dev-003 pahse1`)  
**This report is not owner acceptance.**

No branch switch, commit, push, reset, clean, stash, or discard was performed. Existing uncommitted work was left in place. This increment extends the visual treatment system. It does not replace the EAOS-VISUAL-TREATMENT-001 or 001A reports.

## 1. Architecture

The shared runtime stays in `@eaos/ui/treatment`. Studio's admin shell and the tenant application both consume that package. Studio's `AdminLayout` is not the tenant layout.

- `ApplicationThemeRoot` applies a validated admin treatment document at the application shell root through the existing `AppliedAdminThemeProvider` and `TreatmentStyles`.
- `resolveAdminShell` is the same resolution used by the Studio shell. An explicit component treatment still wins, then an approved component override, then the active application slot.
- Button, Input, Select, and DataTable already read that context. The representative workspace passes the panel and dialog treatments into `Surface`.
- Missing, invalid, or unreachable configuration leaves `document` null. The shell keeps the canonical Admin theme tokens. `--color-primary` is not replaced.
- Generated CSS is not the stored document. The stored value is the schema 1 admin treatment document, with empty `elements` and `customPresets`.

The tenant client is `src/clients/web/application`. On an application or instance route it loads `theme.admin` for that application code and passes the document to `ApplicationThemeRoot`. The launcher has no application theme. Commerce catalogue, inventory, purchase, POS, payments, and invoicing are not implemented. The instance screen is a representative workspace that states that boundary.

## 2. Persistence contract

No new table or settings service was added. The document is an existing AppConfiguration record.

| Field | Value |
| --- | --- |
| API | `GET/POST/PUT /api/v1/app-configurations` on EAOS.SaaSManagement.Host |
| Owner | Platform. Product and Tenant owner types remain unimplemented and return 501. |
| Scope | `Feature`, `scopeId` `commerce` or `academy` |
| Key | `theme.admin` |
| Value type | `Json`, AppConfiguration `schemaVersion` 1, category `theme` |
| Document | Treatment schema 1, `context` `admin`, mode `light` or `dark`, active slot `a` or `b`, both slots using an approved admin preset |
| Concurrency | Create is POST. A later save is PUT with the quoted `If-Match` ETag. |
| Identity | The browser does not send an owner id, tenant id, instance id, or connection string. Development identity remains server-side. |

Commerce and Academy are separate Feature scope ids under the trusted platform owner. The list endpoint does not filter by `scopeId`, so the client filters the returned items. Server validation rejects a non-JSON value, an unapproved preset, a non-empty element or custom-preset list, and strings containing `url(`, `expression(`, `javascript:`, `@import`, `<`, `>`, or `;`. The client rejects a document that does not survive `readStoredAdminTheme`. A document that fails validation is not applied.

The Studio browser key `eaos.admin.visualTreatment.v1` still mirrors the designer so the Studio shell preview updates. `eaos.studio.visualTreatment.v1`, `eaos.studio.themeTokens.prototype.v1`, and `eaos.cms.visualTreatment.v1` are not written by an application-theme save. Switching the designer from Commerce to Academy loads that application's server document, or resets the editor when that application has none.

Development CORS now also allows `http://localhost:5174` and `http://127.0.0.1:5174`. A host started before that change must be restarted.

## 3. Files changed for this increment

Added:

- `src/server/EAOS.SaaSManagement/AppConfiguration/AdminThemeConfigurationRules.cs`
- `src/shared/frontend/ui/src/treatment/application-theme.ts`
- `src/clients/web/application/src/theme/use-application-theme.ts`
- `src/clients/web/application/src/shell/ThemeWorkspace.tsx`
- `src/clients/web/application/src/shell/application-theme-runtime.test.tsx`

Changed:

- `src/server/EAOS.SaaSManagement/AppConfiguration/AppConfigurationValueRules.cs`
- `src/server/EAOS.SaaSManagement.Host/appsettings.Development.json`
- `tests/server/EAOS.AppConfiguration.UnitTests/AppConfigurationValueRulesTests.cs`
- `src/shared/frontend/ui/src/treatment/applied-admin.tsx`
- `src/shared/frontend/ui/src/treatment/index.ts`
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/visual-treatment/AdminThemeScreen.tsx`
- `src/clients/web/druchi-studio/src/visual-treatment/treatment-engine.test.tsx`
- `src/clients/web/application/src/App.tsx`
- `src/clients/web/application/src/shell/Shell.tsx`
- `src/clients/web/application/src/styles.css`
- `src/clients/web/application/src/router/Router.tsx`
- `src/clients/web/application/.env.example`

The public `@eaos/ui` barrel was not changed. `@eaos/design-tokens` was not duplicated. The treatment renderer was not rebuilt.

## 4. Tests and builds

| Check | Result |
| --- | --- |
| Studio Vitest | 26 files, 209 tests passed |
| Application Vitest | 5 files, 17 tests passed |
| `dotnet test` EAOS.AppConfiguration.UnitTests | 38 passed |
| `pnpm typecheck` | Passed |
| `pnpm lint` | Passed |
| `pnpm build` | Passed. Application `dist/assets/index-CCmX1Cn7.js`. Studio `dist/assets/index-D-sjiHjz.js`. |

The new tests cover theme resolution, Commerce versus Academy documents, requests that do not carry tenant or instance identifiers, server acceptance and rejection of `theme.admin`, ordinary JSON remaining outside the theme rule, startup application, remount, an unsupported preset, and the designer save leaving the Visual Studio, theme-token, and CMS keys unchanged. The stored admin document used by the designer is under 16384 bytes and JSON depth 16.

## 5. Browser verification

Running processes used for the demonstration:

- DruChi Studio: `http://localhost:5173/`
- Tenant application: `http://127.0.0.1:5174/`
- EAOS.Host development catalogue: `http://localhost:5000`
- EAOS.SaaSManagement.Host, Development: `http://localhost:5088`

Observed API behavior, without connection strings or tenant secrets:

1. `GET /api/v1/app-configurations?scopeType=Feature&status=Active&search=theme.admin&page=1&pageSize=20` returned 200. Commerce had no theme.
2. `POST /api/v1/app-configurations` returned 201. The body was 2791 bytes.
3. The tenant Commerce instance at `/applications/commerce/instances/dev-commerce-north` rendered `data-vt-shell="admin-enterprise-minimal"`, `data-vt-mode="light"`, and `--vt-page: #f5f7fb`. Navigation, cards, the sample form, buttons, and the DataTable carried that scope.
4. Reloading that URL restored the same light Enterprise Minimal document.
5. The designer was switched to Configuration B, Midnight Glow, and Dark. Page background in the designer was `#070b14`.
6. `PUT /api/v1/app-configurations/d1323e32-7dcc-4d4f-823f-95520d24d15a` returned 200 with `If-Match`. The already-open tenant application changed to `data-vt-mode="dark"`, scope `admin-midnight-glow`, and `--vt-page: #070b14` through its refresh.
7. Reloading the tenant URL kept Configuration B.
8. A later list returned one Active record: owner Platform, scope Feature `commerce`, key `theme.admin`, mode `dark`, active slot `b`, slot A `enterprise-minimal`, slot B `midnight-glow`. No Academy record was created.
9. After both saves, `eaos.studio.visualTreatment.v1` and `eaos.studio.themeTokens.prototype.v1` were byte-for-byte unchanged. `eaos.cms.visualTreatment.v1` stayed absent.

## 6. Evidence

`docs/governance/reports/evidence/EAOS-VISUAL-TREATMENT-002/`

| File | What it shows |
| --- | --- |
| `01-tenant-light-enterprise-minimal.png` | Commerce shell, navigation, surfaces, form, and DataTable in light Enterprise Minimal. 1560×1144. |
| `02-tenant-light-navigation-forms.png` | Navigation, page surfaces, form, and buttons in light mode. |
| `03-tenant-light-datatable.png` | DataTable in light mode. |
| `04-tenant-light-after-reload.png` | Same light theme after reload. |
| `05-admin-theme-designer-after-save.png` | Designer after the Commerce Configuration A save. |
| `06-tenant-dark-midnight-glow.png` | Same Commerce instance in dark Midnight Glow. 1560×1144. |
| `07-tenant-dark-navigation-forms.png` | Navigation, surfaces, form, and buttons in dark mode. |
| `08-tenant-dark-datatable.png` | DataTable in dark mode. |
| `09-tenant-dark-after-reload.png` | Dark Midnight Glow after reload. |
| `10-admin-theme-designer-configuration-b.png` | Designer after saving Configuration B, Midnight Glow, Dark. |

## 7. How to launch

From `D:\GitHub\EAOS\DruChi-EAOS`:

1. `dotnet run --project src/server/EAOS.SaaSManagement.Host/EAOS.SaaSManagement.Host.csproj --launch-profile EAOS.SaaSManagement.Host`
2. Start EAOS.Host so the development catalogue is available at `http://localhost:5000`.
3. `pnpm dev` for Studio at `http://localhost:5173/`.
4. `pnpm dev:application` for the tenant client at `http://127.0.0.1:5174/`.

Open Admin Theme in Studio, choose DruChi Commerce, save, then open DruChi Commerce and a development instance in the tenant client. The instance route is the themed application shell. If `VITE_SAAS_MANAGEMENT_API_URL` is unset, both clients use `http://localhost:5088`.

## 8. Remaining limitations

- Tenant-owned configuration is still not implemented. Isolation is the Feature scope id under the platform owner, not a tenant database row.
- The development catalogue has one server-configured tenant. The browser must not supply tenant or instance identity.
- The first load can paint the canonical shell before the theme response arrives. A later refresh does not clear a theme that is already applied when the service is temporarily unreachable.
- The Commerce screen is a representative workspace. It does not implement catalogue, inventory, purchase, POS, payments, or invoicing.
- Server validation checks the admin document shape and rejects unsafe strings. Full numeric treatment validation remains on the client.
- The Studio admin browser store still mirrors the designer for the Studio shell. It is not the source of truth for the tenant application.
- Noise, mesh, and transform limits from the treatment capability model are unchanged.
