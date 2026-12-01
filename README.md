# EAOS-DEV-003 Final Specification Package — v0.3

**Prepared:** 1 December 2026  
**Status:** Six increment scopes owner-approved; implementation remains individually gated.

## Package contents

| File | Purpose |
|---|---|
| `docs/architecture/EAOS-ARCHITECTURE-RECONCILIATION-2026-11-22.md` | Carried-forward EAOS v1.2 reconciliation reference; do not treat this package copy as a replacement for the authoritative architecture baseline |
| `docs/tasks/EAOS-DEV-003-SPECIFICATION-v0.3.md` | Parent scope, boundaries, six increments, dependencies, acceptance and governance |
| `docs/tasks/EAOS-DEV-003-INCREMENT-PLAN-v0.1.md` | Detailed scope, acceptance evidence and readiness gate for A–F |
| `docs/governance/EAOS-DEV-003-OWNER-APPROVAL-REGISTER-v0.1.md` | Owner scope approval record and remaining gates |
| `docs/specifications/druchi-elements/DTS-177...md` through `DTS-181...md` | Carried-forward detailed draft specifications |
| `docs/specifications/druchi-elements/DTS-186...md` | Carried-forward accessibility/compatibility draft |
| `docs/specifications/druchi-elements/DEV-003-WEB-STUDIO-COMPATIBILITY-MATRIX.md` | Compatibility traceability from approved Web Studio decisions |
| `docs/specifications/druchi-elements/DTS-182-185-SPECIFICATION-STATUS.md` | Records missing detailed DTS sources and required closure; not a replacement for those DTS |
| `docs/implementation/DEV-003A-REPOSITORY-INVENTORY-PROMPT.md` | Read-only Cursor prompt to inspect the actual checkout and propose A's exact manifest |
| `REVISION-0.3-CHANGE-SUMMARY.md` | Revision and authority notes |

## Important approval distinction

The owner approved the scopes of DEV-003A through DEV-003F on 1 December 2026. This does not approve source-code file manifests or authorize implementation of all six increments.

Before each implementation:
- approve the relevant detailed DTS;
- inspect the real repository;
- approve the exact 3–5-file manifest (or a separately approved exception);
- approve exact verification commands and acceptance evidence;
- explicitly authorize that child increment.

DTS-182–185 are listed in Master Plan Batch I, but complete detailed specifications were not present in the inspected DEV-003 source packages or project files. Their requirements are recorded as specification gaps, not silently invented.

## Suggested repository destinations

Copy package contents into the existing repository; do not create a competing documentation structure.

- `docs/architecture/EAOS-ARCHITECTURE-RECONCILIATION-2026-11-22.md` (compare with the existing authoritative copy; do not create a duplicate)
- `docs/tasks/EAOS-DEV-003-SPECIFICATION-v0.3.md`
- `docs/tasks/EAOS-DEV-003-INCREMENT-PLAN-v0.1.md`
- `docs/governance/EAOS-DEV-003-OWNER-APPROVAL-REGISTER-v0.1.md`
- `docs/specifications/druchi-elements/`
- `docs/implementation/DEV-003A-REPOSITORY-INVENTORY-PROMPT.md`

If authoritative documents already exist under different filenames, reconcile/update those files rather than creating duplicate registers. Keep the approved EAOS architecture and existing governance files authoritative.
