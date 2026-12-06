# EAOS Metadata-Driven Entity Form Presentation and Window Management

**Document ID:** EAOS-ARCH-ENTITY-FORM-PRESENTATION-001  
**Document Type:** Architecture and Governance Specification  
**Status:** Proposed — Owner Review Required  
**Version:** 0.1  
**Created:** 2026-12-06  
**Target Initiative:** EAOS-DEV-004 — Entity Form Presentation & Workspace Management  
**Applies To:** EAOS Core, EAOS Metadata Engine, DruChi Studio, and all EAOS-hosted applications and plugins

---

## 1. Purpose

This document defines the governance, architecture, metadata contracts, platform behaviour, reusable UI infrastructure, lifecycle rules, and implementation plan for metadata-driven entity form presentation and window management in EAOS.

An entity may define how its Create, Edit, and View forms are presented. EAOS resolves that metadata and presents the form consistently across Web, Desktop, and Mobile.

The implementation must provide a reusable workspace capability. Plugins and application modules must not implement their own independent window-management systems or create an operating-system window for every form.

The capability must support:

1. Popup presentation in the current parent tab/window, preserving existing popup behaviour.
2. Workspace presentation:
   - Web: a new browser tab using a stable named target.
   - Desktop: one reusable Tauri 2 SDI window.
   - Mobile: a full-screen route in the existing application window.
3. Metadata-controlled sidebar, application header, information bar, breadcrumb, workspace tabs, and form actions.
4. Metadata-controlled Web/Desktop workspace sizing, including maximized and normal states.
5. Multiple open forms managed inside one logical workspace.
6. Consistent form lifecycle, dirty-state protection, persistence, and parent-application notifications.

## 2. Governance Status and Authority

This document is a proposed architecture baseline. It is not implementation authorization.

The owner must explicitly approve the specification before implementation begins. Once approved, implementation must follow the approved contracts and acceptance criteria. Any material deviation requires an architecture decision and owner approval.

### 2.1 Governance rules

- EAOS Core owns the reusable presentation and workspace contracts.
- The Metadata Engine owns metadata storage, validation, versioning, and resolution integration.
- The shared frontend infrastructure owns workspace lifecycle and platform adapters.
- Entity plugins own entity definitions, business rules, and form schemas, but do not own native window creation or workspace orchestration.
- Applications may provide defaults and branding, subject to the resolution rules in this document.
- Platform adapters implement platform-specific mechanics behind shared interfaces.
- Existing Popup Mode behaviour must remain unchanged unless a separately approved change explicitly modifies it.
- Tenant isolation, authentication, authorization, and server-side validation remain mandatory in every presentation mode.

## 3. Scope

### 3.1 In scope

- Entity form presentation metadata for Create, Edit, and View.
- Popup and Workspace presentation modes.
- Web named-tab reuse.
- Desktop Tauri 2 SDI window reuse.
- Mobile full-screen navigation.
- Internal workspace tabs on Web and Desktop.
- Mobile navigation stack and workspace/form switcher.
- Window state and sizing metadata.
- Compact, Standard, and Large sizing profiles.
- Sidebar and application chrome configuration.
- Entity information bar configuration.
- Form instance identity and reuse policy.
- Dirty-state and close lifecycle.
- Workspace state persistence and draft recovery integration.
- Parent/workspace communication contracts.
- Integration with EAOS Metadata Engine, authorization, themes, and metadata-driven form rendering.
- Verification across supported platforms.

### 3.2 Out of scope

Unless separately approved, this initiative does not define:

- A general-purpose browser tab manager.
- Arbitrary third-party website hosting inside workspaces.
- A new entity form field renderer or replacement for the existing metadata-driven form renderer.
- A new authorization or identity system.
- Cross-tenant workspace sharing.
- A new offline synchronization engine.
- Arbitrary native window creation by plugins.
- Multiple independent Tauri windows for each entity form.
- Resizing the user's browser window from a normal browser tab.
- A replacement for existing Popup Mode behaviour.
- Cross-application consolidated reporting or navigation policy.

The workspace architecture should be extensible to other content providers in the future, but this initiative's mandatory content provider is the Entity Form Host.

## 4. Terminology

| Term | Definition |
|---|---|
| Entity | A metadata-defined business object, such as Customer, Product, or Sales Invoice. |
| Form operation | Create, Edit, or View. |
| Presentation mode | The high-level way a form is hosted: Popup or Workspace. |
| Popup Mode | Form is shown inside the current parent application window using the application's existing popup mechanism. |
| Workspace | A reusable application-owned container for one or more form instances. |
| Workspace container | The external platform container hosting a workspace: browser tab, Tauri window, or current mobile application window. |
| Workspace tab | An internal tab representing one open form instance inside a Web/Desktop workspace. |
| Form instance | One specific open Create, Edit, or View form session. |
| Form instance ID | Unique identifier for a form instance. |
| Window state | Requested or restored state of a Web/Desktop workspace container: Auto, Normal, Maximized, or Remember. |
| Size profile | Preferred layout profile: Compact, Standard, or Large. |
| Chrome | Shared application/workspace UI such as sidebar, application header, information bar, breadcrumb, and tab strip. |
| Dirty form | A form containing changes not yet saved or explicitly discarded. |
| Platform adapter | Implementation that maps shared workspace operations to Web, Desktop, or Mobile capabilities. |
| Parent application | The application surface that initiated opening a form. |

## 5. Architectural Principles

