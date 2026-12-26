# WP-3.0 — Blocks Library UX and Source-Grounded Catalogue Integration

**Status:** Implementation in progress  
**Branch:** EAOS-DruChi-Studio-Elements-Library  
**Scope:** Frontend Blocks Library, verified Element dependency metadata and first-class content form presentation

## 1. Objective

Turn the current illustrative Blocks screen into a governed Blocks Library experience aligned with the DruChi Studio Library Master Specification. Preserve the existing Admin Shell and use existing EAOS contracts; do not create a parallel registry or pretend sample records are published platform assets.

## 2. Required catalogue model

Every Block catalogue entry shown in this work package must expose, where known:

- Stable sample/canonical key, display name, description and category.
- Governed industry profile ID, variant key, variant label and variant kind (industry-specific, cross-industry, general-purpose).
- Intended use cases, audience and business goal.
- Content schema status and schema field descriptors.
- Composition/Element dependency summary, with exact references only when available.
- Responsive preview status and compatibility status.
- Lifecycle/readiness status that distinguishes illustrative samples from registry-backed assets.

For local sample records, mark identifiers as illustrative, versions as sample, schemas as illustrative/unregistered and dependencies as not yet bound. Do not invent AssetIds, VersionIds, adapter IDs, registry state or published status.

## 3. Industry coverage

Support the eight governed Studio industry profiles in filters and sample catalogue:

1. Retail / Grocery
2. Education
3. Hospitality
4. Distributor / Stockist
5. Manufacturing
6. Corporate / Professional Services
7. SaaS / Technology
8. Non-profit / Community

Each profile must have multiple materially distinct Block examples. Variants must reflect content vocabulary, slot structure, information hierarchy, audience, interaction or conversion goal—not just color changes.

Initial example families include:
- Retail: Product Card, Offer Banner, Category Tile.
- Education: Course Card, Faculty Profile, Admissions CTA.
- Hospitality: Room Card, Facility Highlight, Booking CTA.
- Distributor: Brand Card, Technical Product Card, RFQ CTA.
- Manufacturing: Specification Panel, Industry Application, Certification.
- Corporate: Service Card, Team Profile, Consultation CTA.
- SaaS: Feature Card, Integration Highlight, Demo CTA.
- Non-profit: Impact Metric, Programme Card, Donation CTA.

These are illustrative sample records until a canonical platform asset is connected.

## 4. First-class Content Editor form

The Block inspector must present a first-class EAOS form experience using existing shared Form/List controls. The form edits content fields only; structure, slots, child references, design tokens and layout remain platform-managed.

- Render controls from typed sample content-schema field descriptors rather than hard-coded per-Block field markup.
- Support text, multiline text, URL and image/media placeholder field types only where a supported control exists.
- Show field label, required state, help text, constraints and content group.
- Clearly mark sample schema metadata as illustrative and unregistered.
- Never infer tenant edit permission from the presence of a form.
- Do not persist sample changes as platform assets or tenant revisions.

## 5. Preview and details

- Preserve Block Preview, Full Page Preview, responsive viewport selection, zoom and Workspace Preview.
- Preview selected Block content from the first-class form.
- Details must show industry profile, variant identity, use case, content schema status, composition dependency status, compatibility and lifecycle/readiness.
- Versions and dependencies must remain explicitly unconnected until backed by the existing platform registry contracts.
- Maintain semantic typography roles for every text element.

## 6. Technical boundaries

Allowed:
- Dedicated Blocks Library React/TypeScript code and styles.
- Typed illustrative catalogue metadata.
- Existing @eaos/ui Form, FieldGroup, FormField and supported input controls.
- Tests and Chromium QA for the Blocks experience.

Not allowed:
- New database, API, registry or lifecycle infrastructure.
- Parallel Element/Block asset stores.
- New backend endpoints or schema changes.
- Admin Shell, EAOS Core, shared engine, Visual Treatment or tenant runtime changes.
- Claims that illustrative samples are published canonical assets.
- Arbitrary executable Block definitions or untrusted HTML/JSX.

Any future live registry or tenant Content Editor integration must reuse the approved Stage 2 asset and content-revision contracts and receive its own implementation plan/authorization.

## 7. Acceptance criteria

1. Eight governed industry profiles are available in filters.
2. Multiple distinct illustrative Block variants exist for each profile.
3. Each sample exposes structured variant metadata and clearly states its illustrative status.
4. Search, category and industry filters work together.
5. First-class form controls render from typed content-schema descriptors.
6. Saving updates preview state only and is clearly identified as local sample behavior.
7. Structure/dependency/version information is not editable through content forms.
8. Block Preview, Full Page Preview, device viewport, zoom and Workspace Preview remain functional.
9. Semantic typography enforcement passes.
10. Unit tests, type checks, production build and Chromium/axe QA pass.
11. No protected backend, shared engine, Admin Shell, Visual Treatment or tenant runtime files are changed.

## 8. Delivery and evidence

1. Inspect existing shared UI form contracts and current Block presentation.
2. Add typed industry/variant/schema metadata to the illustrative catalogue.
3. Replace hard-coded content field controls with schema-driven form rendering.
4. Expand and verify eight-industry sample coverage.
5. Add focused tests for filters, schema-driven form fields, sample-only save behavior and preview.
6. Run the full CI workflow and document exact limitations/evidence.
