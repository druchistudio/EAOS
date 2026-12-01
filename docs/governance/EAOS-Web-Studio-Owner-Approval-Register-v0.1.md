# EAOS Web Studio — Owner Approval Register

**Register ID:** EAOS-WS-APPROVAL-001  
**Version:** 0.1  
**Approval date:** 26 November 2026  
**Related architecture:** `EAOS-Web-Studio-Complete-Architecture-Plan-v0.2.md`  
**Product surface:** DruChi Studio → Web Studio  
**Platform:** EAOS  
**Status:** OWNER APPROVED — IMPLEMENTATION NOT AUTHORIZED

## 1. Approval statement

On 26 November 2026, the owner explicitly approved all 18 recommended
decisions in the consolidated Web Studio approval request, subject to the
existing finalized EAOS architecture constraints and the deferred
specification boundaries.

The owner supplied one qualification:

> In WS-DEC-002. While implementing need to analyse how Block, Section, Page
> are created and grouped.

This qualification is incorporated as a mandatory investigation requirement
under WS-DEC-002 and is also reflected in WS-DEC-001's conceptual hierarchy.
It does not revoke the approval of the five connected libraries or the
conceptual Element → Block → Section → Page → Website terminology.

## 2. Decision register

| Decision ID | Approved option | Approved decision | Status | Qualification / boundary |
|---|---|---|---|---|
| WS-DEC-001 | A | Element → Block → Section → Page → Website | Approved | Conceptual hierarchy only; detailed object creation/grouping mechanics remain subject to the WS-DEC-002 qualification. |
| WS-DEC-002 | B | Five independent but connected libraries | Approved with owner qualification | During implementation planning, analyse how Blocks, Sections and Pages are created and grouped. Document relationships, creation workflows, reuse/nesting, ordering, identity, versioning, ownership and lifecycle before freezing detailed contracts. This does not reduce or merge the five approved library capabilities. |
| WS-DEC-003 | D | Hybrid rendering: SSG + SSR + client-side hydration | Approved | Concrete host integration and operational details are deferred; must fit the approved EAOS host/deployment architecture. |
| WS-DEC-004 | A | Platform/global, industry and tenant catalog ownership | Approved | Physical database placement follows existing EAOS tenancy and data boundaries. |
| WS-DEC-005 | A | Dedicated Design Composition Library as the fifth connected library | Approved | Logical capability/catalog only; not a separate service or component library. |
| WS-DEC-006 | All ten | Approve all ten composition pattern families as catalog families | Approved | Catalog families are reusable structural patterns, not ten fixed templates. |
| WS-DEC-007 | All eight | Approve all eight initial industry profiles; prioritize first six for curated showcase | Approved | Education, retail/grocery, hospitality, distributor/stockist, manufacturing, corporate/professional services, SaaS/technology, non-profit/community. |
| WS-DEC-008 | Mandatory gates | Structural differentiation and duplicate-composition review rules | Approved | Colour, typography, imagery or copy changes alone do not constitute a distinct composition. |
| WS-DEC-009 | Controlled flexibility | Controlled composition customization, reuse and tenant derivatives | Approved | Schema-bounded variants; no arbitrary CSS or unconstrained layout scripting. |
| WS-DEC-010 | A | Structured rich-text/content-run schema | Approved | Typed, validated style/interaction references; no arbitrary HTML or executable content. |
| WS-DEC-011 | Mandatory | Simple Content Editor as a first-class module | Approved | Shares canonical content records, revisions and publishing pipeline with visual builder. |
| WS-DEC-012 | A | Four shared breakpoint defaults: <640, 640–1024, 1025–1365, ≥1366 px | Approved | Platform defaults; controlled overrides and component-specific behavior are specified later. |
| WS-DEC-013 | Baseline V1 | SEO, localization and internationalization baseline in V1 | Approved | Advanced analytics and exact publishing integrations are deferred. |
| WS-DEC-014 | B | JSON-first AI generation; generated React source deferred to later isolated phase | Approved | No untrusted generated source executes in the main renderer. |
| WS-DEC-015 | Hybrid discovery | Provider abstraction plus exact/tag/category/keyword and optional semantic retrieval | Approved | No vector database or new database technology is selected; authorization remains independent of retrieval. |
| WS-DEC-016 | Core V1 | Core content operations in V1; advanced scheduling/expiry later | Approved | Draft, preview, revisions, restore, role permissions, audit and media reuse are baseline. |
| WS-DEC-017 | Mandatory gates | WCAG 2.2 AA and mandatory quality gates | Approved | Automated validation plus human review; security and required publication gates are pass/fail. |
| WS-DEC-018 | 13-phase roadmap | Approve harmonized roadmap, phases 0–12 | Approved | Roadmap is sequencing guidance only; no implementation task or phase execution is authorized. |


