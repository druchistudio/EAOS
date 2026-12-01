# DTS-186 — Component Accessibility and Compatibility

**Version:** 0.1  
**Status:** Draft for owner review  
**Parent workstream:** EAOS-DEV-003  
**Authority:** TECH-022; Engineering Governance; EAOS v1.2 Sections 4–5

## 1. Purpose

Define cross-cutting accessibility, behavioral consistency and compatibility requirements for all DruChi Elements public components.

## 2. Accessibility contract

Every interactive component documents and implements:
- Semantic HTML element/role.
- Accessible name and description behavior.
- Keyboard interaction and shortcuts where applicable.
- Focus entry, movement, trapping where appropriate, restoration and visibility.
- Disabled, read-only, selected, expanded, invalid and loading semantics as applicable.
- Screen-reader announcements for dynamic state changes.
- Label, hint and error association.
- Contrast and non-color-only state indication.
- Reduced-motion behavior where animation is present.

Do not use ARIA to recreate semantics already provided by native HTML elements. Do not apply roles that contradict the underlying control behavior.

## 3. Keyboard and focus behavior

- All interactive functionality is keyboard operable.
- Focus order follows logical reading and interaction order.
- Focus is not hidden behind overlays or sticky application chrome.
- Dialogs/popovers manage focus according to their interaction pattern and restore focus to the invoking control when closed.
- Escape behavior is consistent and documented.
- Menus, tabs, radio groups and listbox-like controls follow their chosen keyboard pattern consistently.
- No keyboard trap except within a modal interaction where focus containment is intentional and escape/close behavior is available.

## 4. Visual and responsive behavior

- Components support narrow widths and text enlargement.
- Avoid fixed heights where content may wrap.
- Text remains readable at all eight typography options.
- Theme tokens provide contrast-safe states for hover, focus, active, disabled, selected and error.
- Motion respects reduced-motion preferences.
- Components do not rely on color alone to communicate state.
- Admin and CMS context styles remain isolated.

## 5. Compatibility policy

Each public component contract records:
- Introduced version.
- Supported public props/variants.
- Deprecated props and replacement guidance.
- Breaking-change status.
- Minimum compatible token/theme contract version.
- Consumer migration notes where required.

Non-breaking changes:
- Additive optional prop with safe default.
- Additive variant where existing behavior is unchanged.
- Internal foundation change that preserves public behavior.

Potentially breaking changes:
- Removing/renaming props or exports.
- Changing defaults or callback semantics.
- Changing keyboard behavior.
- Removing/renaming required tokens.
- Changing controlled/uncontrolled behavior.
- Changing component semantics or accessibility behavior.

Breaking changes require a versioned migration plan and approval under engineering governance.

## 6. Test strategy

- Automated component tests for semantics, labels, keyboard and state transitions.
- Accessibility automation where available in the approved toolchain.
- Manual keyboard and screen-reader validation for representative complex controls.
- Visual regression across Admin/CMS themes and typography sizes.
- Responsive checks at agreed breakpoints.
- Consumer compile/build tests for SMP, DruChi Studio and tenant application.
- Architecture test for prohibited foundation imports outside DruChi Elements.

Exact tooling is inherited from the existing repository. Do not add dependencies or choose new test frameworks in this specification.

## 7. Acceptance criteria

- Each public component has an accessibility contract.
- Keyboard and focus behavior is testable and consistent.
- Text enlargement and responsive layouts do not hide content/actions.
- Admin/CMS theme isolation is verified.
- Public API compatibility and deprecation policy is documented.
- The three consuming applications compile against the public API.
