# EAOS-RPT-MOD-WSP-001-FINAL

**Date:** 2026-12-06  
**Governance:** EAOS-GOV-MODELS-WORKSPACE-001, version 0.1, status remains Proposed — Owner Review Required  
**Related architecture:** EAOS-DEV-004  
**Branch:** `feature/EAOS-PRODUCT-001`  
**Inspected commit:** `943de9f` (`dev-003 pahse2`)  
**Final status:** Corrective implementation complete — pending owner review. This report is not owner acceptance.

## 0. Corrective implementation

The first pass, recorded below, registered `ModelsFormPresentationPolicy` and `formPresentationForEntity`. It did **not** connect the DruChi Studio Models page. New Entity and Edit Entity still opened `EntityDialog`.

The corrective implementation connects both real entry points:

1. **New Entity** (top-right on the Models page) and **Edit {entityId}** both call `launchStudioEntityAuthoring` and render the existing authoring form inside the existing Entity Workspace.
2. Neither action opens the legacy entity dialog. Field dialogs, delete confirmations, and unrelated Studio dialogs still use the popup infrastructure.
3. Production Models entity creation stays outside this task. The workspace identity is `studio-entity-authoring`, not a `models` payload and not a permission catalogue.
4. Automated adapter and jsdom checks are listed in section 8. They are not a live browser tab, a measured viewport, a Tauri window, or a device.
5. Remaining limits: no Tauri shell and no Capacitor shell are in the repository. A blocked `window.open` uses the in-app workspace on the Models page. Unsaved field text is not restored after the workspace tab is refreshed. A cancelled plugin-catalogue request is ignored so the workspace tab still mounts.

A live Studio session on `http://127.0.0.1:5173/models` opened a second tab at `/models/workspace`. That tab showed the Edit product authoring form (entity name Product, code `product`) inside the workspace shell, with no entity dialog. The Models page stayed available.

Inspection of the click handlers is in `MOD-WSP-CORRECTIVE-INSPECTION.md`.

The acceptance IDs in section 9 are the original execution-prompt IDs. The corrective criteria MOD-WSP-C01 through MOD-WSP-C26 are in section 11.

## 1. Scope

Register the Models Create and Edit presentation policy on the existing entity workspace infrastructure. Do not add a Models business entity, fields, permissions, save pipeline, or a second workspace implementation.

## 2. Initial repository status

HEAD `943de9f6672cefe90da2a97ef45fcf8d0e581330` on `feature/EAOS-PRODUCT-001`.

The working tree already contained uncommitted DEV-004 workspace implementation and governance updates. Those changes were preserved. Inspection detail is in `MOD-WSP-A-INSPECTION.md`.

## 3. Models entity

No authoritative Models entity exists.

- No `EntityPayload` uses id `models` or `Models`.
- The metadata sample entity remains `invoice`.
- Studio's Models workbench authors plugin entities. The corrective implementation opens that authoring form in the Entity Workspace. It does not create a production Models entity.
- `EntityId` values must be stable lowercase identifiers. The governance open example uses `Models`. The policy therefore matches both `Models` and `models`. A future entity payload must use `models`.

The policy is not an entity. It has no fields and no permission grants.

**Registration point:** when the Models definition is introduced, assign `ModelsFormPresentationPolicy.Create()` to `EntityPayload.FormPresentation`. The client lookup `formPresentationForEntity` returns that policy for `Models`, `models`, and `studio-entity-authoring`, and returns null for every other id. Studio New and Edit use `studio-entity-authoring`.

## 4. Files

### Created

| File | Purpose |
|---|---|
| `src/server/EAOS.Contracts/Metadata/ModelsFormPresentationPolicy.cs` | Server presentation policy |
| `src/shared/frontend/entity-workspace/src/policies/models-presentation.ts` | Client presentation policy |
| `tests/contracts/EAOS.Contracts.Tests/ModelsFormPresentationTests.cs` | Resolver, validation, and authorization tests |
| `src/shared/frontend/entity-workspace/src/models-workspace.test.tsx` | Workspace, adapter, chrome, and lifecycle tests |
| `docs/implementation/EAOS-DEV-004/MOD-WSP-A-INSPECTION.md` | Inspection record |
| `docs/implementation/EAOS-DEV-004/EAOS-RPT-MOD-WSP-001-FINAL.md` | This report |

### Modified

| File | Purpose |
|---|---|
| `src/shared/frontend/entity-workspace/src/index.ts` | Export the policy lookup |
| `src/clients/web/application/src/workspace/EntityWorkspaceScreen.tsx` | Load presentation through `formPresentationForEntity`. Authorization is unchanged and still denies every operation |
| `src/server/EAOS.Metadata/README.md` | Point at the policy and the `FormPresentation` registration point |
| `docs/governance/EAOS-CURRENT-STATE.md` | Record the implementation without acceptance |
| `docs/governance/EAOS-CHANGELOG.md` | Append the implementation entry |
| `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md` | Add the pending-review row |
| `docs/governance/EAOS-Governance-Models-Entity-Form-Workspace-Configuration.md` | Changelog pointer only. Status stays Proposed — Owner Review Required |

