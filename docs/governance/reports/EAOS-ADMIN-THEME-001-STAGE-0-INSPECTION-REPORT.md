# EAOS-ADMIN-THEME-001 — Stage 0 Inspection Report

**Task ID:** EAOS-ADMIN-THEME-001-S0  
**Status:** Stage 0 — Inspection Complete, Pending Owner Review  
**Date:** 4 December 2026  
**Specification inspected:** `docs/architecture/EAOS-ADMIN-THEME-001-Complete-Plan.md`  
**Specification identity:** Document ID `EAOS-ADMIN-THEME-001`, **Version 1.3**, dated 4 December 2026  
**Specification status line:** “Final implementation baseline — Version 1.3; Stage 0 ready to begin.”  
**Parent task:** EAOS-ADMIN-THEME-001 is **not** implemented and **not** accepted.

This report is inspection and planning only. No application source, schema, API, theme storage, Visual Treatment registry, or UI implementation was changed.

---

## 1. Repository baseline

| Item | Recorded value |
|---|---|
| Repository | `D:\GitHub\EAOS\DruChi-EAOS` |
| Branch | `feature/EAOS-PRODUCT-001` (tracks `origin/feature/EAOS-PRODUCT-001`) |
| HEAD | `608cd1d21f935731c1464775a8e578d8105db046` (`608cd1d` — `dev-003 pahse1`) |
| Branch switch, commit, push, reset, clean, stash | Not performed |

The working tree was already dirty before this inspection. That uncommitted work is the implementation baseline and was preserved.

Tracked modifications present before and after inspection include governance files, Studio shell, design-token consumers, AppConfiguration, Host, Plugin Platform, and UI primitives (`button.tsx`, `input.tsx`, `select.tsx`, `data-table.tsx`). Untracked work includes the Version 1.3 plan, Visual Treatment sources under `src/shared/frontend/ui/src/treatment/`, Studio layout and visual-treatment screens, the tenant application client, platform-authoring server code, and prior implementation reports. The Stage 0 report and the governance status notes added by this task are the only files this inspection wrote.

Inspection commands (read-only):

- `git rev-parse --abbrev-ref HEAD`
- `git rev-parse HEAD`
- `git status --short` and `git status -sb`
- `git log -5 --oneline`

No tests, builds, package installs, migrations, or database commands were run. Nothing in this report claims a test passed.

---

## 2. Inspection scope and method

The authoritative document is the Version 1.3 plan named above. No older theme-builder note was used as a substitute.

Source was read directly for:

- `@eaos/design-tokens` (`src/shared/frontend/design-tokens/src/`)
- `@eaos/ui` public exports and form/table/button primitives (`src/shared/frontend/ui/src/`)
- Visual Treatment registry, schema, renderer, permissions, and storage (`src/shared/frontend/ui/src/treatment/`)
- DruChi Studio Theme Designer, admin shell, and Admin Theme screen
- AppConfiguration ownership and `AdminThemeConfigurationRules`
- Prior visual-treatment reports for the recorded Admin Configuration B

Browser localStorage was not treated as the store for published or tenant-owned themes. Where a browser key exists, it is recorded as a browser preference or designer mirror.

---

## 3. Existing architecture

Three layers already exist, but they are not the Version 1.3 Theme Definition.

1. **DEV-003B token contract** (`TOKEN_CONTRACT_VERSION = "1"`). Primitives, semantic colors, three radii, and eight typography multipliers. `resolveTheme` applies product, context, and component overrides. `ThemeProvider` requires an explicit `admin` or `cms` context and does not infer context from the URL.
2. **Studio Theme Designer prototype.** Six browser-local fields: primary, accent, surface, background, one radius number, and a font name. Key: `eaos.studio.themeTokens.prototype.v1`.
3. **Visual Treatment system.** Shared schema version `1`, shared renderer, twelve compile-time presets, separate Studio and Admin browser documents, and a platform-owned AppConfiguration document (`theme.admin`) for Commerce and Academy application shells.

Accepted DEV-003B values present in `defaultDesignTokens` and `tokenDictionary`:

| Token | Value in source |
|---|---|
| Primary | `#2563eb` (`primitive.color.blue`) |
| Accent | `#14b8a6` (`primitive.color.teal`) |
| Surface | `#ffffff` (`primitive.color.white` via `color.surface`) |
| Background | `#f5f7fb` (`primitive.color.page`) |
| Radii | `primitive.radius.sm` `6px`, `md` `12px`, `lg` `16px` |

These values were not modified.

### 3.1 Theme Designer capabilities

The Studio screen is `ThemeDesigner` in `src/clients/web/druchi-studio/src/App.tsx`. It is not the Admin Theme Designer. The Admin Theme screen is `AdminThemeScreen` and edits Visual Treatment documents, not a Theme Definition.

| Capability | Classification | Evidence |
|---|---|---|
| Open Theme Designer | Implemented and present in Studio navigation | `App.tsx` section `"Theme Designer"` |
| Edit four brand colors | Implemented but incomplete | Color picker plus hex display. No RGB/HSL, no five palettes, no ten shades |
| Edit one radius and one font name | Implemented but incomplete | Range `4`–`24`. Font options: Inter, Roboto, System UI. Not the role dictionary |
| Save | Implemented but incomplete | Writes the six-field JSON to `eaos.studio.themeTokens.prototype.v1` on every change. Save button only flashes a local “saved” state |
| Reset | Implemented for the six fields only | Restores `defaultTokens` |
| Live preview | Present but not verified in this stage | Static markup inside the designer, not DruChi Elements |
| Clone, delete, publish, archive | Not implemented | No theme identity, version, or lifecycle |
| Import / export | Not implemented | No theme-definition file contract |
| Palette regeneration | Not implemented | No generator and no impact report |
| Draft / published versions | Not implemented | No Theme Definition record |
| Admin vs CMS theme contexts | Implemented and verified by existing contract tests in source (tests not re-run) | `THEME_CONTEXTS = ["admin", "cms"]`; `ThemeProvider` and `resolveTheme` reject a missing or crossed context |
| ThemeProvider and resolver | Implemented. Contract must stay | `resolveTheme`, `ThemeProvider`, `useTheme` |
| Server persistence of Theme Designer tokens | Not implemented | DEV-002 recorded Theme Designer server persistence as out of scope. The prototype key remains browser-local |
| Admin Theme Designer (visual treatment) | Implemented for treatment documents, incomplete against Version 1.3 | See section 5 |

Exported token APIs to preserve: `defaultDesignTokens`, `tokenDictionary`, `validateDictionary`, `validateTokenInput`, `resolveTheme`, `TOKEN_CONTRACT_VERSION`, `THEME_CONTEXTS`, `TYPOGRAPHY_SCALES`, `BUTTON_TOKEN_REQUIREMENTS`.

---

## 4. Component inventory

DruChi Elements that exist today live in `@eaos/ui`. There is no Card, Dialog, Tabs, Badge, Alert, Dropdown, or Tooltip component. Studio layout supplies sidebar, top bar, info panel, and status bar as application chrome, not as shared elements.

Token consumption today is Tailwind semantic utilities (`bg-primary`, `border-input`, `text-inherit`) plus `--color-*` variables emitted by `ThemeProvider` for: primary, primaryForeground, secondary, secondaryForeground, accent, accentForeground, accentSubtle, background, surface, input, focus. Radius tokens are in the dictionary. `button.radius` references `radius.sm` (`6px`). Components still use the Tailwind `rounded-md` utility rather than a radius token variable.

Typography consumption is one variable, `--eaos-font-body`, derived from `typography.scale`. There is no named role dictionary.

