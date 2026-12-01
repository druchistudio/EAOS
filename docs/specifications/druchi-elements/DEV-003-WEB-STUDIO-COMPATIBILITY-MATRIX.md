# DEV-003 — Web Studio Downstream Compatibility Matrix

**Version:** 0.2  
**Status:** Draft; part of EAOS-DEV-003 specification package only  
**Source:** Owner-approved EAOS Web Studio Complete Architecture Plan v0.2 and Owner Approval Register v0.1 (26 November 2026)

## 1. Purpose and boundary

This matrix translates only the Web Studio requirements that DruChi Elements must satisfy as a downstream component foundation. It does not transfer ownership of Web Studio subsystems into DEV-003. DruChi Elements owns stable React component APIs and design-token consumption. Web Studio owns its registries, catalog discovery, composition models, visual builder, page schema, renderer, content workflows and publishing.

## 2. Traceability matrix

| Approved Web Studio decision/architecture requirement | DruChi Elements responsibility in DEV-003 | Governing DTS | Explicitly not included in DEV-003 |
|---|---|---|---|
| WS-DEC-001 conceptual Element → Block → Section → Page → Website hierarchy | Define only the atomic public component identity/API boundary; do not assume composition semantics | DTS-177 | Block/Section/Page/Website object models, persistence and authoring |
| WS-DEC-002 five independent but connected libraries; owner qualification | Supply stable component export and descriptive metadata that a future Element Registry can reference | DTS-177, DTS-178, DTS-186 | Element Registry and all other Web Studio libraries; Block/Section/Page creation/grouping investigation |
| Web Studio Element Registry maps trusted catalog entries to DruChi Elements exports | Stable ID, public export identifier, API version, typed props/variants/defaults and compatibility metadata | DTS-177, DTS-178 | Registry storage, discovery UI, catalog lifecycle and renderer mapping implementation |
| Component compatibility includes version and minimum renderer compatibility | Publish component API version and minimum compatible token-contract version; document supported contexts and props | DTS-177, DTS-179, DTS-186 | Web Studio renderer compatibility engine |
| Web Studio uses EAOS-owned design tokens and CMS theme context | Explicit context-aware token consumption; CMS-compatible components declare context support and required tokens | DTS-179, DTS-180 | Theme persistence/API changes, CMS renderer orchestration and publish workflow |
| Approved responsive defaults: `<640`, `640–1024`, `1025–1365`, `>=1366` px | Document component responsive behavior and test at these ranges where applicable | DTS-181, DTS-186 | Web Studio responsive layout/composition engine |
| JSON-first AI generation and trusted component configuration | Ensure public components can be selected by stable identifier and configured with typed, bounded properties | DTS-177, DTS-178 | AI prompt orchestration, JSON generation/repair and draft insertion |
| Generated React source is a deferred fallback | No component source generation or execution; keep metadata declarative and non-executable | DTS-177, DTS-178 | Generated source, isolated build/preview and approval pipeline |
| WCAG 2.2 AA and mandatory quality gates | Component-level semantics, keyboard/focus, contrast, responsive and accessibility tests | DTS-181, DTS-186 | Whole-site Web Studio audit/operations pipeline beyond component tests |

## 3. Minimum component compatibility record

For every component included in the approved DEV-003 slice, record the following where applicable:

- Stable DruChi Elements component ID.
- Public export identifier and documented import path.
- Component/API version.
- Public props, variants, sizes, safe defaults and callback semantics.
- Typed property metadata, with bounded values and no executable content.
- Supported theme contexts (`Admin`, `CMS`, or both).
- Required semantic/component token keys and minimum compatible token-dictionary version.
- Responsive behavior descriptor and known constraints.
- Accessibility semantics, keyboard/focus behavior and known limitations.
- Introduced/deprecated version and breaking-change/migration status.

The Web Studio catalog may add catalog-owned metadata (industry, category, composition compatibility, renderer support, lifecycle and ownership). Those fields are not redefined by this matrix.

## 4. WS-DEC-002 Block/Section/Page investigation — mandatory future gate

Before future detailed Block, Section and Page contracts are frozen, Web Studio planning must investigate and document:

1. Block creation, configuration, grouping and reuse.
2. Section creation and grouping/ordering of Blocks.
3. Page creation and grouping/ordering of Sections.
4. Nesting, shared instances, references, copies and page-specific instances.
5. Stable identity, ownership, ordering, versioning, lifecycle, validation and publishing state.
6. Differences among visual-builder creation, AI-assisted creation and Simple Content Editor updates.
7. Mapping to existing EAOS page/content persistence and tenancy boundaries without duplicate subsystems.
8. Object relationship model, workflows, invariants and proposed contracts.

This investigation is a Web Studio specification/implementation-planning responsibility. It is not a prerequisite for independent DruChi Elements component API, adapter, token or accessibility work unless repository inspection reveals a concrete dependency. Any such dependency must be recorded and escalated; no composition model is to be guessed in DEV-003.

## 5. Compatibility validation checklist

- [ ] Public export resolves through DruChi Elements only.
- [ ] Consumer code does not import shadcn/ui, Radix or adapter internals.
- [ ] Component metadata is typed, bounded and non-executable.
- [ ] API and token compatibility versions are declared.
- [ ] Required token keys and Admin/CMS context support are explicit.
- [ ] Responsive behavior is documented and checked at applicable approved breakpoint ranges.
- [ ] Accessibility and keyboard/focus behavior are documented and tested.
- [ ] Component remains usable at all eight typography options, including `xxxl=1.6`.
- [ ] No Web Studio registry, composition, renderer, persistence or authoring code is included in DEV-003.
