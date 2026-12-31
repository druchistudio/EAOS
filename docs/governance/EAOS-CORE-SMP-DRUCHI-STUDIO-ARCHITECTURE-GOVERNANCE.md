# EAOS Core, SMP and DruChi Studio — Architecture Governance

**Document ID:** EAOS-ARCH-CORE-SMP-STUDIO-001  
**Version:** 1.0  
**Status:** Owner-directed architectural baseline  
**Decision date:** 31 December 2026  
**Applies to:** EAOS Core, SaaS Management Platform (SMP), DruChi Studio, and all current and future EAOS applications  
**Authority:** This document records the owner's explicit architecture clarification and is the controlling baseline for the subject covered here.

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

## 1. Purpose and mandatory interpretation

This document establishes the authoritative responsibility and dependency model between:

1. **EAOS Core** — the generic enterprise application operating platform and owner of reusable platform capabilities.
2. **SaaS Management Platform (SMP)** — the platform administration application through which authorised platform operators manage and govern EAOS.
3. **DruChi Studio** — a dedicated application for website development, also referred to as Web Studio, which consumes EAOS Core website-development capabilities.

The central architectural decision is:

> Website development is an EAOS Core platform capability. DruChi Studio is the dedicated application experience that exposes and uses that capability. Generic platform governance and management capabilities are owned by EAOS Core and administered through SMP. Applications consume platform capabilities; they do not re-own or duplicate them.

This is not a choice between putting everything in SMP or everything in DruChi Studio. The reusable capability belongs to EAOS Core. SMP is the administrative application surface for platform-wide management. DruChi Studio is the application surface for website development.

All implementation, refactoring, repository organisation, API design, database ownership, authentication, UI composition and future governance must follow this separation.

## 2. Architecture decision

### 2.1 EAOS Core owns generic platform functionality

EAOS Core owns the reusable, application-neutral capabilities needed to operate and extend the EAOS platform. These include, but are not limited to:

- Authentication and identity infrastructure and shared authentication UI/functions.
- Shared authorization primitives, trusted execution context and session capabilities, while preserving distinct security boundaries and policies.
- Generic catalogue and asset management capabilities and contracts.
- Generic JSON definition/draft authoring and editing capabilities.
- Generic schema and contract validation orchestration.
- Generic version history and immutable version management.
- Generic submission, validation, publication, deprecation and retirement lifecycle capabilities.
- Generic publication safety, dependency/reference validation and lifecycle coordination.
- Application defaults, application-level policy and availability configuration capabilities.
- Shared UI primitives, shared presentation contracts and reusable engines, including the canonical UIRenderer and ListViewEngine.
- Website development platform capabilities, including the generic composition, authoring, content and rendering infrastructure required to support website development.

EAOS Core must remain generic. It must not contain application-specific business logic, product-specific workflows, DruChi Studio-specific policy, Commerce-specific accounting, Academy-specific school rules, or any other consuming application's private domain logic.

A capability is Core-owned because it is reusable platform functionality, not because it is used by a particular application or displayed in a particular application's screen.

### 2.2 SMP is the platform administration application

SMP is the dedicated application experience for authorised platform operators and employees to administer EAOS platform capabilities.

SMP consumes EAOS Core services, contracts, shared UI and engines. Its responsibilities include:

- Providing the operator-facing platform administration workspace.
- Managing generic platform catalogues and governed asset definitions through Core capabilities.
- Providing JSON definition/draft editing experiences using Core contracts and services.
- Presenting version history and lifecycle operations supplied by Core.
- Managing publication workflows through Core capabilities.
- Managing application defaults and platform-level availability/policy through Core.
- Managing platform employee/operator accounts and platform settings through the appropriate Core identity and administration capabilities.
- Composing the relevant management screens, navigation, dialogs, previews and operator workflows.

SMP may own application-specific composition, navigation, page layout and presentation decisions for its operator experience. It must not fork or privately reimplement the generic domain capability behind those screens.

The fact that an operator uses SMP to manage a capability does not make that capability SMP-owned. The underlying reusable functionality, contracts, rules and lifecycle services remain EAOS Core-owned.

### 2.3 DruChi Studio is the dedicated website development application

DruChi Studio is a separate application dedicated to website development. It consumes the website-development platform capabilities provided by EAOS Core.

