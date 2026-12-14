# EAOS-DEV-004 Testing Evidence

**Date:** 2026-12-06  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD at start:** `943de9f`

Commands that completed with exit code 0:

| Command | Result |
|---|---|
| `dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj` | Passed 272, failed 0, skipped 0 |
| `pnpm --filter @eaos/entity-workspace test` | 2 files, 12 tests passed |
| `pnpm --filter @eaos/entity-workspace typecheck` | `tsc --noEmit` passed |
| `pnpm --filter @eaos/application test` | 5 files, 18 tests passed |
| `pnpm --filter @eaos/application typecheck` | `tsc --noEmit` passed |

`EAOS.Contracts.Tests` includes the existing P001-B-04 metadata tests plus `EntityFormPresentationTests`.

`@eaos/entity-workspace` covers presentation resolution, named web target reuse, popup-blocker fallback, desktop single-label reuse, Tauri find-before-create, mobile stack and system back, dirty close, save failure retention, `record.saved`, message rejection, session sanitizing, tenant draft SQL, and the workspace shell.

`@eaos/application` includes the existing shell tests plus the workspace route. The workspace screen test confirmed the server catalogue tenant is shown as workspace chrome and the browser query values `browser-tenant` and `access_token` are not rendered. `window.open` was not called.

## Not executed

- A live second browser tab was not opened against a running dev server.
- Tauri was not launched. `src/clients/desktop/tauri-shell` is still a README.
- Capacitor was not launched. `src/clients/mobile/tauri-capacitor-shell` is still a README.
- No SQLite file was created. Draft isolation was verified against an injected SQL executor.
- DruChi Studio's confirmation dialog suite was not re-run. Studio source was not modified.
- Commerce Customer, Product, and Sales Invoice were exercised only as presentation fixtures inside `@eaos/entity-workspace` tests. They are not production entities.