| Component | Source path | Existing tokens | Typography roles | States | Gaps |
|---|---|---|---|---|---|
| Button | `src/shared/frontend/ui/src/button.tsx` | Variant classes use primary, secondary, accent, background, input. Focus ring uses theme focus color. Optional treatment overlay | One scaled body size per `sm`/`md`/`lg`. No Button Text role | default, hover (color), focus-visible, disabled (opacity). No loading, selected, read-only, error, success. No destructive variant | Variants are `default`, `secondary`, `outline`, `ghost` only. Radius is `rounded-md`, not the theme radius scale. Sizes use fixed `min-h-*` and padding |
| Input | `src/shared/frontend/ui/src/input.tsx` via `form-control.ts` | `border-input`, `bg-background`, focus ring `--color-focus` | `--eaos-font-body` for value and placeholder | focus-visible, disabled, `aria-invalid` outline, pending attribute | Placeholder is `opacity-60`, not Placeholder Foreground. No success border. No read-only styling. Background is page background, not Surface |
| Textarea | `textarea.tsx` | Same as Input | Same body size | Same as Input | Same gaps. Min height is `min-h-24` |
| Select | `select.tsx` | Same text-control classes. Native `<select>` | Body size | focus, disabled, invalid | Not a dropdown menu component. No elevation or motion tokens |
| Checkbox, Radio, Switch | `checkbox.tsx`, `radio.tsx`, `switch.tsx` | `border-input`, `bg-background`, `text-primary` / `checked:bg-primary` | Legend/label uses body size | focus, disabled, invalid | No selected-token pair beyond native accent. Switch geometry is `h-6 w-11` |
| Label | `label.tsx` | Inherited color | Body size, not Form Label Text | disabled opacity | Same size as Input |
| Description | `description.tsx` | Inherited color | Body size, not Helper Text | none | No muted token |
| ErrorMessage | `error-message.tsx` | Inherited color plus outline | Body size | error text only | Not a status color token (no error background/border/foreground) |
| RequiredIndicator | `required-indicator.tsx` | Presentational | none | none | Not theme-driven |
| Form, FormField, FieldGroup, FieldArray, FormSection, FormWizard | matching files under `ui/src/` | Inherit control tokens | All headings and descriptions use `--eaos-font-body` | Wizard step status text | No Section Header, Panel Title, or Helper roles |
| DatePicker, TimePicker, DateRangePicker, FileUpload | matching files | Text-control or button-like classes | Body size | focus, disabled, invalid where wired | No separate component theme contract |
| DataTable | `data-table.tsx` | Header uses `--color-background` fallback `#f5f7fb`. Cells use `--color-surface` and `--color-input`. Retry uses `bg-primary`. Treated mode uses renderer variables | Header and cells both use body size. Header adds `font-medium` | sort button focus; row selection is a data attribute; treated hover/selected come from renderer CSS | No alternate-row token. No Table Header Text vs Table Cell Text. Density is padding `px-3 py-2`, not a density token |
| Card | Not in `@eaos/ui` | Studio CSS `.panel`, `.stat-card`, `.welcome-card` | Arbitrary pixel sizes in `styles.css` and `admin-layout.css` | hover not standardized | No card token group |
| Dialog | Not in `@eaos/ui` | `AdminThemeScreen` builds a treated surface and traps focus | Inspector CSS uses fixed `11px`/`12px` | Escape, Tab cycle, inert background | Not a shared element. No title-bar token group |
| Tabs | Not in `@eaos/ui` | `AdminInfoPanel` tab buttons | Pixel sizes times `--admin-type-scale` | pressed/selected via `aria-pressed` | No independent tab-bar contract |
| Dropdown | Not in `@eaos/ui` | Native Select only | Body size | see Select | No menu surface, elevation, or motion |
| Badge / Alert | Not in `@eaos/ui` | Studio `.scope-pill`, `.status-dot` | Fixed CSS | none | No status semantic tokens |
| Navigation | `layout/AdminSidebar.tsx`, `AdminTopBar.tsx`, `AdminInfoPanel.tsx` | Theme variables with hex fallbacks. Active item uses accent inset border `3px`. Treatment shell overrides surfaces from `--vt-*` | Pixel sizes times `--admin-type-scale`, not named roles | hover, current page, collapsed, mobile drawer | Sidebar/top/panel/footer are not independently tokenized as Version 1.3 requires |
| Footer / status | `layout/AdminStatusBar.tsx`, `.admin-status-bar` | Surface/line variables; treatment fallback when `[data-vt-shell]` | `11px * scale` | none | Height `28px` matches the profile default. Colors and type do not |
| Focus utilities | `theme-context.tsx`, `form-control.ts`, `treatment/render.ts` | `--color-focus`, `--tw-ring-color`, `focus-visible:ring-2` | n/a | focus-visible | Ring width/offset are utility classes (`2` / `2`), not theme settings |
| Treatment surface | `treatment/surface.tsx`, `host.tsx`, `render.ts` | Treatment schema colors, plus `--color-focus` and `--color-primary` fallbacks | Renderer chooses readable text (`#172033` or `#f8fafc`) | hover/focus/active/selected/disabled opacity inside the treatment | Decorative layer. Must stay separate from semantic meaning |

### 4.1 Hardcoded values that block theme compliance

- **Colors.** Studio `styles.css` still paints the sidebar (`#111a2b`), brand gradient, and many panels with literals. `admin-layout.css` overrides many of those when `.admin-layout` is present, but fallbacks remain (`#243044`, `#172033`, `#2563eb`, `#14b8a6`, `#f5f7fb`, `#ffffff`). Treatment inspector CSS (`treatment-screen.css`) is almost entirely literal (`#d5deea`, `#24477f`, `#fff8ee`). Renderer fallbacks include `#2563eb`, `#0f1724`, `#ffffff`, `#000000`.
- **Typography.** Admin shell uses `calc(Npx * var(--admin-type-scale))` at 10, 11, 12, 13, 14, 21, 23, and 26 px. Elements share one `--eaos-font-body`. No role dictionary exists. Section 10.3 roles are all missing.
- **Radii, dimensions, spacing.** Approved radii exist as tokens. Components use Tailwind spacing (`px-3`, `py-2`, `min-h-8/9/10`, `rounded-md`, `size-4`, `h-6 w-11`). Shell geometry in source: sidebar `248px` (collapsed `76px`) in `styles.css`; top bar `48px`; right panel `320px`; status bar `28px`. Version 1.3 defaults are sidebar `256px` / `64px` and top bar `56px`. Those profile numbers are not what the shell uses today.
- **Components that do not consume a full semantic map.** Every element above. The dictionary has no status, muted, overlay, selection, navigation, card, dialog, table, or input semantic groups.
- **Incomplete interaction states.** Shared interactive elements do not implement the full set in section 16.2 (loading, read-only, success, and a real selected state are absent on Button and inputs). Disabled is opacity, which Version 1.3 says must not be the only disabled meaning.
- **Accessibility utilities that do exist.** `contrastRatio` and `luminance` in `treatment/color.ts`. `readableText` picks between `#172033` and `#f8fafc`. `ThemeProvider` disables button transitions under `prefers-reduced-motion`. Admin layout does the same for sidebar and info panel. Form controls expose `aria-invalid`, `aria-describedby`, and `aria-busy`. These do not constitute a theme-wide contrast report.
- **Component-level theme overrides.** Dictionary allows `button.radius` (`componentOverride: "allowed"`). `button.focus` forbids component override. `ThemeProvider` accepts `componentOverrides` and passes them to `resolveTheme`.
- **Shared contracts that must not be rewritten to close these gaps.** `TOKEN_CONTRACT_VERSION`, protected primitives, `ThemeProvider` context rules, `resolveTheme` precedence, treatment schema version `1`, and the treatment renderer. New semantic and role tokens should be added by an approved contract extension, not by replacing these files’ behavior.

### 4.2 Scale versus layout geometry

`ThemeProvider` sets `--eaos-type-scale` and `--eaos-font-body: calc(1rem * var(--eaos-type-scale))` on the theme root. It does **not** change the document root font size. Element font sizes that use `--eaos-font-body` therefore scale type without scaling every `rem` in the page.

The admin shell does not follow that boundary. `--admin-type-scale` multiplies font sizes **and** at least one control measurement (`min-height: calc(36px * var(--admin-type-scale))` in `admin-layout.css`). A future Typography Scale must not reuse that pattern.

