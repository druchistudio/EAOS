# EAOS Engineering Governance

**Status:** Governance baseline updated to reflect owner-approved DEC, REPO, and TECH decisions  
**Applies to:** All EAOS repositories, projects, services, clients, plugins, documentation, and Cursor-assisted implementation.

## 1. Authority

The authoritative sources, in order, are:

1. Owner-approved architecture baseline and approved ADRs.
2. Approved subsystem specifications and contracts.
3. Approved task specification and exact file manifest.
4. Existing implementation and tests, only where they do not conflict with approved architecture.
5. Cursor-generated suggestions, which have no authority until reviewed and approved.

Cursor must not independently change architecture, invent contracts, broaden scope, or restructure unrelated code.

## 2. Task lifecycle

Every task has a unique immutable ID and follows:

`Proposed → Specified → Approved → In Progress → Verification → Review → Completed`

A task may instead be `Blocked`, `Rejected`, or `Cancelled` with a recorded reason.

Required task fields:

- Task ID and title.
- Parent epic/workstream.
- Objective and scope.
- Source architecture/ADR references.
- Preconditions and dependencies.
- Exact file manifest (create/modify/delete).
- API, database, event, and metadata contracts.
- Business rules and edge cases.
- Security and tenant-isolation impact.
- Acceptance criteria.
- Exact verification commands and expected outcomes.
- Actual verification evidence.
- Changed files and change summary.
- Known issues/deferred work.
- Handoff status and next task.

## 3. Atomic implementation

- One approved implementation task at a time.
- One Cursor Composer session per atomic task; start a fresh thread for the next task.
- A Cursor prompt targets no more than 3–5 files.
- A task exceeding five files is decomposed into independent tasks unless a documented technical dependency makes that impractical and the owner approves the exception.
- Architecture/specification tasks may produce documentation-only artifacts and must not be mixed with application implementation.
- Do not start dependent tasks before predecessor acceptance.

## 4. Mandatory Cursor prompt format

Every implementation prompt must be a single copy-pasteable Markdown code block and follow the user's prescribed structure:

```text
@file1 @file2 [exact file references]

### EXECUTION SCOPE
- Create: [exact paths]
- Modify: [exact paths]
- Do not touch: all other files.
- Do not search the wider repository unless a listed import is missing.

### OBJECTIVE
[1–2 sentence goal]

### STRICT CONSTRAINTS
- Modify ONLY the files listed above unless a new path is explicitly authorized below.
- Do NOT run broad codebase searches or read unrelated directories.
- Follow existing approved project error-handling, logging, and dependency-injection patterns.
- Do not introduce new dependencies unless explicitly listed.
- Do not change public contracts without an approved specification.
- Output concise diffs only. Do not summarize changes after finishing.

### TECHNICAL SPECIFICATION
[Exact interfaces, DTOs, schemas, validation, business rules, edge cases]

### VERIFICATION
[Exact test file(s) and one or more exact terminal commands]

### Reports
[Exact report/register files to update; record implementation evidence and architecture cross-check]
```

The `EXECUTION SCOPE` block is mandatory and must be the first section after file references. The file list must be exact. Never use wildcard paths.

## 5. Reports and records

Maintain these authoritative records:

- Architecture baseline.
- Architecture Decision Register (ADR register).
- Task Register.
- Implementation Register.
- Change Log.
- Verification Evidence Register.
- Current State / Handoff document.
- Known Issues and Deferred Decisions register.

Every meaningful implementation task updates the required records in its own task scope. Do not create a second competing register or alternate source of truth.

## 6. Implementation register minimum fields

| Field | Meaning |
|---|---|
| TaskId | Unique task |
| Component | Logical component |
| Status | Specified / Approved / In Progress / Verified / Completed / Blocked |
| SpecVersion | Governing specification version |
| ADRs | Governing decisions |
| FilesCreated | Exact paths |
| FilesModified | Exact paths |
| ContractsChanged | API/DB/event/metadata contracts |
| TestsAddedOrChanged | Exact test paths |
| VerificationCommand | Exact command |
| VerificationResult | Pass/fail and timestamp |
| Evidence | Log/artifact/reference |
| KnownIssues | Outstanding issues |
| Handoff | Next permitted task |

## 7. Definition of Ready

A task is Ready only when:

- Objective and boundaries are unambiguous.
- Architecture and ADR references are identified.
- Dependencies are completed or explicitly available.
- Exact files are known.
- Contracts and validation rules are defined.
- Acceptance criteria are testable.
- Security and tenant-isolation behavior is specified.
- Verification command is known.
- No blocking architecture decision remains.

## 8. Definition of Done

A task is Done only when:

- Only authorized files changed.
- Build/lint/tests pass as specified.
- Relevant edge cases are tested.
- Tenant/security boundaries are verified where applicable.
- API/database contracts match approved specifications.
- No unapproved dependencies or architectural changes were introduced.
- Actual verification evidence is recorded.
- Task, implementation, change, and handoff records are updated.
- Reviewer/owner acceptance is recorded.

A code change without verification evidence is not Completed.

## 9. Cursor loop prevention

- No broad repository exploration.
- No repeated search for already identified symbols or files.
- No speculative refactoring.
- No unrelated cleanup.
- No dependency installation unless authorized.
- No automatic expansion of task scope.
- If a required import/file is missing, stop and report the exact missing dependency; do not invent replacement architecture.
- If a contract is ambiguous, stop and list the blocking ambiguity instead of guessing.
- If verification fails, report the first actionable failure and stop; do not repeatedly alter unrelated files.
- Do not claim tests passed unless the command was actually run and the result observed.

## 10. Frontend component-system governance — DruChi Elements

DruChi Elements is the authoritative, EAOS-owned UI component system for SMP, DruChi Studio, and tenant applications.

- Application code must import UI components through approved DruChi Elements package exports.
- Direct imports from shadcn/ui or other foundation-specific implementation paths are prohibited outside the DruChi Elements implementation boundary.
- DruChi Elements owns public component APIs, shared types, variants, design-token/theme integration, accessibility expectations, keyboard/interaction behavior, and compatibility policy.
- Foundation-specific dependencies and implementation details must remain internal to DruChi Elements.
- Shared components must not embed tenant/product business rules or bypass application authorization.
- Changes to public component contracts require impact analysis across all consuming applications and relevant visual-builder metadata.
- Foundation replacement requires an approved migration plan and visual, behavioral, accessibility, and compatibility verification. Do not assume zero-effort replacement.
- New components must include documented purpose, props/contracts, states, variants, responsive behavior, accessibility behavior, theme/token usage, and tests appropriate to the component.
- DruChi Studio component-catalog metadata must derive from governed component contracts; do not create a competing undocumented schema.

## 11. Documentation discipline

Document behavior, contracts, decisions, and non-obvious constraints. Do not require comments on every source-code line. Keep docs close to the governed subsystem while retaining one authoritative index/register.

## 12. Change control

Any change affecting an approved invariant requires a new ADR, impact analysis, owner approval, and updates to dependent specs before implementation.

## 13. Security and data handling

Never commit secrets, credentials, production connection strings, signing keys, or customer data. Define secret storage and rotation before introducing integrations. All tenant/product boundaries must be explicit in APIs, data access, synchronization, logs, and tests.
