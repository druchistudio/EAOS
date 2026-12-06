# EAOS-ADMIN-THEME-001-GOV-02 — Acceptance and Stage 2 Scope

**Task ID:** EAOS-ADMIN-THEME-001-GOV-02  
**Date:** 4 December 2026  
**Status:** Governance reconciliation complete. Stage 2 is authorized. Source implementation has not started.  
**Plan:** `docs/architecture/EAOS-ADMIN-THEME-001-Complete-Plan.md`, Version 1.3, section 22

No application source, test, package manifest, or lockfile was edited. Implementation reports were not rewritten.

## Owner decisions recorded

These decisions are final. They are not conditional.

1. Stage 0 — Repository Inspection: ACCEPT.
2. Stage 1 — Theme Definition and Profile Contract: ACCEPT.
3. Stage 1 Package-Boundary Correction: Previously Accepted — No change.
4. Stage 2: AUTHORIZE.

Stage 0 acceptance, Stage 1 acceptance, and the package-boundary acceptance remain separate deliverables. Authorizing Stage 2 does not authorize Stage 3 or any later stage. D1–D10 are unchanged.

## Governance files updated

| File | Change |
|---|---|
| `docs/governance/EAOS-ADMIN-THEME-001-DECISION-REGISTER.md` | Recorded the four decisions. D1–D10 headings and approval lines were not rewritten. |
| `docs/governance/EAOS-CURRENT-STATE.md` | Current statuses updated in section 1, section 5.6, the deliverable table, and constraint 16. |
| `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md` | Main task row updated. The package-boundary correction row stays Accepted — 4 December 2026. |
| `docs/governance/EAOS-CHANGELOG.md` | Appended the GOV-02 entry. Earlier entries were not rewritten. |
| `docs/governance/reports/EAOS-ADMIN-THEME-001-GOV-02-REPORT.md` | This report. |

Not modified: the Stage 0 inspection report, the Stage 1 implementation report, the package-boundary review, and the GOV-01 report.

## Repository

| Item | Value |
|---|---|
| Branch | `feature/EAOS-PRODUCT-001` |
| HEAD | `608cd1d21f935731c1464775a8e578d8105db046` |
| Working tree | Already dirty with Stage 1 source, treatment sources, Studio, server, and governance edits. Those changes were preserved. |
| Git writes | None. |

## Exact Stage 2 scope from the plan

Section 22, Stage 2 — DruChi Elements standardization, is the whole stage definition:

- Update components to consume semantic tokens.
- Standardize typography role consumption.
- Standardize component states.
- Standardize density, radius, elevation and motion.
- Build theme-compliance matrix.
- Add automated compliance tests.

**Exit:** Core components pass agreed compliance checks.

Section 16 is the consumption standard that Stage 2 names through those bullets. Section 16.1 lists Button, Input, Card, DataTable, Dialog, Tabs, Badge, Dropdown, Tooltip, Navigation, Form controls, and Footer. Section 16.2 lists Default, Hover, Active/Pressed, Focus, Selected, Disabled, Loading, Read-only, Error, and Success. Section 16.3 requires a matrix with semantic tokens, typography roles, radius/elevation/density/motion, interactive states, accessibility status, and test evidence. Section 21.6 says each component is checked for semantic colors, typography role, density/radius/elevation/motion, interactive states, and accessibility.

## Dependencies on accepted work

- Stage 0 supplies the inventory of tokens, ThemeProvider, DruChi Elements, and Admin/CMS boundaries.
- Stage 1 supplies the Theme Definition, semantic profile, typography roles, `typographyScale`, profile radius names, and the treatment reference. The live admin shell still resolves dictionary colors unless an appearance is passed.
- The accepted package boundary stays: `@eaos/ui` may depend on `@eaos/design-tokens`. Design-tokens must not import internal UI treatment files. The treatment-aware factory stays in `@eaos/ui`.

D1–D10 constrain any later Stage 2 edit:

- D1: dictionary color literals stay. Profile mappings apply only through the theme profile.
- D2: `typographyScale` is 0.6–3.0 step 0.1, default 1.0, and scales typography only.
- D3: primitive radii stay 6px, 12px, and 16px. Profile radius names stay distinct.
- D4: shell dimensions stay 48px, 248px, and 76px.
- D5: Card, Dialog, Tabs, Badge, Alert, Dropdown, and Tooltip, when built, are shared `@eaos/ui` components. Studio chrome is not a substitute. D5 does not name the stage.
- D6 and D7: treatment schema version stays 1, and the admin allowlist stays the existing six presets. Stage 6 owns treatment integration.
- D8: saved `theme.admin` and visual-treatment documents stay in place.
- D9: tenant ownership stays disabled.
- D10: Light and Dark stay independent. `DARK_SURFACE_OVERRIDES` is not a Dark theme generator.

