# EAOS Core Platform Capabilities and Ownership Governance

**Document ID:** EAOS-ARCH-CORE-CAP-002  
**Version:** 1.0  
**Status:** Owner-directed architectural baseline  
**Date:** 31 December 2026  
**Parent authority:** `EAOS-CORE-SMP-DRUCHI-STUDIO-ARCHITECTURE-GOVERNANCE.md`

---


> **Owner architecture clarification — controlling amendment, 31 December 2026**
>
> **EAOS Core owns all generic platform functionality and all reusable platform UI. Applications consume these capabilities and UI; they do not own, fork, or independently implement them.** This includes complete reusable workflows and their screens—not only backend engines or low-level components—including authentication, identity mechanisms, authorization, platform administration, catalogue management, JSON authoring, validation, version history, publication and retirement, application defaults, website development, content/composition infrastructure, rendering, navigation and shell capabilities, forms, tables, layouts, themes, typography, and shared engines.
>
> SMP, DruChi Studio, and every future application are consumers of EAOS Core. Their responsibility is limited to application-specific business logic, domain-specific schemas/rules, explicit configuration and adapters, and the minimum application bootstrap/composition required to connect that logic to Core. A screen or workflow does not become application-owned merely because one application is its primary user or entry point. Where the UI implements a generic platform capability, that UI belongs in Core and is consumed by the application.
>
> Core remains application-neutral: it must not contain product-specific business rules or depend on an application. Product-specific semantics are supplied through public extension contracts. SMP identity data and tenant/application-instance identity data remain isolated; centralising authentication implementation and UI does not merge identity stores, credentials, tokens, sessions, roles, or permissions.
>
> **This amendment supersedes every conflicting sentence, responsibility row, ownership table, example, and migration target elsewhere in this document that assigns generic platform functionality or reusable platform UI to SMP or DruChi Studio.** Interpret application-shell, navigation, page-composition, and user-experience wording as application bootstrap/configuration only; generic screens, workflows, engines, and UI remain Core-owned. No further owner decision is required to apply this clarification.

## 1. Purpose

This document defines what EAOS Core owns, what generic means, how shared capabilities are exposed, and how application-specific behaviour is kept outside Core.

EAOS Core is the reusable enterprise application operating platform. It is not the SMP application, not DruChi Studio, and not a repository for arbitrary shared code. A capability belongs in Core when it is a generic platform responsibility with stable reusable contracts and no dependency on one consuming application's private business rules.

## 2. Core ownership test

A capability belongs in EAOS Core when all applicable conditions are met:

1. It serves platform operation or more than one application/capability.
2. Its core contract can be expressed without embedding a consuming application's business vocabulary or workflow.
3. Its rules are platform invariants or generic lifecycle/security/UI rules.
4. Application-specific semantics can be supplied through explicit schemas, policies, adapters, registrations or callbacks.
5. It can be tested independently of SMP and DruChi Studio.
6. Its public contracts do not require references to application-private types.

A capability does not become generic simply by moving its files into a shared directory. If its implementation contains application-specific decisions, those decisions must be extracted behind an application-owned contract.

## 3. Core capability inventory

### 3.1 Identity and authentication

Core owns:
- Shared authentication UI and login component kit.
- Reusable authentication flows and client-side functions.
- Shared session/token handling primitives and secure integration contracts.
- Generic identity abstractions and trusted application-context resolution contracts.
- Common authentication policy enforcement mechanisms.
- Shared authorization primitives and permission-evaluation infrastructure where genuinely generic.
- Reusable identity administration UI components and services where applicable.

Boundary-specific ownership remains:
- SMP owns its operator identity population, SMP identity-store binding and SMP-specific role/permission policy.
- Each tenant application instance owns or securely isolates its own identity population and security state as approved by identity governance.
- Applications provide trusted configuration, identity boundary selection and application-specific policy through Core contracts.

Core must not merge user stores or invent a universal global account. Shared implementation means one maintained mechanism, not one shared identity population.

### 3.2 Generic Admin Experience and asset governance

