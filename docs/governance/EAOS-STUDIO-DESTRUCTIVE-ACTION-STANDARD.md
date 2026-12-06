# EAOS Studio – Destructive Action Standard

## 1. Document Control

| Field | Value |
|---|---|
| Document title | EAOS Studio – Destructive Action Standard |
| Document ID | EAOS-STUDIO-GOV-001 |
| Version | 1.0 |
| Status | Proposed – Owner Review |
| Date | 5 December 2026 |
| Product | EAOS |
| Application | DruChi Studio |
| Repository | `D:\GitHub\EAOS\DruChi-EAOS` |

### Scope

This standard applies to every destructive action initiated through DruChi Studio. A destructive action removes, deletes, or otherwise discards an authored resource or a membership that the user can reverse only by performing a separate authoring operation.

The standard covers the confirmation interface used before the action. It does not authorize new delete or remove features. An example in this document is an applicability example, not an instruction to implement that feature.

### Purpose

DruChi Studio must use one shared confirmation interface for destructive actions. Feature screens must not invent their own confirmation dialogs, typed-confirmation helpers, or destructive modal markup.

This document records that rule for owner review. It is not approved and it is not ratified.

## 2. Governance Rule

Every destructive action initiated through EAOS Studio must use the shared `DestructiveConfirmationDialog` component.

Individual pages, feature modules, and application-specific screens must not create their own destructive confirmation dialog implementations. The shared component is the standard confirmation interface for all destructive actions.

This is an EAOS Studio architectural governance convention. It is not an optional UI recommendation.

The rule applies to operations such as:

- Delete Application.
- Remove Plugin from Application Composition.
- Delete Plugin Definition.
- Delete Metadata Definition.
- Delete Configuration.
- Delete Template.
- Delete Theme.
- Delete other authoring resources.

Those names describe where the rule applies when such an operation exists. They do not authorize implementation of operations that are not already present.

## 3. Authoritative Shared Component

The authoritative component is:

`src/clients/web/druchi-studio/src/components/DestructiveConfirmationDialog.tsx`

The exact-match helper exported from that module is `confirmationMatches`.

The component is responsible for:

- Standard destructive dialog presentation, including the modal backdrop, dialog role, and `aria-modal`.
- The red destructive title bar (`.destructive-dialog-title`).
- White title-bar foreground for the title and the close control.
- The warning message.
- Target object identification when the parent supplies `targetName`.
- The confirmation instruction.
- The typed confirmation input.
- Exact-match validation through `confirmationMatches`.
- Confirm and Cancel actions.
- Busy state: the confirm button stays disabled while `busy` is true, and submit returns without calling `onConfirm`.
- Keyboard and accessibility behavior: the dialog is labelled by its title, described by the warning, the input has an accessible name, focus moves to the confirmation input when the dialog opens, Escape calls `onCancel`, and focus returns to the previously focused element when the dialog closes.

The component accepts the operation copy from its parent through props: `title`, `warning`, `targetLabel`, `targetName`, `instruction`, `expectedValue`, `confirmLabel`, and optional `cancelLabel`, `placeholder`, `inputLabel`, `closeLabel`, `busy`, and `children`. `onConfirm` and `onCancel` are parent callbacks. `children` is the parent slot for operation errors or other feature content.

The component must remain reusable. It must not import application entities, plugin catalogues, metadata types, or backend API clients. It must not know which resource is being removed.

Visual rules for the title bar, confirmation field, and focus indicator live in `src/clients/web/druchi-studio/src/layout/admin-layout.css` under `.destructive-dialog-title` and `.confirm-field`. Feature code must not copy those rules into a second stylesheet.

## 4. Responsibility Separation

| Responsibility | Owner |
|---|---|
| Dialog presentation | Shared component |
| Destructive visual styling | Shared component |
| Typed confirmation input | Shared component |
| Exact-match validation | Shared component or its shared helper |
| Open/close state | Parent feature |
| Target object identification | Parent feature |
| Business-rule validation | Owning feature/service |
| Authorization | Backend |
| API invocation | Parent feature/service |
| Actual deletion or removal | Owning backend/service |
| Persistence | Owning service |
| Success/error handling | Parent feature |
| List refresh | Parent feature |

