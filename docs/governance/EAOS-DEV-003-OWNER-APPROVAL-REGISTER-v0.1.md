# EAOS-DEV-003 Owner Approval Register

**Register version:** 0.1  
**Decision date:** 1 December 2026  
**Parent specification:** `EAOS-DEV-003-SPECIFICATION-v0.3.md`  
**Baseline:** `EAOS-BASELINE-2026-12-01-POST-DEV002`  
**Working branch:** `feature/EAOS-DEV-003`

## 1. Owner decision recorded

The owner explicitly instructed on 1 December 2026:

> “Now approve DEV-003A through DEV-003F and give me final document files to save in repository so that we can start DEV-003.”

**Recorded decision:** Approved the scope and roadmap of all six child increments DEV-003A through DEV-003F as described in the v0.3 parent specification and increment plan.

This approval is limited to the defined scopes and governance sequence. It does not waive per-increment DTS approval, repository inspection, exact manifest approval, verification planning or explicit implementation authorization.

## 2. Approval matrix

| ID | Increment | Owner scope decision | Implementation readiness |
|---|---|---|---|
| DEV-003A | Public API and adapter boundary | Approved | Pending DTS approval, repository inventory and exact manifest |
| DEV-003B | Tokens and Admin/CMS theme contexts | Approved | Pending A acceptance, DTS approval, inventory and exact manifest |
| DEV-003C | Typography, accessibility and compatibility | Approved | Pending A/B acceptance, DTS approval, inventory and exact manifest |
| DEV-003D | DataTable API and advanced behavior | Approved | Blocked pending complete DTS-182/183 approval and A/B/C gates |
| DEV-003E | DataTable virtualization | Approved | Blocked pending D, complete DTS-184 approval and performance evidence |
| DEV-003F | Forms and validation | Approved | Blocked pending complete DTS-185 approval and A/B/C gates |

## 3. Detailed specification status

| DTS | Title / area | Source status in inspected materials | Required action |
|---|---|---|---|
| DTS-177 | DruChi Elements public component API | Draft v0.1 carried forward | Owner review/approval before A |
| DTS-178 | shadcn/ui and Radix adapter strategy | Draft v0.1 carried forward | Owner review/approval before A |
| DTS-179 | Design tokens and theme engine | Draft v0.1 carried forward | Owner review/approval before B |
| DTS-180 | Admin and CMS theme isolation | Draft v0.1 carried forward | Owner review/approval before B |
| DTS-181 | Typography and accessibility scale | Draft v0.1 carried forward | Owner review/approval before C |
| DTS-182 | DruChi Elements DataTable API | Listed in Master Plan Batch I; complete detailed file not found in inspected DEV-003 packages/project files | Author detailed DTS and obtain approval before D |
| DTS-183 | Advanced DataTable behavior | Listed in Master Plan Batch I; complete detailed file not found in inspected DEV-003 packages/project files | Author detailed DTS and obtain approval before D |
| DTS-184 | DataTable virtualization | Listed in Master Plan Batch I; complete detailed file not found in inspected DEV-003 packages/project files | Author detailed DTS and obtain approval before E |
| DTS-185 | Forms and validation components | Listed in Master Plan Batch I; complete detailed file not found in inspected DEV-003 packages/project files | Author detailed DTS and obtain approval before F |
| DTS-186 | Component accessibility and compatibility | Draft v0.1 carried forward | Owner review/approval before C |

DTS-109 remains an approved technology direction, not a substitute for the detailed DTS-182/183/184 contracts. It establishes TanStack Table as the initial internal headless engine, DruChi Elements ownership of the public DataTable API, internalization of TanStack-specific types, and optional TanStack Virtual subject to measured need.

## 4. Repository and implementation gates

- Baseline tag and verified Git bundle were confirmed by the owner on 1 December 2026.
- Active feature branch: `feature/EAOS-DEV-003`.
- Owner reported clean working tree and matching HEAD/baseline hashes.
- The baseline is a recovery reference; it does not prove a database backup.
- Exact source file manifests have not been inspected or approved.
- No source-code implementation is authorized by this register alone.
- The first next action is the read-only DEV-003A repository inventory.
- Following inventory, the owner reviews and approves the exact DEV-003A manifest and verification commands before implementation.

## 5. Web Studio boundary

Web Studio WS-DEC-001–018 remain owner-approved as recorded in the Web Studio approval register, subject to the WS-DEC-002 qualification. DEV-003 supplies atomic DruChi Elements component contracts only. The Block/Section/Page creation and grouping investigation remains a Web Studio specification responsibility and is not silently included in DEV-003.

## 6. Change control

Any change to approved increment scope, dependencies, public contracts, package boundaries, dependencies, repository structure, database/persistence behavior or Web Studio ownership requires a separate owner decision. Cursor recommendations are proposals until explicitly approved.
