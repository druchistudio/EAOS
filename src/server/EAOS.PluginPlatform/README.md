# EAOS.PluginPlatform

Explicit first-party plugin registration for the modular monolith.

`FirstPartyPluginRegistry` accepts a validated `PluginManifest` constructed in code. Registration is ordered, rejects duplicate plugin identity, and leaves the registry unchanged when a call fails.

This project references `EAOS.Contracts` only. The manifest contract lives in `EAOS.Contracts.Plugins`. Identity and semantic versioning stay in `EAOS.Contracts.Identity`.

Not in this project: assembly scanning, executable loading, dependency resolution, installation, lifecycle changes, persistence, and migration execution.