1. **Metadata-driven presentation:** Entity metadata expresses presentation preferences; application code does not hardcode per-entity window behaviour.
2. **One reusable workspace:** A platform uses one logical Entity Workspace container per application session/context, not one native window per form.
3. **Separation of concerns:** Metadata resolution, workspace lifecycle, platform window management, and form rendering remain separate responsibilities.
4. **Platform abstraction:** Entity plugins call one shared API and do not branch on Web/Desktop/Mobile.
5. **Popup compatibility:** Popup Mode retains current behaviour and is not affected by workspace sizing settings.
6. **Focused workspace:** Standalone workspaces hide the full application sidebar by default and use a compact application header.
7. **Responsive mobile:** Mobile uses the existing application window and a full-screen route; it must not create another native window.
8. **Safe lifecycle:** Unsaved work must not be silently discarded.
9. **Security by authority:** Metadata and browser messages are not authorization. The server validates tenant, user, entity, record, and operation permissions.
10. **Theme consistency:** Workspace UI consumes EAOS Design Tokens and approved theme contexts.
11. **Offline-aware:** Draft persistence and synchronization must integrate with EAOS offline-first policies without weakening tenant isolation.
12. **Extensibility:** The workspace may host future content providers, but entity forms are the initial required provider.

## 6. Presentation Modes

Only two high-level presentation modes are defined.

### 6.1 Popup Mode

Popup Mode presents the form within the current parent tab/window using the application's existing popup/dialog mechanism.

Requirements:

- Preserve the current popup implementation and visual/behavioural defaults.
- Do not create a browser tab or native window.
- Do not apply the new Workspace `window` sizing configuration.
- Existing popup sizing, positioning, modality, focus, and close behaviour remain unchanged.
- Entity metadata may select Popup Mode, but the new Workspace window state settings do not apply.
- Existing popup-specific metadata and application defaults, if any, continue to govern popup behaviour.

### 6.2 Workspace Mode

Workspace Mode opens the form in a reusable workspace container:

| Platform | External container | Form navigation |
|---|---|---|
| Web | One stable named browser tab | Internal workspace tabs |
| Desktop | One reusable Tauri 2 SDI window | Internal workspace tabs |
| Mobile | Existing application window | Full-screen navigation stack and switcher |

Workspace Mode must not create a separate external browser tab or native window for every form.

### 6.3 Platform target resolution

The logical target is resolved by platform:

- Web: `new-tab` using a stable, application-scoped target name.
- Desktop: `sdi` using a stable Tauri window label.
- Mobile: `current-window` using in-app navigation.

The metadata may express `target: auto`; it must not require entity plugins to specify platform mechanics.

## 7. Entity Form Presentation Metadata

### 7.1 Metadata ownership

Presentation configuration belongs to the entity metadata definition, with optional operation-specific and platform-specific overrides.

Recommended conceptual structure:

```json
{
  "entity": "Customer",
  "forms": {
    "create": {
      "presentation": {
        "mode": "workspace",
        "target": "auto",
        "reusePolicy": "reuse-workspace",
        "chrome": {
          "sidebar": "hidden",
          "applicationHeader": "compact",
          "informationBar": "hidden",
          "breadcrumb": "visible",
          "workspaceTabs": "visible"
        },
        "window": {
          "state": "auto",
          "sizeProfile": "standard",
          "width": 1000,
          "height": 700,
          "minWidth": 700,
          "minHeight": 500,
          "maxWidth": null,
          "maxHeight": null,
          "resizable": true,
          "rememberState": true
        },
        "mobile": {
          "presentation": "full-screen",
          "informationBar": "collapsible",
          "actions": "sticky-bottom"
        }
      }
    },
    "edit": {
      "presentation": {
        "mode": "workspace",
        "target": "auto",
        "reusePolicy": "reuse-workspace",
        "chrome": {
          "sidebar": "hidden",
          "applicationHeader": "compact",
          "informationBar": "compact",
          "breadcrumb": "visible",
          "workspaceTabs": "visible"
        },
        "window": {
          "state": "auto",
          "sizeProfile": "standard",
          "width": 1000,
          "height": 700,
          "minWidth": 700,
          "minHeight": 500,
          "resizable": true,
          "rememberState": true
        },
        "mobile": {
          "presentation": "full-screen",
          "informationBar": "collapsible",
          "actions": "sticky-bottom"
        }
      }
    }
  }
}
```

This is a conceptual contract example. The final serialized schema, naming conventions, required fields, and validation rules must be ratified in DEV-004A before implementation.

### 7.2 Required metadata dimensions

| Dimension | Property | Allowed values / purpose |
|---|---|---|
| Presentation | `mode` | `popup`, `workspace` |
| Target | `target` | `auto`, platform-resolved target |
| Workspace reuse | `reusePolicy` | `reuse-workspace`, `create-if-missing` |
| Sidebar | `sidebar` | `hidden`, `compact`, `expanded`, `inherit` |
| Application header | `applicationHeader` | `hidden`, `compact`, `full` |
| Information bar | `informationBar` | `hidden`, `compact`, `expanded`, `collapsible` |
| Breadcrumb | `breadcrumb` | `visible`, `hidden` |
| Workspace tabs | `workspaceTabs` | `visible`, `hidden` |
| Window state | `state` | `auto`, `normal`, `maximized`, `remember` |
| Size profile | `sizeProfile` | `compact`, `standard`, `large`, `auto` |
| Dimensions | `width`, `height` | Preferred logical dimensions where supported |
| Minimum dimensions | `minWidth`, `minHeight` | Minimum permitted workspace dimensions |
| Maximum dimensions | `maxWidth`, `maxHeight` | Optional maximum dimensions |
| Resizing | `resizable` | Boolean |
| State persistence | `rememberState` | Boolean |
| Mobile presentation | `presentation` | `full-screen`; optional `bottom-sheet` only where explicitly supported |
| Mobile information bar | `informationBar` | `hidden`, `compact`, `collapsible` |
| Mobile actions | `actions` | `sticky-bottom`, `inline` |

### 7.3 Create/Edit/View independence

Create, Edit, and View may define different presentation settings.

Recommended defaults:

- Create: information bar hidden unless useful to the workflow.
- Edit: compact information bar where record context is useful.
- View: information bar may be expanded if it adds meaningful record context.
- Create, Edit, and View must all use the same workspace manager and form host.

A missing operation-specific configuration falls back through the metadata resolution chain in Section 9.

