# DTS-178 — shadcn/ui and Radix Adapter Strategy

**Version:** 0.1  
**Status:** Draft for owner review  
**Parent workstream:** EAOS-DEV-003  
**Authority:** TECH-006; TECH-022; REPO-015; Engineering Governance

## 1. Decision

shadcn/ui and its underlying Radix primitives are the initial implementation foundation only. DruChi Elements owns the stable application-facing API. The foundation is an internal implementation detail and may be replaced through a governed migration; replacement is not assumed to be zero-effort.

## 2. Architectural boundary

Allowed dependency direction:

`SMP / DruChi Studio / Tenant Application → DruChi Elements public API → internal shadcn/Radix adapters`

Forbidden:
- Consumer applications importing `shadcn/ui`, `@radix-ui/*`, or internal foundation component paths directly.
- Public DruChi Elements APIs requiring consumers to understand Radix-specific prop/type names.
- Foundation packages importing application-specific modules.
- Global CSS or resets injected by individual components.
- A second component abstraction layer in each application.

The exact package names and import paths must follow the approved frontend workspace design and existing repository.

## 3. Adapter responsibilities

DruChi Elements adapters:
- Translate EAOS-owned props and variants into foundation-specific props.
- Normalize default sizes, variants, class composition and state behavior.
- Apply semantic and component tokens.
- Preserve keyboard, focus and accessibility semantics.
- Hide foundation-specific composition details unless intentionally part of the EAOS API.
- Isolate foundation-specific dependencies and CSS.
- Provide a consistent contract across all three consuming applications.

An adapter must not:
- Change the meaning of the public API based on consuming application.
- bypass authorization or tenant context.
- embed business validation or data persistence.
- expose raw foundation component references as the public API.

## 4. Styling boundary

- Tailwind CSS remains the approved styling foundation.
- Foundation-specific classes/utilities are composed internally.
- Public variants are semantic EAOS variant values, not arbitrary shadcn class strings.
- Theme values are sourced from the EAOS design-token contract.
- Component styles must be scoped and avoid global side effects.
- Arbitrary consumer class overrides may be supported only as a documented escape hatch; they must not be required for ordinary use and must not bypass accessibility or theme requirements.

## 5. Replacement and upgrade policy

A foundation upgrade or replacement requires:
1. Dependency and license/security review.
2. Public API compatibility analysis.
3. Adapter impact analysis.
4. Visual comparison across supported theme contexts.
5. Behavioral and keyboard interaction verification.
6. Accessibility verification.
7. All-three-consumer build and smoke test.
8. Migration notes for any unavoidable public behavior change.
9. Owner approval where an approved invariant or public contract changes.

A foundation upgrade that changes only internal implementation may proceed under normal task approval if public behavior remains compatible. A breaking public contract change requires a new ADR/specification revision and explicit owner approval.

## 6. Verification requirements

- Static architecture check for forbidden imports outside DruChi Elements.
- Package dependency graph check.
- Public API consumer fixture compiles without foundation packages.
- Adapter tests verify props, variants, state and event forwarding.
- Visual and accessibility checks verify no regressions across Admin and CMS themes.

## 7. Acceptance criteria

- Foundation-specific dependencies are isolated to the approved internal boundary.
- Consumer imports remain stable if the internal foundation changes.
- Public props/types do not force consumer coupling to Radix/shadcn.
- Theme tokens and accessibility semantics are preserved by adapters.
- Replacement/upgrade policy is documented and testable.

## 8. DEV-003A scope amendment — 2 December 2026

The text above remains draft v0.1. It is not approved by this note.

On 2 December 2026 the owner deferred this adapter strategy from the narrowed DEV-003A acceptance boundary. Record: `docs/governance/EAOS-DEV-003A-SCOPE-AMENDMENT-v0.1.md`. The historical adapter requirements stay in this draft. This note does not approve DTS-178, does not implement an adapter, and does not accept DEV-003A.