The current scale is also not the Version 1.3 slider. `TYPOGRAPHY_SCALES` has eight multipliers: `0.8, 0.9, 0.95, 1, 1.1, 1.2, 1.4, 1.6`. `validateTokenInput` rejects any other number. Admin layout exposes six of those eight by name (`xxs`, `sm`, `md`, `lg`, `xl`, `xxxl`). Default is `md` (`1`), which matches the numeric default `1.0`, but the selectable set does not.

---

## 5. Visual Treatment registry and storage

Authoritative catalogue: `treatmentPresets` in `src/shared/frontend/ui/src/treatment/presets.ts`. Lookup: `listPresets()`, `findPreset(id)`. Schema: `TREATMENT_SCHEMA_VERSION = 1` in `types.ts`. Renderer: `renderTreatment` in `render.ts`. Validation: `validateTreatment`.

There is **no per-preset version field**. The only version is the shared schema version `1`. `Preset` carries `id`, `name`, `description`, `category`, `components`, `modes`, `thumbnail`, `page`, and `treatment`.

### 5.1 Exact twelve presets

Recorded from `treatmentPresets` in source order. IDs and names are copied from that array.

| # | ID | Name | Description in source | Category | Declared components |
|---|---|---|---|---|---|
| 1 | `glass-neon` | Glass Neon | Glass surface, gradient border, and ambient cyan glow. | glass | button, card, panel, dialog, surface |
| 2 | `aurora` | Aurora | Dark gradient surface with a colored glow and translucent edge. | gradient | button, card, panel, dialog, surface |
| 3 | `frosted-glass` | Frosted Glass | Blurred translucent surface with a subtle border. | glass | button, card, panel, dialog, surface |
| 4 | `soft-neumorphic` | Soft Neumorphic | Raised surface with a soft dual shadow. | neumorphic | card, panel, surface |
| 5 | `inset-neumorphic` | Inset Neumorphic | Inset surface with inner dual shadows. | neumorphic | card, panel, surface |
| 6 | `gradient-pro` | Gradient Pro | Gradient background with a matching gradient border. | gradient | card, panel, button, dialog, surface |
| 7 | `midnight-glow` | Midnight Glow | Dark surface with violet and cyan glow. | elevation | button, card, panel, dialog, surface |
| 8 | `minimal-elevation` | Minimal Elevation | Solid surface with a restrained shadow. | elevation | button, card, panel, dialog, form, table, surface |
| 9 | `crystal` | Crystal | Translucent surface with an inner highlight and blur. | glass | button, card, panel, dialog, surface |
| 10 | `aurora-mesh` | Aurora Mesh | Layered radial gradients with soft color transitions. | gradient | card, panel, surface |
| 11 | `enterprise-minimal` | Enterprise Minimal | Neutral surface with a restrained border and elevation. | minimal | button, card, panel, dialog, form, table, surface |
| 12 | `soft-light` | Soft Light | Pale surface, a subtle gradient, and soft elevation. | minimal | button, card, panel, dialog, form, table, surface |

`GALLERY_PRESET_IDS` is a **subset of ten**. It omits `aurora-mesh` and `soft-light`. Studio’s initial gallery is built from that subset, then adds a second Enterprise Minimal element labeled “Reuse target”. The Theme Designer must not treat `GALLERY_PRESET_IDS` as the catalogue.

### 5.2 Admin allowlist (six of twelve)

`ADMIN_APPROVED_PRESET_IDS` in `permissions.ts`, duplicated in `AdminThemeConfigurationRules.ApprovedPresets`:

`enterprise-minimal`, `soft-light`, `minimal-elevation`, `frosted-glass`, `midnight-glow`, `gradient-pro`.

Admin also rejects mesh gradients, neumorphism, noise, decorative shapes, per-side borders, blur above 16px, elevation above 3, transforms, and hover presets other than `none` and `brighten`. Studio has no preset allowlist (`presetSelectionIssue` returns null for `studio`).

Several registered presets are therefore visible to Studio and **not** selectable in Admin: `glass-neon`, `aurora`, `soft-neumorphic`, `inset-neumorphic`, `crystal`, `aurora-mesh`. Version 1.3 says the Theme Designer lists presets from the registry and filters by authorization and applicability. The allowlist is that filter today, but it is a compile-time duplicate, not a registry status field.

### 5.3 Editable properties

The shared schema, not a per-preset form, declares editable groups: `surface`, `border`, `shadow`, `decoration`, `interaction`, plus optional `light`, `dark`, and responsive `compact` / `wide` patches.

`TreatmentInspector` edits those groups and resets one section at a time. Capability flags on `COMPONENT_CAPABILITIES` disable blur, elevation, glow, mesh, gradient borders, decoration, or transforms per component kind. Admin restrictions are a second filter. Preset definitions do not carry a separate “editable property” descriptor. Controls are the shared inspector, narrowed by component capability and admin rules.

Applying a preset copies `preset.treatment` into the active document (`adminSlot`, `elementFromPreset`). Later edits stay on that copy. `findPreset` still returns the original catalogue entry. Reset uses the preset or `defaultTreatment`, depending on the caller. Catalogue mutation from the inspector was not found.

### 5.4 Storage keys and adapters

| Store | Key or API | What it holds | Boundary |
|---|---|---|---|
| Studio treatment | `eaos.studio.visualTreatment.v1` | `TreatmentDocument` context `studio`: elements, custom presets, clipboard | Browser `localStorage`. Not written by an admin application-theme save (asserted in VT-002 report and Studio tests in source) |
| Admin treatment mirror | `eaos.admin.visualTreatment.v1` | `TreatmentDocument` context `admin`: `mode`, `activeSlot` `a`\|`b`, slots A and B | Browser `localStorage`. Studio shell reads it. Not the published-theme store |
| Admin layout preferences | `eaos.studio.adminLayout.preferences.v1` | light/dark/studio appearance, typography id, sidebar, info panel | Separate from both treatment keys |
| Theme Designer prototype | `eaos.studio.themeTokens.prototype.v1` | six token fields | Separate from treatment keys |
| Application theme | AppConfiguration key `theme.admin`, scope `Feature`, scope id `commerce` or `academy` | Same admin `TreatmentDocument`, platform owner | `createApplicationThemeClient` in `application-theme.ts`. Server rule: `AdminThemeConfigurationRules` |

Factory `createAdminDocument()`:

- `mode`: `"light"`
- `activeSlot`: `"a"`
- Slot A: preset `enterprise-minimal`, name `Configuration A`
- Slot B: preset `midnight-glow`, name `Configuration B`

That factory default is **not** “Configuration B active, Dark”. Evidence that Configuration B / Midnight Glow / Dark was the saved running selection is in `docs/governance/reports/EAOS-VISUAL-TREATMENT-002-IMPLEMENTATION-REPORT.md` (Commerce application theme saved and reloaded) and `EAOS-VISUAL-TREATMENT-001A-IMPLEMENTATION-REPORT.md` (Studio shell on `eaos.admin.visualTreatment.v1`). This Stage 0 pass did not open a browser or read a live store, so the live value was not re-verified here. Integration must not call `createAdminDocument()` over an existing saved document.

### 5.5 How a Theme Definition should reference a preset

The existing identity that can be stored without a new treatment schema is:

- `presetId` (string, pattern `TREATMENT_ID_PATTERN`)
- `schemaVersion` (`1`) — this is the only version the schema supports; there is no `PresetVersion`
- `configuration` — a `TreatmentDefinition` already validated by `validateTreatment`

Recommended reference shape for Stage 1, reusing types rather than copying them:

```text
visualTreatment.presetId
visualTreatment.schemaVersion   // 1 until the treatment schema itself is versioned
visualTreatment.configuration   // TreatmentDefinition
```