### 7.4 Entity metadata examples

Simple entity example:

```json
{
  "entity": "Unit",
  "forms": {
    "create": {
      "presentation": {
        "mode": "workspace",
        "window": {
          "state": "normal",
          "sizeProfile": "compact",
          "width": 750,
          "height": 550,
          "minWidth": 600,
          "minHeight": 450,
          "resizable": true,
          "rememberState": true
        }
      }
    }
  }
}
```

Complex transaction example:

```json
{
  "entity": "SalesInvoice",
  "forms": {
    "create": {
      "presentation": {
        "mode": "workspace",
        "window": {
          "state": "maximized",
          "sizeProfile": "large",
          "minWidth": 1000,
          "minHeight": 700,
          "resizable": true,
          "rememberState": false
        },
        "chrome": {
          "sidebar": "hidden",
          "applicationHeader": "compact",
          "informationBar": "compact",
          "breadcrumb": "visible",
          "workspaceTabs": "visible"
        }
      }
    },
    "edit": {
      "presentation": {
        "mode": "workspace",
        "window": {
          "state": "maximized",
          "sizeProfile": "large",
          "resizable": true,
          "rememberState": false
        }
      }
    }
  }
}
```

## 8. Workspace Window Sizing

### 8.1 Core requirement

When a form opens in Workspace Mode:

- Web opens the form in the reusable named browser tab.
- Desktop opens the form in the reusable Tauri SDI window.
- Metadata determines whether the workspace should use a maximized or normal presentation.
- Small/simple forms should be able to use a compact window on Desktop.
- Complex forms with many fields, sections, tabs, or child grids should be able to use a larger or maximized workspace.
- Popup Mode must retain current behaviour and must not be affected by these settings.

### 8.2 Window state values

| State | Meaning | Web | Desktop |
|---|---|---|---|
| `auto` | Resolve from metadata profile and available viewport | Responsive workspace layout | Resolve profile to native window dimensions/state |
| `normal` | Use normal, non-maximized presentation | Constrained workspace content layout within tab viewport | Open/restore a normal native window at configured dimensions |
| `maximized` | Use all available workspace area | Fill available browser-tab viewport | Maximize the Tauri SDI window |
| `remember` | Restore previously saved state when available | Restore saved workspace layout preferences | Restore saved dimensions and maximized/normal state |

Important: a normal browser tab cannot be independently resized or maximized by ordinary Web application code. In Web, `normal` means a constrained workspace layout inside the browser-tab viewport; `maximized` means the workspace content fills the available viewport. Actual resizing of the browser's top-level window is not part of this specification.

### 8.3 Size profiles

| Profile | Intended form complexity | Illustrative Desktop size |
|---|---|---|
| `compact` | Few fields, one simple section, no or minimal tabs | 750 × 550 px |
| `standard` | Several sections or moderate field count, limited tabs | 1000 × 700 px |
| `large` | Multiple tabs, complex forms, child tables/grids, transaction entry | Maximized or approximately 1200 × 850 px where appropriate |
| `auto` | Complexity and available space determine profile | Resolved by the platform adapter |

The dimensions are initial recommendations, not fixed global constants. They must be configurable through application defaults and constrained by the usable screen area.

### 8.4 Complexity must not be inferred from field count alone

Automatic profile selection may consider:

- Number of visible fields.
- Number of form tabs.
- Number of sections or groups.
- Presence and size of child tables/grids.
- Complex transaction layouts.
- Required side-by-side panels.
- Form-specific layout hints.
- Available screen dimensions and device class.

Explicit metadata such as `state: maximized` or `state: normal` takes precedence over automatic profile selection.

### 8.5 Sizing resolution

Resolve sizing using this priority:

1. Explicit operation-specific window state and dimensions.
2. Entity-level window defaults.
3. Application-level window defaults.
4. Auto profile based on form complexity.
5. Platform fallback.

For `remember`:

- Restore prior state only if remembering is enabled and stored state is valid.
- Validate restored dimensions against current usable screen bounds.
- Do not restore off-screen or unusably small windows.
- If no valid saved state exists, fall back to the configured size profile and dimensions.

### 8.6 Desktop behaviour

The Tauri adapter must support:

- Create or locate the one reusable SDI window.
- Focus an existing workspace window.
- Apply normal dimensions and minimum constraints.
- Maximize and restore.
- Persist and restore permitted window state.
- Handle display changes and invalid/off-screen saved coordinates safely.
- Respect operating-system work area and display scaling.
- Avoid creating a second SDI window for another form.

### 8.7 Web behaviour

The Web adapter must:

- Open or focus a stable named browser tab.
- Render the workspace within the available tab viewport.
- Support constrained/normal and full-viewport layouts.
- Handle popup blockers and user-gesture requirements.
- Avoid claiming that the browser's top-level window was resized.
- Reuse the same named target for subsequent requests where browser behaviour permits.
- Provide a fallback if the named tab is unavailable or communication is blocked.

### 8.8 Mobile behaviour

Mobile always uses the existing application window and full-screen route as the default workspace presentation.

- Do not create a new native window.
- Do not apply desktop pixel dimensions.
- Adapt to available viewport and safe areas.
- Keep primary actions accessible.
- Use a collapsible information bar.
- A bottom sheet may be used only for short/simple forms where the mobile metadata and design system explicitly permit it.
- Complex transaction forms should use full-screen presentation.

## 9. Metadata Resolution and Precedence

The effective presentation configuration is resolved in this order:

1. Platform capability and mandatory security constraints.
2. Application-level defaults.
3. Entity-level presentation metadata.
4. Operation-specific metadata (Create/Edit/View).
5. Platform-specific metadata override.
6. User workspace preferences, where explicitly permitted.
7. Runtime fallback when a capability is unavailable.

The resolver must distinguish between inherited, omitted, explicitly hidden, and explicitly configured values.

