# EAOS Engineering Governance

**Version:** 1.0  
**Date:** 2 December 2026  
**Applies to:** EAOS Initial Working Project v0.1 and all first-party
products/plugins

## 1. Governance purpose

EAOS must maintain one authoritative, version-controlled architecture
and a traceable implementation history. Every implementation increment
must be bounded, specified, reviewed, verified and accepted
independently.

A roadmap entry, proposal, design discussion or task identifier does not
by itself authorize implementation.

## 2. Architecture baseline

### 2.1 Locked technology decisions

| Area                | Locked decision                                                                                 |
|---------------------|-------------------------------------------------------------------------------------------------|
| Backend             | ASP.NET Core / .NET 10                                                                          |
| Frontend            | React + TypeScript                                                                              |
| Desktop shell       | Tauri 2                                                                                         |
| Mobile shell        | Tauri 2 with Capacitor                                                                          |
| Database            | SQL Server Express for the current development baseline                                         |
| Architecture        | Modular monolith                                                                                |
| Frontend styling    | Tailwind CSS where used by existing approved packages; preserve established package conventions |
| UI foundation       | DruChi Elements and canonical EAOS design tokens                                                |
| First-party plugins | Same EAOS monorepo                                                                              |
| Third-party plugins | Future independent repositories, EAOS CLI/SDK and Marketplace distribution                      |

Do not introduce Vue, Electron or .NET MAUI into EAOS.

### 2.2 Repository authority

- Repository: `D:\GitHub\EAOS\DruChi-EAOS`.
- Use the approved repository structure REPO-001 through REPO-024 as the
  sole structural baseline.
- Do not invent a competing directory structure or move projects without
  an approved task and architecture decision.
- Inspect the current repository before defining exact file targets.
- Do not assume an empty project is implemented merely because its
  project file exists.
- Existing `EAOS.Runtime`, `EAOS.PluginPlatform`, `EAOS.Core` and
  `EAOS.Metadata` projects were reported as empty and not included in
  `EAOS.sln` during the 1 December 2026 readiness inspection. Re-inspect
  before relying on that state.

## 3. Decision hierarchy and change control

1.  Approved architecture v1.2 and approved architecture decisions.
2.  Explicit later owner decisions that clarify a specific area.
3.  Approved task specifications, scope amendments and DTS documents.
4.  This consolidated governance/specification pack.
5.  Proposals and working notes.

If a task reveals a conflict: - Stop the affected work. - Identify the
exact conflicting documents and clauses. - Propose a bounded
clarification or ADR. - Obtain required owner approval. - Update
affected authoritative records consistently. - Resume only within the
approved scope.

Do not silently reinterpret a decision or mark a proposal as approved.

## 4. Mandatory implementation controls

Every implementation task must have:

- Unique ID, title, objective and bounded scope.
- Requirements and explicit exclusions.
- Approved architecture decisions used by the task.
- Dependencies and predecessor status.
- Exact file manifest based on current repository inspection.
- API, DTO, metadata, database and migration contracts as applicable.
- Security and authorization requirements.
- Unit, integration and relevant UI/browser verification plan.
- Acceptance criteria and owner-review requirements.
- Implementation report recording actual files changed, commands run,
  test outcomes, deviations and unresolved issues.

### 4.1 One increment at a time

- Implement one bounded increment at a time.
- Do not start dependent work before predecessor acceptance.
- Do not expand scope opportunistically.
- Do not create speculative frameworks, abstractions, services or
  directories.
- Do not turn a roadmap item into blanket authorization.

### 4.2 Repository preservation

The 1 December 2026 inspection reported 17 modified tracked files and 74
untracked paths, including substantial uncommitted DEV-003
implementation and governance work.

Until the owner explicitly directs otherwise: - Do not reset, clean,
stash, discard, revert or overwrite existing work. - Do not use broad
formatting or lockfile regeneration that could rewrite unrelated
files. - Do not commit or push. - Inspect `git status` and relevant
diffs before and after every implementation task. - Keep generated build
artifacts under review; do not casually revert tracked
`tsconfig.tsbuildinfo`.

### 4.3 Verification integrity

- Never claim a build, test, migration, API, browser workflow or
  database check passed unless it was actually executed.
- Distinguish historical evidence from verification performed in the
  current task.
- Record exact commands, environment, result counts and limitations.
- A test suite passing does not prove visual acceptance or production
  readiness.
- Owner visual acceptance is required when the task changes a visible UI
  surface.

## 5. Acceptance and closure

A task can be marked **owner accepted and closed** only after: 1.
Implementation report is complete. 2. Required automated verification
has passed or deviations are explicitly accepted. 3. Required
browser/visual review has been completed. 4. The owner explicitly
accepts the task. 5. Governance records are updated consistently.

Evidence-based closure without implementation (for example, deciding
virtualization is unnecessary) must be labelled as such, not represented
as owner acceptance.

Parent tasks remain open until parent-level reconciliation and owner
acceptance are explicitly recorded.

## 6. Documentation and records

Maintain these authoritative records under `docs/governance/`: -
`EAOS-GOVERNANCE.md` - `EAOS-CURRENT-STATE.md` -
`EAOS-IMPLEMENTATION-REGISTER.md` - `EAOS-CHANGELOG.md` - Task-specific
authorizations, scope amendments, reports and acceptance records.

Maintain product/platform specifications under `docs/specifications/`
and implementation roadmap under `docs/planning/`.

For every meaningful implementation change, document: - Purpose and
behavior. - Public interfaces and contracts. - Business rules and
authorization. - Database and migration impact. - Tests and
verification. - Known limitations and follow-up decisions.

