# DruChi Elements — Stage 2.7 Owner Decision Record

**Decision record:** EAOS-DRUCHI-ELEMENTS-OWNER-DECISION-001  
**Version:** 1.0  
**Decision status:** Approved by Owner  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Decision basis:** `DRUCHI-ELEMENTS-STAGE-2-7-CONSOLIDATED-GAP-ANALYSIS-AND-OWNER-REVIEW-PLAN.md`  
**Base commit:** `b23e758e5c28b82ad62d228bb1b7cbd9fa222f01`

## 1. Owner decision

The Owner approved all recommendations OR-01 through OR-10 in Stage 2.7.

| Decision ID | Recommendation | Owner decision |
|---|---|---|
| OR-01 | Adopt root `@eaos/ui` export allowlist as the only public catalogue binding boundary | **Approved** |
| OR-02 | Implement Batch A metadata/export binding contract first | **Approved** |
| OR-03 | Keep Popover and Command internal to Lookup | **Approved** |
| OR-04 | Keep Navigation Engine as behavior owner and require a narrow presentation contract | **Approved** |
| OR-05 | Require Dialog accessibility preflight before public export | **Approved** |
| OR-06 | Treat visual-reference styles as treatments/compositions unless semantic behavior proves otherwise | **Approved** |
| OR-07 | Keep FileUpload selection separate from server media upload/storage | **Approved** |
| OR-08 | Defer shared Icon, Card, Toast and media-gallery APIs until verification and requirements are complete | **Approved with Icon decision below** |
| OR-09 | Execute implementation in the proposed batches with a stop/review gate between batches | **Approved** |
| OR-10 | Maintain docs-only restriction until explicit implementation authorization is given | **Approved** |

## 2. Icon library decision

The Owner approved **Lucide React** as the selected icon library for EAOS.

The approved architectural direction is:

- Lucide React is the underlying icon source.
- Shared application-facing usage should be standardized through a single `Icon` API in `@eaos/ui`.
- Application code should not independently import Lucide icons once the shared API is implemented, except where an explicitly approved exception exists.
- Use a curated, statically imported icon registry and typed icon-name contract.
- Do not allow arbitrary runtime module resolution, dynamic imports, executable SVG, or untrusted SVG markup through catalogue metadata.
- Preserve tree-shaking by registering/importing only approved icons.
- Standardize dimensions, stroke width, color semantics and accessibility behavior.
- Keep product/company brand logos separate from the Lucide icon registry.
- Before adding the shared wrapper, inspect and reuse the existing `lucide-react` dependency and migrate current direct imports in scope.

The icon decision does not approve a second icon library or an independently maintained icon system.

## 3. Interpretation of approval and implementation authorization

This approval accepts the architectural recommendations and authorizes preparation of a detailed implementation task breakdown.

It does **not** authorize source-code changes. OR-10 explicitly preserves the docs-only restriction until a separate, explicit Owner instruction authorizes implementation.

Therefore, the next permitted work is documentation and planning only:

1. Prepare the Batch A implementation task breakdown.
2. Identify exact source files, types, contracts, validation rules and test locations likely to be involved.
3. Record dependencies, migration/compatibility concerns and acceptance criteria.
4. Include the approved Lucide shared Icon API as a separately gated work item or a later batch, not as an unapproved expansion of Batch A.
5. Identify the specific implementation authorization required to proceed.

Do not edit source code, tests, exports, dependencies, package manifests, configuration or runtime behavior during this planning step.

## 4. Implementation sequencing confirmed

The Owner-approved order remains:

1. Batch A — Catalogue metadata and public export contract.
2. Batch B — Existing component reuse and conformance verification.
3. Batch C — Dialog accessibility and public API preflight.
4. Batch D — Navigation presentation contract.
5. Batch E — Visual composition and icon policy, including Lucide React shared API planning.
6. Batch F — Feedback and media capabilities.
7. Batch G — Catalogue coverage closure.

Each batch retains its own scope and stop/review gate. Approval of the overall plan does not waive those gates or authorize implementation outside the specifically approved batch.

## 5. Scope and repository controls

- Existing branch only: `EAOS-DruChi-Studio-Stage-2`.
- No new branch.
- No source/test/config/dependency/runtime modifications.
- Do not change EAOS Core or shared engines.
- Preserve canonical Lookup and DataTable.
- Preserve Form View and Navigation Engine ownership boundaries.
- Do not add a Lucide dependency until its current monorepo presence/version and package ownership are verified in an explicitly authorized implementation stage.
- Record all future implementation decisions and test results in the relevant governance documents.

## 6. Next action

Prepare **Stage 2.8 — Batch A Detailed Implementation Task Breakdown** as a documentation-only deliverable. It must be specific enough for review and subsequent explicit implementation authorization.

**Owner approval:** OR-01 through OR-10 approved.  
**Icon library:** Lucide React approved.  
**Source implementation authorization:** Not yet granted.