Security and authorization constraints cannot be overridden by entity metadata or user preferences.

### 9.1 Platform overrides

Illustrative example:

```json
{
  "mode": "workspace",
  "target": "auto",
  "platformOverrides": {
    "web": {
      "target": "new-tab",
      "window": {
        "state": "maximized"
      }
    },
    "desktop": {
      "target": "sdi",
      "window": {
        "state": "normal",
        "sizeProfile": "compact"
      }
    },
    "mobile": {
      "target": "current-window",
      "mobile": {
        "presentation": "full-screen"
      }
    }
  }
}
```

Platform overrides may refine presentation but must not bypass security, authorization, tenant isolation, or mandatory application policy.

## 10. Chrome and Information Bar Governance

### 10.1 Sidebar

Recommended default for Workspace Mode: `hidden`.

Supported values:

- `hidden`: no application sidebar in the workspace.
- `compact`: icon-only or narrow navigation, where supported.
- `expanded`: full sidebar.
- `inherit`: use the application-defined default.

Popup Mode continues to show the parent application behind the popup according to existing behaviour.

### 10.2 Application header

Recommended Workspace Mode default: `compact`.

The compact header may contain:

- Application identity or icon.
- Workspace title/context.
- Workspace-level controls.
- Close/minimize/maximize controls where the platform supports them.

It must not duplicate the full application navigation.

### 10.3 Information bar

The information bar is separate from the form toolbar and may display:

- Record identifier and display name.
- Record status.
- Parent entity or transaction context.
- Important business indicators.
- Validation or warning summaries.
- Metadata-defined contextual fields.

Supported states:

- `hidden`
- `compact`
- `expanded`
- `collapsible`

Recommended defaults:

- Create: hidden unless useful.
- Edit: compact where useful.
- View: compact or expanded according to entity requirements.
- Mobile: collapsible by default when shown.

The information bar must not become a second form renderer or duplicate editable fields without an explicit form design contract.

### 10.4 Breadcrumb and workspace tabs

- Breadcrumb is visible by default on Web/Desktop Workspace Mode.
- Mobile uses back navigation and may show a compact context title.
- Workspace tabs are visible by default on Web/Desktop when multiple forms may be open.
- Mobile uses a navigation stack and a workspace/form switcher rather than a desktop-style tab strip.

## 11. Workspace Architecture

### 11.1 Logical composition

```text
EAOS Application Shell
|
+-- Main Application
|   +-- Application Header
|   +-- Main Sidebar
|   +-- Application Navigation
|   +-- Main Content
|
+-- Entity Workspace
    +-- Workspace Header
    +-- Workspace Tab Bar (Web/Desktop)
    +-- Entity Form Container
        +-- Entity Form Header
        +-- Entity Information Bar
        +-- Entity Form Toolbar
        +-- Metadata-Driven Form Renderer
        +-- Entity Form Footer
    +-- Workspace State Manager
    +-- Workspace Lifecycle Manager
```

### 11.2 Reuse model

The platform container is reused:

- Web: one stable named browser tab per defined application/workspace context.
- Desktop: one Tauri window with a stable label per defined application/workspace context.
- Mobile: one in-process route/navigation workspace in the current application window.

Forms are internal workspace items. Opening another form must not create another browser tab or native window.

The exact scope of a reusable workspace (per application instance, authenticated session, or other approved context) must be finalized in DEV-004A. It must not cross tenant or authorization boundaries.

### 11.3 Internal form tabs

Web/Desktop workspace tabs represent individual form instances.

Each tab should support:

- Display title and entity identity.
- Operation indicator (Create/Edit/View).
- Dirty-state indicator.
- Active/inactive state.
- Close action.
- Optional loading/error state.
- Keyboard navigation where supported.

Mobile should support:

- Navigation stack.
- Back navigation.
- Form switcher for multiple retained form instances, where feasible.
- Dirty-state protection when switching or leaving.

## 12. Form Instance Identity and Reuse

Every open form receives a unique `formInstanceId`.

Recommended reuse policies:

| Policy | Behaviour |
|---|---|
| `entity-record` | One active form instance per entity and record within the workspace |
| `entity-operation-record` | Distinguish entity, operation, and record |
| `always-new` | Always create a new form instance |
| `reuse-workspace` | Reuse the workspace container; form-level identity is resolved separately |

For Create operations, use a unique draft identity unless the entity explicitly defines a safe create-form reuse rule.

Recommended defaults:

- Editing the same record again focuses the existing form instance when the entity policy permits.
- Editing a different record creates a different internal tab.
- Separate Create actions create separate drafts by default.
- Opening the same record from a different business context must not silently overwrite the existing form's context.
- A reuse decision must never merge data from different tenants or authorization contexts.

## 13. Public Frontend API

Entity plugins must call a shared service.

Illustrative contract:

```typescript
type EntityFormOperation = "create" | "edit" | "view";

interface EntityFormOpenRequest {
  applicationId: string;
  entityId: string;
  operation: EntityFormOperation;
  recordId?: string;
  parentContext?: string;
  initialValues?: Record<string, unknown>;
  reuseKey?: string;
}

interface EntityFormHandle {
  formInstanceId: string;
  workspaceId: string;
}

interface IEntityFormService {
  open(request: EntityFormOpenRequest): Promise<EntityFormHandle>;
  close(formInstanceId: string): Promise<void>;
  save(formInstanceId: string): Promise<void>;
  focus(formInstanceId: string): Promise<void>;
}
```

The final API must define error types, cancellation, loading, result semantics, and whether `save` is exposed publicly or remains owned by the form host.

Example use:

```typescript
const handle = await entityFormService.open({
  applicationId: "druchi-commerce",
  entityId: "Customer",
  operation: "edit",
  recordId: customerId
});
```

The calling plugin must not need to know the current platform or create a browser/native window.

### 13.1 Service responsibilities

`EntityFormService`:

