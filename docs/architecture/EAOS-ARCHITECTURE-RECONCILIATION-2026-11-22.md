# EAOS Architecture Reconciliation — Owner Clarifications

**Document ID:** EAOS-ARCH-REC-20261122-001  
**Version:** 0.1  
**Date:** 22 November 2026  
**Status:** Owner-confirmed decisions recorded; formal document/register incorporation pending  
**Scope:** EAOS v1.2 AppConfiguration and typography clarifications

## 1. Authority and purpose

This document records the owner's explicit clarifications supplied on 22 November 2026 at 10:04:49 UTC. It resolves ambiguities in the supplied EAOS v1.2 source while preserving the v1.1 baseline.

Precedence remains:
1. EAOS v1.1 is the approved baseline for unaffected decisions.
2. EAOS v1.2 takes precedence only where it explicitly clarifies or corrects v1.1.
3. The owner clarifications in this document resolve the two identified v1.2 ambiguities.
4. Detailed specifications must implement these decisions without widening their scope.

This is a documentation reconciliation. It does not authorize code changes, database migrations, repository restructuring or feature implementation.

## 2. AppConfiguration — authoritative clarified decision

### 2.1 Product and tenant boundary

Each Application Product has its own database boundary. For each tenant using an Application Product, that tenant's product database configuration boundary must provide the product's logical `AppConfiguration` table.

- A tenant using Commerce has Commerce tenant configuration in the Commerce product database.
- A tenant using Academy has Academy tenant configuration in the Academy product database.
- A tenant using multiple Application Products has configuration isolated within each corresponding product database.
- Application-level and plugin-level settings for a product share that product's logical `AppConfiguration` table; do not create one table per plugin.
- The SaaS Management Platform's platform-owned configuration in `SaaSManagementDB` is a separate capability and security/storage boundary. It is not the tenant/product `AppConfiguration`.

For Shared Database mode, the product database contains one physical/logical table with tenant-scoped records and every read/write is constrained by `TenantId`. For Dedicated Database and Client Custom Server modes, the tenant's product database contains its own table. This retains the database-mode behavior in v1.1/v1.2 and does not imply a separate physical table for each tenant in a shared product database.

### 2.2 Developer-owned definitions; tenant-owned values

Configuration has two distinct ownership layers:

**Developer-owned definition/catalogue**
- Application Product developers define the supported configuration options.
- First-party plugin developers define options within their plugin namespace.
- Definitions include stable key, owner/scope, category path, label, description/help, data type, editor/control type, default, validation, allowed values/range, secret designation, required/reload behavior, display order, and schema/definition version.
- Tenants cannot add, delete, rename, retype, or otherwise author configuration definitions.

**Tenant-owned value**
- A tenant administrator may change the value of a developer-defined option when authorized.
- The tenant cannot create a new option or alter its definition, type, validation policy, namespace, or ownership.
- A tenant's customized value must remain distinct from the developer default so that future product defaults can be delivered safely.

### 2.3 Provisioning behavior

During tenant provisioning for an Application Product:
1. Resolve the product release and the set of enabled/installed first-party plugins.
2. Collect the versioned configuration definitions shipped by that product release and those plugins.
3. Apply the product/plugin configuration schema migrations in the product tenant database.
4. Seed missing configuration definitions/default values into the tenant's `AppConfiguration`.
5. Record the applied definition/release version sufficiently to make the operation repeatable and auditable.
6. Complete provisioning only after required configuration seeding succeeds or a documented recoverable failure state is recorded.

Provisioning seeding must be idempotent. Re-running the same release seed must not create duplicate logical keys or overwrite tenant-customized values.

### 2.4 Upgrade and migration behavior

When an Application Product or plugin upgrade introduces new configuration options:
1. The upgrade package carries versioned developer-owned configuration definitions and migration/seed instructions.
2. The tenant upgrade process discovers definitions not yet applied to that tenant/product.
3. It inserts newly introduced options with their developer defaults.
4. It updates definition metadata when compatible metadata changes are supplied.
5. It preserves existing tenant values unless an explicit, reviewed migration is required to transform the value because of a type/schema change.
6. It does not silently reset tenant values to new defaults.
7. It records applied release/definition versions, migration outcome and failures.
8. The process is retryable and safe after partial failure; repeated execution must not duplicate records or reapply destructive transformations.

A developer-created new option must be pushed to existing tenant AppConfiguration tables through the controlled application-product upgrade/migration/seed lifecycle. It is not enough to make the option appear only in the current developer package or UI metadata.

Removal/deprecation of a developer option must not silently delete tenant data. The lifecycle must retain or deprecate the stored value according to a future explicit retention policy.

### 2.5 Configuration UX

The tenant-facing configuration experience shall follow Visual Studio **Tools → Options**:

