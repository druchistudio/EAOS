# Theme validation and contrast

The builder calls `validateDefaultThemeDefinition`. Blocking issues and warnings are listed separately. Warnings are `ACTIVE_STEP_UNRESOLVED` and `TYPOGRAPHY_SCALE_NOT_ON_STEP`. Other issues block a future publish. The current builder cannot publish, so a blocking result stays on the draft.

The contrast table uses WCAG 2.2 relative luminance for the base foreground and background pairs. Normal text uses 4.5:1. Large text and non-text use 3:1. Each row shows the pair, the ratio rounded to two decimals, pass or fail, and a recommendation. A failing recommendation tells the author to increase the lightness difference. The calculator does not change either color.

This table is not a WCAG conformance claim. It does not cover every text node, non-text boundary, focus appearance, or target size in the product.