- Validate the request shape.
- Resolve entity metadata.
- Resolve effective presentation.
- Delegate Popup Mode to the existing popup host.
- Delegate Workspace Mode to the workspace manager.
- Return a form instance handle.
- Surface controlled failures to the caller.

## 14. Core Services and Package Boundaries

The following are logical boundaries. Initial implementation may use a cohesive package and split packages only when justified.

| Component | Responsibility |
|---|---|
| `EntityPresentationResolver` | Resolve effective presentation metadata |
| `EntityFormService` | Public application/plugin API |
| `EntityWorkspaceManager` | Open, reuse, focus, switch, and close workspaces/forms |
| `WorkspaceLifecycleManager` | Dirty state, close guards, restoration |
| `WorkspaceStateManager` | Active form, tab ordering, preferences, state |
| `WorkspaceCommunicationService` | Parent/workspace messaging |
| `PlatformWindowAdapter` | Common platform interface |
| `WebWorkspaceAdapter` | Named browser tab and Web communication |
| `DesktopWorkspaceAdapter` | Tauri SDI window and native lifecycle |
| `MobileWorkspaceAdapter` | In-app navigation and stack |
| `EntityFormHost` | Hosts the existing metadata-driven form renderer |
| `WorkspaceShell` | Shared workspace chrome and layout |

Potential package name: `@eaos/entity-workspace`.

Potential logical package areas:

- `@eaos/entity-presentation`
- `@eaos/entity-workspace`
- `@eaos/entity-form-host`
- `@eaos/workspace-shell`
- `@eaos/workspace-communication`
- `@eaos/platform-adapters`

These names are proposals and must be aligned with the repository's existing package naming and workspace conventions.

## 15. Platform Adapter Contract

Illustrative shared interface:

```typescript
interface IWorkspacePlatformAdapter {
  openWorkspace(): Promise<void>;
  focusWorkspace(): Promise<void>;
  closeWorkspace(): Promise<void>;
  isWorkspaceAvailable(): Promise<boolean>;
  sendMessage(message: WorkspaceMessage): Promise<void>;
}
```

The final interface must also support the required sizing and state operations, either through an extended contract or a separate window-state capability:

```typescript
interface IWorkspaceWindowStateAdapter {
  applyWindowState(config: ResolvedWorkspaceWindowConfig): Promise<void>;
  getWindowState(): Promise<WorkspaceWindowStateSnapshot>;
  restoreWindowState(snapshot: WorkspaceWindowStateSnapshot): Promise<void>;
}
```

Not every platform supports every operation. Capability detection and safe fallbacks are mandatory.

### 15.1 Web adapter

- Use a stable named `window.open` target initiated from a valid user gesture where required.
- Reuse/focus the named target when possible.
- Do not create one browser tab per form.
- Use a controlled bootstrap protocol to pass a workspace request.
- Use `BroadcastChannel` or a controlled `postMessage` protocol where appropriate.
- Validate message origin, workspace identity, correlation ID, and payload.
- Do not put credentials, sensitive record data, or trusted authorization context in URLs.
- Handle popup blockers, closed tabs, stale tabs, refresh, and communication failure.
- A normal browser tab cannot resize its browser window; only the workspace content layout can be controlled.

### 15.2 Desktop adapter

- Use Tauri 2 APIs and supported window lifecycle mechanisms.
- Use one stable window label for the Entity Workspace.
- Locate/focus the existing window before creating it.
- Apply normal/maximized state and size constraints.
- Restore valid persisted dimensions and state when enabled.
- Use controlled Tauri event/message communication.
- Do not allow plugins to create arbitrary workspace windows.
- Handle window close requests through dirty-state and lifecycle guards.
- Ensure the window is bound to the correct authenticated application and tenant context.

### 15.3 Mobile adapter

- Use the existing application window.
- Navigate to a full-screen workspace route.
- Maintain a form navigation stack.
- Provide a workspace/form switcher when multiple forms are retained.
- Integrate Android/system back navigation with the lifecycle manager.
- Respect safe areas, keyboard appearance, and viewport changes.
- Keep primary actions accessible using sticky bottom actions where appropriate.
- Never create a separate native window for an entity form.

## 16. Workspace Lifecycle

### 16.1 Open lifecycle

```text
User invokes Add / Edit / View
          |
          v
EntityFormService.open()
          |
          v
Validate request and resolve metadata
          |
          v
Resolve effective presentation
          |
          +-----------------------------+
          |                             |
          v                             v
      Popup Mode                  Workspace Mode
          |                             |
          v                             v
Existing Popup Host             Workspace Manager
          |                             |
          v                             v
Render form                 Locate/reuse container
                                        |
                                        v
                              Apply window/layout state
                                        |
                                        v
                              Create or focus form tab
                                        |
                                        v
                                Render Entity Form
```

### 16.2 Save behaviour

Recommended defaults:

| Operation/action | Default result |
|---|---|
| Create + Save | Save and stay on form |
| Edit + Save | Save and stay on form |
| View | No implicit save; close is explicit |
| Save and Close | Save, then close the internal form tab |
| Create and Add Another | Save, reset to a new draft, retain workspace |
| Cancel | Close only after dirty-state policy is satisfied |

A successful save should publish a `record.saved` event so the parent application can refresh affected lists, projections, summaries, and other views.

Do not automatically close a form after saving by default.

### 16.3 Dirty-state management

The shared lifecycle manager must:

- Track dirty state per form instance.
- Prompt before closing a dirty form.
- Prompt before navigating away from a dirty form.
- Aggregate dirty-state checks before closing the entire workspace.
- Support Save, Discard, and Cancel actions.
- Prevent silent data loss.
- Handle concurrent save/close requests deterministically.
- Expose validation and save-in-progress state to close guards.

### 16.4 Workspace close

Closing the external workspace container must first ask the lifecycle manager to evaluate all open form instances.

