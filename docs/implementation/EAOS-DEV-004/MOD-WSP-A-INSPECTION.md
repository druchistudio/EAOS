# MOD-WSP-A — Repository inspection

**Date:** 2026-12-06  
**Document:** EAOS-GOV-MODELS-WORKSPACE-001  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD:** `943de9f` (`dev-003 pahse2`)  
**Status:** Inspection only. No production Models entity was found.

## Governance and accepted design

Read in full:

- `docs/governance/EAOS-Governance-Models-Entity-Form-Workspace-Configuration.md`
- `docs/governance/EAOS-Metadata-Driven-Entity-Form-Presentation-and-Window-Management.md`
- `docs/implementation/EAOS-DEV-004/EAOS-RPT-DEV-004-FINAL.md`
- `docs/implementation/EAOS-DEV-004/EAOS-DEV-004-METADATA-SCHEMA.md`
- `docs/implementation/EAOS-DEV-004/EAOS-DEV-004-API.md`

DEV-004 is implemented in the working tree and is not owner-accepted. Its report said Commerce entities were not registered. That statement was rechecked and is still true.

## Repository state at inspection

The branch tracks `origin/feature/EAOS-PRODUCT-001`. HEAD is `943de9f6672cefe90da2a97ef45fcf8d0e581330`.

Uncommitted DEV-004 work was already present and was left in place. Tracked modifications included the governance registers, `pnpm-lock.yaml`, the tenant application route and shell, `EntityPayload.FormPresentation`, the metadata normalizer, the schema validator, and `src/server/EAOS.Metadata/README.md`. Untracked DEV-004 paths included `docs/implementation/EAOS-DEV-004/`, `src/shared/frontend/entity-workspace/`, the tenant `src/clients/web/application/src/workspace/` route, the presentation contract, validator, resolver, authorization type, and `EntityFormPresentationTests.cs`. The governance specification for this task was also untracked.

No reset, clean, or overwrite of that work was performed.

## Workspace integration points

| Concern | Location |
|---|---|
| Presentation contract | `src/server/EAOS.Contracts/Metadata/EntityFormPresentationContract.cs` |
| Validation | `src/server/EAOS.Contracts/Metadata/EntityFormPresentationValidator.cs` and `validatePresentation` in `@eaos/entity-workspace` |
| Resolver | `EntityPresentationResolver` and `resolvePresentation` |
| Entity attachment point | `EntityPayload.FormPresentation`, copied by `MetadataDeclarationNormalizer` and validated by `MetadataSchemaValidator` |
| Authorization | `EntityOperationAuthorizer`. Presentation is not an input. `MetadataGrantsPermission` is always false |
| Form service | `EntityFormService.open` resolves metadata, authorizes, then opens popup or `EntityWorkspaceManager` |
| Workspace manager | `src/shared/frontend/entity-workspace/src/workspace/manager.ts` |
| Web adapter | `WebWorkspaceAdapter` and `createBrowserWebTabPort` |
| Desktop adapter | `DesktopWorkspaceAdapter` and `createTauriDesktopPort` |
| Mobile adapter | `MobileWorkspaceAdapter` |
| Shell chrome | `WorkspaceShell` in `src/shared/frontend/entity-workspace/src/ui/shell.tsx` |
| Tenant route | `/applications/{code}/instances/{instanceId}/workspace` in `src/clients/web/application/src/workspace/EntityWorkspaceScreen.tsx` |
| Save, close, dirty state, `record.saved` | `EntityWorkspaceManager` and `WorkspaceCommunicationService` |

Popup mode still ignores workspace sizing. Omitted presentation stays on the built-in popup defaults. There is no second workspace framework.

## Models entity

No authoritative Models business entity exists.

- `EntityPayload` states that Commerce business entities are not defined there.
- The contract sample entity is `invoice`, not Models.
- `PluginEntityStore` can persist authored plugin entities, and DruChi Studio has a Models workbench for that authoring. That workbench is not an entity named Models, and its documents have no `FormPresentation` field.
- No metadata file, catalogue entry, or `EntityId` with value `Models` or `models` was found.
- Stable entity ids must match `PlatformIdentifier`: 3–64 lowercase letters, digits, or hyphens. The workspace examples use `Models`. A future `EntityPayload.Id` must be `models`. The display name can be Models.

The Studio Models New and Edit dialogs author plugin entities. They were not redirected into the entity workspace.

## Registration point when the entity exists

The inspection found one authoritative attachment point: `EntityPayload.FormPresentation`. `MetadataDeclarationNormalizer` copies it and `MetadataSchemaValidator` validates it through `EntityFormPresentationValidator`. The client equivalent is the `metadataFor` callback on `EntityFormService`.

A future Models definition must use stable entity id `models`. The workspace open request in the governance examples uses `Models`. Both identifiers need to resolve to the same presentation object. No other entity's metadata should be changed.

Until that definition exists, a presentation-only policy can be resolved by those identifiers. It must not add fields, permissions, validation rules, or a fake entity payload.

## Platform limits found before implementation

- No Tauri project. Desktop maximize can be requested through `DesktopWindowPort` only.
- No Capacitor project. Mobile navigation is the in-app adapter.
- The tenant workspace route is the workspace document. It does not call `window.open`.
- The tenant service authorization callback denies every operation because no production permission catalogue is registered.