Core owns the generic capability behind Admin Experience, including:
- Generic asset type registry and type declaration contracts.
- Generic asset identity, owner/scope model and version envelope.
- Generic catalogue service contracts and lifecycle orchestration.
- Schema-aware JSON draft authoring/editing primitives.
- Canonicalisation, checksums, optimistic concurrency and validation orchestration.
- Version history and immutable published versions.
- Submission, validation, publication, deprecation and retirement transitions.
- Reference and dependency graph validation.
- Exact immutable dependency references and deterministic runtime resolution.
- Publication reservations, retirement safety, idempotent lifecycle events and reconciliation mechanisms where specified by the approved publication architecture.
- Audit contracts and platform-level policy enforcement.

Application-owned contributions include:
- Asset-specific document schemas and semantic validators.
- Asset-specific reference/slot/child contracts.
- Runtime compatibility declarations.
- Application renderers and domain interpretation.
- Application-specific preview and authoring experiences.

SMP presents and operates these generic capabilities. It does not own a separate catalogue engine.

### 3.3 Application defaults and availability policy

Core owns generic application defaults and availability/policy capabilities:
- Definition and persistence contracts for application defaults.
- Resolution and precedence rules.
- Validation and effective-value computation.
- Generic availability/enablement policy contracts.
- Audit and change lifecycle.

SMP provides the operator-facing management experience. Applications consume effective values through supported contracts and must not invent competing default stores or hard-code platform-managed defaults.

Application-specific settings that belong to a tenant product's own AppConfiguration model remain application/tenant-owned. Do not confuse platform-level application defaults with tenant-specific operational configuration.

### 3.4 Shared UI and engines

Core owns generic UI components, tokens, shared presentation contracts and engines.

Mandatory examples:
- Shared authentication UI/functions.
- Canonical UIRenderer for governed UI element manifests.
- Canonical ListViewEngine, enhanced additively rather than replaced.
- Shared form, lookup, typography, theme and layout primitives where platform-wide.
- Shared admin shell primitives only where they are truly generic and configured by consumers.

Applications may supply:
- Navigation trees and route definitions.
- Application identity/branding metadata.
- Application-specific screen composition.
- Domain-specific row actions, forms, validation and workflows through supported extension points.
- Policy and context adapters.

Shared UI must not contain application-specific navigation, business rules, hard-coded URLs, product-specific text or private application data access.

### 3.5 Website development platform

Website development is a first-class EAOS Core platform capability.

Core owns reusable platform mechanisms and contracts for website development, such as:
- Governed website composition model and generic content/structure contracts.
- Generic Element, Block, Section, Page and Website Template asset/composition contracts.
- Reusable composition and reference/dependency validation mechanisms.
- Generic content revision and persistence abstractions where platform-owned.
- Generic preview/publication/render-manifest mechanisms where reusable across website applications.
- Trusted, deterministic rendering infrastructure and shared renderer contracts.
- Generic content editor form/schema integration.
- Shared website-development services that do not contain Studio-specific application UX or product policy.

DruChi Studio remains the dedicated application experience. It owns website-specific UX and workflow composition, not the underlying generic Core platform capability.

Application-specific website semantics must be contributed through contracts. For example, industry-specific website content rules or a Studio-specific editing workflow must not be hard-coded into a generic Core engine.

### 3.6 Platform infrastructure

Core also owns the generic platform infrastructure required to compose and run capabilities, including:
- Trusted execution and application context abstractions.
- Capability registration/composition contracts.
- Generic persistence abstractions and infrastructure interfaces.
- Cross-cutting diagnostics, audit primitives and lifecycle orchestration.
- Shared API/client contracts where they are platform-wide.

Host applications remain responsible for process composition and environment-specific configuration. The Core capability does not become the host executable merely because it supplies shared infrastructure.

## 4. What must never be placed in EAOS Core

The following remain outside Core:
- DruChi Commerce accounting, inventory, POS or GST business logic.
- DruChi Academy school, student, examination or fee business logic.
- DruChi Hospitality operational business logic.
- DruChi Trading domain workflows.
- DruChi Studio-only UX, navigation, route composition, page copy or user journey policy.
- SMP-only operator screen layout, navigation and presentation composition.
- Product-specific database entities or private persistence implementations unless explicitly owned by a generic platform capability.
- Application-specific identity roles, permission names and business authorization rules as Core hard-coded constants.
- Industry-specific website business rules that are not generic platform contracts.