- If no form is dirty or saving, close may proceed.
- If one or more forms are dirty, show a consolidated close decision.
- If a save is in progress, prevent unsafe closure or require an explicit supported cancellation path.
- Closing one internal tab must not close the external workspace container while other tabs remain.
- Behaviour when the final internal tab closes must be configurable at application level.

## 17. Persistence and Recovery

Persist only the minimum state required to restore the workspace safely.

Potential state:

- Workspace ID and application context.
- Open form instance IDs.
- Entity and operation identifiers.
- Record IDs, subject to permission revalidation.
- Active tab and tab order.
- Window dimensions and maximized/normal state.
- Workspace presentation preferences.
- Draft recovery references and version metadata.

Do not persist credentials, access tokens, secrets, or trusted authorization claims in workspace state.

Recommended storage:

| Platform | Workspace state | Draft recovery |
|---|---|---|
| Web | Session-scoped storage; IndexedDB where justified | IndexedDB under approved security and retention rules |
| Desktop | Local SQLite workspace state | EAOS-approved local SQLite draft storage |
| Mobile | Local SQLite workspace state | EAOS-approved local SQLite draft storage |

Persistence must respect tenant isolation, user identity, application instance boundaries, data retention, encryption requirements, and offline synchronization policies.

On restore, revalidate authentication, tenant context, permissions, record existence, and metadata version. A saved record ID or draft reference is not authorization.

## 18. Communication and Events

### 18.1 Message envelope

Illustrative message contract:

```typescript
interface WorkspaceMessage {
  messageId: string;
  correlationId: string;
  workspaceId: string;
  formInstanceId?: string;
  type: string;
  payload?: unknown;
  timestamp: string;
  schemaVersion: number;
}
```

All messages must be validated against an explicit message schema and allowed event set.

### 18.2 Suggested events

| Event | Direction | Purpose |
|---|---|---|
| `workspace.open.requested` | Parent → Workspace | Request workspace activation |
| `workspace.ready` | Workspace → Parent | Workspace initialized |
| `form.open.requested` | Parent → Workspace | Request form tab |
| `form.focus.requested` | Parent → Workspace | Focus existing form |
| `form.dirty.changed` | Form → Workspace | Update dirty state |
| `form.save.started` | Form → Workspace | Save lifecycle begins |
| `record.saved` | Workspace → Parent | Notify successful save |
| `form.close.requested` | Parent/UI → Workspace | Request guarded close |
| `form.closed` | Workspace → Parent | Confirm form closure |
| `workspace.close.requested` | Parent/OS → Workspace | Request guarded workspace close |
| `workspace.state.changed` | Workspace → Parent | Notify active tab/state changes |
| `workspace.error` | Either direction | Report controlled failure |

Messages must not be treated as proof of user identity, tenant identity, record ownership, or authorization.

## 19. Security and Authorization Requirements

- Every form read, create, update, and delete operation must be authorized by EAOS authorization services and enforced server-side.
- Tenant and application-instance context must be resolved from trusted authenticated context.
- Client-provided tenant, firm, user, or application identifiers must not be trusted merely because they appear in a message or URL.
- Record IDs must be validated against the current tenant and entity permissions.
- Cross-window communication must validate origin and expected workspace identity.
- Tauri communication must validate the sender/window context and allowed message types.
- Do not expose access tokens or secrets through URLs, browser storage, or workspace messages.
- Metadata controls presentation only; it does not grant data access or business permissions.
- Restored workspace state must undergo fresh authorization checks.
- Draft storage and recovery must preserve tenant isolation and follow EAOS offline security policy.
- Logging must avoid sensitive form values and secrets.

## 20. UI and Design System Requirements

Workspace components must use the EAOS design system and approved theme-context resolution.

Required reusable UI components:

- `WorkspaceShell`
- `WorkspaceHeader`
- `WorkspaceTabBar`
- `EntityFormHeader`
- `EntityInformationBar`
- `EntityFormToolbar`
- `EntityFormHost`
- `EntityFormFooter`
- `UnsavedChangesDialog`
- `WorkspaceCloseDialog`
- `WorkspaceSwitcher` (Mobile and any supported compact layout)

### 20.1 Header responsibilities

Workspace-level controls belong in the Workspace Header:

- Application identity.
- Workspace title/context.
- Workspace-level navigation or tabs.
- Native window controls where applicable.

Entity-level actions belong in the Entity Form Toolbar:

- Save.
- Save and Close.
- Cancel.
- Print or other entity-specific actions, subject to permissions.

Do not confuse native window close/minimize/maximize with entity Save/Cancel.

### 20.2 Responsive behaviour

- Compact profile should remain usable without horizontal overflow.
- Standard profile should use available space efficiently.
- Large profile should support complex forms, tabs, and child grids.
- Mobile must account for keyboard, safe areas, and sticky actions.
- The information bar may collapse on constrained screens.
- Workspace tabs may scroll or use an overflow switcher when space is limited.

## 21. Integration Requirements

The implementation must integrate with:

- EAOS Metadata Engine for metadata definitions, validation, versioning, and resolution.
- EAOS authorization and tenant/application context.
- Existing metadata-driven Entity Form Renderer.
- DruChi Elements and approved design tokens/theme contexts.
- EAOS offline-first and local SQLite strategy.
- Plugin registration and application composition.
- Parent application list/projection refresh mechanisms.
- Existing Popup Host without behavioural regression.
- Tauri 2 desktop shell.
- React + TypeScript frontend architecture.

The initiative must not introduce Vue, Electron, or .NET MAUI into the EAOS stack.

## 22. Implementation Initiative: EAOS-DEV-004

**Initiative title:** Entity Form Presentation & Workspace Management

**Implementation status:** Not authorized until this specification is approved.

### DEV-004A — Architecture and Specification

- Finalize metadata schema and validation.
- Define workspace scope and reuse identity.
- Define window sizing and profile resolution.
- Define chrome and information bar contracts.
- Define form instance identity and reuse policy.
- Define lifecycle, dirty-state, and close behaviour.
- Define platform adapter and communication contracts.
- Define security and persistence boundaries.
- Produce architecture decision records and testable acceptance criteria.