- Left panel: searchable nested tree.
- Tree nodes represent Application Product → Module/Plugin → Category hierarchy as appropriate.
- Application and plugin ownership must be visually distinguishable.
- Categories can be nested to the supported metadata depth.
- Right panel: form generated from developer-owned metadata for the selected category.
- Supported editor controls are selected from the declared data type/editor contract.
- Show descriptions, validation messages, default/current value, modified/unsaved state and save outcome.
- Allow reset-to-developer-default only where the user has permission and the setting policy allows it.
- Secret values are masked; secret material is not returned to clients in plaintext through ordinary read operations.
- Uninstalled, disabled or incompatible plugin settings must not be silently erased.
- Tenants cannot add options or change the developer-defined catalogue.

### 2.6 Platform configuration separation

`SaaSManagementDB` continues to own SMP/platform configuration as implemented by DEV-002. Tenant product configuration is not moved into `SaaSManagementDB`. Do not merge the two domains, expose platform configuration to tenant application users, or use a common tenant-facing API surface without an explicit security and ownership contract.

### 2.7 Contracts still required before implementation

The architecture decision is settled; these technical details remain for the relevant detailed specifications:
- Physical schema, indexes, uniqueness and `TenantId` enforcement.
- Definition catalogue packaging/registration contract.
- Definition version and compatibility rules.
- Value serialization and schema validation.
- Secret encryption/key reference and authorized reveal/update flow.
- Default/effective-value precedence and protected policy behavior.
- Migration transaction boundaries, retries, partial failure and rollback.
- Shared database tenant-isolation test strategy.
- Audit/history contract and actor attribution.
- Local-first mirror and synchronization behavior under v1.1.

Do not invent physical schema or migration tooling in the implementation task until the corresponding database/migration specifications settle them.

## 3. Typography — authoritative clarification

### 3.1 Eight user-facing choices

Both Admin Theme Designer and CMS Theme Designer expose eight independent base reading-size choices:

`xxs`, `xs`, `sm`, `md`, `lg`, `xl`, `xxl`, `xxxl`.

The owner explicitly corrected the `xxxl` multiplier to **1.6**. The malformed source value `1.1.6` is invalid and must not be propagated.

### 3.2 Multiplier mapping status

The previously discussed working mapping is:

| Option | Multiplier |
|---|---:|
| `xxs` | 0.8 |
| `xs` | 0.9 |
| `sm` | 0.95 |
| `md` | 1.0 |
| `lg` | 1.1 |
| `xl` | 1.2 |
| `xxl` | 1.4 |
| `xxxl` | **1.6** |

The owner confirmed the eight-choice scale and corrected `xxxl` to `1.6` in response to the complete mapping table presented immediately before the confirmation. The complete mapping above is therefore recorded as the owner-confirmed working scale for this reconciliation.

### 3.3 Typography implementation invariant

- Admin and CMS typography settings remain independent.
- Use rem-based typography tokens and a dedicated scale multiplier.
- Do not change the browser root font size to implement the reading-size preference.
- Keep spacing, layout geometry and component dimensions independent of the typography multiplier.
- Respect browser zoom and operating-system accessibility settings.
- Validate enlarged text in forms, tables, menus, dialogs, navigation and responsive layouts.

## 4. Decision register reconciliation

The existing decision register records:
- ADR-0028: AppConfiguration cardinality.
- ADR-0029: AppConfiguration scope.
- ADR-0030: Tools → Options UX.
- ADR-0031: separate Admin/CMS theme designers.
- ADR-0032: typography.
- TECH-022: DruChi Elements public API and foundation isolation.

Required reconciliation:
1. Expand ADR-0028/0029 descriptions to include per-Application-Product tenant database ownership, shared database `TenantId` enforcement, developer-owned definitions, tenant-editable values, provisioning seed and upgrade seed.
2. Expand ADR-0030 with the tenant prohibition on adding/changing definitions and the nested Module/Plugin/Category tree plus right-hand editor form.
3. Amend ADR-0032 from six to eight choices; correct `xxxl` to 1.6; retain the status distinction for the other seven multipliers.
4. Add a traceable owner-clarification record rather than silently rewriting historical approval timestamps.
5. Keep DEV-002 scope unchanged: its `SaaSManagementDB` platform configuration implementation is not tenant product configuration.

## 5. Reconciliation status

| Item | Outcome |
|---|---|
| Tenant product AppConfiguration boundary | Resolved by owner |
| Platform vs tenant/product AppConfiguration separation | Resolved conceptually; detailed API/security boundary remains a spec item |
| Developer-owned definitions | Resolved by owner |
| Provisioning seed | Resolved by owner |
| Upgrade/migration seed of newly introduced options | Resolved by owner |
| Preserve tenant-customized values | Resolved by owner |
| Tenant cannot add configuration options | Resolved by owner |
| Tools → Options UI | Resolved by owner |
| Eight typography choices | Resolved by owner |
| `xxxl = 1.6` | Resolved by owner |
| Eight-option multiplier mapping | Owner-confirmed working scale as presented in the clarification exchange |
| Physical schema and migration implementation | Detailed specification required |
| Code implementation | Not authorized |

## 6. Non-authorization

This reconciliation does not:
- Modify `SaaSManagementDB` or any tenant database.
- Create migrations, seed jobs, APIs, UI screens or component code.
- Change the approved repository structure.
- Start or authorize EAOS-DEV-003.
- Authorize full-width layout work.