Do not add a parallel preset catalogue inside the Theme Designer. Do not write `eaos.studio.visualTreatment.v1`, `eaos.admin.visualTreatment.v1`, or `eaos.studio.adminLayout.preferences.v1` when creating or publishing a theme definition. The admin document is a **two-slot** editor state (`activeSlot`, `mode`, slots A and B, per-kind overrides). A theme definition is a single selected preset plus configuration. Mapping one into the other is a migration design, not a silent overwrite. Existing saved Midnight Glow / Dark documents stay where they are until an authorized migration copies them.

### 5.6 Registry capabilities that are missing

Reported only. Not implemented in Stage 0.

| Needed by Version 1.3 | What exists |
|---|---|
| Load catalogue at runtime | `treatmentPresets` is a compile-time array. `listPresets()` returns that array |
| Add, update, deprecate, or remove a preset without a Theme Designer release | No catalogue service. A new preset requires an edit to `presets.ts`. Admin also requires edits to `permissions.ts` and `AdminThemeConfigurationRules.cs` |
| Preset version distinct from schema version | Not in `Preset` or `TreatmentDefinition` |
| Availability / authorization on the registry entry | Admin allowlist is a separate constant. Studio custom presets (`custom-N`) live inside the Studio browser document and are rejected for Admin |
| Refresh that does not overwrite the draft | No registry subscription. `writeTreatmentDocument` writes the whole document |
| Audit of catalogue publication | None. AppConfiguration history exists for configuration records, not for a preset catalogue |

`CustomPresetRecord` in the Studio document is a user-saved treatment, not a platform catalogue.

### 5.7 Tests present, not executed

Source tests exist and were not run in Stage 0:

- `src/clients/web/druchi-studio/src/visual-treatment/treatment-engine.test.tsx`
- `src/clients/web/druchi-studio/src/elements/theme-context.test.tsx`
- `src/clients/web/druchi-studio/src/elements/token-contract.test.ts`
- `src/clients/web/druchi-studio/src/elements/token-resolver.test.ts`
- `src/clients/web/application/src/shell/application-theme-runtime.test.tsx`
- `tests/server/EAOS.AppConfiguration.UnitTests/` (includes theme validation coverage in the dirty tree)

Prior reports claim browser checks for Midnight Glow. Those checks were not repeated.

---

## 6. Typography findings

### 6.1 Typography Scale

| Spec rule | Current source |
|---|---|
| Slider `0.6`–`3.0`, step `0.1`, 25 values, default `1.0` | Eight named multipliers. Admin UI offers six of them. Default multiplier `1` |
| Font size only | Element path (`--eaos-font-body`) is font-size only. Shell path also scales at least one control height |
| Do not change document root font size | `ThemeProvider` does not set `html` font-size. This part is reusable |
| Role base size × scale | No role base sizes exist, so the multiplier scales one body size (and ad hoc shell pixel sizes) |
| Keyboard slider and `1.0x` announcement | Not present. Admin typography is a named list in the Info Panel |
| Low/high readability warnings | Not present |

`readNumber` in `contract.ts` accepts only the eight approved multipliers. A `0.6`–`3.0` value cannot be stored in `typography.scale` without a contract change. That change needs owner approval because the eight multipliers are the accepted DEV-003C/DEV-003B scale. Stage 1 should propose a **separate** Theme Definition field for the Version 1.3 slider and leave `primitive.typography.*` and `typography.scale` validation unchanged until the owner authorizes an extension.

### 6.2 Layout Typography roles

Section 10.3 roles, all **missing** as named, configurable roles:

Application Name Text, Page Header Text, Page Description Text, Section Header Text, Section Description Text, Panel Title Text, Primary Content Text, Secondary Content Text, Card Title Text, Card Description Text, Navigation Text, Navigation Group Text, Breadcrumb Text, Tab Text, Button Text, Form Label Text, Input Text, Placeholder Text, Helper Text, Table Header Text, Table Cell Text, Badge Text, Caption Text, Footer Status Text, Tooltip Text.

What is used instead:

- DruChi Elements: `--eaos-font-body` for labels, inputs, descriptions, errors, table header, table cells, and wizard headings.
- Admin shell: unrelated pixel sizes times `--admin-type-scale`.
- Theme Designer font control: a single family name, not a stack with fallbacks, and not per role.

Inheritance rules in section 10.5 cannot be implemented until those roles exist. Font-size keys `xs`–`xxl` and the rem dictionary in section 15.1.E are not in the token contract. The contract’s `xxs`/`xs`/… ids are scale multipliers, not role sizes. Those two vocabularies must not be merged.

---

## 7. Default profile completeness

No Version 1.3 Admin Default Theme Profile exists. `createAdminDocument()` and `defaultDesignTokens` cover only the rows marked as partial below. Reset of the six Theme Designer fields exists. Reset of a theme-definition section does not. Nothing in this matrix is persisted as a versioned theme profile. Typed validation exists only for the DEV-003B dictionary and the treatment schema.

Legend: **Impl** = an implementation of that editable setting exists. **Default** = a deterministic default exists. **V1.3** = that default matches Version 1.3. **Reset** = a reset control restores the profile value. **Persisted** = the value is stored as part of a theme definition. **Schema** = a typed theme-definition field and validator exist.

### 7.1 Brand palettes, utilities, semantics

| Property group | Impl | Default | V1.3 | Reset | Persisted | Schema |
|---|---|---|---|---|---|---|
| Primary / Secondary / Accent / Neutral / Custom palettes, shades 50–900 (50 values) | No | No | No | No | No | No |
| White `#ffffff` | Partial. `primitive.color.white` is the surface primitive, not a selectable utility | Yes, `#ffffff` | Matches the utility default, but it is not exposed as a utility choice | No | Only as the protected primitive | Token dictionary, not a theme profile |
| Black `#000000` | No | No | No | No | No | No |
| Primary, Primary Foreground | Yes, semantic tokens | `#2563eb` / `#ffffff` | Primary matches. Foreground matches | No theme-profile reset | Platform dictionary only | Yes, as tokens |
| Secondary, Secondary Foreground | Yes | `#e8eef6` / `#243044` | **Does not match.** Profile wants Secondary 600 `#7c3aed` and White | No | Dictionary only | Yes |
| Accent, Accent Foreground | Yes | `#14b8a6` / `#ffffff` | Accent matches. **Foreground does not.** Profile wants Neutral 900 `#0f172a` | No | Dictionary only | Yes |
| Surface, Surface Foreground | Surface yes. Surface Foreground no | Surface `#ffffff`. Foreground is not a token; shell uses `color.secondaryForeground` `#243044` | Surface matches. Foreground does not (`#0f172a`) | No | Dictionary only | Surface only |
| Background, Foreground | Background yes. A general Foreground token no | Background `#f5f7fb` | Background matches. Foreground token missing | No | Dictionary only | Background only |
| Success / Warning / Error / Info background, foreground, border (12) | No | No | No | No | No | No |
| Muted background/foreground, border, subtle border, ring, disabled foreground, placeholder foreground, overlay/scrim, selection background/foreground | No, except `color.input` and `color.focus` and optional `color.accentSubtle` | Those three have defaults. The rest do not | `color.focus` points at primary `#2563eb`, which is consistent with Ring → Primary 600, but it is not a palette reference | No | Dictionary only | Partial |

### 7.2 Navigation, components, density

