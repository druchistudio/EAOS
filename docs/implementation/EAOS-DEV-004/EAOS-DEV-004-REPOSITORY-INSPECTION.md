# EAOS-DEV-004 Repository Inspection

**Date:** 2026-12-06  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD at inspection:** `943de9f` (`dev-003 pahse2`)  
**Working tree:** clean, tracking `origin/feature/EAOS-PRODUCT-001`

## 1. Git

| Item | Finding |
|---|---|
| Current branch | `feature/EAOS-PRODUCT-001` |
| Latest commit | `943de9f` `dev-003 pahse2` |
| Uncommitted changes | None |
| Other local branches | `main`, `feature/EAOS-DEV-003` |
| Baseline tag | `EAOS-BASELINE-2026-12-01-POST-DEV002` |

Implementation stays on the current branch. No history rewrite and no branch switch. Accepted DEV-002, DEV-003, and PRODUCT-001 work remains in place.

## 2. Actual project structure

- Backend modular monolith: `EAOS.Host`, `EAOS.SaaSManagement.Host`, `EAOS.Contracts`, `EAOS.PluginPlatform`, `EAOS.Infrastructure`, `EAOS.Geometry`.
- `EAOS.Metadata`, `EAOS.Core`, and `EAOS.Runtime` are reserved empty projects and are not in `EAOS.sln`.
- Frontend pnpm workspace: `src/clients/web/*` and `src/shared/frontend/*`.
- Tenant application `@eaos/application` (Vite port 5174) and DruChi Studio `@eaos/druchi-studio` (`pnpm dev`, Vite port 5173).
- Shared UI is `@eaos/ui` (DruChi Elements) plus `@eaos/design-tokens`.
- Desktop: `src/clients/desktop/tauri-shell/README.md` only. No `src-tauri` project.
- Mobile: `src/clients/mobile/tauri-capacitor-shell/README.md` only. No Capacitor project.

Verified host settings remain `http://localhost:5000` for `EAOS.Host` and Studio port 5173. Health endpoint `/health` is unchanged by this initiative.

## 3. Existing reusable components

- DruChi Elements in `@eaos/ui`: Button, Form, FormField, inputs, DataTable, ThemeProvider, admin treatment runtime.
- Tenant shell: launcher, application, and instance routes. Development catalogue comes from the server. Browser tenant query values are ignored.
- Studio confirmation dialog is local to Studio and is not a shared entity popup host.
- No shared entity form renderer beyond the DruChi Elements form controls. No metadata-driven entity screen for Customer or Product.

## 4. Existing APIs and metadata contracts

- Metadata definition, schema validation, and normalization live in `EAOS.Contracts.Metadata` (P001-B-04).
- `EntityPayload.PresentationDeclarations` is a required list of presentation *declaration references*. It is not form chrome or window metadata.
- `MetadataSchemaValidator` rejects a definition set that fails any diagnostic. It does not persist or authorize.
- There is no entity CRUD API, no Commerce schema, and no production authorization service.
- Development application context is server-configured and refused outside Development.

## 5. Form renderer, popup, navigation, theme

- Form rendering integration point: `@eaos/ui` `Form` and related controls. DEV-004 must host that renderer, not replace it.
- Popup: no shared entity popup host. Studio dialogs stay untouched.
- Routing: `matchRoute` in the tenant application. Paths are launcher, application, and instance only.
- Theme: `ThemeProvider` (`admin` context) wraps the tenant app. Design tokens use `--color-*` variables. Tailwind sources `@eaos/ui`.

## 6. Platform capabilities

| Platform | Capability today |
|---|---|
| Web | Tenant app and Studio run in the browser. `window.open` is available to a named-tab adapter. |
| Desktop | Boundary README only. No Tauri window API is linked. |
| Mobile | Boundary README only. No Capacitor bridge is linked. |
| SQLite | No application SQLite driver is referenced. Offline sync is not implemented. |

## 7. Gaps

- No entity form presentation metadata or resolver.
- No workspace manager, form-instance registry, or platform adapter.
- No reusable workspace shell.
- No Tauri or Capacitor host to open a real native window.
- No Commerce Customer, Product, or transaction entity to integrate against.
- Production authentication is not implemented, so server authorization must be a trusted-context contract the host supplies, not a new identity system.

## 8. Proposed implementation locations

- Presentation schema, validation, resolver, and operation authorization: `EAOS.Contracts.Metadata`, beside the existing metadata validator. Do not start a second engine in the empty `EAOS.Metadata` project.
- Shared frontend package: `src/shared/frontend/entity-workspace` (`@eaos/entity-workspace`).
- Tenant integration: workspace route under the existing application/instance path. Browser query values are not authority.
- Desktop and mobile adapters: TypeScript ports. A Tauri port is used only when a host injects the Tauri window API. Tests use an in-memory SDI port. The adapter must not pretend a native window exists when the API is absent.

## 9. Compatibility risks

- Adding required fields to `EntityPayload` would break P001-B-04 tests. Presentation metadata must be optional.
- Changing `matchRoute` for existing launcher, application, and instance paths would break the accepted shell. Only a longer workspace path is added.
- Replacing Studio dialogs or DruChi Elements would violate DEV-003 acceptance. Those files stay unchanged.
- Workspace window metadata must not be forwarded to Popup Mode.
