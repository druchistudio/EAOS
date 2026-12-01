# EAOS Detailed Technical Specifications — Owner Approval Record

**Approval date:** 21 November 2026  
**Repository:** New repository; not initialized  
**Implementation:** Not started and not authorized  
**Scope:** Detailed technical specification direction only

## 1. Owner approvals

The owner approved all ten specification groups:

| Group | Range | Decision | Status |
|---|---|---|---|
| Backend architecture and application foundation | DTS-001–009 | Approve | Approved |
| Tenant, identity and SMP | DTS-010–019 | Approve | Approved |
| Database and data architecture | DTS-020–029 | Approve | Approved |
| Synchronization and offline-first | DTS-030–039 | Approve | Approved |
| DruChi Elements and frontend | DTS-040–052 | Approve | Approved |
| DruChi Studio and metadata | DTS-053–067 | Approve | Approved |
| Plugin platform and extensibility | DTS-068–076 | Approve | Approved |
| Desktop and mobile | DTS-077–085 | Approve | Approved |
| Reporting, AI and integrations | DTS-086–095 | Approve | Approved |
| Marketplace, security and operations | DTS-096–108 | Approve | Approved |

**Result:** DTS-001 through DTS-108 are approved as technical directions for detailed specification work. This approval does not mean that the detailed specifications have been written, technically validated, or approved for implementation.

## 2. Additional owner direction: TanStack Table

The owner requested that TanStack Table be used alongside shadcn/ui for advanced table features.

**DTS-109 — Advanced Data Table Architecture**

**Status:** Approved direction; detailed specification pending.

- DruChi Elements owns and exports the stable public `DataTable` API and its public types.
- Developers in SMP, DruChi Studio, tenant applications and first-party plugins consume DruChi Elements `DataTable`; they do not build application tables directly against shadcn/ui or TanStack Table.
- TanStack Table is the initial headless table engine for advanced table state and row-model capabilities.
- shadcn/ui and Radix primitives may provide presentation primitives; they do not define the application-facing API.
- TanStack Virtual is optional and must be justified by performance testing.
- Application code consumes DruChi Elements APIs and must not couple directly to TanStack Table or shadcn/ui.
- Server-side filtering, sorting, pagination and authorization contracts must be designed explicitly; unbounded datasets must not be loaded into the browser by default.
- Foundation replacement remains possible through the DruChi Elements boundary, but requires compatibility and regression testing.

The owner further clarified that DTS-109 must be delivered through DruChi Elements' own developer-facing `DataTable` API. An illustrative API shape and the required contract topics are recorded in `specifications/clients/DRUCHI-ELEMENTS-TECHNICAL-DESIGN.md`; exact props and types remain subject to the detailed DTS-109 specification review.

DTS-109 supplements the previously approved TECH-022 DruChi Elements decision and DTS-040–052 frontend direction.

## 3. Approval boundaries

The approvals authorize preparation and review of detailed technical documents. They do not authorize:
- Repository initialization or creation.
- Directory scaffolding or project/solution generation.
- Dependency installation or package manifests/lockfiles.
- Database creation, migrations or seed data.
- API, UI, plugin, runtime, desktop or mobile implementation.
- CI/CD configuration or deployment.

All such work remains gated by a later explicit owner authorization.

## 4. Current state

- DEC-001–DEC-018: Approved.
- REPO-001–REPO-024: Approved.
- TECH-001–TECH-022: Approved.
- DTS-001–DTS-108: Approved for detailed specification preparation and review.
- DTS-109: Approved technology direction; detailed specification pending.
- Repository: Not initialized.
- Implementation: Not started.
