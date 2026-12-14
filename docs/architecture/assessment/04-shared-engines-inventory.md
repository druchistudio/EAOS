# 04 — Shared Engines Inventory

A similarly named type is not treated as an engine. The status below requires a caller on a request or screen path.

Shared UI packages are detailed in the DruChi Elements section at the end.

## 1. Entity Workspace Engine

Status: **COMPLETED** for chrome. Data operations stay in the host.

| Item | Evidence |
|---|---|
| Project | `src/shared/frontend/entity-workspace` |
| Entry | `EntityFormService`, `EntityWorkspaceManager` |
| Server twin | `EntityPresentationResolver` in `EAOS.Contracts`. Duplicated in `presentation/resolve.ts`. |
| Database | None |
| Metadata | Form chrome and window policy only |
| Consumers | `EntityWorkspaceScreen.tsx`, `RuntimeScreen.tsx`, `ManagementEntityForm.tsx`, `StudioAuthoringWorkspace.tsx` |
| Tests | `workspace.test.ts` (11), `models-workspace.test.tsx` (8), `workspace-ux.test.tsx` (3), `shell.test.tsx` (2). Not executed. |
| Gaps | `InMemoryDesktopWindowPort` is the desktop stand-in when no Tauri port is injected. `MemoryWorkspaceStateStore` is in memory. `EntityOperationAuthorizer` is not called by the host. |

## 2. Metadata Resolver

Status: **PARTIALLY_IMPLEMENTED** (two resolvers).

| Resolver | Entry | Path | Gap |
|---|---|---|---|
| Runtime | `RuntimeMetadataResolver.Resolve` in `RuntimeUiModel.cs` | Called from `OnboardingService.Runtime` `Compose`. Reads `control.PluginMetadata`. | Process-static cache. |
| Schema | `MetadataSchemaValidator.Validate` | Called from `PlatformAuthoringService`. | Does not persist, merge layers, or authorize. |

`EAOS.Metadata` does not participate. Tests: `RuntimeMetadataTests.cs`, contract `Metadata*` tests. Not executed.

## 3. Menu Engine

Status: **COMPLETED**.

Client `MenuEngine` in `src/clients/web/application/src/engines/MenuList.tsx`. Server filter in `RuntimeMetadataResolver`. API `GET /api/v1/platform/runtime/instances/{instanceId}`. No separate menu service or menu table. Studio admin navigation (`AdminSidebar`) is a separate hardcoded tree and is not this engine.

## 4. List View Engine

Status: **COMPLETED** for presentation and in-memory query.

| Item | Evidence |
|---|---|
| Server | `RuntimeListEngine.Apply` |
| Client | `ListViewEngine` in `MenuList.tsx` |
| DataTable | Imported from `@eaos/ui`. Rendered when the viewport is wider than 800px. |
| Cards | `CardList`, `data-list-implementation="eaos-list-cards"`, at `max-width: 800px` (`listPresentation.ts` lines 3–4). |
| Preferences | `ListPreferenceStore` JSON file per user |
| Consumers | Application runtime screen. Studio `ManagementListView.tsx` reuses the engine. |
| Tests | `ListViewEngineTests.cs` (4 facts), `list-view.test.tsx` (9), `management-list-view.test.tsx` (6). Not executed. |
| Gaps | Filter and page run after records are loaded. `applyListQuery` duplicates the server. SMP column sets are hardcoded before the engine runs. |

No second list-rendering engine was found. Local `<table>` markup remains on authoring and theme screens. Those screens are not the list engine.

## 5. Form Engine

Status: **COMPLETED** for runtime fields. **PARTIALLY_IMPLEMENTED** as a platform form engine.

`FormViewEngine` in `FormView.tsx`. Save and load go through runtime endpoints and `OnboardingService.Runtime`. Several entities throw `read-only` or “no save operation”. Foundation document text says the workflow is not complete (`RuntimePluginMetadata`).

Shared form controls live in `@eaos/ui` (`Form`, `FieldGroup`, `Input`, and related exports). The runtime form uses those controls together with engine layout. Studio previews exercise the controls directly.

## 6. Dashboard Engine

Status: **PARTIALLY_IMPLEMENTED**.

One commerce aggregate on `GET` runtime dashboard (`RuntimeEndpoints`, `OnboardingService.Runtime`). `CommerceDashboard` renders it. There is no dashboard metadata, no widget registry, and no academy dashboard. Shell copy states that POS and payment collection are not available (`Shell.tsx`).

