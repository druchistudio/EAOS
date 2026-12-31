# EAOS Application Boundaries and Core Capability Consumption Contracts

**Document ID:** EAOS-ARCH-APP-BOUNDARY-003  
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

This document defines how SMP and DruChi Studio are composed as separate applications that consume EAOS Core capabilities. It makes clear which application owns each user experience, which platform functionality it consumes, and which dependencies are prohibited.

The applications are not two names for the same application, nor are they modules inside one application's private implementation. They are distinct application boundaries over shared EAOS Core functionality.

## 2. SaaS Management Platform (SMP)

### 2.1 Purpose

SMP is the dedicated platform administration application for authorised EAOS employees/operators. It provides the management experience for platform capabilities and platform-level configuration.

SMP is an application consumer and composition surface. It is not the owner of generic Core capability implementations.

### 2.2 SMP responsibilities

SMP owns:
- Its application entry point, routes, navigation and application shell composition.
- Operator-facing page composition, layouts, dialogs, tables, forms and previews.
- Platform operator workflows and user journeys.
- Application-specific presentation and interaction decisions.
- SMP-specific configuration and composition adapters.
- SMP operator identity population, identity-store binding and SMP-specific authorization policy within its independent security boundary.
- Calling Core services and presenting their outcomes.
- Application-level integration tests for SMP composition and operator workflows.

SMP consumes from Core:
- Shared authentication UI and authentication functions.
- Identity/session/token abstractions and trusted context contracts.
- Generic authorization mechanisms.
- Generic catalogue and asset management services/contracts.
- JSON draft editing and validation contracts.
- Version history and immutable version management.
- Publication, retirement and dependency-safety capabilities.
- Application defaults and availability policy capabilities.
- Shared UIRenderer, ListViewEngine, form and other shared UI/engine capabilities.
- Shared theme, typography and design-system capabilities.

### 2.3 SMP must not own or duplicate

SMP must not:
- Contain a private implementation of generic catalogue lifecycle or asset versioning.
- Maintain a second JSON draft/version/publication engine.
- Reimplement generic schema validation, reference validation or publication safety.
- Define a separate platform defaults engine or store.
- Own a private copy of shared login UI/functions.
- Turn application-specific SMP routes or navigation into Core dependencies.
- Embed DruChi Studio website-development business logic.
- Read or mutate another capability's private tables directly.

### 2.4 SMP identity

SMP operator identity is independent from tenant application identity. Core supplies the shared authentication implementation and reusable identity mechanisms. SMP supplies its own identity boundary configuration, user store and authorization policy. A successful SMP login does not grant access to a tenant application and does not create a tenant identity.

## 3. DruChi Studio application

### 3.1 Purpose

DruChi Studio is the dedicated Web Studio application for website development. It exists as a distinct application experience over the website-development capabilities provided by EAOS Core.

### 3.2 DruChi Studio responsibilities

DruChi Studio owns:
- Studio application entry point, routes, navigation and shell composition.
- Website-development workspace and application UX.
- Visual website builder and visual composition interactions.
- Website page and website content authoring experiences.
- Website-specific Element, Block, Section, Page Template and Website Template composition UX.
- Industry-specific website-development selection and authoring experiences.
- Website-specific simple content editor for non-designer users.
- Website preview, page/site workflow composition and website runtime integration.
- Studio-specific application settings and integration adapters where not platform defaults.
- Website-development application tests.

DruChi Studio consumes from Core:
- Website-development platform services and contracts.
- Generic content, composition, revision and publication mechanisms where applicable.
- Generic asset/catalogue contracts and published immutable asset resolution.
- Schema/contract validation and reference/dependency validation.
- Application defaults and effective platform policy.
- Shared authentication UI/functions and applicable identity/session contracts.
- Shared UI, UIRenderer, ListViewEngine, form, typography, theme and design-system capabilities.
- Shared media and other platform capabilities through their public contracts.

### 3.3 DruChi Studio must not own or duplicate

DruChi Studio must not:
- Own platform-wide catalogue management screens or generic catalogue persistence/lifecycle services.
- Own the generic JSON draft editor engine, version history engine or publication lifecycle engine.
- Own platform application defaults or their generic resolution/persistence capability.
- Own SMP operator identity or platform employee administration.
- Keep a private SMP login implementation.
- Depend on SMP-private pages, services, route components, persistence or data models.
- Implement a parallel catalogue, version, publication, authentication or list-rendering engine.
- Embed platform-wide management screens in the Studio application merely because they were historically implemented there.

Studio may have website-specific authoring and publication user experiences, but these must consume Core mechanisms and must not fork generic platform governance. A website content publishing workflow is not the same thing as owning the generic platform asset publication engine.

### 3.4 Website capability versus Studio application

The following are deliberately distinct:

| Platform capability in Core | Studio application experience |
|---|---|
| Generic website composition/content contracts | Website builder workspace |
| Generic governed asset and composition model | Element/Block/Section/Template selection and editing UX |
| Generic content revision and publication mechanisms | Website page/content authoring workflow |
| Generic schema-driven editor/form capability | Studio content editor screens |
| Shared deterministic renderer and runtime contracts | Website preview and application integration |
| Generic platform defaults and policy | Studio consumption of effective website settings |

Core must provide the reusable mechanism. Studio provides the dedicated application experience. Neither side should absorb the other's responsibility.

## 4. Authentication consumption by both applications

Both applications consume the same canonical Core authentication UI and reusable functions.

