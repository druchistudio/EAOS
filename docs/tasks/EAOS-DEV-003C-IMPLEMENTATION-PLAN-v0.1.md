# EAOS-DEV-003C — Implementation Plan

**Version:** 0.1
**Status:** Draft for owner approval
**Specification:** `docs/tasks/EAOS-DEV-003C-SPECIFICATION-v0.1.md`
**Inspection:** `docs/governance/reports/EAOS-DEV-003C-REPOSITORY-INSPECTION.md`
**Implementation authorization:** Not granted

Sequence: C-1, then C-2, then C-3, then C-4, then C-5. C-3 and C-4 stop if their approval items are declined. C-5 still runs after C-2 so the scale variable can be proved.

Protected throughout:

- Button props, variants, sizes, native element, and `className` appending.
- Admin and CMS `ThemeProvider` isolation and the missing-context error.
- Resolver precedence, protected primitives, and whole-key replacement.
- Gallery order in Button Preview, including the first Tab landing on Default.
- A-1, A-2, and B tests except the explicit assertion named in an approved manifest.
- Package boundaries. No new package and no new public prop.

## EAOS-DEV-003C-1 — Typography scale dictionary

**Objective.** Add the eight protected multipliers and the semantic scale token to the existing dictionary.

**Traceability.** DTS-181 §§1–4. DEV-003B contract version `"1"`.

**Manifest.**

| Action | Path |
|---|---|
| Modify | `src/shared/frontend/design-tokens/src/contract.ts` |
| Modify | `src/shared/frontend/design-tokens/src/index.ts` |
| Modify | `src/clients/web/druchi-studio/src/elements/token-contract.test.ts` |
| Modify | `src/clients/web/druchi-studio/src/elements/token-resolver.test.ts` |

**Contract.**

- Protected numbers: `primitive.typography.xxs` 0.8, `xs` 0.9, `sm` 0.95, `md` 1, `lg` 1.1, `xl` 1.2, `xxl` 1.4, `xxxl` 1.6.
- Semantic `typography.scale` references `primitive.typography.md`, requirement required, component override forbidden, context override allowed.
- Export the eight options from `index.ts` as data, not as CSS.
- Do not change `defaultDesignTokens`.
- Do not modify `resolve.ts` or `validate.ts` unless a failing existing test shows the current number path cannot represent these values. That would be a stop, not a silent fifth file.

**Dependencies.** Accepted B-1 and B-2.

**Verification.** `pnpm --filter @eaos/druchi-studio test` and `typecheck`.

**Acceptance.** Exact multipliers resolve. A context can set `xxxl` to 1.6. The other context can stay at 1. A component override of `typography.scale` fails. Radius and color values are unchanged.

**Exclusions.** Font catalog, heading sizes, provider CSS, Button classes.

## EAOS-DEV-003C-2 — Theme root scale

**Objective.** Emit the active context's scale from `ThemeProvider` without setting `html` font-size and without weakening `SCALAR_VALUE`.

**Traceability.** DTS-181 §4. DTS-186 §4 reduced motion. DTS-180 isolation.

**Manifest.**

| Action | Path |
|---|---|
| Modify | `src/shared/frontend/ui/src/theme-context.tsx` |
| Modify | `src/clients/web/druchi-studio/src/elements/theme-context.test.tsx` |

**Contract.**

- Read the resolved `typography.scale` string only when it is one of the eight multipliers.
- Write `--eaos-type-scale` to that number.
- Write a scoped rule that sets `--eaos-font-body` to `calc(1rem * var(--eaos-type-scale))` on the theme root.
- Add a scoped `@media (prefers-reduced-motion: reduce)` rule that removes the button color transition.
- Leave the color variable map and the focus rule in place.
- Do not read `localStorage`.

**Dependencies.** C-1.

**Verification.** The existing theme-context tests plus assertions that Admin and CMS roots expose different scale values and that invalid context still renders no children.

**Acceptance.** Two providers on one page do not share a scale. Color focus behavior from B remains. `SCALAR_VALUE` still rejects unitless text for colors and lengths.

**Exclusions.** `button.tsx`, Button Preview, new exports.

## EAOS-DEV-003C-3 — Button scale consumption

**Objective.** Make Button text follow `--eaos-font-body` and avoid clipping at 1.6, if the owner approves C-APP-07.

**Traceability.** DTS-181 §5. Existing boundary assertion `h-9` in `druchi-elements-boundary.test.tsx`.

**Manifest.**

| Action | Path |
|---|---|
| Modify | `src/shared/frontend/ui/src/button.tsx` |
| Modify | `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx` |
| Modify | `src/clients/web/druchi-studio/src/elements/ButtonPreview.test.tsx` |

**Contract.**

