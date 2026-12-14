# EAOS-RPT-DEV-004C

**Status:** Complete  
**Date:** 2026-12-06

`EntityWorkspaceManager` covers form identity, tab order, focus, dirty state, save, save-and-close, add-another, close guards, and restore. `WorkspaceLifecycleManager` blocks close while a save is in progress and asks for confirmation when any form is dirty. The manager does not render entity fields.

Verified in `@eaos/entity-workspace` tests: same record reuses a form, a different parent context does not, one close leaves the other form, failed save keeps values, and `record.saved` is published.
