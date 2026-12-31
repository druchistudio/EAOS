# EAOS.Core

EAOS.Core is the implementation boundary for generic, application-neutral EAOS platform capabilities and their reusable workflows. It is not a product application and must not depend on SMP, DruChi Studio, tenant applications, Infrastructure, or product/plugin implementations.

## Ownership

Core owns generic platform functionality and reusable platform UI, including shared mechanisms and workflows for identity/authentication, authorization, platform administration, governed catalogues and assets, schema-driven authoring, validation, versioning, publication/retirement, application defaults, website-development infrastructure, rendering, navigation, forms, tables, layouts, themes, typography, and shared engines.

Applications consume these capabilities. They may contribute product-specific business rules, domain schemas and validators, explicit configuration, adapters, and composition. A capability does not become application-owned because one application is its primary user or presents its screen.

## Dependency rules

- Core may depend on stable, application-neutral contracts in EAOS.Contracts.
- Core must not reference an application, host, Infrastructure, SaaS Management implementation, or plugin implementation.
- Applications and hosts consume Core through public contracts and capability registration.
- Infrastructure remains an adapter/provider boundary; it must not become the owner of generic platform workflows.
- Product and plugin data schemas and migrations remain with their data owners. Core may own reusable migration orchestration, never product schema contents.
- SMP employee identity and each tenant application identity population, credentials, tokens, sessions, roles, and permissions remain isolated. Shared Core mechanisms do not merge security audiences or identity stores.

## Migration policy

Existing implementations must be mapped and migrated incrementally. Preserve public contracts, persisted semantics, routes, trusted context resolution, and lifecycle invariants. Do not create parallel frameworks or delete a current implementation until all consumers have moved and compatibility/regression tests pass.

This project is the authoritative .NET implementation home for generic platform capabilities. The frontend Core surface is provided by the existing `@eaos/*` shared packages; applications must consume those packages rather than implement generic UI or engines locally.
