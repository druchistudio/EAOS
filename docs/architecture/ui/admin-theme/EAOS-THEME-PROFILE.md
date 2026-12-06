# Theme Profile

`createDefaultThemeDefinition` in `@eaos/ui/treatment` builds the default profile. Its id is `eaos-admin-default`. Dark is an independent copy of the Light profile, not a generated inversion and not `DARK_SURFACE_OVERRIDES`.

Profile semantic mappings may point at palette shades. They do not change dictionary literals. Protected literals remain `color.secondary` `#e8eef6`, `color.secondaryForeground` `#243044`, and `color.accentForeground` `#ffffff`.

Primitive radii stay 6px, 12px, and 16px. Profile radius names resolve to the locked lengths: none 0, xs 2, sm 4, md 6, lg 12, xl 16, full 9999. Shell dimensions stay top bar 48px, expanded sidebar 248px, collapsed sidebar 76px, right panel 320px, and footer 28px. Typography scale does not change those dimensions.

`profileTokenOverrides` supplies appearance colors to ThemeProvider only when an appearance is passed. The Admin Shell does not pass the draft appearance, so the live shell keeps the dictionary colors.