| Property group | Impl | Default | V1.3 | Reset | Persisted | Schema |
|---|---|---|---|---|---|---|
| Sidebar, top bar, right panel container, tab bar, selected tab, footer color sets | Partial chrome CSS, not editable theme fields | Shell CSS and token fallbacks | No. Sidebar is not Neutral 900; top bar is primary and `48px`, not White and `56px` | No | No | No |
| Selected border position, thickness, radius | Partial. Sidebar active rule is `inset 3px 0` accent | Fixed in CSS | Thickness `3px` happens to match the sidebar default. Color is accent, not Primary 400. Position is not configurable | No | No | No |
| Navigation state set (default, hover, active, focus, selected, disabled) | Hover and current-page only | CSS | No | No | No | No |
| Navigation typography role assignments | No | No | No | No | No | No |
| Card, dialog, muted/focus, control, table, button variant settings | No theme fields. Some visual defaults exist in CSS/Tailwind | Not the profile table | Card radius is not a setting. Control radius is not `6px` via the profile. Button variants omit Destructive | Theme Designer resets one radius number only | Prototype radius only | `button.radius`, `radius.sm/md/lg` only |
| Density Compact / Comfortable / Spacious | No | No | No | No | No | No |
| Elevation Flat / Soft / Raised / Floating | Treatment `elevation` is a number `0`–`5`, not these presets | `defaultSurface().elevation` is `1` | No | Treatment section reset exists for the treatment document, not the theme profile | Treatment document only | Treatment schema, different vocabulary |
| Radius scale None, XS, SM, MD, LG, XL, Full | Three approved radii only | `6px`, `12px`, `16px` | Those three match MD/LG/XL. None, XS, SM, and Full are absent. Theme Designer range is `4`–`24`, which conflicts with the locked set | Prototype reset restores `"12"` | Prototype only | Three radii |

### 7.3 Typography, layout, motion, lifecycle, treatment

| Property group | Impl | Default | V1.3 | Reset | Persisted | Schema |
|---|---|---|---|---|---|---|
| Typography Scale | Partial, eight multipliers | `1` | Numeric default matches. Range and step do not | Admin preference falls back to `md` if invalid. Not a profile reset | Browser layout preferences | Locked to eight numbers |
| All section 10.3 roles (family, size key, weight, line height, tracking, transform, italic) | No | No | No | No | No | No |
| Spacing scale `0,1,2,3,4,5,6,8,10,12,16` on a 4px unit | Tailwind defaults only, not a theme setting | No theme default | No | No | No | No |
| Top bar `56px`, sidebar `256/64`, right panel `320px`, footer `28px`, control/button/input `36px`, content padding `24px` | Shell has some of these as CSS | Top bar `48px`, sidebar `248/76`, panel `320px`, footer `28px` | Panel and footer match. Top bar and sidebar do not. Control heights differ by component | No | No | No |
| Motion Reduced / Snappy / Smooth / Dramatic | No | No | No | No | No | No |
| Sidebar `200ms`, right panel `200ms`, dropdown `150ms`, easing `ease-in-out` | Sidebar width transition `.2s` in `styles.css`. Treatment interaction default `160ms` / `ease-out` | Not the profile | No | No | Treatment duration only, inside a treatment document | Treatment interaction only |
| Reduced motion | OS media query in ThemeProvider and admin layout. Treatment `reducedMotion: "respect"` | Respect OS | Profile’s `0ms` nonessential rule is not encoded as a theme setting | No | No | Literal `"respect"` only |
| Light/Dark design mode | Admin layout has light, dark, and “Saved Theme Designer”. Treatment document has `mode` light or dark. Dark layout overrides are a fixed map, not independent semantic editing | Layout default `light`. New admin treatment document mode `light` | New-theme Light matches the factory treatment mode. It is not a theme-definition design mode | No | Browser / treatment document | Not a theme profile |
| Runtime appearance System | No System preference. `appearanceFor` infers dark from the studio background hex | Default layout theme is `light` | Profile wants System. Source defaults to Light | No | Browser preference | Three layout ids only |
| Applicability Admin, status Draft, ownership | No theme-definition fields | No | No | No | No | No |
| Visual Treatment default Enterprise Minimal for a **new theme**, while leaving saved Midnight Glow / Dark untouched | Factory slot A is Enterprise Minimal and slot B is Midnight Glow. Active slot is A and mode is light when no document exists | Yes for a missing admin document | New-theme default matches Enterprise Minimal only if “new theme” is defined as “missing admin document”. It does not match a single-preset theme profile, and it must not be written over a saved Dark Midnight Glow document | Section reset exists inside the treatment inspector | Browser document and, when saved, `theme.admin` | Treatment schema version 1. No preset version |

Every editable Version 1.3 property still needs a deterministic default or an explicit inheritance reference. That profile does not exist yet. Stage 1 should define it as data, not as blank form state.

---

## 8. Palette regeneration and contrast validation

### 8.1 What exists

`src/shared/frontend/ui/src/treatment/color.ts` exports `parseColor`, `luminance`, `contrastRatio`, `mix`, `colorWithOpacity`, `readableText`, `toHex`.

`render.ts` computes one contrast ratio between a painted surface sample and the text color it chose. If the ratio is below `4.5` it pushes a warning string: “Text contrast is below 4.5:1 for this surface.” It does not return Pass, Fail, or NotEvaluated. It does not list component, state, token path, threshold class (normal text, large text, UI boundary), or a before/after diff.

`readableText` **substitutes** a text color. Version 1.3 forbids silently rewriting user-selected colors to force a pass. That helper is appropriate for decorative treatment text on an arbitrary surface. It must not become the theme contrast policy.

If `parseColor` fails, `luminance` returns `1`. A failed parse can therefore look like a light color. That path must not be reported as Pass.

### 8.2 What the required report needs, and does not have

| Required coverage | Present |
|---|---|
| Light and Dark | Treatment patches can differ. Contrast warning uses the resolved paint of one render, not both appearances of a theme |
| Every affected semantic token | No |
| All DruChi Elements, variants, and states | No |
| Buttons, inputs, cards, dialogs, tabs, dropdowns, badges, alerts, tables | Only a treatment surface sample, plus table CSS that mixes primary at 24% |
| Sidebar, top bar, right panel, footer | Shell uses variables. No contrast inventory |
| Focus and UI boundaries at 3:1 | No |
| Treatment compositing | `mix` and `colorWithOpacity` can compute some overlays. The contrast warning does not walk glow, gradient stops, blur, or mesh. Uncomputable pairs are not labeled NotEvaluated |
| Existing versus new failures | No |
| Report before apply, again after apply, again before publish | No regeneration action exists |
| Coverage gaps | No |

Palette regeneration is not implemented. There is no preview of generated shades, no manual-override retention, and no impact report.

---

## 9. Ownership, persistence, and security

### 9.1 Reusable server model

AppConfiguration is the only persisted configuration service inspected.

- Contract: `src/server/EAOS.Contracts/AppConfiguration/AppConfigurationContracts.cs`
- Owner enum: `Platform`, `Product`, `Tenant`
- Store constraint: `CK_AppConfiguration_PlatformOwner` requires `OwnerType = Platform` (`AppConfigurationEntityConfiguration`, migration snapshot)
- Service: `AppConfigurationService` returns `FeatureDisabled` for Product and Tenant (“trusted context and tenant database routing, which are not implemented”)
- History operations exist (`Created`, `Updated`, and further values on `AppConfigurationHistoryOperation`)
- Optimistic concurrency: `eTag` and `If-Match` on update
- Identity types exist (`TenantId` in `PlatformIdentifiers.cs`) and are used by application-instance contracts. They are not wired to theme records
- Development application context rejects an untrusted context identifier (`DevelopmentApplicationContextEndpoint`). That pattern is reusable. Theme code must not invent a second tenant id

`theme.admin` is stored as a **platform-owned** Feature configuration for `commerce` or `academy`. It is an application visual-treatment document. It is not an EAOS-global or tenant-owned Theme Definition, it is not versioned as draft/published, and the server rule only checks schema version, context, slot preset ids against the six-id allowlist, and unsafe strings. It does not validate the full treatment schema.

### 9.2 Theme lifecycle gaps

