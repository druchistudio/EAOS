# EAOS Semantic Typography Standard

**Status:** Implemented shared frontend foundation; mandatory adoption standard  
**Package:** `@eaos/ui`  
**Scope:** EAOS application UI text and user typography preferences  
**Default base size:** `1rem`  
**Supported resolved size range:** `0.6rem` to `3rem`

## 1. Policy

All visible application UI text must be assigned a registered semantic typography role. Component names, page names and visual context do not justify independent font-size definitions.

Examples include application/page/section titles, navigation labels and descriptions, form labels and values, table headings and cells, metrics, alerts, notifications, badges, tooltips and empty states.

New and changed UI text must use the `Typography` component or a shared component that demonstrably consumes the same registered semantic role. Direct arbitrary font-size declarations and unregistered text-role tokens are prohibited. Native semantic HTML remains required: a visual role does not determine the heading level or accessible element.

Existing legacy theme typography roles remain supported for compatibility. Migration to this contract must preserve their existing visual behavior until each application area is converted and verified.

## 2. Semantic role catalogue

The shared role registry is exported as `TYPOGRAPHY_ROLE_IDS` from `@eaos/ui`. It includes:

- Application and page hierarchy: `app-title`, `app-subtitle`, `page-title`, `page-description`, `section-title`, `section-description`, `subsection-title`, `card-title`, `dialog-title`, `dialog-description`.
- Body content: `body`, `body-small`, `body-strong`, `lead`, `caption`, `helper-text`, `muted-text`, `eyebrow`, `blockquote`.
- Navigation: `sidebar-label`, `sidebar-description`, `sidebar-group-title`, `sidebar-submenu-label`, `breadcrumb-label`, `breadcrumb-current`, `tab-label`, `menu-item-label`, `button-label`.
- Forms: `form-label`, `form-label-required`, `form-description`, `form-helper`, `form-error`, `form-success`, `form-placeholder`, `form-value`, `form-section-title`.
- Data and business: `data-table-header`, `data-table-cell`, `data-table-secondary`, `data-table-numeric`, `data-table-total`, `metric-value`, `metric-label`, `metric-trend`, `currency-value`, `status-label`.
- Feedback: `alert-title`, `alert-description`, `toast-title`, `toast-description`, `badge-label`, `tooltip-text`, `empty-state-title`, `empty-state-description`.

The registry is the source of truth. A role must not be invented locally. New roles require a shared package change, documentation and tests.

## 3. Size model

- Base typography reference: `1rem`.
- Application defaults are defined in rem for every registered role.
- Users may override each role independently.
- A resolved role size is an absolute rem value, not a scale multiplier.
- Allowed resolved values: `0.6rem` through `3rem`, inclusive.
- Editor step: `0.025rem`.
- Invalid, unknown or out-of-range persisted entries are ignored.
- Resetting a role removes its override and restores the application default.

The global legacy theme scale (`typographyScale`) remains a separate compatibility setting and must not be multiplied into these absolute user overrides a second time.

## 4. Shared API

```tsx
import { Typography } from "@eaos/ui";

<Typography variant="page-title" as="h1">Product Catalogue</Typography>
<Typography variant="page-description" as="p">
  Manage products and their details.
</Typography>
<Typography variant="form-label" as="label" htmlFor="product-name">
  Product name
</Typography>
```

The `variant` prop is required and must be a registered semantic role. `as` selects the semantic HTML element and does not change the typography role. Where an equivalent `@eaos/design-tokens` role exists, the component inherits that role’s resolved theme values until a user override is applied.

Applications may provide role-specific defaults through platform-controlled application configuration:

```tsx
import { TypographyProvider } from "@eaos/ui";

<TypographyProvider
  applicationDefaults={{
    "page-title": { defaultSizeRem: 1.8, fontWeight: 650 }
  }}
>
  {children}
</TypographyProvider>
```

The `TypographySettings` component renders the searchable role editor, range controls, live preview, per-role reset and reset-all behavior.

## 5. Preference persistence and precedence

1. Existing EAOS theme appearance roles provide platform visual defaults, including the current global `typographyScale`.
2. Platform-controlled application defaults supplied through `TypographyProvider` override those mapped theme defaults.
3. A user's per-role preference overrides the resolved default for that role.

Tenant Admin Experience remains restricted to its existing global `typographyScale`; tenant-defined per-role sizes are not enabled by this contract.

Tenant application overrides are stored through the existing runtime User Settings endpoint, scoped by authenticated user + application + instance. SMP operator overrides use the existing management User Settings endpoint after the SMP session endpoint has verified and returned the operator user ID. Both use category `appearance`, key `typography.roles`, schema version 1. The existing `appearance/typography` setting remains the legacy global scale and is not overwritten.

When the matching `UserSettingsProvider` is not enabled, the editor stores preferences in browser local storage using a user/application/instance-specific key where that identity is available. This fallback is device/browser scoped and is not account-synchronized.

## 6. Enforcement and migration

- New shared and application UI text must use registered semantic roles.
- Shared components must expose or internally consume the correct role.
- No new arbitrary font-size values or direct utility font-size classes are permitted.
- Role usage must be covered by tests for shared components.
- Application migration must be performed by bounded work packages with visual regression checks; legacy theme roles must not be removed until consumers are migrated.
- CI compliance checks must be added to each application as its typography migration is completed. A successful build of the shared API alone does not certify that every existing screen has been migrated.

## 7. Accessibility and layout

Typography customization must not remove native labels, heading hierarchy, accessible names or validation semantics. Layouts must tolerate text wrapping and larger sizes; fixed-height containers must not clip content. Browser zoom and operating-system accessibility settings remain supported.

## 8. Implementation status

The shared role registry, theme-role mapping, role-aware text component, application-default provider, user settings editor, validation and Studio typography preferences workspace are implemented. The shared controls and shell surfaces listed in the EAOS Semantic Typography Adoption and Enforcement specification consume registered semantic roles. Product-specific screen text still requires a screen-by-screen legacy audit and migration; the implementation does not claim that every existing text node has been converted.