Deliverable: Approved DEV-004 specification and contracts.

### DEV-004B — Presentation Metadata Integration

- Integrate presentation metadata with the Metadata Engine.
- Implement metadata schema and validation.
- Implement `EntityPresentationResolver`.
- Support application, entity, operation, and platform overrides.
- Support inheritance and explicit hidden values.
- Support defaults and capability fallback.

Deliverable: Tested metadata contracts and resolver.

### DEV-004C — Shared Workspace Core

- Implement `EntityWorkspaceManager`.
- Implement form instance registry and identity policies.
- Implement internal tab state and activation.
- Implement `WorkspaceLifecycleManager`.
- Implement dirty-state and close guards.
- Implement workspace state manager.
- Define stable workspace identity and scope.

Deliverable: Platform-independent workspace core.

### DEV-004D — Web Workspace Adapter

- Implement stable named browser tab.
- Implement workspace bootstrap and activation.
- Implement internal form tabs.
- Implement parent/workspace communication.
- Implement viewport-based normal/maximized layouts.
- Handle popup blockers, refresh, stale tabs, and recovery.
- Verify Popup Mode remains unchanged.

Deliverable: Reusable Web workspace.

### DEV-004E — Desktop Workspace Adapter

- Implement one reusable Tauri 2 SDI window.
- Implement stable window label and focus/reuse.
- Implement normal dimensions, minimum constraints, maximize, and restore.
- Implement remembered window state.
- Implement controlled Tauri communication.
- Implement close interception and dirty-state guards.
- Handle display/work-area changes.

Deliverable: Reusable Desktop workspace.

### DEV-004F — Mobile Workspace Adapter

- Implement full-screen route in the existing application window.
- Implement navigation stack and back behaviour.
- Implement workspace/form switcher.
- Implement collapsible information bar.
- Implement sticky bottom actions and safe-area handling.
- Implement draft recovery integration.
- Verify no additional native window is created.

Deliverable: Mobile workspace experience.

### DEV-004G — Shared Workspace UI

- Implement workspace shell and header.
- Implement workspace tabs and switcher.
- Implement information bar.
- Implement entity form header, toolbar, and footer.
- Implement dirty-state and close dialogs.
- Implement compact, standard, and large responsive layouts.
- Integrate with DruChi Elements and theme contexts.

Deliverable: Reusable shared UI components.

### DEV-004H — Application Integration and Verification

- Integrate with Entity Form Renderer.
- Integrate with application/plugin metadata.
- Integrate with authorization and tenant context.
- Integrate save notifications and parent refresh.
- Integrate offline draft recovery.
- Test Create, Edit, and View.
- Test all platforms and sizing profiles.
- Verify no plugin-specific window management is required.

Deliverable: Verified end-to-end implementation and acceptance report.

## 23. Acceptance Criteria

| ID | Mandatory acceptance criterion |
|---|---|
| WSP-001 | Forms open using metadata-driven presentation rules. |
| WSP-002 | Popup Mode creates no separate browser/native window. |
| WSP-003 | Existing Popup Mode behaviour remains unchanged. |
| WSP-004 | Web Workspace Mode reuses one stable named browser tab. |
| WSP-005 | Desktop Workspace Mode reuses one Tauri SDI window. |
| WSP-006 | Mobile Workspace Mode uses the existing application window. |
| WSP-007 | Multiple forms can be retained in one logical workspace. |
| WSP-008 | Switching forms preserves unsaved form state. |
| WSP-009 | Sidebar visibility is configurable. |
| WSP-010 | Application header visibility/size is configurable. |
| WSP-011 | Information bar visibility and presentation are configurable. |
| WSP-012 | Create/Edit/View can have independent presentation metadata. |
| WSP-013 | Platform overrides resolve correctly. |
| WSP-014 | Save, Cancel, and Save and Close behaviour is consistent. |
| WSP-015 | Dirty forms cannot be silently discarded. |
| WSP-016 | Workspace state can be restored safely. |
| WSP-017 | Parent application receives successful save notifications. |
| WSP-018 | Tenant isolation and entity permissions are enforced. |
| WSP-019 | Metadata can specify `maximized` workspace state. |
| WSP-020 | Metadata can specify `normal` workspace state. |
| WSP-021 | Metadata can specify preferred width and height where supported. |
| WSP-022 | Auto sizing supports Compact, Standard, and Large profiles. |
| WSP-023 | Desktop SDI supports maximize and restore. |
| WSP-024 | Web workspace adapts to the available browser-tab viewport without attempting to resize the browser window. |
| WSP-025 | Remembered window dimensions/state are restored when enabled and valid. |
| WSP-026 | Mobile remains full-screen in the existing application window and adapts to device dimensions. |
| WSP-027 | Popup sizing and behaviour are not changed by Workspace window metadata. |
| WSP-028 | No plugin needs to implement its own window-management logic. |
| WSP-029 | Workspace components use approved EAOS design tokens and theme contexts. |
| WSP-030 | Unauthorized or stale restored form state is rejected safely. |
| WSP-031 | Workspace messages are validated and cannot establish authorization. |
| WSP-032 | Closing one internal form does not inadvertently close other forms. |

## 24. Required Verification Scenarios

At minimum, verify the following:

### 24.1 Presentation

- Entity configured for Popup opens in the existing popup.
- Entity configured for Workspace opens in the platform workspace.
- Create and Edit resolve different chrome settings.
- Platform overrides resolve correctly.
- Missing metadata falls back to approved defaults.

### 24.2 Workspace reuse

- Open a form, then open another entity form: only one external workspace container exists.
- Open the same record again: configured reuse policy is applied.
- Open a different record: a separate internal form instance is created.
- Close one internal tab: other tabs remain available.
- Focus an existing workspace: no duplicate external container is created.

### 24.3 Window sizing

