# MOD-WSP corrective inspection

**Date:** 2026-12-06  
**Task:** EAOS-GOV-MODELS-WORKSPACE-001 corrective implementation  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD:** `943de9f` (`dev-003 pahse2`)  
**Working tree:** Uncommitted DEV-004 workspace work and the earlier presentation-policy registration were preserved. Nothing was reset or cleaned.

This inspection traces the DruChi Studio Models page. It does not describe a production Models business entity.

## 1. What the first implementation left open

`EAOS-RPT-MOD-WSP-001-FINAL.md` registered `ModelsFormPresentationPolicy` and `formPresentationForEntity`. It stated that Studio New/Edit dialogs were not redirected. That statement matched the code at that point:

- `ModelsWorkspace` in `src/clients/web/druchi-studio/src/platform/EntityAuthoring.tsx` kept an `editor` state.
- The top-right **New Entity** button called `setEditor({ mode: "create" })`.
- Each row's **Edit {entityId}** button called `setEditor({ mode: "edit", entity })`.
- That state mounted `EntityDialog`, which rendered `role="dialog"` / `aria-modal="true"` with the names "New Entity" and "Edit Entity".

The policy never ran for those clicks.

## 2. Studio Models page and the two actions

| Item | Location |
|---|---|
| Models page | `PlatformWorkbench` renders `ModelsWorkspace` when `section === "Models"` (`src/clients/web/druchi-studio/src/platform/PlatformWorkbench.tsx`) |
| Route | `/models` via `src/clients/web/druchi-studio/src/routing/studioRoutes.ts`, inside `AdminLayout` in `App.tsx` |
| New Entity | `ModelsWorkspace` button, class `primary`, label "New Entity". Disabled until a plugin is selected |
| Edit Entity | Row button labelled `Edit {entity.entityId}` |
| Previous popup | `EntityDialog` in the same file. Field add/edit stayed in `FieldDialog`. Entity delete and field delete stayed in `DestructiveConfirmationDialog` |
| Save pipeline | `PlatformWorkbench.saveEntity` → `createPlatformAuthoringApi().savePluginEntity` (PUT). Success notice remains `Saved entity {id}` |
| Load pipeline | `PlatformWorkbench.listEntities` → `listPluginEntities` |
| UI gate | A selected catalogue plugin. Server authorization stays on the authoring API. No production Models permission catalogue is required |

## 3. Workspace infrastructure already present

| Piece | Location |
|---|---|
| Presentation contract | `src/server/EAOS.Contracts/Metadata/EntityFormPresentationContract.cs` |
| Resolver | `EntityPresentationResolver` and `src/shared/frontend/entity-workspace/src/presentation/resolve.ts` |
| Models / Studio policy | `ModelsFormPresentationPolicy` and `formPresentationForEntity` |
| Form service | `EntityFormService` |
| Manager and lifecycle | `EntityWorkspaceManager`, `WorkspaceLifecycleManager` |
| Web named tab | `WebWorkspaceAdapter`, `createBrowserWebTabPort`, target `eaos-entity-workspace:{applicationId}` |
| Desktop SDI | `DesktopWorkspaceAdapter`, `InMemoryDesktopWindowPort`, `createTauriDesktopPort` |
| Mobile route | `MobileWorkspaceAdapter` |
| In-page host | `InAppWorkspaceAdapter` and `WorkspaceShell` |
| Saved event | `WorkspaceCommunicationService.publish("record.saved")` |
| URL safety | `assertWorkspaceUrlSafe`, `readAuthorityFromUrl` |
| Tenant route | `src/clients/web/application/src/workspace/EntityWorkspaceScreen.tsx`. Its authorize callback still denies every operation |

Stable identity chosen for Studio authoring: `studio-entity-authoring` (`STUDIO_ENTITY_AUTHORING_ID` / `ModelsFormPresentationPolicy.StudioAuthoringEntityId`). `Models` and `models` remain presentation aliases. They are not a production entity and are not the Studio form identity.

## 4. Execution path after the correction

**New Entity**

1. Click **New Entity** in `ModelsWorkspace`.
2. `openAuthoring("create")` requires the selected plugin. That is the existing Studio gate.
3. `launchStudioEntityAuthoring` resolves `formPresentationForEntity("studio-entity-authoring")` for the detected platform.
4. The open request stores only `requestId`, `operation`, `pluginId`, `authoredEntityId`, and `draftKey`. No field bodies, tokens, or tenant authority.
5. Web calls `window.open("/models/workspace", "eaos-entity-workspace:druchi-studio")` and reuses that named tab. A blocked `window.open` falls back to the in-app workspace on the Models page so the same form still mounts.
6. Desktop reuses one `DesktopWorkspaceAdapter` window and applies the maximized Large profile. Mobile `history.pushState`s `/models/workspace` in the current window.
7. `/models/workspace` is outside `AdminLayout`. `StudioAuthoringWorkspaceRoute` loads plugins through the existing authoring API and ignores browser tenant and token query values.
8. `StudioAuthoringWorkspace` opens an `EntityFormService` form with a unique create `reuseKey`. The form renderer is the existing authoring form, now `EntityAuthoringForm`, inside `WorkspaceShell`.

**Edit Entity**

1. Click **Edit {entityId}**.
2. The same launch runs with `operation: "edit"` and the selected `authoredEntityId`.
3. The workspace form identity is `edit:studio-entity-authoring:{pluginId}:{entityId}:{pluginId}`.
4. The slot loads the entity with the existing `onList` API. A missing plugin or missing entity is shown. No fields are invented.
5. Editing the same entity focuses the existing form. A different entity is a separate form.

Save still calls `savePluginEntity`. The form **Save Entity** button and the workspace **Save** action both go through `EntityFormService.save`, which publishes `record.saved` and leaves the form open. **Save and Close** uses `saveAndClose` and removes only that form. A dirty close uses the existing unsaved-changes dialog. A successful save also notifies the Models page, by plugin id and entity id only, so the table refreshes in this tab or another tab.

Field add/edit dialogs, field delete confirmation, entity delete confirmation, application dialogs, and plugin removal dialogs are unchanged popups.