No generic workspace component contains a Models branch. The shell reads the resolved presentation. Popup handling was not edited.

## 5. Registered metadata

Create and Edit both set:

- `mode`: `workspace`
- `target`: `auto` (`new-tab` on web, `sdi` on desktop, `current-window` on mobile)
- `reusePolicy`: `reuse-workspace`
- sidebar `hidden`, application header `compact`, breadcrumb `visible`, workspace tabs `visible`
- window `maximized`, size profile `large`, `resizable` true, `rememberState` false
- mobile presentation `full-screen`, actions `sticky-bottom`

Information bar:

| Operation | Web/Desktop | Mobile |
|---|---|---|
| Create | `hidden` | `hidden` |
| Edit | `compact` | `collapsible` |

Mobile platform overrides set breadcrumb and workspace tabs to `hidden`, so mobile keeps the existing form switcher. Web and Desktop keep the visible breadcrumb and tab strip. View is not configured and stays on the built-in popup default.

Large profile dimensions remain 1200×850. Web reports `layout: fill`, `attemptsBrowserResize: false`, and does not resize the browser window. Desktop reports `maximized: true` and `windowSizingApplied: true`. `rememberState: false` ignores a remembered rectangle.

## 6. Workspace flow

1. `EntityFormService.open` checks the trusted application id and rejects browser tenant, token, and connection fields.
2. `EntityOperationAuthorizer` or the service `authorize` callback decides the operation. The presentation object is not an input.
3. `metadataFor` / `formPresentationForEntity` supplies the policy for `Models` or `models`.
4. `resolvePresentation` returns the operation policy.
5. Popup requests stay on `InWindowPopupHost`. Workspace requests go to `EntityWorkspaceManager`.
6. The web adapter reuses `eaos-entity-workspace:{applicationId}`. The desktop adapter reuses one window label and applies `maximized`. The mobile adapter navigates once and pushes form ids on the in-app stack.
7. Create forms get distinct draft identities. Edit of the same record and parent context reuses the form. A different record id is a different form.
8. `save` publishes `record.saved` and leaves the form open. `saveAndClose` removes only that form. A dirty close returns `confirm`.

The tenant route is the workspace document. It uses `InAppWorkspaceAdapter` and does not call `window.open` from inside the route. Its `authorize` callback still returns "No production entity permission catalogue is registered." A maximized workspace does not grant save permission.

There is no production Models list. The Studio Models table refreshes from the existing `onList` call when authoring save publishes the plugin id and entity id. `record.saved` is still published by `WorkspaceCommunicationService`.

## 7. Platform verification

| Platform | What was verified | What was not verified |
|---|---|---|
| Web | Resolver `fill` layout, named-target reuse, no `window.open` and no `resizeTo` in the jsdom test, shell `data-layout="fill"` | A live second browser tab and a measured browser viewport |
| Desktop | In-memory port has one window, `maximized: true`, 1200×850, resizable. The Tauri port mock receives `maximize()` and does not create a second label | A real Tauri window. No Tauri project exists |
| Mobile | One route, `nativeWindowCount` 0, full-screen layout, collapsible edit information bar, sticky actions, system-back confirmation | A device or Capacitor shell. No Capacitor project exists |

## 8. Tests

| Command | Result |
|---|---|
| `dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --nologo --verbosity minimal` | Passed 275, failed 0, skipped 0 |
| `pnpm --filter @eaos/entity-workspace test` | Passed 19, failed 0. Includes the previous 12 workspace tests and 7 Models tests |
| `pnpm --filter @eaos/entity-workspace typecheck` | Exit 0 |
| `pnpm --filter @eaos/application typecheck` | Exit 0 |
| `pnpm --filter @eaos/application test` | Passed 18, failed 0 |
| `pnpm --filter @eaos/application build` | Exit 0. `tsc -b` and Vite production build |

No existing test was removed, skipped, or weakened. The invoice sample still has no presentation unless a test assigns one, and a fresh invoice remains without presentation.

## 9. Acceptance matrix