## Exclusions

The plan assigns these to later stages. Stage 2 authorization does not include them:

- Stage 3 storage, tenant isolation, and publication audit.
- Stage 4 palette catalogue and shade editing.
- Stage 5 semantic and navigation authoring screens.
- Stage 6 component, density, radius, elevation, and visual-treatment settings, including the twelve-preset renderer integration.
- Stage 7 typography slider and role-to-page mapping. The numeric scale already exists from Stage 1.
- Stage 8 Light/Dark authoring and runtime selection.
- Stage 9 contrast engine, motion authoring, and live preview. Section 17 and section 18 belong there.
- Stage 10 publishing.
- A new component library, CSS framework, or CMS designer, under section 24.

`@eaos/ui` currently exports Button, Input, Textarea, Select, Checkbox, RadioGroup, Switch, DatePicker, TimePicker, DateRangePicker, FileUpload, Label, Description, ErrorMessage, form composition, DataTable, and ThemeProvider. It does not export Card, Dialog, Tabs, Badge, Alert, Dropdown, or Tooltip. Navigation and Footer are admin-shell regions, not elements in that package.

## Ambiguities

Source implementation is stopped here because the plan conflicts with itself and with D5. Closing these is an owner decision. This report does not choose one reading.

1. **Component set.** Stage 2 says “components” and its exit says “core components” and “agreed compliance checks,” without a list. Section 16.1 is a twelve-row table. D5 names seven components and says “the relevant later implementation stage,” not Stage 2. Alert is in D5 and in section 17, and is absent from section 16.1.
2. **Create versus update.** Stage 2 says “Update components.” That fits elements that already exist. Creating Card, Dialog, Tabs, Badge, Alert, Dropdown, and Tooltip would add components the stage text does not name. D5 forbids substituting Studio chrome, but it does not say Stage 2 is the creation stage.
3. **Overlap with Stage 6.** Stage 2 says standardize density, radius, elevation, and motion. Stage 6 also owns density, radius, elevation, and visual treatment. The plan does not say which stage changes component geometry and which stage only adds designer settings.
4. **Overlap with Stage 7.** Stage 2 says standardize typography role consumption. Section 23’s typography checklist says “Actual components consume the roles” under the typography group that Stage 7 implements. Both stages claim component consumption.
5. **Overlap with Stage 9.** Section 16.3 includes accessibility status. Section 18 and Stage 9 own contrast validation. A Stage 2 matrix can record a gap. Implementing the contrast engine in Stage 2 would take Stage 9 work.
6. **Navigation and Footer.** Section 16.1 includes them. They are not current `@eaos/ui` elements. Stage 5 owns navigation and footer authoring. Stage 2 does not say whether the admin shell is in scope.
7. **State list.** Section 16.2 requires Loading, Read-only, Error, and Success on every reusable interactive component. Several existing controls have no such state. The plan does not say whether Stage 2 adds those states or records them as absent.

## Proposed increments

These increments are not started. They are not safe to execute until the ambiguities above are closed. They follow the existing package direction: changes stay in `@eaos/ui` and its Studio tests, and design-tokens does not import UI internals.

1. Record a compliance matrix for the elements `@eaos/ui` already exports, using section 16.1 and 16.2 as the checklist. Mark Card, Dialog, Tabs, Badge, Dropdown, Tooltip, Navigation, and Footer as absent. Do not add Alert unless the owner adds it to the Stage 2 list.
2. Change Button only, so it consumes semantic button colors and the Button Text role. Keep control height, radius, and icon size off `typographyScale`.
3. Change Input, Textarea, Select, and the shared form control classes for surface, border, focus, input text, placeholder, and validation border.
4. Change DataTable for header text, cell text, and row colors.
5. Add only the states the owner assigns to Stage 2. Do not invent Loading, Read-only, or Success on controls that do not have them until that decision exists.
6. Leave density, elevation, and motion unchanged unless the owner assigns that behavior to Stage 2 rather than Stage 6 or Stage 9.
7. Do not create the D5 components in this sequence unless the owner assigns their creation to Stage 2.

## First increment and verification

No first code increment is cleared.

The candidate, after the owner resolves ambiguity 1, is increment 1: a compliance matrix and a Studio test that fails when an existing `@eaos/ui` element is missing from the matrix and that records the section 16 components which are not exported. Verification for that increment would be `pnpm --filter @eaos/druchi-studio typecheck` and the new matrix test. It would not change rendered components.

Behavior-changing work, starting at Button, stays blocked by ambiguities 2 through 7.

## Blockers

The seven ambiguities above are the blocker. Stage 2 is authorized. Source implementation was not begun, because choosing a component set or a stage boundary would be a new scope rather than the approved plan.
