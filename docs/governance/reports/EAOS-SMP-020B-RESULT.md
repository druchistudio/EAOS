# EAOS-SMP-020B — Result

Completed 2026-12-10. SMP management lists and their create, edit, and view forms now follow the existing shared UI governance. No new list engine, form engine, or entity workspace was added. Nothing was committed or pushed.

The governing document is `docs/governance/mandatory/Mandatory EAOS-Governance-Shared-UI Components and Engines.md`. That is the repository copy of Mandatory EAOS Governance — Shared UI, Components and Engines.

## Root cause of the Plan Revision screen

The plan list was already the shared List View Engine. The revision form was not.

Execution path before the correction:

1. SMP navigation opens `ManagementConsole` for the Plans section (`src/clients/web/druchi-studio/src/App.tsx`).
2. `ManagementConsole` renders `ManagementListView`.
3. `ManagementListView` renders `ListViewEngine` from `src/clients/web/application/src/engines/MenuList.tsx`.
4. The list metadata in `managementLists.plans` allows Edit.
5. Choosing Edit called `openRow`, which stored the row in `planDraft`.
6. The same component always rendered a handwritten `<form>` titled “Plan revision” after the list. The form was present as soon as the list opened, before any edit or create action.
7. Submit read `FormData` and called the existing `POST /api/v1/platform/management/plans` or `PUT /api/v1/platform/management/plans/{id}` API.

That form did not call `FormViewEngine`, did not call `EntityFormService`, and did not resolve presentation metadata. View actions on the other management lists rendered `JSON.stringify` in a `<pre>` under the table. Both are inline presentations. The shared resolver’s built-in mode, used when an entity has no presentation override, is `popup`.

`formPresentationForEntity("smp.plans")` returns null. `resolvePresentation` for that null metadata returns mode `popup`. The inline form violated that mode, and it also opened a form automatically on the list page.

## Shared packages and APIs reused

| Requirement | Existing capability | Use in SMP |
| --- | --- | --- |
| Entity list | `ListViewEngine` | Unchanged. `ManagementListView` still supplies records, search, paging, and preferences. |
| Tabular list | Shared DataTable inside `ListViewEngine` | Unchanged. |
| Create, edit, view | `FormViewEngine` | Renders the plan form and the other management record forms from entity fields and sections. |
| Presentation mode | `resolvePresentation` and `formPresentationForEntity` in `@eaos/entity-workspace` | Null entity metadata keeps the built-in popup. A future workspace override still opens `WorkspaceShell`. |
| Form host | `EntityFormService` | Authorizes the operation and opens the popup or workspace. SMP does not choose the mode itself. |
| Actions | Existing plan API | The form commit still calls `POST /plans` or `PUT /plans/{id}`. Benefits, price, status, and internal level use the same request. |
| Controls | `@eaos/ui` `Button` and the form engine’s field renderer | The dialog does not introduce a second field system. |

No DruChi Element, token set, or theme provider was copied.

## What changed

- Removed the always-visible Plan revision `<form>` from `ManagementConsole.tsx`.
- Removed the JSON `<pre>` details under management lists and the registered application and plugin catalogues.
- Added `ManagementEntityForm.tsx`. It opens `EntityFormService` with `formPresentationForEntity`. Popup mode renders `FormViewEngine` in the existing `runtime-popup` dialog. Workspace mode renders the existing `WorkspaceShell`.
- Plan fields now declare create, edit, and view modes, a form section, and `allowCreate`. Edit no longer changes the plan code or application. Internal level stays editable only when creating a plan. Currency, billing period, and revision stay read-only.
- List search and paging stay in `ManagementListView`, so opening or closing the form does not reset them.

## SMP screen compliance

