# EAOS UI Correction — Remove Duplicate Admin Experience Form

**Status:** Implemented — Pending Owner Review  
**Date:** 2026-12-18  
**Authorization:** Owner approved. No commit, push, merge, or deploy performed.

---

## 1. Root cause

`TenantAdminExperienceSettings` (heading **Admin experience**, Layout template / Theme / Visual treatment, Save, Restore application defaults) was mounted in **application page content** in two places:

1. `Shell.tsx` → `InstanceShell` (development catalogue instance dashboard for Commerce and Academy)
2. `WebEntry.tsx` → inside `ApplicationRuntimeHost` (host-runtime workspace pages)

Personal appearance already lived in Right Panel → Settings via `UserSettingsProvider`. The page form was a second, tenant-AdminExperience-oriented UI that duplicated the owner-facing preference surface.

---

## 2. Hierarchy corrected

| Before | After |
|---|---|
| Page content rendered `TenantAdminExperienceSettings` when `experience.state` was set | Form **not** mounted in page content |
| `useTenantAdminExperience` still applied layout/treatment in `Shell` | Unchanged — governance apply path preserved |
| Right Panel Settings | Unchanged single personal preference UI |

`TenantAdminExperienceSettings.tsx` is retained for isolated unit tests / possible future tenant-admin surfaces; it is no longer in the application render tree.

Tenant-level **Layout template** publish preview (`LayoutChoice` on the instance dashboard when not governed) remains — that is AppConfiguration publish tooling, not the Admin Experience Save/Restore form.

---

## 3. Files changed

- `src/clients/web/application/src/shell/Shell.tsx` — removed page mount; policy message + disable personal layout override when governed
- `src/clients/web/application/src/entry/WebEntry.tsx` — removed page mount and unused experience hook
- `src/clients/web/application/src/favourites/ApplicationFavouritesPanel.tsx` — Admin Layout `disabled` when `onLayoutTemplate` absent
- `src/clients/web/application/src/shell/application-shell.test.tsx` — assert form absent; Right Panel Settings present
- `docs/architecture/user-settings/EAOS-Remove-Duplicate-Admin-Experience-Form-Report.md` — this report

---

## 4. Right Panel Settings retained

Application Appearance (order):

1. Admin Layout (disabled + notice when Admin Experience governs layout)
2. Theme Mode  
3. Theme  
4. Typography  
5. Interface Zoom  

**Visual Treatment:** No personal UserSetting key exists in the current contracts. Treatment remains tenant/AdminExperience-resolved via `useTenantAdminExperience` / `applyAdminExperience`. No competing storage was invented.

Persistence keys (existing): `appearance.admin.layout`, `appearance.theme.mode`, `appearance.theme`, `appearance.typography`, `appearance.interface.zoom`.

---

## 5. UserSetting / AdminExperience governance

- UserSetting APIs, provider, and table: untouched  
- Admin Experience backend, catalogue, resolution, Studio management screens: untouched  
- Shell still prefers governed layout over local AppConfiguration when Admin Experience supplies a non-fallback template  
- When governed: Right Panel Admin Layout is disabled and shows a policy notice  

---

## 6. Test results

| Suite | Result |
|---|---|
| `application-shell.test.tsx` | **16 passed** (includes new “no Admin Experience form in page content”) |
| `tenant-settings.test.tsx` | **7 passed** (component unit tests still valid) |
| `tsc --noEmit` (@eaos/application) | **pass** |

---

## 7. Browser verification

Against running Commerce (:5174) and Academy (:5175):

| Check | Commerce | Academy |
|---|---|---|
| `section[aria-label="Admin experience"]` | Absent | Absent |
| Restore application defaults | Absent | Absent |
| Visual treatment page control | Absent | Absent |
| Right Panel Settings (Admin Layout, Theme Mode, Theme, Typography, Interface Zoom) | Present | Present |

---

## Final status

**Implemented — Pending Owner Review**