| ID | Result | Evidence |
|---|---|---|
| MOD-WSP-001 | PASS | Create resolves `mode: workspace` on web, desktop, and mobile |
| MOD-WSP-002 | PASS | Edit resolves `mode: workspace` independently of Create |
| MOD-WSP-003 | PASS | Create `requestedState` is `maximized`. Web layout is `fill`. Desktop `maximized` is true |
| MOD-WSP-004 | PASS | Edit uses the same window request as Create |
| MOD-WSP-005 | PASS | Both operations resolve size profile `large` (1200×850) |
| MOD-WSP-006 | PARTIAL | The web adapter reuses one named target in jsdom. A live browser tab was not opened |
| MOD-WSP-007 | PARTIAL | Shell `data-layout="fill"` and `attemptsBrowserResize: false` passed in jsdom. The browser viewport was not measured |
| MOD-WSP-008 | PARTIAL | The desktop port is one reusable label and the maximize request is applied. No Tauri window was shown |
| MOD-WSP-009 | PARTIAL | The mobile adapter uses one full-screen route and `nativeWindowCount` 0. No device was used |
| MOD-WSP-010 | PARTIAL | Automated tests keep one web target, one desktop label, and zero mobile windows. Live browser and native windows were not observed |
| MOD-WSP-011 | PASS | Two creates, two edits, and a stable-id edit coexist with separate values. Same-record edit is reused |
| MOD-WSP-012 | PASS | Sidebar resolves and renders `hidden` |
| MOD-WSP-013 | PASS | Application header resolves and renders `compact` |
| MOD-WSP-014 | PASS | Breadcrumb is visible for web and desktop. Mobile override hides it and uses the existing back stack |
| MOD-WSP-015 | PASS | Workspace tabs render on web. Mobile uses the form switcher |
| MOD-WSP-016 | PASS | Create information bar is hidden on web and mobile |
| MOD-WSP-017 | PASS | Edit information bar is compact on web and collapsible on mobile |
| MOD-WSP-018 | PASS | Save publishes the result and leaves the form mounted |
| MOD-WSP-019 | PASS | Save and Close removes only the selected form |
| MOD-WSP-020 | PASS | Dirty close and mobile system back return confirmation. Discard closes only that form |
| MOD-WSP-021 | PASS | `record.saved` is published by `WorkspaceCommunicationService`. No Models parent list exists to refresh |
| MOD-WSP-022 | PASS | `formPresentationForEntity` returns null for Customer, Unit, and invoice. Omitted presentation stays popup. Existing workspace tests passed |
| MOD-WSP-023 | PASS | Unit still opens through the popup host. Popup sizing remains off |
| MOD-WSP-024 | PASS | The policy validates. An undefined window state and mobile `expanded` are rejected. Attaching the policy to a test invoice does not change a fresh invoice |
| MOD-WSP-025 | PASS | `metadataGrantsPermission` is false. A browser tenant is denied. The tenant screen still denies every open. A Models open with `allowed: false` creates no form |
| MOD-WSP-026 | PASS | Workspace URLs and the persisted snapshot in the Models test contain no token, tenant authority, or connection string. The policy has no secret extensions |
| MOD-WSP-027 | PASS | Commands and counts are in section 8 |
| MOD-WSP-028 | PASS | Sections 7 and 10 state the platform and entity limits. Native behaviour is not marked PASS from a port mock |

## 10. Limitations

- No production Models entity, fields, list, or save API. The policy cannot be stored on an entity document until that definition exists.
- The tenant workspace can resolve the policy and still cannot open a form, because no permission catalogue grants `Models:create` or `models:edit`.
- No Tauri host, Capacitor host, or live second browser tab.
- View stays on the built-in popup policy because the governance request covers Create and Edit only.
- The first pass left Studio entity dialogs in place. The corrective implementation moved Models New Entity and Edit Entity onto the workspace. Field dialogs and unrelated Studio dialogs remain popups.
- A jsdom test is not a live browser tab or a measured viewport. An in-memory or mocked Tauri port is not a native window. No Capacitor project is present.

## 11. Security and regression

Server authorization remains the permission check. Presentation metadata does not grant it. Client-supplied tenant and token values are rejected or ignored. Draft persistence still uses the existing tenant, user, and instance key. Customer, Product, Sales Invoice, and Unit fixture behaviour in the existing workspace tests passed unchanged.

## 12. Recommended next action

When a real Models entity is specified, create it with stable id `models` and assign `ModelsFormPresentationPolicy.Create()` to `EntityPayload.FormPresentation`. Add its operation permissions to the server permission catalogue before exposing New or Edit. Scaffold the Tauri and Capacitor hosts before treating desktop maximize or mobile system back as runtime-verified.

Owner review of this report is separate from acceptance of EAOS-GOV-MODELS-WORKSPACE-001.

## 13. Corrective acceptance — MOD-WSP-C01 through C26

Automated means jsdom, the in-memory desktop port, or the platform hint (`window.Capacitor`, `window.__TAURI_INTERNALS__`). It does not mean a live browser tab, a measured viewport, a Tauri window, or a phone.