DruChi Studio owns its application experience and website-development workflows, including the user-facing Web Studio workspace, such as:

- Website and site-project workspace.
- Visual website builder and visual composition experience.
- Website page and content authoring experience.
- Element, Block, Section, Page Template and Website Template composition and selection experiences.
- Industry-specific website composition choices and website-development workflows.
- Simple content-editor experience for non-designer business users.
- Website preview and website-specific runtime experiences.
- Website-specific application navigation and presentation.

These are application experiences and domain workflows. They must use the generic Core contracts, engines, catalogue/version/publication capabilities, identity and shared UI where those capabilities apply.

DruChi Studio must not become the owner of platform-wide catalogue management, generic JSON draft/version/publication infrastructure, application defaults, platform employee identity, or generic platform governance merely because its current repository happens to contain screens or code for them.

DruChi Studio must not duplicate a Core capability to avoid consuming its canonical implementation.

### 2.4 Relationship summary

| Concern | EAOS Core | SMP application | DruChi Studio application |
|---|---|---|---|
| Generic platform capability | Owns implementation, contracts, rules and lifecycle | Consumes and administers | Consumes where relevant |
| Authentication and shared login UI/functions | Owns reusable implementation | Uses it for SMP operator boundary | Uses shared capability for its own configured identity boundary |
| Identity data/security boundary | Provides reusable mechanisms; preserves boundary isolation | SMP has its own independent identity population/store and policy | Uses the applicable application/instance identity boundary; never inherits SMP identity |
| Generic catalogue management | Owns service, contract, persistence abstractions and lifecycle | Provides operator management UI | Consumes governed catalogue/runtime contracts; does not own platform catalogue management |
| JSON draft editing | Owns generic authoring capability/contracts | Provides operator-facing editing workspace | Uses applicable content-authoring capabilities; does not fork generic platform authoring |
| Version history | Owns generic version capability | Presents and administers history | Consumes relevant version contracts |
| Publication lifecycle | Owns generic lifecycle and safety mechanisms | Provides platform operator workflow | Uses relevant publication/content workflow contracts |
| Application defaults | Owns generic capability and contracts | Provides administration UI | Consumes effective configuration |
| Website development platform | Owns reusable platform capability | May administer platform-wide definitions/policies | Dedicated application experience and workflow |
| Website-specific UX | Supplies shared capabilities | Not the website-development application | Owns the application experience |
| Application-specific business logic | Must not own it | Owns only SMP-specific composition/workflows | Owns only website-development application workflows |

## 3. Dependency direction and composition

The required dependency direction is:

```text
                    EAOS Core
     (generic capabilities, contracts, shared UI,
      engines, identity mechanisms, lifecycle services)
                   /          \
                  /            \
        SMP Application     DruChi Studio Application
        (platform admin)    (website development)
```

Rules:

1. EAOS Core must not depend on SMP or DruChi Studio application projects.
2. SMP and DruChi Studio may depend on EAOS Core public contracts and supported capabilities.
3. DruChi Studio must not depend on SMP's private UI, private application services or private persistence implementation.
4. SMP must not depend on DruChi Studio's private UI, private application services or private persistence implementation.
5. Applications must not create competing implementations of an existing Core capability.
6. Cross-application communication must use explicit supported contracts/APIs, not direct access to another application's private tables or implementation types.
7. Core capabilities must receive application-specific configuration, policy and adapters through explicit contracts or composition. Core must not hard-code the consuming application's identity, navigation, domain rules or workflow.
8. A capability may be shared by both applications without forcing the applications to share identity stores, roles, sessions, authorization grants or tenant data.

## 4. Authentication and identity decision

All authentication functionality is centralised as an EAOS Core shared capability. This includes the shared authentication UI and reusable authentication functions. Applications must consume the shared implementation; they must not maintain independent copies of login components or authentication flows.

Centralising authentication functionality does **not** mean centralising all users into one global identity store.

Security boundaries remain independent:
- SMP operator/employee identity is separate from tenant application identities.
- Tenant application identity remains scoped to the applicable Application + Application Instance boundary.
- No automatic identity, credential, session, token, role, claim or permission sharing is permitted between SMP and tenant applications or between separate application instances.
- Core supplies reusable authentication mechanisms and shared UI/functions; each application boundary supplies its trusted configuration, identity-store binding and authorization policy.
- Authentication and authorization must be enforced by trusted backend services. Frontend route guards and visibility rules are supplementary only.