| Requirement | Finding |
|---|---|
| EAOS global themes | No theme aggregate. Platform AppConfiguration is the closest owner, and it is a single mutable JSON value |
| Tenant-owned themes | Owner type exists and is disabled. Database check constraint forbids non-platform rows |
| Tenant isolation | Not implemented for configuration. Feature scope id is the application code, supplied by the Studio client (`commerce` / `academy`), not a tenant id resolved from the authenticated session |
| Trusted authenticated context | AppConfiguration API uses the platform host identity. Theme client does not send a browser tenant id. It also does not receive a server-resolved tenant |
| Admin and CMS applicability | Token contexts `admin` and `cms` exist. No theme record stores applicability. No CMS theme document was found (`eaos.cms` is only asserted absent in tests) |
| Draft and immutable published versions | AppConfiguration is mutable in place. Status is Active or Deprecated, not Draft / Validated / Published / Archived |
| Assignment and runtime resolution | Tenant application loads `theme.admin` for its application code (`useApplicationTheme`). Resolver does not consider appearance, pinned version, or publication state |
| Public CMS delivery | Not implemented |
| Import / export | Not implemented |
| Audit | AppConfiguration history can record writes. It is not a theme publish audit |
| Authorization matrix in section 14.4 | Not implemented. No platform-versus-tenant theme permissions were found |

Browser keys must remain user-local preferences. They must not become the source of truth for a published theme.

---

## 10. Gap matrix

| Specification area | Existing implementation | Gap | Reusable files / APIs | Dependencies | Recommended stage |
|---|---|---|---|---|---|
| 3. Locked DEV-003B baseline | Primitives and resolver match the four colors and three radii | None for those values. Do not retarget them | `contract.ts`, `resolve.ts`, `theme-context.tsx` | Owner approval before any contract edit | Preserve in all stages |
| 3.3 Three-layer tokens | Primitive / semantic / component layers exist for a small dictionary | Palettes, status, navigation, component, type roles, motion are absent | `TokenDefinition`, `validateDictionary` | Stage 1 schema must extend, not replace | 1 |
| 4–5 Theme information architecture and lifecycle | One prototype screen and a treatment screen | No 10-section designer, no clone/delete/publish/archive/import/export | Studio shell navigation in `App.tsx` | Stages 3 and 4 for real actions | 4, then 5–10 for sections |
| 6 Brand colors and regeneration | Four colors | Five palettes, shade editor, regeneration, impact report | `parseColor` only | Contrast contract from Stage 1; engine in Stage 9; UI in Stage 4 | 1 contract, 4 UI, 9 analysis |
| 7 Semantic colors | 11 semantic colors | Status, muted, overlay, selection, foreground roles. Secondary and accent-foreground defaults differ from section 15.1 | `semanticColor`, `resolveTheme` | Owner decision on new defaults versus dictionary values | 1, UI in 5 |
| 8 Navigation | Studio chrome | Not tokenized per region or state | `AdminSidebar`, `AdminTopBar`, `AdminInfoPanel`, `AdminStatusBar`, `admin-layout.css` | Theme definition navigation group | 5 |
| 9 Components, density, elevation, radius | Button, inputs, table, three radii, treatment elevation number | Profile vocabulary does not match. Destructive variant missing. No density | `button.tsx`, `form-control.ts`, `data-table.tsx` | Stage 1 tokens, then component edits | 2 and 6 |
| 9.10 Visual Treatment | Full shared system, 12 presets | Dynamic catalogue, preset version, theme reference, admin/studio store separation during theme save | `treatment/*` public exports | Do not fork the renderer | 1 reference, 6 designer section |
| 10 Typography | One multiplier, eight locked values | Slider, role dictionary, font-size-only guarantee in the shell | `--eaos-font-body` pattern | Owner decision before changing `readNumber` | 1 dictionary, 7 UI |
| 11 Layout and density | Fixed shell geometry | Not a theme setting. Several dimensions differ from 15.1 | `admin-layout.css`, `styles.css` | Do not change shell behavior until Stage 6 is authorized | 6 |
| 12 Motion | Reduced-motion media queries; treatment duration | No Reduced/Snappy/Smooth/Dramatic theme preset | `InteractionTreatment.durationMs` | Keep treatment motion separate from theme motion | 9 |
| 13 Light / Dark | Layout theme ids; treatment `mode`; dark color map | Not independent semantic maps. No System runtime filter. No theme family | `buildAdminContextOverrides`, treatment `light`/`dark` patches | Dark map must not be reused as generated Dark | 8 |
| 14–20 Ownership and APIs | Platform AppConfiguration; tenant owner disabled | No theme aggregate, no isolation, no immutable publish, no public CMS payload | `AppConfigurationService`, `TenantId`, history, eTag | Tenant routing is a platform dependency, not something to fake in the browser | 3 and 10 |
| 15 Theme Definition | Conceptual only | No type, no profile, no migration story | Treatment types for one field | Owner approves schema before UI | 1 |
| 16 DruChi Elements standard | Partial token use | Compliance matrix and missing elements | Package exports in `ui/src/index.ts` | Stage 1 contract | 2 |
| 17 Live preview | Prototype drawing; treatment dashboard uses real Button, Input, Select, DataTable | Not a draft theme preview of every region | `ButtonPreview`, `FormsPreview`, `DataTablePreview`, `AdminThemeScreen` | Real elements from Stage 2 | 9 |
| 18 Accessibility | Local contrast helper and focus rings | No theme-wide report; `luminance` failure returns `1` | `color.ts` | Must return NotEvaluated when color or compositing is unknown | 9 |
| 19 Import / export | None | Full document plus ownership from the server session | Future schema | Stage 3 storage | 3 boundaries, 4 draft IO, 10 publish |
| 21 Tests | Token, theme context, treatment, and application-theme tests exist | Not executed in Stage 0. No profile, contrast-impact, or catalogue-sync tests | Existing `*.test.ts(x)` listed in section 5.7 | Each later stage extends them | 11 runs the full set |
| 23 Acceptance | Unchecked in the plan | No item is met | This report | Owner authorization per stage | 11 |

### 10.1 Preserve, extend, add, and conflicts

**Preserve**

- DEV-003B primitive colors and radii, `TOKEN_CONTRACT_VERSION`, protected primitive rules, admin/cms context separation, `resolveTheme` precedence, `ThemeProvider` failure behavior when resolution fails.
- Treatment schema, `validateTreatment`, `renderTreatment`, `treatmentPresets`, separate Studio and Admin keys, AppConfiguration `theme.admin` for the current application shells.
- Saved Admin Configuration B / Midnight Glow / Dark documents. Factory defaults apply only when a document is missing.
- AppConfiguration platform-owner constraint. Do not store tenant themes by relaxing that constraint inside a theme task without an approved persistence design.

**Extend**

- Token dictionary with new semantic keys, once approved, leaving current keys’ values in place.
- `ThemeProvider` CSS variable map when new semantic keys exist (Stage 2), without changing the required `context` prop.
- Theme Definition reference to `presetId` + schema version `1` + `TreatmentDefinition`.
- AppConfiguration only as a pattern (eTag, history, server-side validation). A theme aggregate still needs its own contract.

**Add**

- Theme Definition schema and versioned default profile.
- Typography role dictionary and a font-size-only scale field that is not `typography.scale` until the owner merges them.
- Palette model, regeneration, and contrast-impact report.
- Draft/published storage, authorization, import/export, runtime resolver for published themes.
- Missing elements, or an explicit decision to map “Card/Dialog/Tabs/Badge/Dropdown/Tooltip” onto existing Studio structures for the first release. Version 1.3 section 16 lists them as DruChi Elements. They are not in the package today.

**Conflicts**

- Version 1.3 secondary default `#7c3aed` and accent foreground `#0f172a` versus dictionary `#e8eef6` / `#243044` and accent foreground `#ffffff`.
- Version 1.3 slider versus `readNumber` eight-value lock.
- Version 1.3 radius scale (including `0`, `2px`, `4px`, `9999px`) versus the locked three radii. New steps can be added; `6/12/16` must remain.
- Shell geometry versus profile dimensions (top bar `48` vs `56`, sidebar `248/76` vs `256/64`).
- Admin shell scaling control height with the type scale.
- `readableText` color substitution versus “do not silently rewrite colors”.
- `GALLERY_PRESET_IDS` (10) and `ADMIN_APPROVED_PRESET_IDS` (6) versus “the registry is the catalogue”.
- Two-slot admin treatment document versus a single treatment reference on a theme.
- Platform-only AppConfiguration versus tenant-owned themes.

