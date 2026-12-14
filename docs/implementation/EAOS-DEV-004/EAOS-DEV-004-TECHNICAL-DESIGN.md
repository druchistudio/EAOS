# EAOS-DEV-004 Technical Design

**Status:** Implemented from the accepted architecture specification  
**Date:** 2026-12-06  
**Package:** `@eaos/entity-workspace`  
**Metadata home:** `EAOS.Contracts.Metadata`

The owner authorization for this initiative accepts specification decisions D004-01 through D004-15. This design does not reopen them.

## 1. Metadata schema

`EntityFormPresentationMetadata` is an optional object on `EntityPayload.FormPresentation`.

`PresentationDeclarations` stays the P001-B-04 reference list. Form presentation does not replace it.

```json
{
  "schemaVersion": 1,
  "defaults": { "mode": "workspace", "chrome": { "sidebar": "hidden" } },
  "create": { "chrome": { "informationBar": "hidden" } },
  "edit": { "chrome": { "informationBar": "compact" } },
  "view": { "chrome": { "informationBar": "expanded" } }
}
```

Schema version 1 is the supported version. Omitted optional fields inherit. A higher schema version is rejected so a newer document is not applied by a v1 reader. Unknown extension keys are ignored. Extension keys `tenantId`, `accessToken`, `refreshToken`, `connectionString`, `password`, and `authorization` are rejected.

Explicit `informationBar: "hidden"` is a configured value. A missing property is inherited. `sidebar: "inherit"` uses the application default, then the workspace default `hidden`.

## 2. Resolution

`EntityPresentationResolver` merges, field by field, later layers replacing only specified fields:

1. Built-in defaults. Unspecified mode is `popup` so existing behaviour is not migrated.
2. Application defaults.
3. Entity `defaults`.
4. Create, Edit, or View.
5. Platform override from those layers, in the same order.
6. Remembered window state, only when `rememberState` is true and the requested state is `auto` or `remember`, and the saved rectangle fits the work area.
7. Platform capability fallback.

Explicit `normal` or `maximized` beats remembered state. Popup mode sets `windowSizingApplied` to false and does not produce a native or browser resize instruction.

Security constraints are not a metadata layer. The resolver sets `metadataGrantsPermission` to false.

### Sizing

| Profile | Desktop box |
|---|---|
| compact | 750 × 550, minimum 600 × 450 |
| standard | 1000 × 700, minimum 700 × 500 |
| large | 1200 × 850, minimum 1000 × 700, or maximized when that box does not fit |

`auto` profile uses visible fields, tabs, sections, child grids, transaction layout, and simultaneous panels. A child grid or transaction layout selects `large` even when the field count is small. Explicit profile and state win.

Web `normal` is a constrained content box. Web `maximized` fills the tab viewport. The resolver sets `attemptsBrowserResize` to false. Mobile ignores desktop pixels and uses a full-screen route. `bottom-sheet` is kept only for a simple form; complex forms become full-screen.

## 3. Workspace identity

`ws:{tenantId}:{applicationId}:{applicationInstanceId}`

The tenant id comes from the host's trusted server context. URL query tenant, token, and connection-string values are ignored. A request `applicationId` that does not match the trusted context is rejected.

## 4. Form instance identity

| Case | Identity |
|---|---|
| Edit or View, same entity, record, and parent context | Reuse and focus |
| Edit or View, different record or different parent context | New internal form |
| Create without `reuseKey` | New draft id |
| Create with `reuseKey` | `create:{entity}:{reuseKey}` inside the same workspace |

`reuse-workspace` reuses the external container. It does not merge form data. Instances from another workspace id are never reused.

## 5. Platform adapters

`WorkspaceContainerAdapter` is the shared port.

| Adapter | External container | Name |
|---|---|---|
| Web | One named browser tab | `eaos-entity-workspace:{applicationId}` |
| Desktop | One SDI window label | `eaos-entity-workspace:{applicationId}` |
| Mobile | Current application window | In-app stack |

Web uses `window.open(url, targetName)`. The URL is the workspace route and must not contain tokens or tenant authority. Popup blocking returns a controlled result and the service falls back to the in-app workspace. `resizeTo` is not called.

Desktop finds the label before creating it. The in-memory port used in tests enforces one window per label. `createTauriDesktopPort` binds an injected Tauri window API. If the API is absent, open returns `desktop_host_unavailable` and does not report success.

