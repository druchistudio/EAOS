# EAOS-RPT-DEV-004D

**Status:** Complete for the adapter. Live browser-tab verification was not run.  
**Date:** 2026-12-06

`WebWorkspaceAdapter` opens one named target, focuses it on the next call, and records layout without calling `resizeTo`. A null `window.open` returns popup-blocked, and `EntityFormService` keeps the form in-app. The workspace URL is `/applications/{code}/instances/{instanceId}/workspace`.

Evidence: `@eaos/entity-workspace` web tests, including a `window.open` spy that stayed at zero for popup mode and a `resizeTo` spy that stayed at zero. A second real browser tab was not opened in this session.