- Compact entity configured as Normal opens in a compact Desktop window.
- Complex entity configured as Maximized opens maximized on Desktop.
- Standard entity uses configured dimensions.
- Auto profile considers more than field count.
- Remember restores valid dimensions.
- Invalid/off-screen saved dimensions fall back safely.
- Web normal and maximized layouts adapt to tab viewport.
- Popup sizing is unchanged.
- Mobile remains full-screen.

### 24.4 Lifecycle and data safety

- Dirty form close prompts.
- Workspace close checks every open form.
- Save in progress blocks unsafe closure.
- Save publishes `record.saved`.
- Parent list/projection refreshes appropriately.
- Failed save retains user-entered data.
- Refresh/restart recovery revalidates permissions.
- Stale or unauthorized record references are rejected.

### 24.5 Platform and integration

- Web popup blocker behaviour is handled.
- Web communication failure has a controlled fallback.
- Tauri window reuse and focus work.
- Tauri close requests invoke lifecycle guards.
- Mobile system back invokes lifecycle guards.
- Mobile keyboard and safe-area layout remain usable.
- Theme context and design tokens apply correctly.
- Tenant boundaries remain enforced.

## 25. Risks and Mitigations

| Risk | Mitigation |
|---|---|
| Browser blocks opening a new tab | Initiate from a user gesture, detect failure, and offer a controlled fallback. |
| Browser tab cannot be resized | Control workspace layout only; document the platform limitation. |
| Duplicate Desktop windows | Stable Tauri window label and find/focus-before-create logic. |
| Dirty data loss | Centralized lifecycle manager and close guards. |
| Invalid remembered window bounds | Validate against current display work area and apply fallback. |
| Metadata becomes overly complex | Keep a small shared schema with clear defaults and inheritance. |
| Plugins bypass shared workspace | Enforce use of shared Entity Form Service in integration guidance and review. |
| Cross-window message spoofing | Validate origin, sender context, workspace ID, schema, and allowed event types. |
| Stale restored state | Revalidate authentication, tenant, permissions, metadata, and record existence. |
| Mobile navigation becomes confusing | Use a defined stack model and explicit workspace/form switcher. |
| Workspace and form chrome duplicate controls | Keep window-level and entity-level actions separate. |

## 26. Decisions Requiring Owner Approval

The following decisions should be explicitly recorded during DEV-004A review:

| Decision ID | Proposed decision |
|---|---|
| D004-01 | Adopt Popup and Workspace as the two high-level presentation modes. |
| D004-02 | Use one reusable named browser tab for Web Workspace Mode. |
| D004-03 | Use one reusable Tauri 2 SDI window for Desktop Workspace Mode. |
| D004-04 | Use full-screen in-app navigation for Mobile Workspace Mode. |
| D004-05 | Manage multiple Web/Desktop forms as internal workspace tabs. |
| D004-06 | Hide the main sidebar by default in Workspace Mode. |
| D004-07 | Use a compact application header by default. |
| D004-08 | Make information bar visibility and presentation metadata-controlled. |
| D004-09 | Make Create/Edit/View presentation settings independently configurable. |
| D004-10 | Support Auto, Normal, Maximized, and Remember window states. |
| D004-11 | Support Compact, Standard, Large, and Auto size profiles. |
| D004-12 | Keep Popup Mode sizing and behaviour unchanged. |
| D004-13 | Use centralized dirty-state and workspace close management. |
| D004-14 | Make workspace persistence platform-specific and security-controlled. |
| D004-15 | Keep workspace infrastructure independent of the entity form renderer. |

## 27. Recommended Initial Defaults

Unless an application or entity explicitly overrides them:

| Setting | Default |
|---|---|
| Presentation mode | Application-defined; no forced migration from existing behaviour |
| Workspace target | Platform `auto` |
| Workspace reuse | Reuse existing workspace |
| Sidebar | Hidden |
| Application header | Compact |
| Information bar — Create | Hidden |
| Information bar — Edit | Compact where useful |
| Information bar — View | Compact |
| Breadcrumb — Web/Desktop | Visible |
| Workspace tabs — Web/Desktop | Visible |
| Mobile presentation | Full-screen |
| Window state | Auto |
| Size profile | Auto |
| Resizable | True on Desktop |
| Remember state | Application/entity controlled |
| Save behaviour | Stay on form |
| Dirty close behaviour | Confirm |
| Mobile primary actions | Sticky bottom |

Existing applications must not be migrated to new defaults in a way that silently changes current behaviour. Migration and compatibility rules must be specified and tested.

## 28. Final Architecture Decision Recommendation

Adopt three independent metadata concerns:

1. `presentation.mode` — determines Popup or Workspace.
2. `presentation.chrome` — determines sidebar, application header, information bar, breadcrumb, and workspace tab visibility.
3. `presentation.window` — determines Auto, Normal, Maximized, Remember, dimensions, size profile, and resizing behaviour.

Maintain three independent infrastructure responsibilities:

1. **Entity Presentation Resolver:** determines how the entity form should be presented.
2. **Workspace Manager:** determines where and how the form is hosted, reused, focused, and closed.
3. **Entity Form Renderer:** renders the form fields and business data using existing metadata-driven form infrastructure.

The Entity Workspace should remain independent of the Entity Form Renderer so that future EAOS content providers—such as reports, document viewers, approval workflows, and transaction screens—can reuse the same workspace infrastructure.

**Recommended governance outcome:** Approve this document as the DEV-004 architecture baseline, then finalize the detailed schemas, interfaces, and repository-specific design during DEV-004A. No implementation should begin before explicit owner approval.

---

## 29. Change Log

| Version | Date | Change |
|---|---|---|
| 0.1 | 2026-12-06 | Initial proposed governance specification. Defines metadata-driven Popup/Workspace presentation, reusable Web tab and Desktop SDI window, Mobile full-screen navigation, configurable chrome and information bar, and metadata-controlled window sizing. |