Do not add comments to every source line. Document intent, contracts and
non-obvious behavior.

## 7. Permission governance reference

The following permission catalogue is recorded in the approved
architecture baseline and clarifications.

| Permission          | Code                                                | Meaning                                                                                                                                                          |
|---------------------|-----------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Read                | R                                                   | Read entity data, subject to authorization and record scope                                                                                                      |
| View                | V                                                   | View entity detail/UI capability as defined by the consuming application                                                                                         |
| Visible in Menu     | VIM                                                 | Controls menu/navigation visibility only; grants no data access                                                                                                  |
| Create              | C                                                   | Create entity records                                                                                                                                            |
| Update              | U                                                   | Update entity records                                                                                                                                            |
| Delete              | D                                                   | Delete entity records, subject to lifecycle and retention rules                                                                                                  |
| Print               | P                                                   | Print authorized entity data                                                                                                                                     |
| Import              | I                                                   | Import entity data                                                                                                                                               |
| Export              | E                                                   | Export authorized entity data                                                                                                                                    |
| Share               | S                                                   | Share entity data through authorized mechanisms                                                                                                                  |
| UI Customization    | UIC                                                 | Access entity UI customization / Projection functionality                                                                                                        |
| Create Subviews     | CSV                                                 | Create subviews, as recorded in the architecture permission catalogue; exact relationship to Projection creation must be kept distinct unless owner clarifies it |
| Global Access       | Explicit permission; no single-letter code approved | Bypasses the Owner restriction only                                                                                                                              |
| Unauthorised Access | Explicit permission; no single-letter code approved | Allows public read through explicitly approved field projections; not unrestricted anonymous entity access                                                       |

### 7.1 Permission enforcement

- Assignments may be role-wise and user-wise.
- The approved baseline states role permissions take precedence over
  user-level permissions. The detailed merge/deny algorithm must not be
  invented; implement consistently with the approved authorization
  specification.
- `VIM` is never a security boundary. Hidden menu items do not bypass
  route checks; visible menu items do not grant data access.
- Enforce permissions server-side and in local/offline data-access paths
  where applicable.
- Authorization must cover list, detail, search, filters, queries,
  reports, export, print, direct routes, embedded screens, sync
  push/pull and background jobs.
- `Global Access` bypasses the Owner restriction only. It does not
  bypass tenant boundaries, application boundaries, operation
  permissions or other authorization checks. It is not Super Admin.
- `Unauthorised Access` allows public read only through explicitly
  approved field projections. It does not authorize anonymous writes or
  unrestricted reads.
- `CreatedBy` is not `Owner`. A null `Owner` does not automatically mean
  unrestricted access.

### 7.2 UIC — UI Customization

Owner clarification dated 2 December 2026: - UIC means **UI
Customization**. - UIC is the permission to access entity Projection/UI
customization functionality. - UIC allows authorized users to create and
customize metadata-defined Projections for the entity. - UIC does not
grant Create, Read, Update, Delete or other business-data permissions. -
A Projection inherits its parent entity permissions and cannot elevate
them. - UIC does not permit creating a new persistent entity, table or
independent data store.

### 7.3 AD-09 terminology remains unresolved

The approved AD-09 query/report direction names three checks: Read,
Global Read and Unauthorised Read. The later permission catalogue uses
Global Access and Unauthorised Access. Existing approved decision
records explicitly state that these names are not assumed equivalent and
the equivalence is unresolved. Do not map them automatically. The
permission identifiers and exact semantics must be resolved before
implementing the affected query/report/metadata authorization path.

## 8. Application and plugin governance

- A tenant may subscribe to multiple applications.
- A tenant may have multiple instances of the same application.
- One firm/business is associated with one application instance.
- Each application instance has an isolated database, plugin
  composition, configuration, entitlements and migration state.
- A plugin owns its business entities, services, APIs and database
  mappings.
- Plugins may not access another plugin’s private tables.
- Applications compose plugins; plugins declare database requirements.
- Mandatory plugins cannot be disabled while the application instance is
  active.
- Optional plugins are selected per application instance.
- Dependencies resolve recursively. Dependencies already included in the
  billing scope must not be billed twice.
- Plugin disablement blocks normal operations but does not delete data
  or downgrade migrations. Historical read-only access is permitted only
  if separately entitled.
- Re-enable preserves data and applies forward upgrades only.
- Uninstall retains data/schema by default. Permanent purge requires a
  separate explicit authorization and retention workflow.
- Subscription entitlements are enforced server-side.
- Entitlement titles/names may differ by application. Do not force a
  global application-facing entitlement vocabulary.

## 9. Workflow governance

Workflow definitions are optional. They are not mandatory infrastructure
for every entity or plugin. A plugin should define
workflow/state/transition metadata only where its business process
requires it. Do not add a workflow engine dependency to otherwise simple
entities merely for uniformity.

## 10. P001 design-review gates

Before implementation begins: - P001-C Product Catalogue: owner reviews
and approves the full model/features. - P001-G Inventory, Procurement,
Distribution & Manufacturing: owner reviews and approves the full
model/features. - P001-H POS, Sales, Payments and Invoicing: owner
reviews and approves the full model/features.

Each review must include data model/ERD, fields, constraints, APIs,
validations, workflows where needed, UI, plugin dependencies,
entitlements and acceptance criteria. Approval to review a design is not
approval to implement it.

## 11. Owner approval authority

The owner retains final authority over product direction, business
rules, architecture decisions, scope, implementation authorization and
acceptance.
