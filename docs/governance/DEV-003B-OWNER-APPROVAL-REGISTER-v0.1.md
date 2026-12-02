# EAOS-DEV-003B — Owner Approval Register

**Version:** 0.1  
**Purpose:** Consolidated decisions for the specification and read-only repository inspection. Approval does not authorize implementation.

## A. Scope and governance

**B-APP-01 — Scope**
- [ ] **Recommended:** DTS-179 token engine + DTS-180 Admin/CMS isolation; Button is the first runtime integration target.
- [ ] Alternative: narrower scope (specify).

**B-APP-02 — Dependency**
- [ ] **Recommended:** DEV-003A accepted → DEV-003B → DEV-003C. No parallel C implementation.
- [ ] Alternative: evidence-based change (specify).

**B-APP-03 — Repository inspection**
- [ ] **Recommended:** Authorize the supplied Cursor prompt for read-only inspection now.
- [ ] Alternative: do not authorize inspection.

**B-APP-04 — Implementation authority**
- [ ] **Recommended:** No implementation authorization now. Require inspection report, exact manifest and separate implementation authorization.

## B. Token architecture

**B-APP-05 — Token layers**
- [ ] **Recommended:** Primitive → Semantic → Component, as required by EAOS v1.2.

**B-APP-06 — Package ownership**
- [ ] **Recommended:** Retain/extend existing `@eaos/design-tokens` if inspection confirms it is the approved owner. Do not create a second token package.
- [ ] Alternative: separate architecture decision only if existing package cannot serve.

**B-APP-07 — Canonical dictionary**
- [ ] **Recommended:** EAOS-owned typed, versioned dictionary; freeze final keys/representation only after inventory reconciles existing tokens and Button dependencies.

**B-APP-08 — Value model**
- [ ] **Recommended:** Typed scalar values for color, length, number, font family/weight, line-height, letter-spacing, radius and shadow/elevation. No arbitrary CSS or expression evaluation.
- [ ] Alternative: identify additional types.

**B-APP-09 — Versioning**
- [ ] **Recommended:** Token-contract version independent of component API version; components declare minimum compatible token version and required keys.

**B-APP-10 — Resolution precedence (owner decision)**
- [x] **Recommended:** (1) platform/base design-system defaults, (2) application/product token defaults, (3) active context theme overrides, (4) component-specific overrides only where explicitly permitted. Protected platform constraints cannot be overridden. No implicit deep merge.
- [ ] Alternative: provide a different precedence.

Approved 1 December 2026 in the EAOS-DEV-003B execution authorization, as part of B-APP-01 through B-APP-21. The earlier unchecked box was a documentation discrepancy. The recommended precedence is the implemented order. No further approval is required.

**B-APP-11 — Required/optional tokens**
- [ ] **Recommended:** Missing/invalid required token = validation failure. Optional token = documented deterministic fallback within active context only. Never cross-fallback Admin↔CMS.

## C. Theme contexts and isolation

**B-APP-12 — Context API**
- [ ] **Recommended:** Explicit React provider/context boundary; reuse an existing compliant provider if present. No URL/hostname inference or mutable global active-theme singleton.
- [ ] Alternative: specify another explicit model.

**B-APP-13 — Namespace representation**
- [ ] **Recommended:** Separate canonical Admin and CMS namespaces. Shared components consume normalized semantic aliases supplied only by the active context boundary. If CSS custom properties are used, scope them to the context root.
- [ ] Alternative: fully prefixed CSS variables at every component consumption point.

**B-APP-14 — Shared component**
- [ ] **Recommended:** Same Button may render in both contexts and resolve each context's values without unnecessary public prop changes.
- [ ] Alternative: prohibit cross-context reuse.

**B-APP-15 — Multiple contexts**
- [ ] **Recommended:** Independent Admin/CMS roots can coexist where React tree permits; nested behavior is deterministic and tested if supported.
- [ ] Alternative: one context per application root.

**B-APP-16 — Preview/applied**
- [ ] **Recommended:** Resolver supports candidate/preview and applied token inputs using identical validation/resolution. No save/publish/persistence workflow.

## D. Integration and constraints

**B-APP-17 — Initial component slice**
- [ ] **Recommended:** Button only for first vertical integration unless inspection identifies another already-existing component that is demonstrably ready and justifies inclusion.

**B-APP-18 — Temporary A-2 Studio theme**
- [ ] **Recommended:** Inspect it and recommend retain/adapt/remove after new contract is proven. Any change must be listed in approved manifest; no silent removal.
- [ ] Alternative: leave untouched throughout DEV-003B.

**B-APP-19 — Persistence boundary**
- [ ] **Recommended:** No Theme Designer storage/API, AppConfiguration, tenant DB, SMP, server or provisioning changes.

**B-APP-20 — Dependencies**
- [ ] **Recommended:** No new package unless evidence proves a requirement and owner separately approves exact dependency and rationale.

**B-APP-21 — Manifest size**
- [ ] **Recommended:** 3–5 changed files per atomic Cursor task. If more are needed, stop and propose split/expanded manifest with rationale.

## Approval instruction

A concise owner response can be:

> Approve B-APP-01 through B-APP-21 using all recommended options. Authorize read-only repository inspection only. Approve DEV-003B specification and DTS-179/DTS-180 for inspection planning, not source implementation. Cursor must return exact inventory, proposed manifest, risks and verification commands. Wait for my separate implementation authorization.

Identify any overridden B-APP number and replacement decision.

## Effect
After approval, Cursor may inspect the checkout without modifying it. The report is reviewed before implementation authorization. No source changes, package installation, commit or push are permitted by the inspection approval itself.

## Approval record — 1 December 2026

The execution authorization approved the recommended B-APP-01 through B-APP-21 decisions and then authorized implementation of B-1 through B-4. B-APP-10 is marked above. B-APP-04's original recommendation deferred implementation until a separate authorization; that authorization is the 1 December 2026 execution instruction. This note does not rewrite the earlier recommendation text.

## Closure record — 1 December 2026

The owner accepted the completed increment. The unchecked recommendation boxes above remain the original decision form. They are not open questions.

| Record | Status |
|---|---|
| B-APP-01 through B-APP-21 recommended decisions | Accepted basis of the completed work. B-APP-10 is checked. The other boxes stay as the historical form. |
| B-1 Token contract | **Complete — owner accepted 2026-12-01.** |
| B-2 Token resolver | **Complete — owner accepted 2026-12-01.** |
| B-3 Admin/CMS providers | **Complete — owner accepted 2026-12-01.** |
| B-4 Two-root Button proof | **Complete — owner accepted 2026-12-01.** |
| Automated verification | Accepted. |
| Physical keyboard Tab verification | PASS. |
| `src/clients/web/druchi-studio/tsconfig.tsbuildinfo` | Review completed. Tracked generated metadata was left unchanged. |
| Commit and push | Not performed. |
| Section 10 limitations in the implementation report | Non-blocking. Not converted into new scope. |

Evidence: `docs/governance/reports/EAOS-DEV-003B-IMPLEMENTATION-REPORT.md`, sections 8, 10, 12, and 13.
