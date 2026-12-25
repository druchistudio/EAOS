# EAOS Semantic Typography Adoption and Enforcement

**Status:** Implemented on the Elements Library branch; final CI verification in progress  
**Branch:** `EAOS-DruChi-Studio-Elements-Library`  
**Shared contract:** `@eaos/ui` semantic typography API  
**Theme source:** `@eaos/design-tokens` appearance roles  
**Preference source:** EAOS User Settings

## 1. Objective

Make the semantic typography contract the shared presentation standard for EAOS web applications. Preserve existing appearance and Admin Shell behavior while aligning shared controls and application surfaces to registered semantic roles.

The semantic role registry in `@eaos/ui` is the naming contract. Existing theme appearance roles in `@eaos/design-tokens` remain the visual default source for compatibility. Each semantic role maps to an existing theme role where one exists; user-level semantic overrides are absolute rem values and take precedence over theme defaults.

## 2. Preference precedence and boundaries

Effective typography precedence:

1. Existing platform/theme appearance role values, including the current global theme typography scale.
2. Application-owned role defaults, where explicitly configured by platform/application code.
3. Authenticated user's per-role semantic override.

The existing tenant Admin Experience contract permits the global `typographyScale` only. It does not permit arbitrary tenant role-size overrides. This work must not relax that authorization or validation rule. Tenant theme appearance and the existing global scale continue to influence mapped default roles through the current theme provider.

## 3. Persistence

- Application-instance user preferences use the existing runtime User Settings endpoint and the existing user + application + instance cache scope.
- SMP operator preferences use the existing management User Settings endpoint and authenticated SMP session identity.
- Browser-local typography storage is a fallback only when the corresponding server-backed User Settings provider is not enabled.
- The server-backed setting is `appearance / typography.roles`, schema version 1. The shared C# `TypographyRoleContract` validates the same 55 registered role IDs and rejects non-object payloads, unknown roles, non-finite/out-of-range values and values outside the `0.025rem` increment before persistence.
- The legacy `appearance / typography` global scale remains unchanged and is not overwritten by per-role values.
- No new database tables, endpoints, or server persistence model are introduced.

## 4. Semantic role-to-theme mapping

The 55-role semantic catalogue maps to the existing 25 theme roles where the concepts align (for example, `page-title` to `page-header-text`, `button-label` to `button-text`, `form-value` to `input-text`, and `data-table-header` to `table-header-text`). Roles without a direct theme counterpart use their registered platform fallback definition.

This mapping preserves existing theme treatment values and the global typography scale until a user explicitly customizes a semantic role.

## 5. Adoption scope

- Shared `@eaos/ui` controls: buttons, form labels/descriptions/errors, text controls, data tables, navigation and common interactive primitives.
- Tenant application runtime: use the existing authenticated runtime User Settings provider.
- DruChi Studio and EAOS SMP: use the existing SMP management User Settings endpoint after the authenticated session is verified.
- Elements Library: retain its dedicated workspace and existing Admin Shell separation.
- Existing application screens: migrate high-reuse shared primitives first; migrate remaining screen-specific content in bounded follow-up batches.

## 6. Enforcement

A repository guard checks newly added or modified lines for direct font-size declarations and arbitrary Tailwind font-size utilities. Central typography/theme implementation files are explicitly exempt because they define the contract itself. The guard is not a substitute for semantic review: new/changed visible text must use a registered `Typography` variant or a shared component that consumes the corresponding canonical theme role and exposes its semantic role.

CI runs the guard together with application type-checks, tests, production builds and browser accessibility checks.

## 7. Accessibility and compatibility

- Native HTML semantics, heading levels, form labels, accessible names and live-region behavior remain intact.
- Font size must not be used to encode status or meaning by itself.
- Text must wrap at narrow viewports and at enlarged user sizes.
- Existing theme, light/dark appearance, visual treatment, and Admin Shell geometry remain authoritative.
- Tailwind CSS v4 source continues to use the configured `tw:` prefix; do not introduce unprefixed or legacy `tw-` syntax in new Tailwind source.

## 8. Explicit exclusions

- No change to tenant role-level typography authorization or server validation.
- No change to theme/visual-treatment persistence, Admin Shell geometry, or shared layout architecture.
- No new database schema or endpoint.
- No blanket claim that all legacy application text has been migrated merely because the guard is installed.

## 9. Delivered adoption

The following shared surfaces now consume registered roles and the same user preference variables:

- Buttons, form labels, descriptions, validation errors, inputs, selects, textareas, radio labels and sliders.
- Data table headings, cells, captions, empty/error states and filter/pagination text.
- Navigation items, group headings, badges, breadcrumbs, tabs, menu items, tooltips, dialogs and accordions.
- Form sections, field groups, form wizards, file-upload status and the shared Admin Shell / Universal Admin Shell.
- Studio page headings and Elements Library headings.

The tenant application runtime mounts `TypographyProvider` inside the existing theme and User Settings providers. Its Settings panel exposes a collapsed per-role editor alongside the retained global typography scale. DruChi Studio/SMP mounts the provider after the authenticated SMP session is verified and uses the management User Settings endpoint. The standalone Elements Library retains its device-local fallback.

The CI workflow tests the server-side typography contract, checks the shared runtime application and DruChi Studio independently (type-check, tests and production builds), then runs Chromium visual/accessibility QA.

## 10. Remaining migration boundary

The shared primitives and shell are adopted, but legacy screen-specific headings, paragraphs and bespoke content outside these shared components have not been exhaustively migrated. The source guard is incremental: it prevents new arbitrary font-size declarations and invalid role attributes in added lines; it does not certify every pre-existing screen. Continue screen-specific migration in bounded product work packages and report their coverage separately.
