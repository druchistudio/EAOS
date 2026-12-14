# EAOS Governance – Models Entity Form Workspace Configuration

**Document ID:** EAOS-GOV-MODELS-WORKSPACE-001  
**Document Type:** Entity Presentation Governance and Configuration Specification  
**Status:** Proposed — Owner Review Required  
**Version:** 0.1  
**Created:** 2026-12-06  
**Related Architecture:** EAOS Metadata-Driven Entity Form Presentation and Window Management  
**Related Initiative:** EAOS-DEV-004 — Entity Form Presentation & Workspace Management  
**Entity:** Models  
**Operations:** Create (New), Edit

---

## 1. Purpose

This document defines the presentation and workspace configuration requirements for the **Models** entity in EAOS.

The Models entity's New and Edit forms must open in **Workspace Mode** and use a **maximized presentation** on platforms that support a maximized workspace window.

The configuration must use the shared EAOS Entity Form Presentation and Workspace Management infrastructure. It must not introduce entity-specific window-management code, a separate form host, or a new window for every form.

This document is an entity-specific configuration and governance record. It does not replace or modify the accepted EAOS-DEV-004 architecture.

## 2. Governance Context

The shared EAOS Metadata-Driven Entity Form Presentation and Window Management architecture defines:

- Popup and Workspace presentation modes.
- Reusable Web named-tab workspaces.
- Reusable Desktop Tauri SDI workspaces.
- Mobile full-screen navigation in the existing application window.
- Metadata-driven chrome and information bar configuration.
- Metadata-driven window sizing.
- Workspace reuse, form instance lifecycle, dirty-state handling, and persistence.
- Shared Entity Form Service and platform adapters.

The Models entity consumes these shared capabilities.

### 2.1 Governance rules

1. Models Create and Edit must use Workspace Mode.
2. Models Create and Edit must request a maximized workspace state.
3. Web must reuse the shared named browser tab and fill the available tab viewport.
4. Desktop must reuse the shared Tauri SDI window and maximize it.
5. Mobile must use the existing application window and full-screen route.
6. Multiple Models forms may coexist as internal workspace tabs or mobile form-stack entries.
7. Opening another Models form must not create another browser tab or native window.
8. Popup Mode behaviour elsewhere in EAOS must remain unchanged.
9. Models must use the shared Entity Form Service and Entity Form Host.
10. Presentation metadata must not grant data access or bypass authorization.

## 3. Scope

### 3.1 In scope

- Models Create/New form presentation.
- Models Edit form presentation.
- Workspace Mode selection.
- Maximized workspace state.
- Large workspace size profile.
- Sidebar and application header visibility.
- Information bar behaviour.
- Breadcrumb and workspace tab visibility.
- Mobile full-screen presentation.
- Workspace reuse and internal form instance behaviour.
- Save, close, and unsaved-change behaviour.
- Metadata registration and validation.
- Platform-specific verification.

### 3.2 Out of scope

- Redesigning the Models entity schema.
- Defining the complete Models field catalogue.
- Defining Models business validation rules.
- Replacing the existing metadata-driven form renderer.
- Introducing a Models-specific workspace manager.
- Creating a native window for every Models form.
- Changing Popup Mode defaults for other entities.
- Changing global workspace defaults.
- Changing global application sidebar or header defaults.
- Changing authentication, authorization, tenant isolation, or application-instance policies.

The actual Models fields, sections, tabs, and business rules must come from the authoritative Models entity specification and implementation. This document does not invent those fields.

## 4. Entity Presentation Policy

### 4.1 Required configuration

| Property | Create/New | Edit |
|---|---|---|
| Presentation mode | Workspace | Workspace |
| Logical target | Auto/platform-resolved | Auto/platform-resolved |
| Workspace reuse | Reuse existing workspace | Reuse existing workspace |
| Window state | Maximized | Maximized |
| Size profile | Large | Large |
| Sidebar | Hidden | Hidden |
| Application header | Compact | Compact |
| Information bar | Hidden | Compact |
| Breadcrumb | Visible | Visible |
| Workspace tabs | Visible | Visible |
| Resizable | True where supported | True where supported |
| Remember window state | False | False |
| Mobile presentation | Full-screen | Full-screen |
| Mobile primary actions | Sticky bottom | Sticky bottom |
| Mobile information bar | Hidden | Collapsible |

### 4.2 Create/New form

When the user invokes New Model:

