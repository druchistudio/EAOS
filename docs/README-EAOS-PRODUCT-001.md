# EAOS Governance, Specification and Implementation Pack

**Project:** EAOS — Enterprise Application Operating System  
**Working project:** EAOS Initial Working Project v0.1  
**Document baseline date:** 2 December 2026  
**Repository:** `D:\GitHub\EAOS\DruChi-EAOS`

This pack consolidates the current governance baseline, platform/product
specification and implementation roadmap. It is a repository
documentation package; it does not modify application source code or
authorize implementation beyond the owner-approved boundaries recorded
below.

## Contents

| File                                                             | Purpose                                                                                                                         |
|------------------------------------------------------------------|---------------------------------------------------------------------------------------------------------------------------------|
| `docs/governance/EAOS-GOVERNANCE.md`                             | Decision hierarchy, implementation controls, permission catalogue, acceptance and repository preservation rules                 |
| `docs/governance/EAOS-CURRENT-STATE.md`                          | Current verified/reported development state and known gaps                                                                      |
| `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`                | Task register, statuses, gates and next sequence                                                                                |
| `docs/governance/EAOS-CHANGELOG.md`                              | Consolidated project history through 2 December 2026                                                                            |
| `docs/specifications/EAOS-PLATFORM-AND-PRODUCT-SPECIFICATION.md` | Consolidated target architecture, tenancy, application instances, plugins, metadata, validation, projections and Commerce scope |
| `docs/planning/EAOS-IMPLEMENTATION-PHASES.md`                    | Master phase roadmap, P001 milestones and design-review gates                                                                   |

## Authority and precedence

1.  The approved EAOS architecture v1.2 and owner-approved architecture
    decisions remain the architecture baseline.
2.  Later explicit owner decisions recorded in this pack clarify or
    extend that baseline only in the areas stated.
3.  Existing task specifications, scope amendments, DTS documents and
    owner authorization records govern their individual tasks.
4.  This consolidated pack is a navigation and synchronization aid. It
    does not silently supersede detailed approved source records.
5.  Where an unresolved decision exists, it is explicitly labelled
    unresolved; implementers must not invent a value or behavior.

## Important status warning

EAOS-DEV-003 remains open and in progress. Its accepted child increments
do not constitute parent acceptance. EAOS-PRODUCT-001A is implemented
and pending owner review. P001-B has not been implemented. P001-C,
P001-G and P001-H require owner review of their models and features
before implementation.

## Repository installation

Copy the `docs/` directory in this pack into the repository, compare
with existing authoritative files, and merge deliberately. Do not
blindly overwrite existing governance records or task evidence. Preserve
all current uncommitted source and governance changes.
