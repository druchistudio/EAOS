# EAOS-RPT-DEV-004E

**Status:** Adapter complete. Native window not available.  
**Date:** 2026-12-06

`DesktopWorkspaceAdapter` and `InMemoryDesktopWindowPort` keep one window per label, apply normal 750×550, and set maximized when the resolved presentation says so. `createTauriDesktopPort` calls `getByLabel` and does not create a second window when a binding already exists. Missing host returns `desktop_host_unavailable`.

`src/clients/desktop/tauri-shell` is still a README. No Tauri process was started. Close guards are in the workspace manager and were tested with the desktop port.
