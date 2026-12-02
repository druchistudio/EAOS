# DTS-180 — Admin and CMS Theme Isolation

**Version:** 0.1 | **Status:** Draft for owner approval  
**Parent:** EAOS-DEV-003B

## 1. Purpose
Define independent Admin and CMS theme contexts that may share the EAOS token engine while retaining separate theme configurations, token namespaces and runtime resolution.

## 2. Context responsibility
**Admin Theme:** authenticated navigation, menus, toolbars, forms, tables, dialogs, dashboards, reports and workspaces.

**CMS Theme:** public websites, layouts, navigation, headers/footers, public forms, calls to action, catalog/storefront pages, landing pages and CMS blocks.

A component declares supported context(s). CMS must not inherit Admin tokens because it reuses a low-level primitive.

## 3. Independent configuration and namespaces
- Admin and CMS theme values are stored/versioned independently under the architecture.
- DEV-003B defines runtime contracts only; it does not change persistence.
- Separate canonical namespaces are independently resolved.
- A shared engine is allowed.
- Shared primitives are reusable only when they consume the active context's semantic tokens.
- No implicit Admin↔CMS inheritance.

## 4. Context binding
The runtime receives explicit context at a governed component/application boundary. Choose the concrete React provider/context API only after repository inspection.

No URL/hostname inference, mutable global active-theme singleton, hidden dependence on last Theme Designer opened, or silent component context switching. Context is not identity or authorization. Unsupported context must fail validation or follow explicitly documented neutral behavior, never borrow the other context's tokens.

## 5. Isolation tests
Prove Admin and CMS values resolve independently; values coexist; changes do not mutate the other context; missing required tokens do not cross-fallback; optional fallback stays in-context; nested/multiple providers are deterministic if supported; no global CSS leakage; component requirements are validated against context and token version.

## 6. Preview and lifecycle
Theme changes must be previewable before applying/publishing. DEV-003B defines runtime distinction between candidate/preview and applied values and identical resolution logic for identical inputs. No Theme Designer UI, save/publish, persistence/API or history changes.

## 7. Compatibility
Component metadata identifies supported contexts, required/optional keys and fallback policy, minimum token version and component API version. Metadata is typed, declarative and validation-oriented, not executable or authorization.

## 8. Acceptance
Same Button renders with different Admin/CMS values; context changes do not cross-affect; no cross-fallback; missing/invalid required tokens surfaced; optional fallback deterministic; preview/runtime consistent; A-1/A-2 API and behavior preserved; no persistence/API/database changes.

## 9. Traceability
EAOS v1.2 §4.1–4.4; DEV-003 v0.3 §8.3.