**Cross-stage dependencies**

- Stage 2 cannot standardize components until Stage 1 names the tokens and roles.
- Stage 4 palette UI depends on Stage 1 schema and Stage 3 draft storage if saves are server-backed. A browser draft is not an acceptable published store.
- Stage 6 must consume the existing renderer. It should not start before the Stage 1 reference shape is approved.
- Stage 9 contrast depends on the Stage 2 consumption matrix. Without that matrix the report cannot list component and state.
- Stage 10 depends on Stage 3 ownership. Tenant publish cannot be real while tenant AppConfiguration is disabled.
- Stage 7 should land after roles exist in the contract, and after Stage 2 stops hardcoding font sizes, or the slider will appear to work only in the designer.

**Security and migration risks**

- Accepting `scopeId` or an owner id from the browser would break section 14.5. Current `theme.admin` scope id is chosen in the Studio UI (`commerce` / `academy`). That is acceptable only as an application code for a platform-owned record, not as a tenant id.
- Replacing `eaos.admin.visualTreatment.v1` or `theme.admin` with a new JSON shape will drop Midnight Glow / Dark and slot overrides.
- Duplicating the twelve presets into the designer will drift from `presets.ts`.
- Publishing a theme that embeds treatment CSS text would bypass `validateTreatment` and the unsafe-string checks already in `AdminThemeConfigurationRules`.

**User data to preserve**

- `eaos.studio.themeTokens.prototype.v1`
- `eaos.studio.adminLayout.preferences.v1`
- `eaos.studio.visualTreatment.v1` (including custom presets)
- `eaos.admin.visualTreatment.v1`
- AppConfiguration rows with key `theme.admin`

---

## 11. File-level implementation map

This map is not authorization to edit these files.

### Stage 1 — Theme Definition and token-consumption contract

- **Create:** a theme-definition module next to the token package, for example `src/shared/frontend/design-tokens/src/theme-definition.ts` (schema, profile version, palette, semantic refs, navigation, component, typography roles, layout, motion, and a `visualTreatment` reference). Companion `theme-definition.test.ts`.
- **Reuse:** `TokenDefinition`, `TokenInputValue`, `ThemeContextName`, `validateTokenInput`, `TreatmentDefinition`, `TREATMENT_SCHEMA_VERSION`, `findPreset`.
- **Do not modify in Stage 1:** `presets.ts`, `render.ts`, `persistence.ts`, `ThemeProvider` props, primitive color literals, `TYPOGRAPHY_SCALES`, `readNumber`.
- **Owner approval required before editing** `contract.ts`: any new semantic key, any change to secondary or accent-foreground defaults, any widening of numeric token validation, any `TOKEN_CONTRACT_VERSION` bump.
- **Tests:** schema accepts the section 15.1 profile; rejects a missing role; accepts `presetId` plus schema version `1` plus a validated `TreatmentDefinition`; does not require a preset version field.
- **Migration:** none. No persisted theme definition exists. Do not read or write browser treatment keys.
- **Exit:** owner approves the schema and the default profile, including the conflicts in section 10.1.

### Stage 2 — DruChi Elements standardization

- **Modify:** `button.tsx`, `form-control.ts`, `input.tsx`, `textarea.tsx`, `select.tsx`, `checkbox.tsx`, `radio.tsx`, `switch.tsx`, `label.tsx`, `description.tsx`, `error-message.tsx`, `data-table.tsx`, `theme-context.tsx` (CSS variable map only), form composition files that set headings.
- **Create only if the owner confirms they are elements:** Card, Dialog, Tabs, Badge, Alert, Dropdown, Tooltip under `src/shared/frontend/ui/src/`. Otherwise map those section 16 rows to Studio chrome and record the exception.
- **Reuse:** `useTheme`, treatment props already on Button, Input, Select, and DataTable.
- **Tests:** extend `button-compatibility`, `data-table`, `forms-*`, and `theme-context` tests.
- **Exit:** compliance matrix filled from code, not from a screenshot.

### Stage 3 — Theme storage and authorization foundation

- **Inspect before choosing a store:** `AppConfigurationService`, `EfAppConfigurationStore`, `AppConfigurationEntityConfiguration`, `DevelopmentApplicationContextEndpoint`, `TenantId`.
- **Likely new:** theme contracts under `src/server/EAOS.Contracts/` and a host module. Do not drop `CK_AppConfiguration_PlatformOwner` to simulate tenants.
- **Reuse:** eTag, history, server-side validation style from `AdminThemeConfigurationRules` (as a pattern only).
- **Proposed APIs requiring approval:** catalogue, draft upsert, clone, delete eligible draft, validate, publish, archive, import, export, resolve published, assign. Route names are not frozen by the plan.
- **Tests:** tenant A cannot read tenant B; browser owner id ignored; published payload immutable; public reader cannot see drafts.
- **Migration:** leave `theme.admin` rows in place. A new aggregate must not rewrite them until Stage 6/10 says how treatment configuration is copied.

### Stage 4 — Theme Management and Brand Colors

- **Modify:** `App.tsx` Theme Designer region, or a new screen module under `src/clients/web/druchi-studio/src/` that replaces the six-field editor only after the owner accepts the cutover. Keep reading the old prototype key until a migration copies it.
- **Create:** palette editor and regeneration preview components.
- **Reuse:** Stage 1 schema, Stage 3 draft API.
- **Do not reuse as the data model:** `StudioThemeTokens`.
- **Tests:** five palettes, ten shades, manual override retained, import creates a draft.

### Stage 5 — Semantic Colors and Navigation

- **Modify:** semantic section of the designer; `admin-layout.css`, `AdminSidebar.tsx`, `AdminTopBar.tsx`, `AdminInfoPanel.tsx`, `AdminStatusBar.tsx` so regions read semantic variables.
- **Preserve:** treatment shell rules in `admin-layout.css` (`[data-vt-shell]`) so existing saved treatments still paint.
- **Tests:** right-panel container, tab bar, and selected tab can differ; selected border position enum.

### Stage 6 — Components, Layout, and Visual Treatment

- **Modify:** designer section only. **Read** `presets.ts`, `permissions.ts`, `TreatmentInspector.tsx`, `render.ts`, `applied-admin.tsx`.
- **Do not copy** preset objects into the designer.
- **Create:** a thin catalogue adapter that calls `listPresets()` and applies `presetSelectionIssue` until a real registry service exists. Document that this adapter is still compile-time.
- **Persistence:** theme draft stores the reference from section 5.5. Saves must not call `writeTreatmentDocument` for the Studio key. Writing the Admin mirror requires an explicit migration plan so Midnight Glow / Dark is adopted rather than reset.
- **Layout:** change `48px` / `248px` / `76px` only when the owner agrees the profile dimensions replace the shell. Right panel `320px` and footer `28px` already match.
- **Tests:** extend `treatment-engine.test.tsx` to prove theme save does not touch `STUDIO_TREATMENT_KEY` or the prototype token key.

### Stage 7 — Typography

- **Modify:** shell CSS that multiplies non-font measurements by `--admin-type-scale`; element font sizes to role variables.
- **Reuse:** `--eaos-font-body` as the pattern for “font-size custom properties”, extended per role.
- **Leave unchanged until approved:** `TYPOGRAPHY_SCALES` and `readNumber`.
- **Tests:** scale `0.6`, `1.0`, and `3.0`; a width/padding assertion that does not change; Button Text distinct from Form Label Text.

### Stage 8 — Light/Dark and theme selection

- **Modify:** `admin-preferences.ts` `DARK_SURFACE_OVERRIDES` only if the owner retires the generated dark map in favor of independent appearance documents.
- **Reuse:** treatment `light` and `dark` patches for the treatment layer only.
- **Tests:** editing Light does not write Dark semantic slots; runtime filter; System preference.

### Stage 9 — Accessibility, motion, and preview

