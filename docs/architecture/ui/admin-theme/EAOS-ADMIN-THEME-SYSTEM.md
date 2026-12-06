# Admin Theme System

EAOS-ADMIN-THEME-COMPLETE-001 records the Theme System that is actually in the repository.

`@eaos/design-tokens` owns the Theme Definition, palette, semantic, navigation, component, typography, and layout contracts. `@eaos/ui` owns ThemeProvider, the treatment-aware default profile factory, and component consumption. DruChi Studio owns the Theme Builder. EAOS.Host and AppConfiguration still own `theme.admin`, which remains a Visual Treatment document, not a Theme Definition store.

The Theme Builder keeps drafts in component state for the browser session. It does not write `theme.admin`, `eaos.admin.visualTreatment.v1`, or `eaos.studio.themeTokens.prototype.v1`. Publish, archive, immutable published versions, and tenant-owned themes are not implemented. Decision D9 forbids a tenant-owned AppConfiguration record, and no separate Theme Definition server store exists.

The existing prototype Theme Designer remains in the same Studio section and still writes the prototype token key. The running Admin Shell stays on the saved treatment and canonical dictionary colors.

Package boundaries are unchanged. `@eaos/ui` may depend on `@eaos/design-tokens`. `@eaos/design-tokens` does not import UI treatment internals.