| Screen | List | Create, edit, view | Status |
| --- | --- | --- | --- |
| Plans | `ListViewEngine` | `FormViewEngine` in the resolved popup. Save uses the existing plan API. | Corrected |
| Entitlements | `ListViewEngine` | View opens `FormViewEngine`. No separate edit API is exposed. | Compliant |
| Tenants | `ListViewEngine` | View opens `FormViewEngine`. Suspend and Activate remain list actions. | Compliant |
| Instances | `ListViewEngine` | View opens `FormViewEngine`. | Compliant |
| Databases | `ListViewEngine` | View opens `FormViewEngine`. Secrets stay omitted from the records. | Compliant |
| Provisioning | `ListViewEngine` | View opens `FormViewEngine`. Retry remains a confirmed list action. | Compliant |
| Migrations | `ListViewEngine` | View, edit, and delete stay off. The list is the audit record. | Compliant |
| Applications | `ListViewEngine` | Catalogue view opens `FormViewEngine`. | Compliant for the catalogue |
| Plugins | `ListViewEngine` | Catalogue view opens `FormViewEngine`. | Compliant for the catalogue |
| Payments | `ListViewEngine` | The verification decision panel is still local. | Owner approval required for the decision panel |
| Plugin authoring, dependencies, and composition | Platform workbench | Draft editor in `PlatformWorkbench.tsx`, not `FormViewEngine`. Models already use Entity Workspace. | Owner approval required before replacing the draft editor |
| Plan benefits and plan-plugin composition | Shown as plan and entitlement fields, not separate screens | No second screen was added. | No separate screen to correct |
| Subscriptions, domains, users, roles | No SMP screen | None | No screen was invented |
| App Configuration | Studio only. SMP navigation does not include it. Local table and editor. | Not a metadata entity form. | Owner approval required |
| Theme Designer | Studio only. Visual design surface. | Not a metadata entity form. | Owner approval required |

## Metadata presentation verification

- `formPresentationForEntity("smp.plans")` is null, so no SMP-specific presentation policy was introduced.
- `resolvePresentation({ operation: "edit", platform: "web", entity: null })` returns `popup`.
- The rendered dialog has `data-presentation="popup"` and the form has `data-engine="form"`, `data-entity="smp.plans"`, and `data-mode="edit"`.
- The list page does not contain a “Plan revision” heading, and it does not contain a dialog until Edit or Create is chosen.
- If entity metadata later resolves to `workspace`, `ManagementEntityForm` renders `WorkspaceShell` instead of the popup. The current SMP entities do not carry that override, so they are not forced into a workspace.

## Tests

- `src/management/management-entity-form.test.tsx`: the plan list stays on screen, Edit opens the shared form as a popup, Save sends `PUT /plans/commerce-growth`, the dialog closes, and the list search text remains.
- `src/management/management-list-view.test.tsx`: 5 passed.
- `src/management/management-console.test.tsx`: 1 passed.
- `pnpm --filter druchi-studio exec tsc --noEmit` passed.

The live browser at `http://127.0.0.1:5178/plans` is still the SMP sign-in gate. The first-login password change was not submitted, so this pass did not capture a logged-in screenshot of the plans page. The rendered management console test is the runtime check of the list, the form engine, the popup, save, and preserved list state.

## Missing shared capabilities for owner approval

These were not replaced with an SMP-local form or table.

1. Payment verification decisions. The list uses `ListViewEngine`. The decision panel also needs a proof file, a confirmation, verify, reject, and resubmission commands, and submission and audit history. `FormViewEngine` has no file-proof field and no audit timeline. Proposed package: `@eaos/entity-workspace` or the form engine, owned by EAOS Core, with a reusable decision-and-evidence section. Affected applications: SMP payments, and any later application that verifies an offline payment.
2. App Configuration editing. The screen needs an ETag concurrency token and secret-reference display. The form engine does not carry a concurrency token. Proposed package: the metadata form engine, with a concurrency field and a secret-reference renderer. Affected applications: DruChi Studio App Configuration.
3. Theme Designer. It is a visual token editor, not an entity form. Proposed package: the existing theme-builder package, kept as a shared design tool rather than folded into `FormViewEngine`. Affected applications: DruChi Studio.
4. Platform authoring drafts. Plugin identity, dependency ranges, supported applications, and composition are draft documents. Models already open through Entity Workspace. The rest of `PlatformWorkbench` is still a local editor. Proposed package: the metadata form engine fed by authoring entity metadata, owned by EAOS Core. Affected applications: DruChi Studio and SMP catalogue authoring.

## Files

- `src/clients/web/druchi-studio/src/management/ManagementConsole.tsx`
- `src/clients/web/druchi-studio/src/management/ManagementEntityForm.tsx`
- `src/clients/web/druchi-studio/src/management/ManagementListView.tsx`
- `src/clients/web/druchi-studio/src/management/managementLists.ts`
- `src/clients/web/druchi-studio/src/management/management-entity-form.test.tsx`

No database schema, plan seed, or business rule was changed.