- **Create:** contrast report types. **Extend** `color.ts` so unparsable input is NotEvaluated, not luminance `1`, when used by the report. Do not change `readableText` behavior for the treatment renderer in the same change unless the owner accepts it.
- **Modify:** `ButtonPreview.tsx`, `FormsPreview.tsx`, `DataTablePreview.tsx`, and the admin shell regions used as the preview surface.
- **Tests:** a pair the renderer cannot composite is NotEvaluated; no user color is replaced; report runs before and after a simulated regeneration.

### Stage 10 — Publishing and runtime resolution

- **Modify:** `use-application-theme.ts` and `ApplicationThemeRoot` only after the published resolver exists. Today they load `theme.admin`.
- **Reuse:** `ThemeProvider` with explicit `admin` or `cms`.
- **Tests:** section 21.5. Public CMS returns published presentation fields only.

### Stage 11 — End-to-end acceptance

- **Extend:** the tests listed in section 5.7, plus server theme tests from Stage 3.
- **Commands to run then, not now:** package typecheck, frontend unit tests, relevant `dotnet test` projects, and a browser pass of authoring, publish, and both application shells.
- **Exit:** owner acceptance. This report does not grant it.

---

## 12. Recommended order inside the approved stages

1. Stage 1 schema and default profile, with the owner decisions in section 13 closed first.
2. Stage 2 component consumption, including a decision on missing elements.
3. Stage 3 storage, without migrating `theme.admin` yet.
4. Stage 4 and Stage 5 designer sections on that draft store.
5. Stage 6 treatment reference, preserving both browser keys and the saved Midnight Glow document.
6. Stage 7 typography after roles exist, using font-size variables only.
7. Stage 8 independent appearances.
8. Stage 9 contrast and preview, using the Stage 2 matrix.
9. Stage 10 publish and resolver.
10. Stage 11 evidence.

Do not build the designer UI before the contract. The current Theme Designer is the example the plan warns against: it changes four colors and a preview drawing while elements keep their own classes.

Dynamic preset catalogue synchronization (section 9.10) is a **missing registry capability**. It should be a separate authorized change to the treatment package and the server allowlist. Stage 6 can call `listPresets()` so the designer is not a second handwritten list of twelve names. That still will not show a preset added at runtime until the registry itself can change at runtime.

---

## 13. Owner decisions required before Stage 1

1. **Secondary and accent foreground.** Keep dictionary values (`#e8eef6`, `#243044`, accent foreground `#ffffff`) as the DEV-003B contract, and put Version 1.3 mappings only in the new theme profile? Or change the dictionary defaults?
2. **Typography slider.** Approve a new Theme Definition number that allows `0.6`–`3.0` step `0.1`, while `typography.scale` stays on the eight multipliers until a later contract version?
3. **Radius scale.** Add None, XS, SM, and Full beside the locked `6/12/16`, without changing those three tokens?
4. **Shell dimensions.** Are `48px` top bar and `248/76` sidebar the accepted shell, with the profile updated, or should a later stage change the shell to `56px` and `256/64`?
5. **Missing elements.** Implement Card, Dialog, Tabs, Badge, Alert, Dropdown, and Tooltip in `@eaos/ui`, or accept Studio equivalents for the first compliance matrix?
6. **Preset version.** Accept `schemaVersion: 1` as the only version until the treatment schema gains per-preset versions?
7. **Admin preset filter.** Keep the six-id allowlist as the authorization rule, or expose all twelve in the Theme Designer?
8. **Saved Midnight Glow.** Confirm that Stage 6 must adopt the existing `theme.admin` / `eaos.admin.visualTreatment.v1` document and must not reset active slot or mode when the new profile defaults to Enterprise Minimal.
9. **Tenant persistence.** Confirm Stage 3 may not enable `AppConfigurationOwnerType.Tenant` or drop `CK_AppConfiguration_PlatformOwner` until tenant routing exists.
10. **Dark appearance.** Confirm the fixed `DARK_SURFACE_OVERRIDES` map is not an acceptable generator for Dark semantic colors.

---

## 14. Verification record

| Check | Result |
|---|---|
| Specification file located | `docs/architecture/EAOS-ADMIN-THEME-001-Complete-Plan.md` |
| Version confirmed | 1.3 |
| Commands | Git read-only commands in section 1. Workspace search and file reads. |
| Tests executed | None |
| Browser executed | None. Prior VT-001A and VT-002 reports describe Midnight Glow / Dark; they were not repeated |
| Application code changed | No |
| Registry, schema, renderer, ThemeProvider, token literals changed | No |
| Working tree | Preserved. Pre-existing modifications and untracked files remain. This report and the Stage 0 governance notes are the inspection outputs |

### Files inspected (primary)

- `docs/architecture/EAOS-ADMIN-THEME-001-Complete-Plan.md`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/EAOS-CHANGELOG.md`
- `docs/governance/reports/EAOS-VISUAL-TREATMENT-001-IMPLEMENTATION-REPORT.md`
- `docs/governance/reports/EAOS-VISUAL-TREATMENT-001A-IMPLEMENTATION-REPORT.md`
- `docs/governance/reports/EAOS-VISUAL-TREATMENT-002-IMPLEMENTATION-REPORT.md`
- `src/shared/frontend/design-tokens/src/index.ts`
- `src/shared/frontend/design-tokens/src/contract.ts`
- `src/shared/frontend/design-tokens/src/resolve.ts`
- `src/shared/frontend/ui/src/index.ts`
- `src/shared/frontend/ui/src/theme-context.tsx`
- `src/shared/frontend/ui/src/button.tsx`
- `src/shared/frontend/ui/src/input.tsx`
- `src/shared/frontend/ui/src/select.tsx`
- `src/shared/frontend/ui/src/data-table.tsx`
- `src/shared/frontend/ui/src/form-control.ts`
- `src/shared/frontend/ui/src/label.tsx`
- `src/shared/frontend/ui/src/treatment/presets.ts`
- `src/shared/frontend/ui/src/treatment/types.ts`
- `src/shared/frontend/ui/src/treatment/persistence.ts`
- `src/shared/frontend/ui/src/treatment/permissions.ts`
- `src/shared/frontend/ui/src/treatment/application-theme.ts`
- `src/shared/frontend/ui/src/treatment/defaults.ts`
- `src/shared/frontend/ui/src/treatment/color.ts`
- `src/shared/frontend/ui/src/treatment/index.ts`
- `src/shared/frontend/ui/src/treatment/render.ts` (contrast and shell-related sections)
- `src/clients/web/druchi-studio/src/App.tsx`
- `src/clients/web/druchi-studio/src/layout/admin-preferences.ts`
- `src/clients/web/druchi-studio/src/layout/admin-layout.css`
- `src/clients/web/druchi-studio/src/layout/AdminSidebar.tsx`
- `src/clients/web/druchi-studio/src/styles.css` (sidebar widths)
- `src/clients/web/druchi-studio/src/visual-treatment/AdminThemeScreen.tsx`
- `src/clients/web/druchi-studio/src/visual-treatment/TreatmentInspector.tsx`
- `src/clients/web/druchi-studio/src/visual-treatment/treatment-screen.css`
- `src/clients/web/application/src/theme/use-application-theme.ts`
- `src/server/EAOS.SaaSManagement/AppConfiguration/AdminThemeConfigurationRules.cs`
- `src/server/EAOS.SaaSManagement/AppConfiguration/AppConfigurationService.cs` (tenant feature-disabled path)
- `src/server/EAOS.Contracts/AppConfiguration/AppConfigurationContracts.cs`
- `src/server/EAOS.Infrastructure/AppConfiguration/AppConfigurationEntityConfiguration.cs` (platform owner constraint, via search)

---

## 15. Stage 0 result

**Stage 0 — Inspection Complete, Pending Owner Review**

EAOS-ADMIN-THEME-001 is not implemented and not accepted. Stage 1 is not started. The owner can authorize Stage 1 against section 11 and the decisions in section 13 without repeating this inspection.
