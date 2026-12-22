# DruChi Studio Stage 1 — Current-State Assessment

**Document ID:** DCS-STAGE1-BASELINE-001  
**Branch:** `EAOS-DruChi-Studio-Stage-1`  
**Assessment date:** 2026-12-22  
**Status:** Repository inspection completed; implementation baseline only. No runtime or test execution is claimed by this report.

## 1. Executive finding

The repository already contains a functioning DruChi Studio administration/workbench foundation. It does **not yet demonstrate the complete Web Studio product capability** described by `DRUCHI-STUDIO-SPECIFICATION.md`.

The existing application should be extended in place. Stage 1 must not create a second Studio frontend, a parallel form/list engine, or a second design-token/theme system.

The requested Stage 1 branch already existed at assessment time and was the newest branch head inspected. No additional branch was created.

## 2. Existing assets confirmed in the repository

### 2.1 Frontend application

The existing application is `src/clients/web/druchi-studio`, a React + TypeScript + Vite workspace package named `@eaos/druchi-studio`.

Existing capabilities visible in the repository include:

- Admin application shell and navigation.
- SMP sign-in/session handling and application configuration.
- Platform workbench and metadata authoring workspace.
- Plugin registry and plugin installation consoles.
- DruChi Elements integration and component previews.
- Theme Builder and admin Visual Treatment screens.
- Admin experience templates, themes, publication and audit screens.
- Frontend tests covering these existing capabilities.

The existing route labelled **Visual Studio** currently renders `StudioTreatmentScreen`. It is not evidence of a complete public-website visual builder.

### 2.2 Shared capabilities to reuse

The repository contains shared packages and modules for:

- `@eaos/ui`
- `@eaos/entity-workspace`
- `@eaos/design-tokens`
- Shared frontend API client and identity UI kit
- Server-side metadata authoring and Form/List authoring contracts
- Existing admin theme/treatment infrastructure

The current Studio specification and governance explicitly protect the existing EAOS Form and Navigation List View engines. Their source, behavior, APIs and contracts are out of scope for Studio-specific changes.

### 2.3 Backend baseline

The current backend includes `EAOS.Host`, `EAOS.Contracts`, `EAOS.Infrastructure`, `EAOS.Metadata`, module and plugin platform projects, and SaaS Management projects.

The inspected Host project references the EAOS contracts/infrastructure/platform projects and GST plugin. Its current platform-authoring code concerns metadata/plugin authoring. No dedicated website/page/content/revision/publication backend module was found in the inspected source tree.

This finding means the website domain and persistence boundary still need to be established. It does not imply that the existing platform authoring subsystem should be repurposed as website content storage.

## 3. Gap assessment against the product specification

| Capability | Repository evidence | Assessment |
|---|---|---|
| Studio admin shell and navigation | Existing Studio React app and AdminLayout | Existing foundation |
| Theme and admin visual treatment | Theme Builder, StudioTreatmentScreen and shared treatment package | Existing admin/design-system capability; not yet proof of public website treatment catalog |
| Website and page domain | No dedicated website/page/content module found in inspected source tree | Stage 1 foundation required |
| Website template and composition catalog | No dedicated website template/section/block domain found in inspected source tree | Stage 1 foundation required |
| Public website renderer | No dedicated renderer route/module found in inspected Studio source paths | Required in subsequent implementation |
| Visual Website Builder | Existing Visual Studio route is treatment-oriented | Product builder remains to be implemented |
| Simple Content Editor | Existing generic authoring and Form/List capabilities exist, but no website section content workflow was found | Integrate through existing contracts; do not create engines |
| Canonical content, revisions and publication | Admin Experience publication exists; no website content revision/publishing domain was found | Website-specific lifecycle required |
| Public/private media integration | Shared media architecture is a requirement; no Studio website media integration was confirmed in this inspection | Reuse shared EAOS Media Service; verify its actual contracts before integration |
| Interaction Preset Library | No dedicated Studio website interaction-preset domain was found in inspected Studio paths | Governed declarative catalog required |
| Tenant authorization | Existing EAOS identity/authorization foundations | Reuse; define Studio resource permissions |

## 4. Architecture direction for Stage 1

The next implementation increment should establish a **DruChi Studio-owned website domain boundary** inside the approved EAOS modular-monolith architecture.

The boundary should own website-specific concepts such as:

- Website identity and settings
- Page identity, hierarchy, slug and status
- Section/content schema definitions and content instances
- Template, block and section references
- Versioned website content revisions
- Draft and published snapshots
- Visual Treatment and Interaction Preset references

It must consume EAOS identity, tenant context, authorization, media, design-token and shared UI capabilities through their supported contracts.

Do not place website content tables in SMP/control-plane storage. Website content belongs to the tenant/application business database under a Studio-owned schema or other separately approved product-owned persistence boundary. Do not introduce cross-plugin table access.

**Project placement is an approval point:** the repository has no clearly established dedicated DruChi Studio backend project. Before adding one or placing Studio domain code inside `EAOS.Host`, confirm the intended module/project boundary. The assessment recommends a Studio-owned module/project referenced by the modular-monolith host, rather than adding website business logic to generic Host PlatformFoundation.

## 5. Non-negotiable implementation constraints

1. Continue on `EAOS-DruChi-Studio-Stage-1`; do not create sub-phase branches.
2. Extend the existing `@eaos/druchi-studio` frontend.
3. Do not modify, fork, bypass or duplicate the shared EAOS Form or Navigation List View engines.
4. Do not modify EAOS Core/shared contracts or services for Studio-only requirements without separate owner approval.
5. Do not use SMP/control-plane persistence for tenant website content.
6. Keep website Visual Treatments separate from Interaction Presets.
7. Store declarative, validated configuration; do not execute arbitrary CSS, HTML or JavaScript from catalog entries.
8. Keep Visual Builder and Simple Content Editor on one canonical content/revision/publication model.
9. Treat the existing admin Theme Builder and admin treatment screens as reusable infrastructure where appropriate, not as a substitute for public website design capabilities.
10. Mark work as implemented, tested and owner-verified only when corresponding evidence exists.

## 6. Proposed next implementation increment

After approval of the project/persistence boundary in section 4, proceed with the minimum product foundation:

1. Add Studio-owned backend contracts for website, page, section, content schema, revision and publication identifiers.
2. Add tenant-scoped persistence interfaces and SQL implementation in the approved Studio-owned module.
3. Add contract validation and tests for identity, tenant ownership, slug uniqueness, page hierarchy and revision state transitions.
4. Add the first Studio website-management frontend route in the existing app, consuming the backend API.
5. Keep public rendering, full Visual Builder and Simple Content Editor as later increments built on these canonical contracts.

No database migration or runtime API is claimed as implemented by this assessment.

## 7. Owner decision required

**Decision DCS-S1-001 — Backend module boundary**

- **Option A (recommended):** Create a dedicated Studio-owned backend project/module (for example, `EAOS.DruChi.Studio`) and reference it from the existing modular-monolith Host. Keep its domain, persistence and APIs owned by Studio.
- **Option B:** Keep the Studio domain within the existing `EAOS.Host` project, but isolate it in a dedicated Studio namespace/module and Studio-owned tenant schema. This is a smaller project-structure change but increases Host ownership of product-specific code.

Both options must keep website content in the tenant/application database, not SMP/control-plane storage. Neither option authorizes changes to EAOS Core/shared engines.

**Recommended decision:** Option A, subject to owner approval.

## 8. Verification limits

This assessment is based on repository tree and source-file inspection on the named branch. It is not a local build, test run, API exercise, database migration test or UI walkthrough. Those checks must be performed after implementation in the development workspace.
