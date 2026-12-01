# DTS-181 — Typography and Accessibility Scale

**Version:** 0.1  
**Status:** Draft for owner review  
**Parent workstream:** EAOS-DEV-003  
**Authority:** EAOS v1.2 Section 5; ADR-0032; owner clarification 22 November 2026

## 1. Purpose and decision

Define independent typography controls for Admin and CMS themes and the eight user-facing base reading-size choices.

The owner confirmed:
- Eight options: `xxs`, `xs`, `sm`, `md`, `lg`, `xl`, `xxl`, `xxxl`.
- `xxxl` multiplier is exactly **1.6**.

## 2. Reading-size options

Working multiplier table from the owner clarification discussion:

| Option | Multiplier | Status |
|---|---:|---|
| `xxs` | 0.8 | Owner-confirmed working scale |
| `xs` | 0.9 | Owner-confirmed working scale |
| `sm` | 0.95 | Owner-confirmed working scale |
| `md` | 1.0 | Owner-confirmed baseline |
| `lg` | 1.1 | Owner-confirmed working scale |
| `xl` | 1.2 | Owner-confirmed working scale |
| `xxl` | 1.4 | Owner-confirmed working scale |
| `xxxl` | **1.6** | Owner-confirmed |

The malformed source value `1.1.6` is invalid and must never appear in code, data or documentation.

## 3. Independent settings

Admin and CMS typography configuration must be independent. Each context supports:
- Base reading-size choice.
- H1–H6 heading sizes.
- Font family.
- Body and heading font weights.
- Line height.
- Letter spacing.
- Optional minimum readable size.
- Live preview of headings, paragraphs, labels, buttons, inputs, tables, navigation and dialogs.

The exact font-family catalog and heading defaults require a design decision; this specification does not invent a brand font.

## 4. Scale implementation invariant

Use a typography multiplier token. Do not change the global browser `html { font-size }` to implement the user preference because that would also scale rem-based layout geometry.

Illustrative pattern:

```css
.admin-theme {
  --admin-type-scale: 1;
  --admin-font-body: calc(1rem * var(--admin-type-scale));
}

.cms-theme {
  --cms-type-scale: 1;
  --cms-font-body: calc(1rem * var(--cms-type-scale));
}
```

- Root rem baseline remains under browser/user control.
- Typography tokens use rem expressions multiplied by the selected scale.
- Spacing, layout dimensions and component geometry use independent tokens.
- Admin and CMS typography scales are independent.
- Browser zoom and operating-system accessibility settings remain respected.

## 5. Responsive and accessibility requirements

- No fixed-height control may clip text at supported sizes.
- Menus, dialogs, popovers, forms, tables and navigation must wrap, scroll or reflow safely.
- Keyboard focus remains visible.
- Text/background contrast remains sufficient.
- Enlarged text must not hide actions or validation messages.
- Test all eight options at representative desktop/tablet/mobile widths and browser zoom settings.
- The `xxxl` setting must be included in visual and interaction regression testing.

## 6. Acceptance criteria

- Both theme contexts expose all eight options.
- `xxxl` maps to 1.6 exactly.
- Admin/CMS settings are independent.
- Typography scaling does not change layout geometry tokens.
- Browser zoom remains functional.
- No clipping or inaccessible controls are found in the agreed validation matrix.
- Heading-size defaults and the font-family catalog still require design review before they are frozen as canonical values.