## 3. Mandatory WS-DEC-002 investigation

Before detailed Block, Section and Page contracts are frozen, the
implementation planning/specification work must analyse and document:

1. How a Block is created, configured, grouped and reused.
2. How Sections are created and how they group Blocks.
3. How Pages are created and how they group/order Sections.
4. Whether nesting, shared instances, references, copies or page-specific
   instances are supported, and the implications of each.
5. How object identity, ownership, ordering, versioning, lifecycle,
   validation and publishing state are represented.
6. How visual-builder creation differs from AI-assisted creation and
   Simple Content Editor content updates.
7. How these concepts map to existing EAOS page/content persistence and
   tenancy boundaries without introducing a duplicate subsystem.

The analysis must result in a documented object relationship model,
creation/grouping workflows, key invariants and proposed contracts. These
must be checked against the approved EAOS architecture before the relevant
implementation task is submitted for owner approval.

**Important:** The analysis is a required design/specification activity. It
does not authorize implementation now, and it does not predetermine physical
tables, APIs or repository file locations.

## 4. Deferred specification boundaries

The following are intentionally deferred and are not outstanding
architecture approvals:

- Physical database tables, indexes, migrations and storage placement.
- Exact API routes, DTOs, validation and authorization contracts.
- Detailed schemas for every element, block, section, archetype and
  composition profile.
- Concrete hybrid rendering host integration, caching and regeneration.
- AI provider/model, prompts, quotas and evaluation datasets.
- Search indexing and any semantic/vector infrastructure.
- Media transformations, CDN and storage implementation.
- Exact security policy names, permission matrices and sandbox settings.
- Publishing state transitions, role matrix, scheduling and rollback.
- Component-specific responsive rules and detailed test commands.

These details must be specified and reviewed before the affected
implementation tasks are authorized. They must remain consistent with the
approved EAOS architecture.

## 5. Existing EAOS constraints preserved

This approval does not change:

- ASP.NET Core / .NET 10 backend.
- React + TypeScript frontend.
- Tauri 2 desktop shell and Tauri 2 with Capacitor mobile shell.
- Existing EAOS modular-monolith and repository boundaries.
- DruChi Studio as the Studio product surface.
- DruChi Elements as the shared React component foundation.
- Existing EAOS database, tenant/product and media boundaries.
- Separate Admin and CMS Theme Designer contexts.
- The prohibition on application consumers importing shadcn/ui directly.
- The prohibition on untrusted page JSON or AI-generated source executing
  in the main renderer.
- The requirement that Web Studio capabilities remain logical modules
  unless a separate deployment boundary is explicitly approved.

## 6. Approval does not authorize implementation

The owner approval:

- Approves the Web Studio architectural direction and the 18 decisions
  listed in this register.
- Does not amend, replace or reopen the finalized EAOS architecture.
- Does not approve physical database schemas, API contracts or unreviewed
  subsystem specifications.
- Does not authorize repository changes, code generation, implementation
  tasks or execution of the roadmap.
- Does not automatically authorize EAOS-DEV-003 or any other existing EAOS
  development task.

Any implementation requires a separately specified and explicitly approved
task, including its exact scope, dependencies, file manifest, contracts,
acceptance criteria and verification requirements.

## 7. Decision reopening policy

The consolidated Web Studio architecture decision round is closed. Do not
reopen an approved decision merely to revisit a preference or repeat an
approval round. Reopening is appropriate only when:

1. A material conflict with the finalized EAOS architecture is discovered.
2. A deferred specification exposes a constraint that makes an approved
   decision infeasible or unsafe.
3. The owner explicitly requests a change.

Any such change must be recorded as a new, traceable decision with its
rationale and impact.

## 8. Approval evidence

**Owner instruction received:** 26 November 2026.

> EAOS Web Studio owner approval response:
> I approve all 18 recommended decisions subject to the existing EAOS
> architecture constraints and deferred specification boundaries.
> Exceptions:
> In WS-DEC-002. While implementing need to analyse how Block, Section,
> Page are created and grouped.
> Please consolidate the approved decisions into the revised architecture
> document and approval register. Do not start implementation.

**Recorded outcome:** All 18 decisions approved; WS-DEC-002 qualification
incorporated; implementation not authorized.