The shared confirmation component must never perform deletion, removal, API calls, filesystem operations, or persistence itself.

The parent decides when the dialog is mounted. The parent stores the exact target before opening the dialog. The parent performs the operation only after `onConfirm`. The parent closes the dialog after the operation succeeds. The parent leaves the dialog mounted when the operation fails, so the typed value and the error remain visible.

## 5. Typed Confirmation Standard

`confirmationMatches(expected, typed)` returns true only when `typed.trim() === expected`.

The standard matching behavior is:

- The user must type the expected target name or identifier.
- Surrounding whitespace is trimmed.
- Matching is case-sensitive.
- Matching must be exact.
- Empty or incorrect input must not enable the destructive action.
- Enter must not bypass validation. The confirm control is a submit button, and the submit handler returns without calling `onConfirm` when the value does not match or when the dialog is busy.
- The target shown to the user must correspond to the actual operation target.

Each feature chooses an appropriate confirmation value. Do not impose a universal identifier type where the domain requires a different exact target value.

| Destructive operation | Confirmation value |
|---|---|
| Delete Application | Application name |
| Remove Plugin | Plugin ID |
| Delete Plugin Definition | Plugin identifier |
| Delete Metadata Definition | Metadata definition name |

Delete Application and Remove Plugin are the values used by the current Applications page. Delete Plugin Definition and Delete Metadata Definition are examples of how a future feature would choose its own exact target. They are not a claim that those screens already use this dialog.

## 6. Standard Dialog Appearance

Consuming features inherit the shared design. They supply copy and the expected value. They do not restyle the dialog.

The mandatory shared visual standard, as implemented for the current component, is:

- Red/danger title bar, using `--color-danger` with a `#b42318` fallback.
- White title and close-control foreground, using `--color-danger-foreground` with a `#ffffff` fallback.
- A clearly visible warning message in the dialog body.
- A clearly identified target object when `targetName` is set, rendered as the target label and a strong target value.
- A visible confirmation label, which is the `instruction` associated with the input.
- A persistent input border when the field is unfocused (`1px solid` input border, minimum height 42px).
- Input padding of 10px by 12px.
- A visible focus indicator: a 2px focus outline with a 2px offset and a focus-colored box shadow.
- Cancel on the secondary button and the destructive action on the danger button, in that order, inside `.modal-actions`.
- Responsive behavior from the shared workbench modal: the dialog scrolls inside `max-height: calc(100vh - 40px)` rather than growing past the viewport.
- Accessible labels and keyboard interaction as described in section 3.

Feature-specific implementations must not diverge from this design by copying the markup or by introducing a second danger title bar.

## 7. Interaction Lifecycle

The standard lifecycle is:

1. The user initiates the destructive action.
2. The parent identifies and stores the exact target.
3. The parent opens the shared dialog by rendering it.
4. The user enters confirmation text.
5. The shared component validates the text with `confirmationMatches`.
6. Confirm becomes available only when the typed value matches and the dialog is not busy.
7. The user confirms.
8. The parent invokes its own operation. The shared component only calls `onConfirm`.
9. The backend or owning service validates authorization and business rules.
10. On success, the parent closes the dialog and refreshes the relevant view.
11. On failure, the parent keeps the dialog open and displays the error, using the dialog `children` slot when the error belongs inside the dialog.
12. Cancel closes the dialog without modifying data. The parent must not call the destructive operation from `onCancel`.

Busy-state and duplicate-submission protection:

- The parent passes `busy` while its operation is in progress.
- The shared component disables Confirm and ignores submit while `busy` is true.
- The parent also ignores a second confirm while its own in-flight flag is set, so a second submit in the same turn cannot start a second operation.
- Cancel and Escape do not start the operation. A parent may ignore Cancel while a confirmed operation is already in flight, so a click on Cancel cannot be mistaken for an abort of a request that has already been sent.
- The parent must not report success before the operation succeeds.

