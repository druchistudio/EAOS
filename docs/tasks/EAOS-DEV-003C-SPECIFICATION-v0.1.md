# EAOS-DEV-003C — Typography, Accessibility and Compatibility

**Version:** 0.1
**Status:** Draft for owner approval
**Parent:** EAOS-DEV-003 — DruChi Elements
**DTS:** DTS-181 v0.1, DTS-186 v0.1
**Dependency:** DEV-003A source present; DEV-003B owner accepted 1 December 2026
**Implementation authorization:** Not granted

## 1. Purpose and objectives

Give the accepted token contract and Admin/CMS theme contexts an independent typography scale, and give the existing public Button an accessibility and compatibility record.

Objectives:

1. Represent the eight owner-confirmed reading sizes as protected numeric multipliers.
2. Let Admin and CMS resolve different scales through the existing resolver and provider.
3. Scale Button text without changing the root `html` font size or the spacing and radius tokens.
4. Keep Button keyboard focus visible and record its accessibility and compatibility facts.
5. Prove the two scales in the existing DruChi Studio Button Preview.

## 2. Scope and explicit exclusions

Included:

- The eight multipliers from DTS-181: `xxs` 0.8, `xs` 0.9, `sm` 0.95, `md` 1.0, `lg` 1.1, `xl` 1.2, `xxl` 1.4, `xxxl` 1.6.
- One semantic scale token whose platform default is `md`.
- Provider CSS that exposes the active context's scale.
- Button consumption of that scale, only if the owner approves the metric change in the approval register.
- A Button accessibility and compatibility record, only if the owner approves the additive public export.
- Studio proof of independent Admin and CMS scales.
- A reduced-motion override for the Button color transition.

Excluded:

- A font-family catalog, H1–H6 sizes, and a minimum readable size. DTS-181 leaves those for design review.
- Inputs, tables, navigation, dialogs, menus, and any live preview of components that do not exist.
- Theme Designer persistence, `eaos.studio.themeTokens.prototype.v1`, App Configuration, server, database, SMP, and provisioning.
- Web Studio registries, composition, renderer, and authoring.
- Changes to token precedence, protected-primitive rules, or the ban on deep merge.
- New packages, Vue, Electron, or .NET MAUI.
- DEV-003D, DEV-003E, and DEV-003F.
- A commit or push.

## 3. Dependencies

- DEV-003A public Button, `@eaos/ui` exports, and the boundary test remain in place.
- DEV-003B `tokenDictionary`, `resolveTheme`, and `ThemeProvider` remain the token and theme implementation.
- DTS-179 v0.1 and DTS-180 v0.1 stay the accepted token and isolation contracts.
- DTS-181 v0.1 and DTS-186 v0.1 are the source requirements. Their status in the files is still "Draft for owner review" until the owner approves them in the DEV-003C approval register.

## 4. DTS traceability

| Requirement | Source | Specification response |
|---|---|---|
| Eight options and exact `xxxl` = 1.6 | DTS-181 §§1–2 | Protected number primitives. `1.1.6` is rejected. |
| Independent Admin and CMS scales | DTS-181 §3 | Context override of the semantic scale token. No cross-context fallback. |
| Do not set `html` font-size | DTS-181 §4 | Scale is a custom property on the theme root. |
| Layout geometry stays independent | DTS-181 §4 | Spacing, radius, and fixed layout tokens are not multiplied. |
| No clipping at enlarged text | DTS-181 §5 | Button fixed heights are a known collision. See section 13. |
| Keyboard focus remains visible | DTS-181 §5, DTS-186 §3 | Existing focus ring stays. |
| Accessibility contract | DTS-186 §2 | Proposed Button record. Other components are out of scope because they do not exist. |
| Reduced motion | DTS-186 §4 | Scoped override for `transition-colors`. |
| Compatibility record | DTS-186 §5 | Proposed additive metadata. New export requires owner approval. |
| Three consuming applications compile | DTS-186 §6 | Studio can be checked. SMP and the tenant app are README boundaries. |
| Responsive ranges `<640`, `640–1024`, `1025–1365`, `>=1366` | Compatibility matrix | Documented for Button. No Web Studio layout engine. |

## 5. Functional requirements

1. The dictionary defines eight protected multipliers and `typography.scale`, defaulting to 1.
2. A context override may replace `typography.scale` with one of the eight values. A component override may not.
3. Any other number is a validation failure for that token.
4. `resolveTheme` uses the accepted precedence. Preview and applied stay identical.
5. `ThemeProvider` writes `--eaos-type-scale` and a body-font custom property whose CSS uses `calc(1rem * var(--eaos-type-scale))`. That `calc()` text is provider CSS. It is not a token literal.
6. Admin and CMS roots on the same page can carry different scales.
7. Missing theme context still throws the accepted DEV-003B error. It does not borrow the other theme.
8. Button keeps its current props, variants, sizes, default type, and native disabled behavior.
9. If the owner approves the metric decision, Button text uses the scale variable and its fixed height becomes a minimum height so `xxxl` does not clip the label. `data-size` values stay `sm`, `md`, and `lg`.
10. If the owner does not approve that metric decision, Button classes stay as they are. The scale variable still exists for a later approved consumer.
11. Studio Button Preview shows both contexts and all eight options without writing the Theme Designer storage key.

