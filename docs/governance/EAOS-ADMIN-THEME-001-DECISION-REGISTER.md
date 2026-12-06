# EAOS-ADMIN-THEME-001 Decision Register

**Task:** EAOS-ADMIN-THEME-001  
**Date recorded:** 4 December 2026  
**Specification:** `docs/architecture/EAOS-ADMIN-THEME-001-Complete-Plan.md`, Version 1.3  
**Stage 0 evidence:** `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-0-INSPECTION-REPORT.md`  
**Stage 1 package:** `docs/tasks/EAOS-ADMIN-THEME-001-STAGE-1-AUTHORIZATION.md`

No earlier EAOS-ADMIN-THEME-001 decision register existed. This file is the authoritative register for D1–D10. It does not rewrite the Stage 0 inspection report. Decisions below were approved after that inspection.

| Status | Meaning |
|---|---|
| Stage 0 inspection | Complete. Pending separate deliverable acceptance. |
| D1–D10 | Owner Approved — 4 December 2026. D2 is amended from the Stage 0 recommendation. |
| Stage 0 deliverable | Accepted — 4 December 2026. Separate from D1–D10 approval and from Stage 1 acceptance. |
| Stage 1, when these decisions were recorded | Prepared for Owner Authorization — Not Authorized. |
| Stage 1, after owner authorization on 4 December 2026 | Accepted — 4 December 2026. Separate from Stage 0 acceptance and from the package-boundary correction. |
| Package-boundary correction, 4 December 2026 | Accepted — 4 December 2026. No change. Separate deliverable. D1–D10 unchanged. |
| Stage 2 | Authorized — 4 December 2026. Scope decisions 1–7 are Owner Decision: Final. Increment 1 (EAOS-ADMIN-THEME-001-S2-I1) is Owner Accepted — 4 December 2026. Increment 2 (EAOS-ADMIN-THEME-001-S2-I2) is Accepted by the EAOS-ADMIN-THEME-COMPLETE-001 assignment. Stage 2 is not accepted. |

No implementation, tests, build, or runtime work was performed to record these decisions. The owner later authorized Stage 1 execution on 4 December 2026. That authorization is not formal acceptance of Stage 0 or of Stage 1. Implementation evidence: `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-1-IMPLEMENTATION-REPORT.md`. The later package-boundary correction does not change D1–D10. Evidence: `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-1-PACKAGE-BOUNDARY-REVIEW.md`.

## Owner acceptance — Stage 1 Package-Boundary Correction

**Owner decision — 4 December 2026: Accepted EAOS-ADMIN-THEME-001 Stage 1 Package-Boundary Correction only.**

The accepted deliverable is the Stage 1 package-boundary correction recorded in `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-1-PACKAGE-BOUNDARY-REVIEW.md`. This is a separate acceptance. It does not accept Stage 0. It does not accept Stage 1 as a whole. Stage 2 is not started and is not authorized. D1–D10 below are unchanged.

The acceptance covers the correction reported by Cursor:

1. The treatment-aware Theme Definition factory moved into `@eaos/ui`.
2. `@eaos/design-tokens` no longer imports internal UI treatment modules.
3. The existing package dependency direction is preserved.
4. No additional shared frontend package was introduced.
5. Approved D1–D10 decisions remain unchanged.
6. Cursor-reported verification: Studio typecheck passed; 27 test files and 218 tests passed; Studio build passed.

That verification is attributed to the Cursor report. This governance record does not describe it as independently verified.

## Owner acceptance — Stage 0, Stage 1, and Stage 2 authorization

**Owner decisions — 4 December 2026:**

1. Stage 0 — Repository Inspection: ACCEPT.
2. Stage 1 — Theme Definition and Profile Contract: ACCEPT.
3. Stage 1 Package-Boundary Correction: Previously Accepted — No change.
4. Stage 2: AUTHORIZE.

These decisions are final. They are not conditional. Stage 0 acceptance, Stage 1 acceptance, and the earlier package-boundary acceptance are separate deliverables. Accepting Stage 0 does not by itself accept Stage 1. Accepting Stage 1 does not change the package-boundary correction. Authorizing Stage 2 does not authorize Stage 3 or any later stage. D1–D10 below are unchanged.

Stage 2 source implementation has not started. The approved plan’s Stage 2 wording overlaps later stages and does not name its component set. That ambiguity is recorded in `docs/governance/reports/EAOS-ADMIN-THEME-001-GOV-02-REPORT.md`. The owner closed it with the Stage 2 scope decisions below.

## Stage 2 scope decisions

**Owner Decision: Final — 4 December 2026.**

No additional conditions were supplied. D1–D10 are unchanged. These decisions close the Stage 2 ambiguities recorded in `docs/governance/reports/EAOS-ADMIN-THEME-001-GOV-02-REPORT.md`. They do not authorize Stage 3 or any later stage.