## 8. Destructive Action Safety

These rules are mandatory:

- Backend authorization must not rely on UI confirmation.
- The backend must validate the actual target.
- UI confirmation is not a substitute for server-side authorization.
- Deletion or removal must be restricted to the requested resource.
- The parent must not report success before the operation succeeds.
- Failure must not silently remove the resource from the UI.
- Related data must not be deleted unless the owning feature explicitly authorizes that behavior.
- Dependencies and mandatory-resource restrictions must be enforced by the owning service.

For plugin composition removal, the current host behavior is the authority. `SaveComposition` in `src/server/EAOS.Host/PlatformAuthoring/PlatformAuthoringCatalogue.cs` replaces the selected application's composition items. It checks catalogue membership, requirement values, duplicate plugin ids, version range, and supported application. It does not delete the plugin catalogue record, the plugin manifest, or another application's composition.

A composition item may be stored with requirement `Mandatory` or `Optional`. That label is membership metadata. The current `SaveComposition` implementation does not reject removal of a `Mandatory` item merely because of that label. Studio must not add a client-side ban that the host does not enforce. If the host rejects the replacement composition, Studio must keep the membership, keep the dialog open, and show the diagnostic.

Catalogue deletion is a different operation. `DeletePlugin` rejects a catalogue delete with `PLUGIN_IN_USE` when an application still composes the plugin, and with `PLUGIN_REQUIRED` when another catalogue plugin declares a dependency on it. Removing a plugin from one application's composition must not call catalogue delete.

## 9. Prohibited Implementations

The following are prohibited for governed destructive operations:

- Feature-specific destructive confirmation dialogs.
- Duplicated modal markup.
- Duplicated confirmation validation logic. Call `confirmationMatches` or render `DestructiveConfirmationDialog`. Do not reimplement the trim and exact-match rule.
- Simple browser `window.confirm()` for governed destructive operations.
- Immediate deletion or removal from an unconfirmed Remove or Delete button.
- Deletion or removal directly inside the shared UI component.
- Browser-only deletion where server persistence is authoritative.
- Confirmation based on a different object from the actual deletion or removal target.
- Bypassing business rules through the confirmation callback. `onConfirm` may only start the owning feature's existing operation.

A screen that already uses one of these patterns is not compliant until it is migrated. Migration of a screen that is outside the current task requires its own approved task. This document does not perform that migration.

## 10. Adoption Requirements for New Modules

Every new EAOS Studio module that initiates a destructive action must:

1. Reuse `DestructiveConfirmationDialog`.
2. Supply its own target and expected confirmation value.
3. Own its own business operation, including the API call and the persistence result.
4. Use the standard shared visual design by rendering the shared component rather than restyling a private copy.
5. Add tests for valid and invalid confirmation.
6. Test cancel and failure behavior, including that failure keeps the dialog open and does not report success.
7. Preserve backend authorization and business rules.

A new destructive dialog component requires explicit architectural exception approval from the owner. An exception is not implied by a feature specification, a prototype, or this document's proposed status.

## 11. Current Adoption Register

This register records repository evidence as of 5 December 2026. It does not claim adoption by modules that were not found using the shared component.

| Feature | Destructive operation | Implementation |
|---|---|---|
| Applications | Delete Application | Adopted. `PlatformWorkbench` renders `DestructiveConfirmationDialog`. The confirmation value is the application name. The parent calls the existing application delete API only after confirm. |
| Applications / Plugin Composition | Remove Plugin | Adopted by EAOS-STUDIO-PLUGIN-REMOVE-CONFIRMATION-004. `PlatformWorkbench` renders the same `DestructiveConfirmationDialog`. The confirmation value is the plugin ID. The parent calls the existing composition save only after confirm. |

