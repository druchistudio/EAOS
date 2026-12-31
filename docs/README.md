# EAOS Documentation

Canonical project documentation is maintained under this directory:
- `architecture/` — architecture baseline and repository structure.
- `specifications/` — detailed DTS documents grouped by domain.
- `governance/` — approvals, implementation register, changelog, current state and mandatory architecture rules.

## Core, SMP and DruChi Studio architecture governance

The following three documents form one coordinated and controlling architecture baseline. Read them together; the first document establishes the decision and precedence rules.

1. [EAOS Core, SMP and DruChi Studio — Architecture Governance](governance/EAOS-CORE-SMP-DRUCHI-STUDIO-ARCHITECTURE-GOVERNANCE.md) — authoritative ownership model, responsibility matrix, dependency direction and prohibited architecture.
2. [EAOS Core Platform Capabilities and Ownership](governance/EAOS-CORE-PLATFORM-CAPABILITIES-AND-OWNERSHIP.md) — detailed generic Core capability inventory and application-specific exclusion rules.
3. [EAOS Application Boundaries and Core Capability Consumption Contracts](governance/EAOS-APPLICATION-BOUNDARIES-AND-CONSUMPTION-CONTRACTS.md) — SMP and DruChi Studio responsibilities, consumption contracts and repository migration direction.

These documents supersede conflicting ownership statements in older documentation. Existing specialised governance remains applicable for detailed security, lifecycle, data and implementation requirements where it is consistent with this baseline.

## Shared component governance

- Canonical DruChi Lookup (single platform Lookup; Combobox internals): `architecture/governance/EAOS-Canonical-DruChi-Lookup-Governance.md`
- Canonical DruChi Lookup implementation report (keyboard/focus correction evidence): `architecture/governance/EAOS-Canonical-DruChi-Lookup-Implementation-Report.md`
- DruChi Elements compliance matrix: `architecture/ui/EAOS-DRUCHI-ELEMENTS-COMPLIANCE-MATRIX.md`
- Shared UI components and engines (mandatory): `governance/mandatory/Mandatory EAOS-Governance-Shared-UI Components and Engines.md`