The existing detailed authentication governance remains applicable and must be read consistently with this central ownership decision. Any older statement that implies authentication UI or reusable authentication functionality belongs privately to SMP or DruChi Studio is superseded.

## 5. Generic catalogue and lifecycle decision

The generic platform catalogue capability belongs to EAOS Core. SMP is its platform management surface.

Core owns the generic contracts and reusable mechanisms for:
- Asset type registration and ownership.
- Catalogue identity and owner/scope metadata.
- Definition schemas and validation contracts.
- JSON draft authoring and canonicalisation.
- Version identity, immutable versions and concurrency.
- Reference/dependency validation and exact-version resolution.
- Lifecycle transitions and publication policy enforcement.
- Publication reservations and retirement safety.
- Audit and runtime resolution contracts.

SMP owns the operator-facing screens and workflow composition for managing those capabilities. It must not independently own the lifecycle engine or create a second catalogue model.

Application-specific asset semantics, schemas, validators and renderers are contributed by their owning capability/application through governed contracts. Core must not embed website-specific or other application-specific business semantics in the generic catalogue engine.

DruChi Studio consumes the appropriate published catalogue and runtime contracts for website development. It may provide website-specific authoring and composition UX, but it must not privately reimplement platform catalogue governance.

## 6. Website development decision

Website development is a first-class EAOS Core platform feature. The platform must provide reusable website-development capabilities that can be consumed by a dedicated application.

DruChi Studio is the dedicated application that demonstrates and delivers the website-development experience. This separation allows the platform capability to remain reusable and governed while the application provides the focused user experience.

The following distinctions are mandatory:
- Core owns reusable website-development infrastructure, generic contracts and shared platform mechanisms.
- DruChi Studio owns its dedicated website-development application experience and website-specific workflow composition.
- SMP owns platform-wide administration of generic catalogues, policies, defaults and governed definitions.
- A website-development feature does not become SMP-owned merely because it is a platform feature.
- A generic management engine does not become DruChi Studio-owned merely because Studio consumes it.
- Website-specific domain rules must not leak into generic Core services.

Website content editing and publication must retain the established server-side content workflow. The previously approved Studio governance that offline-first is not required for website content editing remains in force unless separately amended.

## 7. Shared UI and engines

Reusable UI and engines belong in the EAOS Core shared platform layer, not in either application's private folder.

- The canonical `UIRenderer` is a shared platform renderer for governed UI element manifests. Both applications may consume it through its public contract.
- The existing `ListViewEngine` remains the canonical list engine. It may be enhanced additively and backward-compatibly for new supported scenarios. Do not introduce a parallel SMP or Studio list engine.
- Shared form, identity, theme, typography, layout and other UI capabilities remain platform-owned when they are generic.
- Applications compose these capabilities and supply application-specific metadata, routes, policies and callbacks.
- Shared UI must not contain application-specific business logic or hard-coded application navigation.

No application may move a generic shared engine into its private folder or fork it for local convenience.

## 8. Data, persistence and security boundaries

Ownership of a UI screen does not determine database ownership. Data must be stored according to the platform capability and security boundary that owns it.

- Platform catalogue, platform defaults, platform operator administration and platform governance data belong to the approved SaaS management/control-plane persistence boundary.
- Tenant business data and application-instance identity data remain in the relevant tenant application database/security boundary.
- Website content data follows the approved tenant website/content ownership model and must not be moved into the SMP database merely because SMP manages platform catalogues.
- SMP identity data remains separate from tenant identity data.
- Core abstractions may be shared; persistence stores and security boundaries must not be accidentally merged.
- No application or plugin may query another capability's private tables to bypass its service/contract.
- Trusted application, tenant, instance, actor and owner context must be resolved and validated server-side.

Database and migration ownership must be documented per capability. A refactor must not silently relocate data, merge identity stores or change tenant isolation.

## 9. Repository and implementation placement rules

Repository folders and packages must reflect the logical ownership model:

- Generic Core contracts, services, shared UI, reusable engines and platform capabilities belong in EAOS Core/shared platform projects or packages.
- SMP operator-facing application composition belongs in the SMP application boundary.
- Website-development application composition and Studio-specific workflows belong in the DruChi Studio application boundary.
- Server-side generic platform capabilities belong in Core/platform modules, not in application-private modules.
- Application-specific validators, schemas, adapters and domain workflows remain with the owning application/capability and are registered through explicit contracts.
- A file's current location is not proof of correct ownership. Existing misplaced code must be assessed and moved to its canonical owner as part of governed refactoring.