- Resolve the Models Create presentation metadata.
- Select Workspace Mode.
- Locate or open the shared workspace container.
- Request maximized presentation.
- Hide the main sidebar.
- Use a compact application header.
- Hide the entity information bar by default.
- Show breadcrumb and workspace tabs on Web/Desktop.
- Render the Create form using the existing metadata-driven Entity Form Host.
- On Mobile, navigate to the full-screen Models Create route.
- Keep Save and Cancel actions accessible.

A new Create invocation should create a separate draft form instance unless a separately approved and safe reuse rule applies.

### 4.3 Edit form

When the user invokes Edit Model:

- Resolve the Models Edit presentation metadata.
- Select Workspace Mode.
- Locate or open the shared workspace container.
- Request maximized presentation.
- Hide the main sidebar.
- Use a compact application header.
- Show a compact Models information bar.
- Show breadcrumb and workspace tabs on Web/Desktop.
- Render the Edit form using the existing metadata-driven Entity Form Host.
- On Mobile, navigate to the full-screen Models Edit route.
- Use a collapsible information bar on Mobile.
- Keep Save and Cancel actions accessible.

The information bar may display record identification and contextual metadata supplied by the Models entity definition. It must not invent or duplicate editable business fields.

## 5. Metadata Configuration

The following is the recommended entity metadata configuration.

