# EAOS-RPT-DEV-004G

**Status:** Complete  
**Date:** 2026-12-06

`@eaos/entity-workspace` exports `WorkspaceShell`, `WorkspaceHeader`, `WorkspaceTabBar`, `WorkspaceSwitcher`, `EntityFormHeader`, `EntityInformationBar`, `EntityFormToolbar`, `EntityFormHost`, `EntityFormFooter`, `UnsavedChangesDialog`, and `WorkspaceCloseDialog`.

Buttons are the DruChi Elements `Button`. Colors use the existing `--color-*` variables. The shell test rendered a hidden sidebar, compact header, constrained layout, compact information bar, two tabs, and the unsaved-changes dialog. `EntityFormHost` renders the caller’s form body and does not replace `@eaos/ui` form controls.