1. Component set: ACCEPT — Existing `@eaos/ui` exports only.
2. D5 components (Card, Dialog, Tabs, Badge, Alert, Dropdown, Tooltip): DEFER — Do not create them in Stage 2.
3. Density, radius, elevation and motion: ACCEPT — Standardize existing consumption only; new designer settings and treatment integration remain Stage 6.
4. Typography: ACCEPT — Compliance assessment only; full role-to-component/page mapping remains Stage 7.
5. Accessibility: ACCEPT — Record and test existing accessibility behavior; contrast engine and motion authoring remain Stage 9.
6. Navigation and Footer: DEFER — Exclude Admin shell regions from Stage 2.
7. Component states: ACCEPT — Standardize supported existing states; record unsupported states as compliance gaps without inventing behavior.

## Stage 2 Increment 1

**EAOS-ADMIN-THEME-001-S2-I1 — 4 December 2026. Implementation Complete — Pending Owner Review.**

The increment is the DruChi Elements compliance matrix and its inventory test. It does not standardize a component. It does not accept Stage 2. D1–D10 and the seven scope decisions are unchanged. Evidence: `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-2-INCREMENT-1-REPORT.md`.

The Increment 2 authorization on 4 December 2026 records Increment 1 as Owner Accepted. That acceptance does not accept Stage 2.

## Stage 2 Increment 2

**EAOS-ADMIN-THEME-001-S2-I2 — 4 December 2026. Accepted by EAOS-ADMIN-THEME-COMPLETE-001.**

Button consumes the existing semantic color variables and the existing `button-text` role. The public Button API is unchanged. Evidence: `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-2-INCREMENT-2-REPORT.md`.

The EAOS-ADMIN-THEME-COMPLETE-001 assignment lists Increment 2 as accepted work. This register follows that assignment. It does not accept Stage 2 as a whole.

## EAOS-ADMIN-THEME-COMPLETE-001

**4 December 2026. Incomplete — Pending Owner Review.**

The session Theme Builder edits the accepted Theme Definition and previews it without writing `theme.admin` or the visual-treatment stores. Publish, archive, server persistence, and tenant isolation are not implemented. D1–D10 are unchanged. D9 still forbids tenant-owned AppConfiguration. Evidence: `docs/governance/reports/EAOS-ADMIN-THEME-001-COMPLETE-IMPLEMENTATION-REPORT.md`.

## D1 — Secondary and accent foreground

**Owner Approved — 4 December 2026**

Preserve the existing DEV-003B token dictionary values:

- Secondary foreground values: `#e8eef6` and `#243044`.
- Accent foreground: `#ffffff`.

Version 1.3 semantic mappings belong in the new theme profile. Do not silently change the existing DEV-003B dictionary defaults.

Source keys in `src/shared/frontend/design-tokens/src/contract.ts` at the time of this record:

| Dictionary key | Literal |
|---|---|
| `color.secondary` | `#e8eef6` |
| `color.secondaryForeground` | `#243044` |
| `color.accentForeground` | `#ffffff` |

The two secondary literals are the values the owner named. Stage 1 must keep those dictionary literals. The Version 1.3 profile mappings (including Secondary 600 `#7c3aed` and accent foreground Neutral 900 `#0f172a`) are profile assignments, not replacements of those dictionary defaults.

## D2 — Typography scale

**Owner Approved — 4 December 2026. Amended from the Stage 0 recommendation.**

The Stage 0 report recommended a new slider field while leaving the eight multipliers in place. The owner amended that recommendation.

Add a dedicated `typographyScale` value:

- Minimum: `0.6`
- Maximum: `3.0`
- Increment: `0.1`
- Default: `1.0`

Remove the existing eight-value typography scale contract. Do not retain it as a parallel setting, compatibility fallback, or second scale selector.

The new field must have one authoritative contract and deterministic validation.

Typography scaling must affect typography only. Do not scale spacing, component dimensions, control heights, icons, borders, radii, or general layout geometry. Use dedicated typography font-size tokens or variables and corresponding line-height behavior. Do not implement this with global CSS zoom, transforms, or a root font-size change that also scales rem-based layout dimensions.

Audit existing consumers of the eight-value scale and identify required migrations. Do not silently break existing consumers. Document the migration and update affected tests when Stage 1 is authorized. Preserve the distinction between the global typography scale and the named Layout Typography roles.

Consumers identified on 4 December 2026, for the later authorized migration:

| Consumer | Current use |
|---|---|
| `src/shared/frontend/design-tokens/src/contract.ts` | `TYPOGRAPHY_SCALES`, `primitive.typography.*`, `typography.scale`, `readNumber` locked to eight multipliers |
| `src/shared/frontend/design-tokens/src/index.ts` | Re-exports `TYPOGRAPHY_SCALES` and `TypographyScaleId` |
| `src/shared/frontend/ui/src/theme-context.tsx` | Accepts only an eight-value `typography.scale` and sets `--eaos-type-scale` and `--eaos-font-body` |
| `src/clients/web/druchi-studio/src/layout/admin-preferences.ts` | Six named ids mapped onto `TYPOGRAPHY_SCALES`; writes `typography.scale` |
| `src/clients/web/druchi-studio/src/layout/admin-layout.css` | Multiplies font sizes and at least one control `min-height` by `--admin-type-scale` |
| `src/clients/web/druchi-studio/src/elements/ButtonPreview.tsx` | Renders one provider per `TYPOGRAPHY_SCALES` entry |
| `src/clients/web/druchi-studio/src/elements/token-contract.test.ts` | Asserts the eight multipliers and `primitive.typography.md` |
| `src/clients/web/druchi-studio/src/elements/token-resolver.test.ts` | Asserts `1`, `1.6`, `0.8`, and rejection of `2` |
| `src/clients/web/druchi-studio/src/elements/theme-context.test.tsx` | Context overrides `1` and `1.6` |
| `src/clients/web/druchi-studio/src/layout/admin-layout.test.tsx` | Asserts the eight multipliers and studio scale `0.8` |

`0.95` (`sm` in the eight-value contract) is not a multiple of `0.1` from `0.6`. An authorized Stage 1 migration must not round it silently. See the Stage 1 package.

## D3 — Radius scale

**Owner Approved — 4 December 2026**

Add None, XS, SM, and Full.

Preserve the existing approved 6px, 12px, and 16px radius tokens. Do not change their values.

Those existing tokens are `primitive.radius.sm` = `6px`, `primitive.radius.md` = `12px`, and `primitive.radius.lg` = `16px`. The new profile names MD, LG, and XL use the same three lengths. Profile SM is `4px` and must not be assigned onto `primitive.radius.sm`.

## D4 — Admin shell dimensions

**Owner Approved — 4 December 2026**

Retain:

- Top bar: 48px.
- Sidebar expanded: 248px.
- Sidebar collapsed: 76px.

Do not introduce the proposed 56px top bar or 256px/64px sidebar dimensions.

This amends section 15.1.F of Version 1.3 for those three measurements. Right panel `320px` and footer `28px` are unchanged and already match the shell.

## D5 — Missing reusable UI elements

**Owner Approved — 4 December 2026**

Implement the following as shared reusable components in `@eaos/ui` in the relevant later implementation stage:

- Card
- Dialog
- Tabs
- Badge
- Alert
- Dropdown
- Tooltip

Do not substitute Studio-only chrome for the shared component requirement.

This decision does not expand Stage 1 into component implementation.

## D6 — Visual Treatment preset version

**Owner Approved — 4 December 2026**

Use the existing Visual Treatment `schemaVersion: 1` as the preset schema version for now.

Do not introduce a separate per-preset version field or duplicate preset catalogue.

## D7 — Admin preset authorization

**Owner Approved — 4 December 2026**

Keep the six-preset Admin authorization allowlist.

Available choices must be derived from the existing Visual Treatment registry and filtered through the existing authorization rules. Do not create a second independent preset catalogue or bypass authorization to expose all twelve presets.

The allowlist in source is `enterprise-minimal`, `soft-light`, `minimal-elevation`, `frosted-glass`, `midnight-glow`, and `gradient-pro`, enforced by `ADMIN_APPROVED_PRESET_IDS` and `AdminThemeConfigurationRules`.

## D8 — Existing Midnight Glow configuration

**Owner Approved — 4 December 2026**

Preserve the existing saved `theme.admin` and `eaos.admin.visualTreatment.v1` documents.

Do not replace, reset, or overwrite:

- Active slot.
- Selected appearance mode.
- Existing Midnight Glow configuration.
- Existing slot overrides.

Factory defaults apply only when no saved document exists. Any future migration must be explicit, lossless, and separately authorized.

## D9 — Tenant persistence boundary

**Owner Approved — 4 December 2026**

Do not enable `AppConfigurationOwnerType.Tenant` or remove or relax `CK_AppConfiguration_PlatformOwner` as part of this task before trusted tenant routing and an approved tenant persistence design exist.

Do not accept tenant ownership or tenant identifiers from browser input.

## D10 — Dark appearance

**Owner Approved — 4 December 2026**

The fixed `DARK_SURFACE_OVERRIDES` map is not an acceptable generator for a Dark theme.

Light and Dark must have independent semantic mappings. Do not claim that a fixed surface override map generates a complete Dark theme.

Version 1.3 section 15.1 does not publish a separate Dark value table. That gap is recorded in the Stage 1 package. It is not resolved by using `DARK_SURFACE_OVERRIDES`.