- No new props.
- `data-variant`, `data-size`, and `type="button"` stay.
- Replace fixed `h-8`, `h-9`, and `h-10` with minimum heights that keep today's medium control at least the current `h-9` size at scale 1.
- Point the size text classes at the scale variable.
- Allow the label to wrap when the scale is larger than 1, so `whitespace-nowrap` does not hide it.
- Update the `h-9` assertion in the same task. Do not leave the test expecting a class the component no longer emits.
- Button Preview tests continue to expect the gallery Default button to receive the first Tab, and Admin and CMS buttons to stay isolated.

**Dependencies.** C-2 and approval item C-APP-07.

**Verification.** `pnpm --filter @eaos/druchi-studio test` and `typecheck`.

**Acceptance.** At scale 1, variant and size identity still match the current tests. At `xxxl`, the label is not clipped by a fixed height. Focus classes `focus-visible:ring-2` and `focus-visible:ring-offset-2` remain.

**Exclusions.** If C-APP-07 is declined, do not modify these three files under this task. The scale variable from C-2 remains unused by Button.

This task is four concerns in three files because the accepted test pins the class this change removes. Splitting the test edit into a later task would leave the suite failing.

## EAOS-DEV-003C-4 — Button compatibility record

**Objective.** Publish the DTS-186 compatibility and accessibility facts for Button as data, if the owner approves C-APP-08.

**Traceability.** DTS-186 §§2 and 5. Compatibility matrix section 3.

**Manifest.**

| Action | Path |
|---|---|
| Create | `src/shared/frontend/ui/src/button-compatibility.ts` |
| Modify | `src/shared/frontend/ui/src/index.ts` |
| Modify | `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx` |
| Create | `src/clients/web/druchi-studio/src/elements/button-compatibility.test.tsx` |

**Contract.**

- Value export name: `BUTTON_COMPATIBILITY`.
- Fields are static data: id, package, introduced version, props, defaults, minimum token contract, contexts, required token keys already listed by `BUTTON_TOKEN_REQUIREMENTS`, keyboard and focus summary, deprecation, and breaking-change status.
- No functions, no CSS, and no executable strings.
- The boundary test's `ExpectedValueExport` gains this name in the same task.

**Dependencies.** C-1. Runs after C-3 when C-3 is approved, because both edit the boundary test. If C-3 is skipped, C-4 edits only the export list.

**Verification.** Boundary test and the new compatibility test. `typecheck`.

**Acceptance.** The export list matches the runtime keys. Existing `Button` behavior assertions stay true.

**Exclusions.** If C-APP-08 is declined, do not create the file and do not add the export.

The fourth file is the boundary test. It is required because that test rejects any new value export. That is the same kind of exception recorded for DEV-003B's provider export.

## EAOS-DEV-003C-5 — Two-root scale proof

**Objective.** Show all eight options independently in the Admin and CMS Button Preview roots.

**Traceability.** DTS-181 §§2–3 and §6. DEV-003B Button Preview structure.

**Manifest.**

| Action | Path |
|---|---|
| Modify | `src/clients/web/druchi-studio/src/elements/ButtonPreview.tsx` |
| Modify | `src/clients/web/druchi-studio/src/elements/ButtonPreview.test.tsx` |

**Contract.**

- The gallery stays first.
- Each theme root receives an explicit scale. The proof must include `md` = 1 and `xxxl` = 1.6, and the two roots must be able to differ.
- The proof reads the scale from the provider output. It does not write `eaos.studio.themeTokens.prototype.v1`.
- Existing labels `Admin primary`, `CMS primary`, `Admin outline`, and `CMS outline` remain.

**Dependencies.** C-2. Visual text size also depends on C-3. If C-3 is declined, the proof asserts the CSS variable and says the Button classes are unchanged.

**Verification.** `pnpm --filter @eaos/druchi-studio test`. After implementation authorization, the existing Studio preview is checked in the browser. `build` is allowed only as the recorded verification command and its `tsconfig.tsbuildinfo` diff is reviewed.

**Acceptance.** Admin and CMS show different scales at the same time. The first gallery Tab target is still Default. Theme Designer behavior is unchanged.

**Exclusions.** `App.tsx`, `styles.css`, and the A-2 `@theme` block.

## Commands

These commands already exist. They are not run by this plan document.

| Command | When |
|---|---|
| `pnpm --filter @eaos/druchi-studio test` | After each authorized child task |
| `pnpm --filter @eaos/druchi-studio typecheck` | After each authorized child task |
| `pnpm --filter @eaos/druchi-studio lint` | After the last authorized child task in a session |
| `pnpm --filter @eaos/druchi-studio build` | Once, at the end of authorized implementation |

Do not add a test framework. Do not install a package.