| Feature | Destructive operation | Adoption |
|---|---|---|
| Plugins | Delete Plugin Definition | Not yet adopted. The Plugins page uses an inline catalogue panel with the buttons "Confirm delete" and "Cancel delete". It does not render `DestructiveConfirmationDialog` and it does not require typed confirmation. |
| Theme builder | Delete theme draft, and reset a dirty theme draft | Not yet adopted. `ThemeBuilder.tsx` calls `window.confirm` for catalogue draft delete, session draft delete, and dirty reset. |
| Metadata | Delete Metadata Definition | Not applicable yet. No Studio metadata-definition delete flow was found in the DruChi Studio client during this inspection. |
| App Configuration | Delete Configuration | Not applicable yet. No Studio configuration delete flow was found in the DruChi Studio client during this inspection. |
| Templates | Delete Template | Not applicable yet. No Studio template delete flow was found in the DruChi Studio client during this inspection. |

Do not mark a row adopted until the feature renders `DestructiveConfirmationDialog` and the parent owns the operation.

## 12. Testing and Compliance

A code review of a destructive action checks:

- Does the feature use the shared component?
- Is the target clearly identified, and is that the same object the operation will change?
- Is exact confirmation required?
- Is incorrect confirmation rejected, including empty input, a different value, and a different case?
- Does Enter fail to run the operation when the confirmation is invalid?
- Does Cancel preserve data and avoid the API call?
- Does the parent own the operation?
- Does the backend validate the operation?
- Are failures handled without false success, with the dialog left open and the typed value preserved?
- Are unrelated resources preserved?
- Are tests included?

Shared-component tests live in `src/clients/web/druchi-studio/src/components/confirmation-dialog.test.tsx`. Feature tests for Applications live in `src/clients/web/druchi-studio/src/platform/platform-workbench.test.tsx`.

## 13. Governance and Change Control

- This standard applies to all EAOS Studio modules once the owner approves it.
- Until then, the status remains `Proposed – Owner Review`. Implementation of the plugin-composition integration does not approve this document.
- Exceptions require explicit owner approval. A task that needs a private dialog must stop and record the exception request. It must not add the private dialog while the exception is unapproved.
- Changes to the shared component must consider every existing consumer, including Delete Application and Remove Plugin.
- Shared component changes must preserve backward compatibility or explicitly migrate all affected consumers in the same change.
- This document does not amend `docs/governance/EAOS-GOVERNANCE.md` or `docs/governance/EAOS-ENGINEERING-GOVERNANCE.md`. Those documents remain the general engineering controls. This standard is the Studio-specific confirmation convention proposed under them.
- Owner acceptance of a Studio task is a separate record. Do not treat this file as an approval register.

## 14. References

Repository files inspected for this version:

- `src/clients/web/druchi-studio/src/components/DestructiveConfirmationDialog.tsx` — shared dialog and `confirmationMatches`.
- `src/clients/web/druchi-studio/src/components/confirmation-dialog.test.tsx` — shared exact-match and Delete Application dialog tests.
- `src/clients/web/druchi-studio/src/layout/admin-layout.css` — `.destructive-dialog-title`, `.confirm-field`, and `.modal.workbench-modal`.
- `src/clients/web/druchi-studio/src/platform/PlatformWorkbench.tsx` — Applications delete dialog, plugin composition remove dialog, and the Plugins page inline delete panel.
- `src/clients/web/druchi-studio/src/platform/platform-workbench.test.tsx` — Applications and composition behavior tests.
- `src/clients/web/druchi-studio/src/platform/platformAuthoringApi.ts` — `saveComposition` and `deleteApplication` client calls. The dialog does not import this module.
- `src/server/EAOS.Host/PlatformAuthoring/PlatformAuthoringCatalogue.cs` — `SaveComposition` and `DeletePlugin`.
- `src/clients/web/druchi-studio/src/theme-builder/ThemeBuilder.tsx` — current `window.confirm` call sites. Not adopted.
- `docs/governance/EAOS-GOVERNANCE.md` — engineering governance, including the rule that a proposal is not owner acceptance.
- `docs/governance/EAOS-ENGINEERING-GOVERNANCE.md` — task lifecycle and the requirement that Cursor-generated documents have no authority until reviewed and approved.

No other destructive-confirmation component was found under `src/clients/web/druchi-studio/src/components/`.