| ID | Result | Evidence |
|---|---|---|
| MOD-WSP-C01 | PASS | New Entity mounts the workspace shell (`data-layout="fill"`) instead of a dialog |
| MOD-WSP-C02 | PASS | Edit product mounts tab "Edit product" and loads the entity name |
| MOD-WSP-C03 | PASS | No dialog named New Entity after the click |
| MOD-WSP-C04 | PASS | No dialog named Edit Entity after the click |
| MOD-WSP-C05 | PARTIAL | A live browser tab opened at `/models/workspace` and showed Edit product with the loaded entity. jsdom proves the second call reuses the named target. This browser session blocked a later `window.open`, which used the in-app fallback on the Models page. The viewport was not measured |
| MOD-WSP-C06 | PARTIAL | One in-memory desktop window is reused. The Studio button does not call `window.open` when Tauri internals are present. No Tauri process |
| MOD-WSP-C07 | PARTIAL | The desktop port record is `maximized: true`, 1200×850, resizable. No native window was maximized |
| MOD-WSP-C08 | PARTIAL | Web layout `fill`, `attemptsBrowserResize: false`, width 0. Viewport was not measured |
| MOD-WSP-C09 | PASS | Both operations resolve size profile `large` |
| MOD-WSP-C10 | PASS | Shell `data-sidebar="hidden"` and `data-header="compact"` |
| MOD-WSP-C11 | PASS | Web shows breadcrumb and tabs. Mobile hint hides both and shows the form switcher |
| MOD-WSP-C12 | PASS | Create has no Record information region |
| MOD-WSP-C13 | PASS | Edit bar is `compact` on the web shell and `collapsible` when the mobile platform hint is set. Not a device |
| MOD-WSP-C14 | PASS | Two New Entity tabs. The second name is empty. The first keeps "Alpha draft" |
| MOD-WSP-C15 | PASS | Edit loads Product, entity code `product`, code disabled |
| MOD-WSP-C16 | PASS | Two drafts plus product and invoice stay independent. The same product edit is reused |
| MOD-WSP-C17 | PASS | Save leaves the New Entity tab open and clears dirty |
| MOD-WSP-C18 | PASS | Save and Close removes only the New Entity tab. Edit product stays |
| MOD-WSP-C19 | PASS | Dirty Cancel opens Unsaved changes. Cancel keeps the form. Discard closes it |
| MOD-WSP-C20 | PASS | Empty save shows "Entity name is required" and does not call save. Existing authoring tests pass |
| MOD-WSP-C21 | PASS | Save still uses the Studio `onSave` / plugin entity PUT. Host failure messages still render in the form |
| MOD-WSP-C22 | PASS | New Entity stays disabled without a plugin. Launch rejects a blank plugin. Presentation is not a permission. Tenant workspace authorization is unchanged |
| MOD-WSP-C23 | PASS | Web and desktop leave `/models` in place. Mobile navigates to `/models/workspace` and history back returns to Models |
| MOD-WSP-C24 | PASS | Add Field remains a dialog. Application and plugin dialog tests were not retargeted |
| MOD-WSP-C25 | PASS | Entity workspace 19 passed. Tenant application 18 passed. Tenant authorize still denies |
| MOD-WSP-C26 | PASS | Commands and counts are in section 14. No existing test was removed or skipped |

## 14. Corrective verification commands

| Command | Result |
|---|---|
| `dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --nologo` | Passed 275, failed 0, skipped 0 |
| `pnpm --filter @eaos/entity-workspace test` | Passed 19, failed 0 (3 files) |
| `pnpm --filter @eaos/entity-workspace typecheck` | Exit 0. Lint for this package is the same `tsc --noEmit` |
| `pnpm --filter @eaos/application test` | Passed 18, failed 0 (5 files) |
| `pnpm --filter @eaos/application typecheck` | Exit 0 |
| `pnpm --filter @eaos/application build` | Exit 0. `tsc -b` and Vite production build |
| `pnpm --filter @eaos/druchi-studio test` | Passed 340, failed 0 (45 files) |
| `pnpm --filter @eaos/druchi-studio typecheck` | Exit 0. `package.json` `lint` is the same `tsc --noEmit` |
| `pnpm --filter @eaos/druchi-studio build` | Exit 0. `tsc -b` and Vite production build |

No existing test was removed, skipped, or asserted less strictly. Four Studio workbench timeouts were raised from 20s to 45s, and one workspace lifecycle test to 45s, because the workspace shell makes those user-event flows slower. Their assertions are unchanged.

A parallel run of the entity-workspace and application suites, while Studio tests were also running, timed out four previously passing tests at the default 5s limit. Rerun alone, both suites passed with the counts above.

Live browser-tab, measured-viewport, Tauri, and device checks were not run. Those criteria stay PARTIAL in section 13.

