# EAOS.Core

EAOS.Core is the application-neutral implementation boundary for generic EAOS platform capabilities and their reusable workflows. It is not a product application and must not depend on SMP, DruChi Studio, tenant applications, host composition, or Infrastructure adapters.

## Ownership

Core owns generic platform functionality and reusable platform UI, including shared mechanisms and workflows for identity/authentication, authorization, platform administration, governed catalogues and assets, schema-driven authoring, validation, versioning, publication/retirement, application defaults, website-development infrastructure, rendering, navigation, forms, tables, layouts, themes, typography, and shared engines.

Applications consume these capabilities. They may contribute product-specific business rules, domain schemas and validators, explicit configuration, adapters, and composition. A capability does not become application-owned because one application is its primary user or presents its screen.

## Current server capability composition

The Core assembly owns the generic server capability implementations, including module lifecycle and plugin contribution registration. Metadata persistence implementation is compiled into Core; the former EAOS.Metadata project remains temporarily as a dependency-only migration facade for existing consumers.

- EAOS.Contracts — stable cross-capability contracts.
- EAOS.Contracts — stable cross-capability contracts.
- Metadata repository and validation orchestration — canonical plugin metadata persistence and ownership validation.
- Module platform — module registration, dependency resolution, application-instance composition, and lifecycle.
- Plugin platform — plugin contribution contracts, registration, runtime projections, and tenant-schema compatibility.

The EAOS.Metadata project is a temporary dependency-only facade; implementation is compiled into EAOS.Core. Do not add new generic platform capabilities to legacy project boundaries.

## Dependency rules

- Core may depend on stable contracts and application-neutral platform capability implementation units during the governed migration.
- Core must not reference an application, host, Infrastructure, SaaS Management implementation, or product/plugin implementation.
- Applications and hosts should consume Core rather than taking direct dependencies on the capability implementation projects.
- Infrastructure remains an adapter/provider boundary; it must not become the owner of generic platform workflows.
- Product and plugin data schemas and migrations remain with their data owners. Core may own reusable migration orchestration, never product schema contents.
- SMP employee identity and each tenant application identity population, credentials, tokens, sessions, roles, and permissions remain isolated. Shared Core mechanisms do not merge security audiences or identity stores.

## Migration policy

Existing implementations must be mapped and migrated incrementally. Preserve public contracts, persisted semantics, routes, trusted context resolution, and lifecycle invariants. Do not create parallel frameworks or delete a current implementation until all consumers have moved and compatibility/regression tests pass.

This project is the authoritative .NET implementation boundary for generic platform capabilities. The frontend Core surface is provided by the existing `@eaos/*` shared packages; applications must consume those packages rather than implement generic UI or engines locally.