Application composition supplies:
- The identity boundary identifier/context.
- The appropriate authentication API endpoint/client configuration.
- Application-specific branding or presentation options supported by the shared component.
- Post-authentication application route/continuation policy.
- The relevant authorization policy and permission-to-feature mapping.

Core supplies:
- Canonical shared login UI and components.
- Reusable authentication functions and session integration.
- Secure token/session handling abstractions.
- Shared error, loading and authentication-state contracts.
- Security-safe defaults and accessibility.

The shared component must not silently decide that SMP and tenant application identities are interchangeable. It must not select a fallback identity store. Backend services remain authoritative.

## 5. Platform management capability consumption

Generic platform catalogue, JSON draft editing, version history, publication and application defaults are managed through SMP, using Core-owned services and contracts.

The expected separation is:

1. Core defines and implements the generic capability.
2. Core exposes supported service/API/client contracts.
3. SMP composes the operator-facing management workspace.
4. The authorised operator interacts with the SMP workspace.
5. SMP invokes Core-backed operations.
6. Core enforces validation, ownership, lifecycle, concurrency, publication and audit invariants.
7. Consumer applications resolve and consume only the appropriate published/effective results through supported contracts.

DruChi Studio may consume the published catalogue, effective application defaults and runtime contracts. It must not become the second platform administration surface for the same generic capability.

## 6. Cross-application integration rules

- SMP and DruChi Studio communicate through supported platform APIs/contracts where communication is required.
- No direct import of another application's private source modules.
- No direct access to another application's private persistence tables.
- No sharing of private application state, sessions or tokens.
- No application-to-application authentication inheritance.
- No implicit dependency on another application's deployment lifecycle.
- Shared functionality must be extracted to Core rather than imported from the first application that implemented it.
- API consumers must use versioned, documented contracts and respect authorization, owner scope and concurrency rules.

## 7. Navigation and screen placement

Navigation is an application experience concern.

- SMP navigation contains platform administration capabilities, such as generic catalogue management, platform defaults, platform settings and operator administration.
- DruChi Studio navigation contains website-development capabilities, such as website workspace, visual builder, content editor and website composition libraries.
- Generic Core capabilities do not own either application's navigation.
- A platform capability's management screen belongs in SMP, not in DruChi Studio.
- A website-development screen belongs in DruChi Studio, not in SMP merely because the underlying capability is platform-owned.
- Shared shell components may be used by both applications, but application route trees and menu composition remain separate.

The exact menu labels and grouping may evolve without changing capability ownership.

## 8. Current repository implications and migration direction

Existing source placement may not yet match this architecture. Historical placement must not be treated as an approved ownership decision.

The repository should be progressively aligned as follows:

| Existing or observed concern | Canonical target |
|---|---|
| SMP sign-in UI/functions located in DruChi Studio source | EAOS Core shared identity/authentication package |
| Generic Admin Experience catalogue screens/workflows located in DruChi Studio | Core-owned generic capability plus SMP-owned operator screen composition |
| Generic catalogue/version/publication services | EAOS Core platform capability |
| Application defaults capability | EAOS Core; operator UI composed in SMP |
| Studio website builder/content authoring UX | DruChi Studio application |
| Generic UIRenderer | EAOS Core shared UI |
| Generic ListViewEngine | EAOS Core shared engine; consumed by SMP and Studio |
| Application route/navigation registration | Each owning application |

This table is a target ownership map, not a claim that all moves have already been implemented. Each migration must inspect current dependencies, preserve contracts and data, add tests, and report implementation evidence.

## 9. Implementation sequencing and safety

A boundary correction should follow this order:

1. Identify the canonical Core capability and its public contracts.
2. Inventory all current implementations, callers, persistence and tests.
3. Separate generic mechanism from application-specific UI/workflow composition.
4. Establish or reuse Core public contracts without creating a parallel framework.
5. Move/extract generic implementation into Core while preserving required behaviour and data.
6. Make SMP consume the Core capability and compose its management UI.
7. Make DruChi Studio consume the Core capability required for website development.
8. Remove obsolete duplicated or misplaced implementations after all consumers are migrated.
9. Add dependency-boundary tests that prevent regression.
10. Run relevant typechecks, unit/integration tests, builds and CI.
11. Update current-state and implementation registers with evidence.

Do not perform superficial file moves that leave application-specific logic in Core or generic logic privately owned by an application.

## 10. Required architecture tests

The implementation should include automated checks for:
- Core has no project/package dependency on SMP or DruChi Studio.
- SMP has no dependency on DruChi Studio private packages.
- DruChi Studio has no dependency on SMP private packages.
- Shared authentication UI/functions are imported from the canonical Core package by both applications.
- No duplicate authentication component or generic catalogue lifecycle implementation remains in an application.
- Generic Admin Experience management is exposed through SMP composition.
- DruChi Studio navigation and routes do not contain platform-wide SMP management screens.
- Both applications use the canonical shared UIRenderer and ListViewEngine where applicable.
- Identity stores and token/session boundaries remain isolated.
- Application-specific business logic is not present in Core generic services.

## 11. Conformance and documentation

A work package must not be declared architecture-complete solely because it builds. It must show boundary conformance, tests and current repository evidence.

This document must be read with:
- `EAOS-CORE-SMP-DRUCHI-STUDIO-ARCHITECTURE-GOVERNANCE.md`
- `EAOS-CORE-PLATFORM-CAPABILITIES-AND-OWNERSHIP.md`

Specialised authentication, Admin Experience, catalogue, website-development and repository documents remain in force where consistent with these three architecture governance documents.
