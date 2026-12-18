# EAOS — Shared Form Input Reset Bug Fix Report

**Status:** Implemented — Pending Owner Review  
**Date:** 2026-12-18  
**Priority:** Critical  
**Authorization:** Owner-directed investigation and fix. No commit, push, merge, or deploy performed.

---

## 1. Executive summary

Metadata-driven entity forms (Commerce, Academy, and Studio management) wiped text and select values while the user edited them. The defect was in `FormViewEngine` hydration: it reapplied seed values whenever the `defaults` / `record` **object identity** changed, and create-mode callers rebuilt a new `defaults` object on every parent render after `markDirty`. Shared DruChi Elements `Input` / `Select` / `useFormState` were not the source of the wipe; they already keep typed values across later `initialValues` prop changes.

The fix makes hydration semantic (content fingerprint) and refuses to overwrite dirty local state. Create-mode defaults are memoized, and detail popups keep a stable `record` reference opened with the popup.

---

## 2. Confirmed root cause

**Primary defect — Form View Engine rehydration on object identity**

File: `src/clients/web/application/src/engines/FormView.tsx` (pre-fix)

```ts
const initialValues = useMemo(() => valuesFrom(record, entity, defaults), [record, entity, defaults]);
useEffect(() => {
  setValues(initialValues);
  setDetails(initialDetails);
  setErrors({});
}, [initialValues, initialDetails]);
```

`valuesFrom` always returns a **new** object (`src/clients/web/application/src/engines/engine.ts`). Any new `defaults` or `record` reference recomputed `initialValues` and the effect replaced live `values`, including mid-typing.

**Trigger — unstable create defaults + dirty notification loop**

File: `src/clients/web/application/src/runtime/RuntimeScreen.tsx` (pre-fix)

```ts
defaults={form.operation === "create" ? { ...defaults, ...cloneDefaults } : undefined}
onDirty={(dirty) => service.manager.markDirty(form.formInstanceId, dirty)}
```

Sequence:

1. User types → `setValues` → form becomes dirty.
2. `onDirty(true)` → `EntityFormService.manager.markDirty` → `emit()` (`src/shared/frontend/entity-workspace/src/workspace/manager.ts`).
3. `RuntimeScreen` / workspace shell re-renders.
4. New `{ ...defaults, ...cloneDefaults }` object → new `initialValues` → effect resets fields to blanks / metadata defaults.
5. Select returns to the empty `"Select"` placeholder.

**Secondary trigger — detail popup record identity**

`record={detailRecord(popup.row)}` built a new `RuntimeRecord` on every parent render, so nested popup forms were wiped whenever the parent re-rendered.

Introduced with `FormView.tsx` in commit `6015ad4` (`admin shell`). The rehydrate-on-identity pattern was unchanged until this fix.

---

## 3. Why text inputs lost characters

Text fields are controlled: `value={values[field.id] ?? ""}` with `onChange` updating `values`. After the first keystroke, dirty notification forced a parent render, seed identity changed, and the hydration effect wrote blank/`defaultValue` strings back into `values`. The controlled input therefore showed the wiped value (characters “deleted” or the field reset).

This was not remounting of field components (`key={field.id}` is stable) and not a shared `Input` binding bug.

---

## 4. Why Select values reset

Selects use the same `values` map and the same hydration effect. After wipe, `value` became `""`, which matches `<option value="">Select</option>`, so the control appeared unselected / “null”. The select handler always writes strings; it did not independently coerce a valid selection to `null`.

---

## 5. Same root cause for both symptoms?

**Yes, for metadata entity forms.** Text and select both read `values` and both were replaced by the same `setValues(initialValues)` rehydration.

Shared Elements path (`useFormState` → `register` → `textFromBinding` → `Input`/`Select`) does **not** reapply later `initialValues` and was not producing this wipe. Regression tests were still added there to lock that contract.

---

## 6. Exact implementation changes

### FormViewEngine hydration

- Added `formSeedKey(...)` — JSON fingerprint of entity field defaults, mode, record id/version/values/details, and defaults content.
- Hydration effect applies seed only when the fingerprint **changes**.
- After the form has been seeded once, a fingerprint change while **dirty** is ignored (dirty fields are not overwritten).
- Detail popups store `record: detailRecord(detailRow)` at open time and pass that stable reference instead of recreating it each render.

### RuntimeScreen create defaults

- Memoized `createDefaults` with `useMemo` so create forms do not receive a new object on every dirty-driven re-render.

No public FormViewEngine props, metadata contracts, Entity Workspace APIs, or DruChi Elements APIs were changed.

---

## 7. Files modified and why

