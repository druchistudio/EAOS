# DTS-179 — Design Tokens and Theme Engine

**Version:** 0.1  
**Status:** Draft for owner review  
**Parent workstream:** EAOS-DEV-003  
**Authority:** EAOS v1.2 Sections 4–5; ADR-0031/0032; TECH-022

## 1. Purpose

Define the EAOS-owned token model consumed by DruChi Elements. The token engine is shared infrastructure; Admin and CMS themes retain independent token sets and configuration.

## 2. Token layers

### 2.1 Primitive tokens

Raw design values without semantic intent:
- Color palette values.
- Typography font families, weights and base scales.
- Spacing primitives.
- Radius primitives.
- Elevation/shadow primitives.
- Border widths and motion primitives where approved.

### 2.2 Semantic tokens

Intent-based values consumed by components:
- Background/foreground.
- Primary and primary-foreground.
- Secondary and secondary-foreground.
- Muted and muted-foreground.
- Accent and accent-foreground.
- Destructive and destructive-foreground.
- Card/popover.
- Border/input/ring/focus.
- Status intent tokens where standardized.
- `color.success` and `color.successForeground` for persistence-confirmation actions. The canonical background is `#117335` and the foreground is white.
- `color.danger` and `color.dangerForeground` for Cancel, Close, and Delete actions. The owner-approved background is `#dc2626` and the foreground is white.

### 2.3 Component tokens

Component-specific values:
- Button height/radius/font size.
- Input height/radius/border.
- Card radius/shadow.
- Dialog surface/overlay.
- Table row height (when DTS-182–184 are specified).
- Focus outline dimensions.

The examples are categories, not a frozen final dictionary. The canonical dictionary, names, types and required/optional status must be versioned before implementation.

## 3. Token naming and types

Every token definition must declare:
- Stable token key.
- Layer (`primitive`, `semantic`, `component`).
- Value type (color, length, number, font family, font weight, duration, shadow, etc.).
- Default value or required theme value.
- Allowed range/format.
- Description and intended usage.
- Theme scope (`admin`, `cms`, or explicitly shared primitive).
- Introduced/deprecated version.
- Component dependencies, where relevant.

Token keys must be stable and namespaced. Admin and CMS semantic/component tokens must not collide or resolve implicitly across contexts.

## 4. Token resolution

Conceptual resolution:
1. Resolve the active theme context (Admin or CMS).
2. Load the corresponding theme token set.
3. Resolve semantic tokens from that theme's primitives.
4. Resolve component tokens from semantic/primitive tokens.
5. Apply documented fallback for optional tokens.
6. Fail validation for missing required tokens rather than silently substituting unrelated values.

No token resolution may bypass the active theme context.

## 5. Runtime representation

The implementation may use CSS custom properties as the browser-facing representation. The logical token contract remains independent of the chosen serialization format.

Illustrative names:
- `--color-background`
- `--color-foreground`
- `--color-primary`
- `--color-border`
- `--color-focus-ring`
- `--radius-default`
- `--shadow-card`
- `--button-height`
- `--input-height`

Admin/CMS scope must be represented explicitly in the applied theme context. Do not assume one global theme root applies to all application surfaces.

## 6. Theme validation

Validation must detect:
- Missing required tokens.
- Invalid value syntax/type.
- Values outside declared ranges.
- Unknown token references.
- Circular token references if token aliases are supported.
- Component requirements not satisfied by the selected theme.
- Theme-context mismatch.
- Deprecated token use.

Validation results must identify token key, failure type and affected component/theme.

## 7. Versioning and compatibility

- Token dictionary has a version.
- Theme documents record the dictionary version against which they were authored.
- Adding an optional token is normally backward-compatible if safe fallback is defined.
- Removing/renaming a token or changing its meaning is breaking.
- Breaking changes require migration mapping and compatibility tests.
- Plugins/components declare token requirements and minimum compatible token version.
- Theme migration must preserve custom values where semantically possible; no silent destructive reset.

## 8. Preview and application

- Theme changes must be previewable before publishing/applying.
- Preview must use the same token resolution path as the eventual runtime.
- Admin preview must not mutate CMS theme values; CMS preview must not mutate Admin values.
- Publishing/applying a theme is a separate operation from editing a draft.
- This specification does not authorize server persistence changes to the existing Theme Designer prototype.

## 9. Security and isolation

- Tokens are presentation data, not authorization policy.
- No secret material may be stored in theme tokens.
- Plugin tokens must be scoped to the declared plugin/component boundary.
- Plugins must not inject global styles that affect unrelated plugins or the other theme context.

## 10. Acceptance criteria

- Primitive, semantic and component token layers are documented.
- Canonical token dictionary and type model are reviewable and versioned.
- Admin/CMS token namespaces and resolution contexts are separate.
- Required/optional token validation and fallback behavior are defined.
- Component token requirements are machine-readable.
- Preview uses the same resolver as runtime.
- No application consumer needs to import foundation-specific styling APIs.
