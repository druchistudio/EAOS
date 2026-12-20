# EAOS.PluginPlatform

Explicit plugin contribution contracts and deterministic first-party registration for the modular monolith.

- `FirstPartyPluginRegistry` accepts a validated `PluginManifest` constructed in code. Registration is ordered, rejects duplicate plugin identity, and leaves the registry unchanged when a call fails.
- `IPluginRuntimeContributionSource` supplies plugin-owned runtime menu/entity declarations.
- `PluginRuntimeEntity.MetadataEntityId` explicitly binds a runtime entity identifier to its canonical `MetadataCategory.Entity` payload id when those identities differ. If omitted, legacy exact-id matching is retained.
- Runtime contributions are projected through the host's canonical metadata projector; plugin authors do not add branches to shared UI components or EAOS Core.

This project references `EAOS.Contracts` only. The manifest contract lives in `EAOS.Contracts.Plugins`. Identity and semantic versioning stay in `EAOS.Contracts.Identity`.

Not in this project: assembly scanning, executable loading, dependency resolution, installation, lifecycle changes, persistence, and migration execution.