| File | Why |
|------|-----|
| `src/clients/web/application/src/engines/FormView.tsx` | Root-cause hydration fix; stable detail popup record |
| `src/clients/web/application/src/runtime/RuntimeScreen.tsx` | Stable create `defaults` for Commerce/Academy runtime |
| `src/clients/web/application/src/engines/engines.test.tsx` | Form View Engine regression tests |
| `src/clients/web/druchi-studio/src/elements/form-state.test.ts` | Lock `useFormState` against later `initialValues` overwrite |
| `src/clients/web/druchi-studio/src/elements/form-controls.test.tsx` | Multi-field Input/Select rerender regression |
| `docs/architecture/assessment/EAOS-Shared-Form-Input-Reset-Bug-Fix-Report.md` | This report |

---

## 8. Regression tests added

**Form View Engine (`engines.test.tsx`)**

- Create mode: type text, select option, rerender with a new `defaults` object of the same content → values preserved; second field edit does not clear siblings.
- Edit mode: edit text/select, rerender with a shallow-copied `record` → values preserved; intentional clear to empty select still works.
- Detail popup: type in nested form, parent rerenders with new `defaults` → popup value preserved.

**Shared form state / controls**

- `useFormState`: later `initialValues` prop object does not overwrite typed values.
- `Input`/`Select`: rapid multi-field edits survive unrelated parent rerenders; intentional select clear remains empty.

---

## 9. Test and build results

| Suite | Result |
|-------|--------|
| `application` `src/engines/engines.test.tsx` | 7 passed |
| `application` `src/engines/` (all) | 34 passed |
| `application` `tsc --noEmit` | exit 0 |
| `application` `npm run build` (`tsc -b` + `vite build`) | exit 0 |
| `druchi-studio` `form-state.test.ts` | 30 passed |
| `druchi-studio` `form-controls.test.tsx` | 15 passed |
| `druchi-studio` `form-composition` + `form-presentation` | 34 passed |
| `druchi-studio` `tsc --noEmit` | exit 0 |
| `@eaos/entity-workspace` vitest | 23 passed |
| `@eaos/entity-workspace` `tsc --noEmit` | exit 0 |

Hypothesis evaluation (source-level):

| Hypothesis | Verdict |
|------------|---------|
| A. Remounting / unstable keys | Not the wipe mechanism for entity forms |
| B. Shared controlled Input sync | Not the entity-form wipe |
| C. Shared Select null coercion | Not the entity-form wipe; empty string after hydration looked like “null” |
| D. Field registration overwrite | N/A — FormView does not use `register` |
| E. Metadata / defaults reapplication | **Confirmed** |
| F. Validation overwrite | Not involved; validation runs on submit only |

---

## 10. Impact assessment across shared form consumers

| Consumer | Path | Impact of fix |
|----------|------|---------------|
| DruChi Commerce | `RuntimeScreen` → `FormViewEngine` | Fixed (create defaults + hydration) |
| DruChi Academy | Same runtime host | Fixed |
| DruChi Studio management | `ManagementEntityForm` → `FormViewEngine` | Benefits from hydration fix (identity-safe seeds, dirty guard, popup record) |
| Studio / app Elements forms | `useFormState` + `Input`/`Select` | Unchanged behavior; regression coverage added |
| Entity Workspace shell | Hosts forms; does not own field values | Unchanged; tests still pass |

No application-specific workarounds were added inside Commerce/Academy business screens beyond stabilizing the existing create-defaults prop at the Form View integration point.

---

## 11. Architecture preservation confirmation

- EAOS Core, Metadata Engine, Entity Workspace, Form View Engine **roles** unchanged.
- No second form engine or parallel form-state store.
- No replacement of shared Elements controls.
- Universal Admin Shell / navigation / layout / design system untouched.
- Public package boundaries unchanged.

---

## 12. Public API and backward-compatibility assessment

- `FormViewEngine` props and callbacks unchanged.
- `FormServices`, runtime entity/field metadata contracts unchanged.
- `@eaos/ui` `Input` / `Select` / `useFormState` APIs unchanged.
- Behavior change is corrective only: equivalent seed content no longer resets interactive values; dirty values are not overwritten by later equivalent or superseded seeds.

---

## 13. Remaining risks or limitations

1. A **genuine** seed content change (new clone defaults, different record payload) while the form is dirty is intentionally ignored until the form is no longer dirty or remounts. That matches the required dirty-preservation rule; callers that must force a reload should remount the form instance (existing workspace form lifecycle).
2. Seed equality uses `JSON.stringify`. Key order differences in plain objects could theoretically look like a content change; runtime defaults/record maps are built consistently in-engine today.
3. Live browser verification against provisioned Commerce/Academy instances was not part of this change set; automated FormView + workspace suites cover the regression.
4. Unrelated pre-existing working-tree changes in this branch were left untouched.

---

## Final status

**Implemented — Pending Owner Review**