## 7. Report Engine

Status: **PARTIALLY_IMPLEMENTED**.

`inventory.report`, low-stock, and valuation analysis are read-only `RuntimeEntity` lists. There is no report designer, parameter model, or export pipeline.

## 8. Workflow Engine

Status: **NOT_IMPLEMENTED**.

`ValidateWorkflow` is a switch of allowed record kinds (`OnboardingService`). Metadata workflow references cannot carry a payload. Sales commands `sales.bulk-discount` and `sales.advanced-discount` throw that the workflow is not complete.

## 9. Validation Engine

Status: **PARTIALLY_IMPLEMENTED**.

Three checkers, not one engine:

1. `MetadataSchemaValidator` for definition shape.
2. Client `validateRecord` in `engine.ts`.
3. Server `RuntimeValues` in `RuntimeUiModel.cs`.

Password validation is a fourth, separate policy (`IdentityPasswordPolicy`).

## 10. Permission / Authorization Engine

Status: **COMPLETED** for runtime decisions. **PARTIALLY_IMPLEMENTED** as a platform authorization engine.

| Piece | Role |
|---|---|
| `AuthorizationEvaluator` | Pure function: membership status, permission, plugin, plan level, offline expiry |
| `PermissionCatalogue` | Hardcoded permission ids such as `product.read`, `access.role.manage` |
| `authorization-vectors.json` | `src/shared/authorization` |
| Client `authorization.ts` | `decide`, `offlineDecision` |
| `EntityOperationAuthorizer` | Unused by the host |

There are no ASP.NET authorization policies. UI checks are duplicated by server `DemandInstance` on runtime and commerce routes. Payment routes do not use this evaluator. See the identity report.

Tests: `AuthorizationTests.cs` (4 facts), `authorization.test.ts` (4). Not executed.

## 11. Search Engine

Status: **PARTIALLY_IMPLEMENTED**.

List substring search over fields marked searchable. No index, no cross-entity search service.

## 12. Notification Engine

Status: **NOT_IMPLEMENTED**.

Studio `AdminTopBar` renders a Notifications button. No service, table, or API was found behind it.

## 13. Import / Export Engine

Status: **NOT_IMPLEMENTED** as an entity engine.

`ImportFilesystem` copies plugin JSON into SQL when empty. Theme import/export exists in the Studio theme builder. Neither is metadata-driven entity exchange.

## 14. Attachment / File Engine

Status: **NOT_IMPLEMENTED**.

`@eaos/ui` exports `FileUpload`, covered by Studio preview tests. Runtime entities store `imageRef` as text. Payment proofs are files written by onboarding, not an attachment engine.

## 15. Audit Engine

Status: **PARTIALLY_IMPLEMENTED**.

| Sink | When |
|---|---|
| `authorization-audit.log` | `PlatformFoundation:AuditEnabled` true. Committed setting is false. |
| Identity `SecurityAudit` table | Sign-in, refresh, and related identity actions |
| `control.PaymentAudit`, `control.ManagementAudit` | Payment and management mutations |
| Theme audit trigger | EF migration `TR_ThemeAudit_AppendOnly` |

No field-level entity history.

## 16. POS Transaction Engine

Status: **NOT_IMPLEMENTED**.

No POS project, cart, session, or route under `src`. `Shell.tsx` states that POS and payment collection are not available.

## 17. Offline Synchronization Engine

Status: **PARTIALLY_IMPLEMENTED**.

| Piece | Behavior |
|---|---|
| `LocalInstanceDatabase` | SQLite file per instance id: `local_binding`, `sync_cursor`, `pending_command`, `conflict`, `local_meta`. No foreign keys. Not constructed from `Program.cs`. |
| `offlineSession.ts` | `enqueue` and an in-memory store |
| `POST .../commands/replay` | Runtime endpoint |
| Module manifests | Every generated manifest is `OfflineCapabilityDeclaration(false, None)` (`PlatformCatalogue.cs`) |
| Browser | `InstanceDatabaseSet` is a `Map` (`instanceDatabase.ts`) |
| Tauri / Android stores | `platformStorage.ts` reports `assurance: "unavailable"` and `set()` throws |

## 18. Subscription / Entitlement Engine

Status: **COMPLETED** for plan level and feature id on the runtime path. Detail in [08-subscription-entitlement-assessment.md](08-subscription-entitlement-assessment.md).

There is no metadata payload for category `Entitlement`. Enforcement is `AuthorizationEvaluator` plus runtime composition.

## 19. Configuration Engine