Mobile navigates to the workspace route, pushes form ids on a stack, and never creates a window. System back asks the lifecycle manager.

## 6. Lifecycle

| Action | Result |
|---|---|
| Create or Edit Save | Stay on the form, clear dirty on success |
| View | No implicit save |
| Save and Close | Save, then close that internal form |
| Create and Add Another | Save, then a new empty draft |
| Cancel or close | Confirm when dirty |
| Save in progress | Block close |
| Failed save | Keep values and dirty state |
| Last internal form | External container stays open unless the host sets `closeWorkspaceWhenLastFormCloses` |

Successful save publishes `record.saved`. The message is a notification, not an authorization grant.

## 7. Communication

Envelope schema version 1. Allowed types are the specification events (`workspace.open.requested` through `workspace.error`). Validation requires message id, correlation id, matching workspace id, and an allowed type. Payload keys for tokens, passwords, and connection strings are rejected. Origin must match the host origin when supplied.

## 8. Persistence

- Web workspace state: `sessionStorage`, sanitized. No tokens.
- Restore calls the authorization gate again. Rejected forms are dropped.
- Draft keys are `draft:{tenantId}:{userId}:{instanceId}:{formInstanceId}`.
- `TenantDraftStore` issues SQL that always predicates `tenant_id`, `user_id`, and `instance_id`. The repository has no SQLite driver, so the store runs against an injected executor. A live database is not claimed.

Remembered window rectangles are stored with workspace state and discarded when they fall outside the current work area.

## 9. Authorization

`EntityOperationAuthorizer` in `EAOS.Contracts` compares any browser-supplied tenant or application id with `TrustedServerContext` and denies a mismatch. Grants are a server-supplied permission set. Presentation metadata is not an input. Edit and View require a record id. Restore uses the same method.

The frontend service requires an `authorize` callback and will not open a form when it returns denied. There is no production entity permission service in this repository; the tenant screen uses the development catalogue only as trusted context and does not invent Customer permissions.

## 10. UI

`@eaos/entity-workspace` exports `WorkspaceShell`, `WorkspaceHeader`, `WorkspaceTabBar`, `WorkspaceSwitcher`, `EntityFormHeader`, `EntityInformationBar`, `EntityFormToolbar`, `EntityFormHost`, `EntityFormFooter`, `UnsavedChangesDialog`, and `WorkspaceCloseDialog`.

Buttons come from `@eaos/ui`. Colors use the existing `--color-*` token variables. `ThemeProvider` continues to own theme context in the host application.

`EntityFormHost` renders the caller-supplied form body. It does not implement a second field renderer.

On 6 December 2026 the shell stopped rendering workspace title text, the breadcrumb, the tab strip, the operation caption, and the information-bar identity string inside the form. Presentation metadata is unchanged. A form switcher keeps multiple forms independently activatable. The form region scrolls (`min-height: 0`, `overflow: auto`). Save, Save and Close, Save and New, and Cancel stay in `EntityFormToolbar` (`eaos-action-footer`) outside that region. Save actions use Button `success`. Cancel uses Button `danger`. Save and New closes the completed create form and opens a fresh create in the same workspace. See `EAOS-RPT-DEV-004-WORKSPACE-UX-CORRECTION.md`. This is not owner acceptance.

## 11. Application integration

Route: `/applications/{code}/instances/{instanceId}/workspace`.

The instance id must exist in the server development catalogue. The workspace screen hides the parent navigation and mounts `WorkspaceShell`. Commerce has no production entities, so the screen does not list fake Customer or Product records. Fixture metadata is used only in tests.

## 12. Test strategy

- `EAOS.Contracts.Tests`: schema rejection, inheritance, platform overrides, popup window suppression, authorization, tenant draft keys.
- `@eaos/entity-workspace` vitest: resolver, registry, lifecycle, sizing, messages, web named target, desktop single label, mobile stack, shell behaviour.
- `@eaos/application`: route match and workspace screen. Existing launcher tests stay valid.

## 13. Out of scope for this increment

- Scaffolding the Tauri or Capacitor native projects.
- Commerce entity persistence, which is not approved as a fake production model.
- A new offline synchronization engine.
- Replacing DruChi Elements or Studio dialogs.
