# EAOS-RPT-DEV-004B

**Status:** Complete  
**Date:** 2026-12-06

`EntityFormPresentationMetadata`, `EntityFormPresentationValidator`, and `EntityPresentationResolver` are in `EAOS.Contracts.Metadata`. The schema validator calls the presentation validator. The normalizer copies the optional object. The TypeScript resolver in `@eaos/entity-workspace` applies the same precedence for the client.

Verified by `EntityFormPresentationTests` inside the 272 passing contract tests, and by the presentation cases in `@eaos/entity-workspace` (12 passing tests). Omitted presentation still validates an existing invoice entity.