Do not interpret a current package name or historical implementation as overriding this architecture.

## 10. Prohibited architecture

The following are explicit architecture violations:

1. Keeping the only authentication implementation inside DruChi Studio or SMP.
2. Creating separate login UI/function implementations for each application.
3. Putting application-specific business logic into EAOS Core.
4. Keeping generic catalogue, JSON draft, version history, publication or application-default capability privately owned by DruChi Studio.
5. Treating SMP as the owner of reusable platform capability implementations instead of the administration application that consumes them.
6. Treating DruChi Studio as the platform administration application.
7. Making DruChi Studio depend on SMP-private implementation details, or SMP depend on Studio-private implementation details.
8. Duplicating Core engines or introducing a parallel ListViewEngine, UIRenderer, authentication kit or catalogue lifecycle engine.
9. Merging SMP and tenant application identities or security stores for convenience.
10. Allowing generic Core modules to import application-specific modules or hard-code application identifiers, UI routes or product workflows.
11. Bypassing governed services/contracts through direct access to another capability's private persistence.
12. Treating a platform feature as application-specific merely because one application is its current primary consumer.

## 11. Change control and conflict resolution

This document is the controlling architecture baseline for EAOS Core, SMP and DruChi Studio responsibility boundaries.

If an existing architecture, governance, specification, implementation plan or source comment conflicts with this document:
1. Follow this document for ownership and dependency decisions.
2. Preserve any specialised security, data integrity, tenant isolation, accessibility and lifecycle safeguards that do not conflict.
3. Update the conflicting document through a traceable governance amendment; do not silently leave contradictory instructions.
4. Do not implement a conflicting design based on historical code location.
5. Escalate only a genuine unresolved architectural choice. Do not ask the owner to re-approve decisions already recorded here.

A change to these boundaries requires explicit owner approval and an update to this document and its companion documents.

## 12. Implementation conformance requirements

Before a work package is marked complete, its implementation must demonstrate:

- Each capability is located under its canonical owner.
- Core remains application-neutral.
- SMP consumes Core capabilities and provides platform administration UX.
- DruChi Studio consumes Core website-development and shared platform capabilities.
- Shared authentication UI/functions are canonical and consumed by both application boundaries.
- Identity stores, sessions, tokens and authorization policies remain isolated as required.
- Generic catalogue, authoring, versioning, publication and defaults are not duplicated in applications.
- Shared engines are reused; enhancements are additive and backward-compatible.
- No cross-application private dependency or persistence access exists.
- Tests cover both positive composition and prohibited dependency/ownership cases.
- Documentation and repository structure agree with the implemented architecture.

A documentation update alone does not prove implementation conformance. Implementation status must be reported separately as designed, implemented, tested and owner-verified.

## 13. Companion governance documents

This architecture is maintained as a coordinated set:

1. **This document — Architecture Governance:** controlling decision, responsibility model, dependency direction and non-negotiable rules.
2. **EAOS Core Platform Capabilities and Ownership:** detailed capability inventory and Core-versus-application ownership.
3. **EAOS Application Boundaries and Consumption Contracts:** detailed SMP and DruChi Studio application responsibilities, consumption patterns and prohibited dependencies.

Read all three together for full detail. This baseline takes precedence over older contradictory wording. Specialised documents remain authoritative for their detailed subject matter where consistent with this baseline.

## 14. Owner decision record

The following owner-directed decisions are recorded as approved:

- All authentication is moved to EAOS Core as shared UI and functionality; applications consume it.
- Generic catalogue management, JSON draft editing, version history, publication workflows and application defaults are EAOS Core functionality.
- Those platform capabilities are administered through the SMP application.
- DruChi Studio is a dedicated website-development application that consumes EAOS Core website-development capabilities.
- Website development is an EAOS Core platform feature.
- EAOS Core must remain generic and must not contain application-specific business logic.
- SMP and DruChi Studio remain separate application boundaries and must not own or duplicate each other's private implementation.

**Status:** Architecture decision recorded. Repository conformance and implementation work remain separate verification activities.