```json
{
  "entity": "Models",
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
          "state": "maximized",
          "sizeProfile": "large",
          "resizable": true,
          "rememberState": false
        },
        "mobile": {
          "presentation": "full-screen",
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
          "state": "maximized",
          "sizeProfile": "large",
          "resizable": true,
          "rememberState": false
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

This JSON is a configuration example conforming to the accepted DEV-004 conceptual contract. Before registering it, implementation must verify the actual repository schema, field names, enum values, metadata version, and registration conventions. Adapt serialization to the implemented contract without changing the required behaviour.

### 5.1 Metadata requirements

- Both operations must explicitly set `mode` to `workspace`.
- Both operations must explicitly set `window.state` to `maximized`.
- Both operations must specify the `large` profile.
- Both operations must hide the sidebar.
- Both operations must use a compact application header.
- Create must hide the information bar.
- Edit must use a compact information bar.
- Both operations must enable workspace tabs on Web/Desktop.
- Both operations must use full-screen Mobile presentation.
- The configuration must not affect Popup Mode or other entities.

## 6. Platform Behaviour

### 6.1 Web

Required behaviour:

1. Open the shared, stable, named Entity Workspace browser tab.
2. If the workspace already exists, focus and reuse it.
3. Do not open a new browser tab for each Models form.
4. Render the workspace content across the available browser-tab viewport.
5. Treat `maximized` as a full-viewport workspace layout.
6. Do not attempt to resize the browser's top-level window.
7. Display internal workspace tabs for open forms.
8. Preserve form state when switching between internal tabs.
9. Validate workspace communication messages and origin.
10. Handle browser popup restrictions and unavailable workspace tabs through the shared fallback behaviour.

The Web browser tab is the external workspace container. Models forms are internal workspace items.

### 6.2 Desktop

Required behaviour:

1. Locate the existing shared Tauri SDI workspace window.
2. Create it only when no reusable workspace window exists.
3. Focus the existing window when available.
4. Apply maximized state for Models Create and Edit.
5. Keep the window resizable where supported.
6. Use internal workspace tabs for multiple Models forms.
7. Do not create a separate Tauri window for every Models form.
8. Route close requests through the shared workspace lifecycle manager.
9. Preserve other open forms when one Models form is closed.
10. Respect display/work-area and window-state safety rules.

The Desktop adapter must apply the maximized state to the reusable workspace window. It must not create a Models-specific native window.

### 6.3 Mobile

Required behaviour:

1. Use the existing application window.
2. Navigate to the full-screen Models form route.
3. Do not create a native window.
4. Use full-screen responsive layout.
5. Keep primary form actions sticky at the bottom where supported.
6. Keep the Edit information bar collapsible.
7. Integrate system Back with the workspace lifecycle manager.
8. Confirm before leaving a dirty form.
9. Preserve form state when navigating between retained form instances.
10. Respect keyboard and safe-area insets.

Desktop window dimensions and maximize APIs must not be applied to Mobile.

## 7. Workspace Reuse and Form Instance Behaviour

The shared workspace container is reused across Models operations.

| User action | Expected behaviour |
|---|---|
| Open New Model when workspace is closed | Open workspace and create a New Model internal form |
| Open New Model when workspace is open | Focus workspace and create a new draft form instance |
| Open Edit Model when workspace is closed | Open workspace and create Edit Model internal form |
| Open Edit Model when workspace is open | Focus workspace and create/focus the appropriate Edit form instance |
| Open another Model record | Use another internal form instance unless the configured reuse identity matches |
| Switch between Models forms | Preserve each form's independent state |
| Close one Models form | Close only that internal form |
| Close workspace with dirty Models form | Invoke shared dirty-state close guard |
| Close workspace with other forms open | Evaluate all open forms before closing |

### 7.1 Form identity

Every form must have a unique `formInstanceId`.

The reuse identity must distinguish the entity, operation, record/draft, and relevant parent context as required by the shared DEV-004 contract.

Do not merge drafts or record contexts merely because they belong to the Models entity.

### 7.2 Multiple forms

- New and Edit may coexist in the same workspace.
- Multiple Edit forms for different Model records may coexist.
- A repeated Edit request for the same record should follow the shared form-instance reuse policy.
- A Create request should normally create a new draft.
- Closing one internal tab must not close other Models forms or unrelated entity forms.

## 8. Chrome and Layout Requirements

### 8.1 Sidebar

**Required:** Hidden in Models Workspace Mode.

The Models form must not display the full main application sidebar by default.

This rule applies only to the Models workspace presentation and must not modify global application navigation settings.

### 8.2 Application header

**Required:** Compact.

The compact header should preserve application identity and necessary workspace-level controls without duplicating full application navigation.

### 8.3 Information bar

Create:

- Hidden by default.

Edit:

- Compact on Web/Desktop.
- Collapsible on Mobile.

Potential contextual information includes:

- Model identifier.
- Model display name.
- Model status.
- Other approved metadata-defined record indicators.

Only render information fields that are defined and available. Do not invent business values.

### 8.4 Breadcrumb

Visible on Web/Desktop.

Mobile may use a compact context title and native/in-app Back navigation.

### 8.5 Workspace tabs

Visible on Web/Desktop.

Mobile uses the shared navigation stack and workspace/form switcher instead of requiring a desktop-style tab strip.

## 9. Window Sizing Requirements

### 9.1 Required state

Both Models Create and Edit must resolve:

```typescript
state: "maximized"
sizeProfile: "large"
```

### 9.2 Web sizing

- Fill the available browser-tab viewport.
- Do not call browser APIs to resize the top-level browser window.
- Maintain responsive layout when viewport dimensions change.

### 9.3 Desktop sizing

- Maximize the reusable Tauri SDI window.
- Support restore through the shared window controls.
- Keep resizable enabled.
- Do not create a second window when switching between Models forms.

### 9.4 Mobile sizing

- Full-screen route.
- No Desktop pixel dimensions.
- Respect device viewport and safe areas.

### 9.5 Remembered state

`rememberState` is false for this policy.

The Models form should request maximized presentation on each new workspace activation, subject to the shared workspace lifecycle and platform behaviour.

If the user temporarily restores or resizes the active Desktop workspace, do not create another window. The implementation must follow the shared workspace manager's policy for applying presentation state to an already-active workspace and must not unexpectedly disrupt an active form. Any ambiguity in this behaviour should be resolved through the shared DEV-004 policy, not entity-specific code.

## 10. Form Actions and Lifecycle

Recommended behaviour:

| Action | Behaviour |
|---|---|
| Save | Save and remain in the form |
| Save and Close | Save and close only the current internal form |
| Cancel | Invoke dirty-state check |
| Close form tab | Invoke dirty-state check |
| Close workspace | Check all open form instances |
| System Back on Mobile | Invoke shared dirty-state and navigation guard |

### 10.1 Unsaved changes

- Track dirty state independently per Models form.
- Do not silently discard user input.
- Support Save, Discard, and Cancel decisions through the shared lifecycle UI.
- A save in progress must prevent unsafe closure.
- Failed saves must retain user-entered data.

### 10.2 Save notifications

After a successful Models save, publish the shared `record.saved` event with the appropriate entity and record context.

The parent application may refresh affected lists, projections, or related views if they exist.

Do not assume a Models list or production Models API exists unless verified in the repository.

## 11. Public API Integration

Models UI code must use the shared Entity Form Service.

Illustrative usage:

```typescript
await entityFormService.open({
  applicationId: currentApplicationId,
  entityId: "Models",
  operation: "create"
});
```

Edit:

```typescript
await entityFormService.open({
  applicationId: currentApplicationId,
  entityId: "Models",
  operation: "edit",
  recordId: modelId
});
```

These examples must be adapted to the actual shared API contract implemented under DEV-004.

The Models feature must not:

- Call `window.open` directly.
- Create a Tauri window directly.
- Implement its own workspace registry.
- Implement its own dirty-state manager.
- Implement its own platform detection for presentation.
- Bypass the shared metadata resolver.

## 12. Security and Authorization

The Models presentation configuration is not an authorization policy.

All Models operations must continue to use EAOS authorization and trusted tenant/application context.

Requirements:

1. Server-side authorization for Models reads and writes.
2. Validate record IDs within the authenticated tenant.
3. Do not trust browser-supplied tenant or application identifiers.
4. Do not treat workspace messages as authorization.
5. Revalidate authorization when restoring a Models form.
6. Validate cross-window message origin and workspace identity.
7. Do not expose credentials or secrets in URLs or persisted workspace state.
8. Preserve tenant isolation in any draft persistence.
9. Apply existing Models entity and operation permissions.
10. Do not infer that the ability to open a form grants permission to save its data.

## 13. Metadata Registration and Validation

Implementation must:

1. Locate the authoritative Models entity metadata definition.
2. Locate the existing metadata registration and validation mechanism.
3. Register the Create and Edit presentation configuration using the established mechanism.
4. Validate all enum values against the actual implemented DEV-004 metadata contract.
5. Confirm that explicit `maximized` overrides automatic size resolution.
6. Confirm that the Create and Edit information bar settings resolve independently.
7. Confirm that the policy is scoped only to Models.
8. Confirm that unrelated entity metadata remains unchanged.
9. Preserve metadata versioning and migration conventions.
10. Avoid creating duplicate Models metadata definitions.

If the Models entity definition does not yet exist, do not invent or silently register a production entity solely to satisfy this presentation policy. Record the dependency and provide the exact registration location or integration point for when the Models entity is introduced.

## 14. Acceptance Criteria

| ID | Acceptance criterion |
|---|---|
| MOD-WSP-001 | Models Create resolves to Workspace Mode. |
| MOD-WSP-002 | Models Edit resolves to Workspace Mode. |
| MOD-WSP-003 | Models Create resolves `window.state = maximized`. |
| MOD-WSP-004 | Models Edit resolves `window.state = maximized`. |
| MOD-WSP-005 | Both operations resolve the Large size profile. |
| MOD-WSP-006 | Web uses the shared named workspace tab. |
| MOD-WSP-007 | Web workspace fills the available browser-tab viewport. |
| MOD-WSP-008 | Desktop uses the reusable Tauri SDI window. |
| MOD-WSP-009 | Desktop workspace is maximized for Models Create/Edit. |
| MOD-WSP-010 | Mobile uses full-screen presentation in the existing application window. |
| MOD-WSP-011 | No additional native window is created for Mobile. |
| MOD-WSP-012 | Sidebar is hidden for both operations. |
| MOD-WSP-013 | Application header is compact for both operations. |
| MOD-WSP-014 | Create information bar is hidden. |
| MOD-WSP-015 | Edit information bar is compact on Web/Desktop. |
| MOD-WSP-016 | Edit information bar is collapsible on Mobile. |
| MOD-WSP-017 | Breadcrumb and workspace tabs are visible on Web/Desktop. |
| MOD-WSP-018 | New and Edit can coexist as internal workspace forms. |
| MOD-WSP-019 | Opening another form does not create another external workspace container. |
| MOD-WSP-020 | Each form instance preserves its independent state. |
| MOD-WSP-021 | Closing one form does not close other forms. |
| MOD-WSP-022 | Dirty-state protection applies to Models forms. |
| MOD-WSP-023 | Successful save publishes the shared record-saved event. |
| MOD-WSP-024 | Server-side authorization and tenant isolation remain enforced. |
| MOD-WSP-025 | Existing Popup Mode behaviour elsewhere in EAOS is unchanged. |
| MOD-WSP-026 | No Models-specific window-management implementation is introduced. |
| MOD-WSP-027 | Metadata is validated using the shared Metadata Engine contracts. |
| MOD-WSP-028 | The configuration does not alter presentation defaults for other entities. |

## 15. Verification Plan

### 15.1 Metadata tests

- Resolve Models Create.
- Resolve Models Edit.
- Verify both modes are Workspace.
- Verify both window states are Maximized.
- Verify Large profile.
- Verify Create information bar is hidden.
- Verify Edit information bar is compact.
- Verify Mobile overrides.
- Verify unrelated entity metadata is unchanged.

### 15.2 Web tests

- Invoke Models Create and verify named workspace request.
- Invoke Models Edit and verify named workspace reuse.
- Verify full-viewport layout.
- Verify multiple internal form tabs.
- Verify no additional browser tab is created for subsequent forms.
- Verify dirty-state handling.

### 15.3 Desktop tests

- Verify existing Tauri workspace is focused.
- Verify a new workspace is created only when none exists.
- Verify maximized state.
- Verify switching between Models forms does not create another Tauri window.
- Verify close guards and internal tab closure.

Native OS verification must be marked pending if the Tauri shell is not yet available.

### 15.4 Mobile tests

- Verify full-screen route.
- Verify no additional native window.
- Verify collapsible Edit information bar.
- Verify sticky bottom actions.
- Verify system Back dirty-state handling.

Device-level verification must be marked pending if the Mobile shell is not yet available.

### 15.5 Regression tests

- Verify Popup Mode remains unchanged.
- Verify other entities retain their own metadata.
- Verify shared workspace behaviour is unchanged.
- Verify existing form rendering and authorization are unaffected.

## 16. Implementation Tasks

Register the work under the existing EAOS-DEV-004 implementation and application integration governance.

Recommended task sequence:

### MOD-WSP-A — Metadata Registration

- Locate Models metadata.
- Register Create and Edit presentation policies.
- Validate metadata.
- Add resolver tests.

### MOD-WSP-B — Workspace Integration

- Route Models Create/Edit through Entity Form Service.
- Verify shared workspace reuse.
- Verify form instance identity.
- Verify multiple internal forms.

### MOD-WSP-C — Platform Verification

- Web named-tab and full-viewport verification.
- Desktop Tauri maximized-window verification.
- Mobile full-screen verification.

### MOD-WSP-D — Lifecycle and Regression Verification

- Save and Save and Close.
- Dirty-state protection.
- Parent notification.
- Popup regression.
- Tenant and authorization verification.

These are implementation work items, not new architecture phases. Reuse the accepted DEV-004 infrastructure.

## 17. Governance and Reporting

Update the existing governance records according to repository conventions.

Record:

- Models entity presentation policy.
- Metadata registration location.
- Actual Create/Edit resolver results.
- Platform verification status.
- Test evidence.
- Any unavailable platform shell dependencies.
- Any production entity/API dependency.

Recommended report:

`EAOS-RPT-MOD-WSP-001.md`

The report must distinguish:

- Implemented and tested.
- Implemented but not runtime-verified.
- Blocked by missing platform infrastructure.
- Not applicable.

Do not claim native Desktop or Mobile verification based only on adapter/unit tests.

## 18. Owner Approval Decisions

The following is the proposed Models policy for owner review:

| Decision | Recommended value |
|---|---|
| Create presentation | Workspace |
| Edit presentation | Workspace |
| Web workspace | Maximized viewport |
| Desktop workspace | Maximized SDI |
| Mobile workspace | Full-screen |
| Size profile | Large |
| Sidebar | Hidden |
| Application header | Compact |
| Create information bar | Hidden |
| Edit information bar | Compact |
| Workspace reuse | One reusable container |
| Multiple forms | Internal tabs / Mobile stack |
| Save behaviour | Stay on form |
| Dirty close | Confirm |
| Popup behaviour | Unchanged |

The owner may approve the complete recommendation as one decision or identify individual exceptions.

## 19. Final Governance Recommendation

Adopt this configuration as the mandatory presentation policy for Models Create and Edit forms.

The implementation must remain metadata-driven and consume the existing EAOS Entity Workspace infrastructure.

The Models entity must not introduce:

- Its own window manager.
- Its own platform adapter.
- Its own workspace shell.
- Its own dirty-state manager.
- Direct browser or Tauri window creation.

**Expected outcome:** Models New/Edit forms always request a maximized Workspace presentation on Web and Desktop and a full-screen presentation on Mobile, while sharing one reusable workspace container and preserving all existing EAOS security, lifecycle, and Popup Mode behaviour.

---

## 20. Change Log

| Version | Date | Change |
|---|---|---|
| 0.1 | 2026-12-06 | Initial proposed governance specification for Models Create/Edit Workspace Mode with maximized Web/Desktop presentation and full-screen Mobile presentation. |
| 0.1 | 2026-12-06 | Implementation recorded in `docs/implementation/EAOS-DEV-004/EAOS-RPT-MOD-WSP-001-FINAL.md`. This document remains Proposed — Owner Review Required. Implementation is not owner acceptance. |
| 0.1 | 2026-12-06 | Corrective implementation connects DruChi Studio Models New Entity and Edit Entity to the existing Entity Workspace. The first pass had registered presentation only. Status remains Proposed — Owner Review Required. |