Core may provide extension points for these behaviours; it must not implement them.

## 5. Extension and contribution model

Applications and capability modules extend Core through explicit, versioned contracts.

A contribution may declare:
- Stable capability or asset type identifier.
- Contract and schema versions.
- Supported runtime compatibility.
- Validation adapter and semantic rules.
- Supported reference types, slots and composition constraints.
- Application-specific policy metadata.
- Renderer or editor adapter references.
- Capability registration and lifecycle requirements.

Core validates and governs the contribution envelope and platform invariants. The contributing capability validates its domain semantics. Runtime consumers use supported contracts and exact immutable versions.

No untrusted application payload may provide executable code, arbitrary module paths, arbitrary HTML, unrestricted CSS or event handlers to a trusted renderer.

## 6. Shared capability versus application experience

The following distinction is mandatory:

- **Capability:** reusable service, rules, data contract, lifecycle and security mechanism. Owned by Core when generic.
- **Administration experience:** screens and workflows through which operators manage a capability. Composed by SMP.
- **Consumer experience:** screens and workflows through which an application uses a capability to deliver its product function. Composed by the consuming application.

For example, generic asset publication is a Core capability; SMP supplies the platform operator publication workspace; DruChi Studio consumes publication contracts for website content and website assets where applicable.

Do not move the engine into SMP because SMP is the management UI. Do not move it into DruChi Studio because Studio is the first visible consumer.

## 7. Persistence and security ownership

Core defines generic persistence contracts and lifecycle invariants. The owning capability declares the data it owns and the correct persistence boundary.

- Platform governance/catalogue/default data is persisted in the approved platform/SaaS management data boundary.
- Tenant application and website content data remains in its approved tenant/application boundary.
- Identity data remains isolated by the approved security boundary.
- Core abstractions do not justify merging stores or schemas.
- Applications cannot bypass capability contracts to read or mutate another capability's private tables.
- All owner, tenant, application and actor context must be trusted and validated server-side.

## 8. Package and dependency governance

Canonical source location must follow logical ownership:
- Core contracts and generic services: EAOS Core projects/modules.
- Shared frontend packages and generic engines: EAOS Core shared frontend packages.
- SMP pages and operator composition: SMP application package.
- DruChi Studio pages and website-development UX: DruChi Studio application package.
- Application-specific schemas/adapters: owning application/capability package, registered through Core contracts.

Core packages must not import application packages. Applications may import Core public packages. Application-to-application imports are prohibited unless a separately governed public integration contract explicitly permits them.

A repository audit must identify existing misplacements. Existing location is not an architectural exception.

## 9. Conformance checklist

A Core capability is conformant only when:
- Its public contract is application-neutral.
- It contains no consuming-application business logic.
- It has explicit extension points for domain-specific behaviour.
- It does not depend on SMP or DruChi Studio.
- Its persistence and identity boundary are documented.
- It is independently testable.
- It is consumed through public contracts.
- Its lifecycle, security and compatibility invariants are tested.

A consumer is conformant only when:
- It consumes the canonical Core capability.
- It does not fork or duplicate the capability.
- Its private workflow remains in its application boundary.
- It does not access another capability's private data.
- It supplies application-specific policy and semantics through supported contracts.

## 10. Relationship to other governance

This document is subordinate to and must be read with:
- `EAOS-CORE-SMP-DRUCHI-STUDIO-ARCHITECTURE-GOVERNANCE.md` — controlling responsibility and dependency decision.
- `EAOS-APPLICATION-BOUNDARIES-AND-CONSUMPTION-CONTRACTS.md` — application responsibilities and consumption rules.
- Existing authentication, asset catalogue, Admin Experience, website development, plugin and repository governance documents, provided they do not contradict the controlling architecture baseline.

Where a specialised document describes a capability in detail, retain its detailed invariants and update only the ownership language necessary to align it with this baseline.
