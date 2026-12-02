# EAOS-DEV-003B Specification Package v0.1

**Task:** EAOS-DEV-003B — Tokens and Theme Context  
**Parent:** EAOS-DEV-003 — DruChi Elements  
**Status:** Draft for owner approval; repository inspection not yet run; implementation not authorized.

## Contents
- `EAOS-DEV-003B-SPECIFICATION-v0.1.md`
- `DTS-179-design-tokens-and-theme-engine-v0.1.md`
- `DTS-180-admin-and-cms-theme-isolation-v0.1.md`
- `DEV-003B-REPOSITORY-INSPECTION-PROMPT.md`
- `DEV-003B-OWNER-APPROVAL-REGISTER-v0.1.md`

## Authority
Subordinate to the owner-approved EAOS v1.1 baseline and v1.2 clarifications, and the approved DEV-003 v0.3 parent specification/increment plan. It does not amend architecture decisions.

The architecture requires two independent theme experiences, a shared token engine, separate theme configurations and token namespaces, three token layers (primitive, semantic, component), explicit context-aware consumption, validation, preview-before-apply/publish, safe optional-token fallbacks and no cross-context leakage.

**Approval sequence:** The owner can approve the specification decisions and authorize read-only repository inspection in one response. Cursor then returns a verified inventory and exact proposed manifest. Implementation still requires a separate authorization.
