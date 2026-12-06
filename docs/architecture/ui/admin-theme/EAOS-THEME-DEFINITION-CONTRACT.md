# Theme Definition contract

The contract lives in `src/shared/frontend/design-tokens/src/theme-definition.ts`. Schema version is `1`. A definition has a stable id, name, description, theme version, schema version, runtime appearance (`light`, `dark`, or `system`), applicable contexts, a Visual Treatment reference at schema version 1, and separate Light and Dark appearance profiles.

Each appearance contains five palettes, white and black utilities, semantic colors, navigation colors, component appearance, one `typographyScale`, layout typography roles, density, radius, elevation, and motion. `validateThemeDefinition` rejects an invalid definition with path, code, and message. `ACTIVE_STEP_UNRESOLVED` and `TYPOGRAPHY_SCALE_NOT_ON_STEP` are warnings. A scale inside `0.6`–`3.0` that is not on the `0.1` step is a blocking `TYPOGRAPHY_SCALE_STEP` issue. A scale outside that range is `TYPOGRAPHY_SCALE_RANGE`.

The accepted Stage 1 contract was not weakened for the builder. The builder does not add a second schema.
