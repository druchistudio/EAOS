# EAOS-DEV-003E/F — Owner Authorization Record

**Record ID:** EAOS-DEV-003EF-OWNER-AUTH-20261201-001
**Version:** 0.1
**Date:** 1 December 2026
**Parent:** EAOS-DEV-003 — DruChi Elements
**Decision authority:** Product Owner
**Status:** APPROVED — IMPLEMENTATION AUTHORIZED WITH DOCUMENTED GOVERNANCE EXCEPTION

This file is the authoritative owner authorization for DEV-003E and DEV-003F. It does not amend the general EAOS governance policy for other increments.

## 1. Owner decision

The owner explicitly approved:

- DEV-003E preparation.
- DEV-003E evidence-driven strategy.
- DEV-003F preparation.
- DEV-003F adapter-based validation architecture.
- DEV-003F comprehensive component coverage.
- DEV-003F synchronous and asynchronous validation capabilities.
- F-first sequencing.
- Implementation without requiring further detailed-specification approval or exact-manifest approval.

This decision is an explicit exception to the normal per-increment detailed-DTS and exact-manifest approval checkpoints. It applies only to DEV-003E and DEV-003F.

## 2. DEV-003F — Forms and Validation

**Authorization:** APPROVED

### Approved architecture

- Adapter-based validation integration.
- DruChi Elements owns field state, control presentation, accessibility and validation-message presentation.
- Validation engines integrate through adapters.
- Support synchronous and asynchronous validation.
- Preserve typed field values and predictable field state.
- Keep application-specific business validation, authorization and server persistence outside DruChi Elements.

### Approved component coverage

Comprehensive form foundation, including:

- Basic controls: Input, Textarea, Select, Checkbox, Radio and Switch.
- Date/time controls: DatePicker, TimePicker and DateRangePicker.
- FileUpload.
- FormField, Label, Description, ErrorMessage and RequiredIndicator.
- Form, FieldGroup, FieldArray, FormSection and FormWizard.

The implementation must inspect existing repository components and avoid duplicating existing capabilities. Any proposed omission or material change to this coverage must be documented.

### Implementation authorization

The implementation team is authorized to proceed without a further owner approval of DTS-185 or an exact file manifest.

The team must still inspect the actual checkout, identify existing consumers and dependencies, preserve unrelated work, document actual changed files, and run applicable verification.

## 3. DEV-003E — DataTable Virtualization

**Authorization:** APPROVED — EVIDENCE-DRIVEN

### Approved scope

Optional virtualization for the DruChi Elements DataTable only.

### Required approach

1. Inspect the accepted DEV-003D implementation and current DataTable behavior.
2. Establish representative benchmark datasets and workloads.
3. Measure the non-virtualized baseline.
4. Define and record measurable performance thresholds.
5. Evaluate virtualization only against the measured problem.
6. Evaluate dependency options, including TanStack Virtual, without automatically adding a dependency.
7. If evidence justifies virtualization, implement it behind the DruChi Elements public API.
8. Verify accessibility, keyboard interaction, row behavior and fallback behavior.

### No-implementation condition

If the benchmark evidence does not justify virtualization, do not implement it and do not add a virtualization dependency. Record the measurements, conclusion and owner-facing report.

### Implementation authorization

The owner waives the requirement for further DTS-184 and exact-manifest approval. This does not waive the evidence requirement or the accepted DEV-003D predecessor requirement.

## 4. Sequencing

Approved sequence:

1. DEV-003F — Forms and Validation.
2. DEV-003E — DataTable Virtualization.

DEV-003F does not depend on DEV-003D or DEV-003E. DEV-003E depends on accepted DEV-003D and evidence demonstrating the need for virtualization.

## 5. Governance exception and retained controls

The owner-approved waiver applies only to:

- Further detailed specification approval before implementation.
- Further exact file-manifest approval before implementation.

The following controls remain mandatory:

- Inspect the actual repository before source changes.
- Preserve existing uncommitted and unrelated work.
- Respect the approved EAOS architecture and public package boundaries.
- Do not introduce Vue, Electron or .NET MAUI.
- Do not expose internal validation-engine or TanStack-specific types through the DruChi Elements public API.
- Keep implementation changes within the approved E/F scope.
- Record actual files changed, APIs, dependencies, decisions and deviations.
- Run and report applicable tests, type checks, lint and builds.
- Do not claim verification that was not executed.
- Do not commit, push, reset, stash, clean or discard work without explicit authorization.
- Produce implementation and verification reports for owner review.

Any material expansion beyond the approved scope requires a separate owner decision.

## 6. Final authorization status

| Item | Decision |
|---|---|
| DEV-003E preparation | Approved |
| DEV-003E evidence strategy | Approved |
| DEV-003E implementation | Authorized, conditional on evidence and accepted D |
| DEV-003F preparation | Approved |
| DEV-003F adapter architecture | Approved |
| DEV-003F comprehensive coverage | Approved |
| DEV-003F sync + async validation | Approved |
| DEV-003F implementation | Authorized |
| F-first sequencing | Approved |
| DTS approval waiver | Approved for E/F |
| Exact-manifest approval waiver | Approved for E/F |

**Owner decision date:** 1 December 2026
**Record status:** Approved — authoritative owner authorization for DEV-003E and DEV-003F.

DTS-184 and DTS-185 are not written and are not approved. The waiver removes the further detailed-specification checkpoint before implementation. It does not create or approve either document.

Recording this decision did not start implementation, change application source, commit, or push.
