# EAOS.Metadata

Reserved project boundary from the approved EAOS repository structure.

EAOS-DEV-004 form presentation validation and resolution live in `EAOS.Contracts.Metadata` with the existing metadata schema validator. This project is not a second metadata engine.

The Models Create and Edit presentation policy is `ModelsFormPresentationPolicy`. It is not an entity payload. When a Models entity definition exists, assign that policy to `EntityPayload.FormPresentation`.