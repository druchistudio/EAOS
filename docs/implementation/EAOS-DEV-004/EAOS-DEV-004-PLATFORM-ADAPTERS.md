# EAOS-DEV-004 Platform Adapters

| Adapter | External container | Verified behaviour |
|---|---|---|
| `WebWorkspaceAdapter` | Named target `eaos-entity-workspace:{applicationId}` | Reuses one target. Does not call `resizeTo`. A blocked `window.open` returns `popup-blocked` and the service falls back in-app. The workspace URL has no token or tenant query. |
| `DesktopWorkspaceAdapter` | Label `eaos-entity-workspace:{applicationId}` | Finds the label before creating it. The in-memory port keeps one window. `createTauriDesktopPort` focuses an existing Tauri binding and does not create a second window. If no desktop host is injected, open returns `desktop_host_unavailable`. |
| `MobileWorkspaceAdapter` | Current window route | Navigates once. Additional forms push the in-memory stack. `nativeWindowCount` stays 0. System back asks the lifecycle manager. |
| `InAppWorkspaceAdapter` | Already-open workspace route | Used by the tenant workspace page so the page does not open another tab. |

Web `normal` is a constrained content width. Web `maximized` fills the viewport. Desktop applies width, height, minimum size, and maximized state on the port. Mobile ignores those pixels and uses `fullscreen`. A complex form cannot stay on `bottom-sheet`.

Popup mode never calls these adapters and never forwards width or height.
