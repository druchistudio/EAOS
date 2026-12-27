# EAOS Platform Genericity — Baseline and Implementation Governance

**Status:** Active implementation baseline  
**Branch:** `EAOS-DruChi-Studio-Generic`  
**Baseline commit:** `06b0f01f5482a4276a92f3b32a0fbd940556a913`  
**Scope:** EAOS Core, platform services, engines, Admin Shell, shared UI kits, SMP, applications, and plugins.

## 1. Owner mandate

EAOS must remain a generic enterprise application platform. Shared infrastructure must not encode product-specific or current-application-specific business taxonomies as closed lists, enums, switches, SQL constraints, or frontend unions when those concepts are intended to be extensible.

New business types, categories, scopes, states, relationship kinds, capabilities, layouts, and UI variants must be introduced through governed metadata, versioned schemas, registries, policies, and trusted extension contracts.

Genericity does **not** mean removing controls. EAOS must continue to enforce authorization, tenant isolation, ownership, data integrity, immutable publication, dependency integrity, deterministic execution, resource limits, and safe rendering.

## 2. Existing platform mechanisms to reuse

The repository already contains extensibility mechanisms. The implementation must extend and compose these rather than create a parallel generic framework:

- `EAOS.Contracts.Metadata` and `EAOS.Metadata`: canonical plugin-scoped metadata definitions, ownership/scope validation, and schema validation.
- `EAOS.PluginPlatform.Contributions.PluginContributionRegistry`: explicit host registration of trusted plugin contributions, including versioned runtime/migration sources, permissions, catalogue contributions, and entity handlers.
- `EAOS.PluginRegistry`: persisted plugin registry and lifecycle.
- `EAOS.ModulePlatform.Registration.ModuleRegistry` and `EAOS.PluginPlatform.Registration.FirstPartyPluginRegistry`: explicit manifest registration.
- Existing Admin Experience catalogue: authoritative asset/version lifecycle, publication, exact references, and audit trail.
- Existing EAOS composition and render engines: deterministic runtime execution and published render manifests.

No assembly scanning, arbitrary package execution, browser-supplied registration, or untrusted executable configuration is permitted.

## 3. Confirmed baseline findings

The following findings are confirmed from source on the branch baseline. They are not an exhaustive repository-wide inventory.

### 3.1 Admin Experience asset taxonomy

- `AdminExperienceModels.cs` declares a closed set of asset type constants and a fixed `All` list.
- URL segment conversion is a fixed switch.
- `AdminExperienceCatalogueService.cs` validates types against that fixed list and contains asset-specific policy selection, normalization, and relationship compatibility switches.
- `AdminExperienceDocumentValidator.cs` dispatches validation by asset type and contains type-specific document contracts.
- `AdminExperienceEntityConfiguration.cs` declares a SQL `CHECK` constraint restricting persisted asset types to a subset of the supported types.
- `src/shared/frontend/ui/src/admin-experience/types.ts` declares closed TypeScript unions for asset types and URL segments.
- The management API maps only a fixed set of URL segments.

These are cross-layer inconsistencies: for example, the backend model list includes Section, PageTemplate, and WebsiteTemplate, while the EF SQL constraint and management API route handling do not expose the same complete taxonomy.

### 3.2 Validation and runtime behavior

- Some validation rules are business taxonomy restrictions and should become governed schema/extension contracts.
- Other checks are platform invariants and must remain enforced centrally: JSON shape/depth/size, duplicate property rejection, executable-content rejection, safe resource handling, immutable version references, and graph/dependency limits.
- A generic document schema must not be allowed to authorize executable HTML, scripts, CSS, remote resources, or arbitrary runtime code.
- The Button element adapter currently uses a source-controlled export allowlist. A future extension must register a trusted, versioned adapter; metadata alone cannot execute a new component.

### 3.3 Existing metadata boundaries

- Plugin metadata is canonical and plugin-owned; application runtime projections must reference canonical definitions rather than duplicate them.
- Metadata definitions are validated through `EAOS.Contracts.Metadata.MetadataSchemaValidator`; do not create a second metadata validation system.
- Plugin contribution registration is explicit and version-aware. Extend its contribution model where required, preserving exact plugin/version identity and conflict rejection.

## 4. Target generic contracts

For every extensible concept, use the following pattern:

1. **Identity:** stable, namespaced identifier; no display-name identity.
2. **Definition:** versioned metadata/schema with owner, scope, compatibility, and lifecycle.
3. **Registration:** explicit trusted registration by platform or an authorized, installed plugin version.
4. **Policy:** governed applicability, permissions, capabilities, and allowed relationships.
5. **Execution:** registered source-controlled/versioned handler where executable behavior is required.
6. **Persistence:** store identity and version references; avoid per-type table/column/constraint proliferation.
7. **Presentation:** derive labels, categories, navigation, forms, and UI variants from metadata and shared semantic tokens.
8. **Compatibility:** additive evolution, explicit schema migration, and support for existing persisted identifiers.
9. **Audit:** record registration, activation, deprecation, retirement, and policy changes.

A new business type should be addable by registration and governed metadata without editing shared validators, shared UI components, or SQL constraints. If the type needs new executable behavior, that behavior must be supplied by a trusted, versioned extension.

## 5. Implementation sequence

### WP-0 — Repository-wide inventory
Inventory hard-coded taxonomies, enums, switches, SQL constraints, frontend unions, default/fallback identifiers, duplicated schemas, and application-specific assumptions across Core, platform services, engines, Admin Shell, shared UI, SMP, products, and plugins. Classify each finding as:
- platform invariant (retain centrally),
- governed metadata (move to metadata/policy),
- trusted executable extension (move to versioned registration),
- compatibility artifact (preserve/migrate),
- presentation default (configurable, with safe fallback).

### WP-1 — Generic registration contracts
Extend existing metadata and trusted contribution mechanisms for governed type/capability/relationship/UI contributions. Add duplicate/conflict checks, owner/scope validation, version binding, and deterministic resolution.

### WP-2 — Generic persistence
Remove business-taxonomy SQL constraints only after equivalent governed integrity checks and migration/backfill are available. Preserve structural constraints, ownership, referential integrity, uniqueness, JSON validity, and publication protections. Do not rewrite historical migrations; add forward migrations.

### WP-3 — Generic validation and lifecycle
Resolve schemas and lifecycle policies from registered definitions. Keep central platform invariants separate from extension-specific schema validation. Preserve immutable publication and retirement safety.

### WP-4 — Generic engines
Resolve renderers, adapters, relationship handlers, workflow handlers, and capability providers by exact registered extension/version identity. No arbitrary execution from data.

### WP-5 — Generic Admin Shell and shared UI
Resolve navigation, layout composition, semantic typography, form/list presentation, component variants, and state vocabularies from governed contracts. Preserve current shell geometry, visual baseline, accessibility, and `tw:` Tailwind v4 prefix.

### WP-6 — Application and plugin adoption
Migrate current products and plugins to registrations and metadata without making any plugin mandatory or allowing cross-plugin private-table access.

### WP-7 — Compatibility and extensibility verification
Run migrations against existing SMP/tenant fixtures, full backend/frontend tests, build, security checks, accessibility checks, and runtime verification.

## 6. Non-regression requirements

- No new branch without explicit owner instruction. All work remains on `EAOS-DruChi-Studio-Generic`.
- Preserve existing asset IDs, version IDs, keys, checksums, publication states, exact references, and API compatibility unless an approved migration proposal explicitly changes them.
- Do not edit historical migrations to simulate a clean schema; add forward migrations.
- Preserve immutable publication, publication reservations, render manifests, and deterministic rendering.
- Preserve tenant isolation and plugin ownership boundaries.
- Preserve the Admin Shell geometry and approved visual baseline.
- Preserve semantic typography enforcement and Tailwind v4 `tw:` syntax.
- Honor the platform's first-class-only Content Editor Forms option; do not introduce a parallel form system.
- Do not claim a test/build/CI result unless it was actually executed and observed.

## 7. Acceptance test

Register a new test asset/capability type using only the governed metadata and trusted extension registration mechanisms. It must be discoverable, validated, persisted, routed, presented, and executed through the shared platform path without modifying shared validators, shared UI components, SQL business-type constraints, or hard-coded per-type switches.

The test must also prove that an unregistered or unauthorized type is rejected, cross-owner references are rejected, incompatible extension versions are rejected, and immutable published versions cannot be modified or retired unsafely.

## 8. Current implementation status

This document records the accepted implementation baseline and confirmed initial findings. It does not claim that the platform has already been generalized. Code changes must be delivered incrementally with forward migrations and observed test evidence.