## 6. Non-functional requirements

- The dictionary stays in `@eaos/design-tokens`. The provider stays in `@eaos/ui`.
- No new dependency.
- Contract version stays `"1"` while the new scale token is optional for callers and supplied by the platform dictionary. A breaking token change is not part of this draft.
- `defaultDesignTokens` shape stays unchanged.
- Studio `tsc -b` may rewrite `tsconfig.tsbuildinfo`. That file is reviewed after a build and is not restored blindly.

## 7. Public API and consumer compatibility

Current public value exports stay valid.

Proposed additive export, pending owner approval:

- A Button compatibility object that records component id `Button`, package `@eaos/ui`, introduced version `0.1.0`, props `variant` and `size`, default variant `default`, default size `md`, minimum token contract `"1"`, supported contexts `admin` and `cms`, deprecation none, and breaking-change status none.

No prop is removed, renamed, or given a new default. `className` remains appended.

SMP and the tenant application are not given new projects in order to satisfy the three-consumer sentence in DTS-186.

## 8. Design-token and theme-context integration

- Platform default: `typography.scale` = 1.
- Product default and context override may replace that key with one allowed multiplier.
- Component override of `typography.scale` is forbidden.
- Protected multiplier primitives cannot be overridden.
- The provider reads the resolved scale for its own `context` only.
- Color variables, focus ring, and `data-theme` behavior from DEV-003B stay.

## 9. Accessibility requirements

From DTS-186, applied to the existing Button:

- Element is a native `button`. No ARIA role is added.
- Accessible name is the button's text or an explicit accessible name supplied by the caller.
- Tab order follows the DOM. Enter and Space use native button activation.
- Focus ring remains visible. Admin and CMS colors remain the accepted context colors.
- Disabled is the native `disabled` attribute.
- State is not communicated by color alone: disabled also changes opacity, and focus also draws a ring.
- `prefers-reduced-motion: reduce` removes the color transition inside the theme root.

Dialog focus traps, menus, and radio-group patterns are excluded because those components are not in the repository.

## 10. Browser and runtime compatibility

No `browserslist` file exists. This specification does not invent a browser matrix and does not add one.

Recorded runtime from the repository:

- React 19.3.1, with `@eaos/ui` peer `react` `^19.0.0`
- TypeScript 7.0.2
- Tailwind CSS 4.3.5
- Vitest 3.2.7 and Testing Library React 16.3.3
- Vite studio dev server

Desktop remains Tauri 2 and mobile remains Tauri 2 with Capacitor. Those shells are not modified.

## 11. Error handling and fallback

- An invalid scale override fails resolution for that request. The provider keeps the accepted invalid-theme alert and does not render children.
- An absent optional typography token falls back inside the active context only.
- The platform default scale is 1 when the caller supplies no override.
- There is no fallback from Admin to CMS or from CMS to Admin.
- `calc()` and `var()` remain illegal token inputs.

## 12. Testing and acceptance criteria

Use the existing Studio commands:

- `pnpm --filter @eaos/druchi-studio test`
- `pnpm --filter @eaos/druchi-studio typecheck`
- `pnpm --filter @eaos/druchi-studio lint`
- `pnpm --filter @eaos/druchi-studio build`

Acceptance:

- The eight multipliers resolve exactly, including `xxxl` = 1.6.
- Admin and CMS can resolve different scales in one test.
- Spacing and radius tokens are unchanged by the scale.
- Existing Button prop tests still pass, including the boundary export list unless the owner has approved an additive export.
- The physical keyboard focus rings from DEV-003B still resolve to the context focus colors.
- Theme Designer storage is not written by the new proof.

Browser checks at the four compatibility-matrix widths are part of implementation verification after authorization. They are not claimed by this draft.

## 13. Risks and constraints

| Risk | Constraint |
|---|---|
| Tailwind `text-sm` and `text-xs` use rem, so a font-size on the theme root does not scale them. | Button must opt in through the scale variable. That is approval item C-APP-07. |
| `h-8`, `h-9`, and `h-10` plus `whitespace-nowrap` can clip text at 1.6. The boundary test expects `h-9`. | Changing those classes is a behavior change to an accepted Button. It is not authorized by this draft alone. |
| The boundary test pins the five public value exports. | A new export is approval item C-APP-08. |
| `SCALAR_VALUE` rejects a unitless `1.6`. | The provider must special-case the scale. It must not loosen the color and length filter. |
| DTS-181 heading and font defaults are unfrozen. | They are not invented here. |
| `tsc -b` rewrites tracked build metadata. | Review the diff. Do not restore it without a recorded original state. |

## 14. Definition of Done

Done means the owner has approved this specification, DTS-181, DTS-186, the child manifests, and implementation authorization; the authorized child tasks are implemented inside their manifests; the Studio test, typecheck, lint, and build commands pass; the two-root scale proof is visible; and a report records the results. This document's existence is not that completion.

## 15. Owner approval

Approval is recorded only in `docs/governance/DEV-003C-OWNER-APPROVAL-REGISTER-v0.1.md`.

Pending decisions:

- Specification approval.
- DTS-181 and DTS-186 confirmation.
- Child-task scope.
- Button metric change.
- Additive compatibility export.
- Implementation authorization.
- Final acceptance, after implementation.

No item in this section is granted.