Status: **COMPLETED** for SaaS app configuration. **PARTIALLY_IMPLEMENTED** for tenants.

`AppConfigurationService` in `EAOS.SaaSManagement`, API on `EAOS.SaaSManagement.Host`, persistence in `EAOS.Infrastructure`. Tenant host routes return 501. Tenant `platform.AppConfiguration` is a separate table written at provision time.

## 20. Localization Engine

Status: **NOT_IMPLEMENTED**.

No resource catalogue, culture resolver, or translation table was found. Labels are English string literals in seeds and components.

## Duplication

- Runtime UI metadata and contract `MetadataDefinitionRecord`.
- `RuntimeListEngine` and `applyListQuery`.
- `EntityPresentationResolver.cs` and `presentation/resolve.ts`.
- Plugin registry, module registry, and `ApplicationInstanceModules`.
- Studio layout versus application shell. Studio compact breakpoint is 900px (`AdminLayout.tsx`). The list engine breakpoint is 800px.

## DruChi Elements and shared UI

| Element | Implementation | Consumers | Gap |
|---|---|---|---|
| Design tokens | `tokenDictionary` in `design-tokens/src/contract.ts`. Version `"1"`. Contexts `admin` and `cms`. | Studio and theme engine | Application shell also uses hand-written CSS in `styles.css`. |
| Typography | 28 role ids in `theme-definition.ts` | Theme builder and previews | Not automatically applied to every runtime label. |
| Button | Single `Button` in `ui/src/button.tsx` | Application and Studio | Variants `default`, `secondary`, `outline`, `ghost`, `success`, `danger`. Classes are unprefixed Tailwind utilities. |
| DataTable | Single `DataTable` in `ui/src/data-table.tsx`, TanStack Table | List engine and Studio previews | `density="compact"` is cell padding, not the 800px switch. The 800px switch is the list engine. |
| Inputs and forms | `Input`, `Textarea`, `Select`, `Checkbox`, `RadioGroup`, `Switch`, date/time pickers, `Form`, `FieldGroup`, `FieldArray`, `FormSection`, `FormWizard`, `useFormState` | Studio previews and runtime forms | No shared Dialog export. |
| Login | `LoginKit.tsx` plus `passwordPolicy.ts` | `WebEntry.tsx`, `AccountDiscovery.tsx`, `SmpSignIn.tsx` | Policy matches the server rule: length at least 6, upper, lower, digit, special. |
| Layout | Application `Shell.tsx`. Studio `AdminLayout`, `AdminSidebar`, `AdminTopBar`. | Each app | Studio layout is not the application shell. |
| Dialogs | Workspace `UnsavedChangesDialog`, `WorkspaceCloseDialog`. Studio `DestructiveConfirmationDialog`. List delete dialog inline. DataTable column picker `role="dialog"`. | Local | No shared dialog component in `@eaos/ui`. |
| Navigation | Runtime `MenuEngine`. Studio sidebar. | Separate | Studio sidebar is not metadata-driven. |
| Theme | `ThemeProvider` maps tokens to CSS variables, including `--tw-ring-color` | Both apps | `--tw-ring-color` is a Tailwind internal variable, not a `tw-` class prefix. |
| Accessibility | Label, `aria-invalid`, DataTable `scope="col"` and `aria-sort` | Shared controls | No full accessibility audit was executed in a browser. |
| Responsive | Application shell `@media (max-width: 800px)`. List engine same query. Studio admin layout 900px. | As named | Two breakpoints. |

Tailwind: both apps `@import "tailwindcss"` and use `@tailwindcss/vite`. No `tailwind.config` and no `prefix: "tw-"`. Status against the approved baseline: **ARCHITECTURAL_VIOLATION**.

`@eaos/auth-client` and `@eaos/utilities` are stubs and are not engines.

## Application consumption rule

The application runtime list uses shared `Button` and `DataTable`. The application login uses `LoginKit`. Entity chrome uses `@eaos/entity-workspace`.

Independent replacements that remain:

- Studio admin chrome (sidebar, top bar, 900px layout).
- HTML tables in `PlatformWorkbench.tsx`, `EntityAuthoring.tsx`, `ThemeBuilder.tsx`, `AppConfigurationScreen.tsx`, and a sheet table in `FormView.tsx`.
- Hardcoded management list columns before the shared list engine.

Those are platform gaps where a shared capability is missing (dialog, admin shell, metadata-driven SMP lists), and local markup where a shared table already exists (authoring tables).
