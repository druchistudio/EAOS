# EAOS-RPT-DEV-004-FINAL

**Date:** 2026-12-06  
**Branch:** `feature/EAOS-PRODUCT-001`  
**Starting commit:** `943de9f` (`dev-003 pahse2`)  
**Status:** Implementation complete for the shared core. Native shells and Commerce entities are not in this repository, so those runtime checks are partial.

## Executive summary

EAOS can resolve entity presentation metadata and open Create, Edit, and View through one `EntityFormService`. Popup stays in the current window and ignores workspace sizing. Workspace mode reuses one named browser target, one desktop window label, or the current mobile window. Multiple forms are internal tabs. Dirty closes are confirmed. The tenant application has a workspace route that uses the server development catalogue and ignores browser tenant and token query values.

## Architecture

Metadata validation and the authoritative resolver live in `EAOS.Contracts.Metadata`. The client package is `@eaos/entity-workspace`. It does not render a second field engine. `EntityFormHost` accepts the caller’s form body.

## Files created

- `src/shared/frontend/entity-workspace/`
- `src/server/EAOS.Contracts/Metadata/EntityFormPresentationContract.cs`
- `src/server/EAOS.Contracts/Metadata/EntityFormPresentationValidator.cs`
- `src/server/EAOS.Contracts/Metadata/EntityPresentationResolver.cs`
- `src/server/EAOS.Contracts/Metadata/EntityOperationAuthorization.cs`
- `src/clients/web/application/src/workspace/EntityWorkspaceScreen.tsx`
- `tests/contracts/EAOS.Contracts.Tests/EntityFormPresentationTests.cs`
- `docs/implementation/EAOS-DEV-004/`

## Files modified

- `EntityPayload`, metadata normalizer, and schema validator, so presentation is optional and existing invoice validation still passes.
- Tenant routes, shell, package dependency, and shell/route tests.
- `pnpm-lock.yaml`
- `src/server/EAOS.Metadata/README.md` points at Contracts and does not add a second engine.

No files were removed.

## API

`EntityFormService.open`, `close`, `save`, and `focus`. See `EAOS-DEV-004-API.md`.

## Metadata example

Customer create uses workspace, hidden information bar, and normal 750×550. Edit uses a compact information bar. Sales Invoice create requests maximized large. Unit create stays popup, and the resolved width is 0.

## Platform status

| Platform | Status |
|---|---|
| Web | Adapter and tenant route implemented. Named-target reuse and popup-blocker fallback passed in jsdom. A live second browser tab was not opened. |
| Desktop | Port and Tauri binding implemented. One label is enforced in tests. The Tauri project does not exist, so no native window was shown. |
| Mobile | In-app stack implemented and tested. The Capacitor project does not exist, so no device was used. |

## Tests

See `EAOS-DEV-004-TESTING-EVIDENCE.md`. Contract tests 272 passed. Workspace package 12 passed. Tenant application 18 passed. Both TypeScript projects typechecked.

## Security

- Browser tenant, token, and connection-string fields are rejected or ignored.
- Presentation extensions cannot carry those secrets.
- Messages are schema-checked and do not grant authorization.
- Restore drops forms the authorization callback rejects.
- Draft SQL predicates `tenant_id`, `user_id`, and `instance_id`.
- Workspace metadata does not grant permissions (`metadataGrantsPermission` is false).

## Known limitations

- No Tauri or Capacitor host.
- No SQLite driver. The draft store is an executor contract.
- No Commerce entity API, so parent lists cannot be refreshed beyond the `record.saved` event.
- Production authentication is still not implemented. The workspace uses the development catalogue as trusted context.
- Studio confirmation dialogs were not re-executed.

## Acceptance

Recorded in the final response. Items that need a native window, a device, or a production entity are Partial.

## Remaining work

1. Scaffold the Tauri 2 shell and bind `createTauriDesktopPort` to the real window API.
2. Scaffold the Capacitor shell and route system back to `handleSystemBack`.
3. When Commerce entities exist, register their presentation metadata and a real save handler. Do not add placeholder Customer records before that.
