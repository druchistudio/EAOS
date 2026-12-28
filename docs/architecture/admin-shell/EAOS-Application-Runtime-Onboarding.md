# EAOS application runtime onboarding

An EAOS application is not responsible for implementing its Admin Shell. The EAOS platform provides the Admin Shell, and every application consumes it through the mandatory application runtime contract.

The governing contract is `EAOS-Universal-Admin-Shell-Runtime-and-Application-Consumption-Contract.md` in this folder. This note is the developer path. It does not change that contract.

## What the platform owns

`UniversalAdminShell` in `@eaos/ui/runtime` owns the frame:

- Top bar, 48px.
- Sidebar slot, 264px expanded and 76px collapsed.
- Main workspace. It takes the remaining width, with `min-width: 0` and no content `max-width`.
- Optional right panel. The reference width is 320px, and the region is omitted when the registration does not ask for it.
- Footer, 28px.
- Independent scrolling for the sidebar, the main workspace, and the right panel. The document itself does not scroll.

`NavigationMenu` in `@eaos/ui/navigation` is the only navigation renderer. Accordion is the Studio and SMP presentation. Tree is the Commerce and Academy presentation. The shell places the menu. The application supplies the metadata.

Layout templates stay the existing four: `classic-sidebar`, `compact-sidebar`, `horizontal-navigation`, and `workspace-layout`. The published value is AppConfiguration key `admin.layout.template`. Draft and Deprecated values are ignored. An unknown id resolves to Classic Sidebar. There is no second configuration table.

## What a new application supplies

Register an `ApplicationRegistration` and render `UniversalAdminShell`. Do not add a top bar, sidebar, navigation renderer, workspace frame, right panel, footer, or shell scroll rule in the application.

```ts
import { NavigationMenu } from "@eaos/ui/navigation";
import { resolveApplicationRuntime, UniversalAdminShell } from "@eaos/ui/runtime";

const registration = {
  identity: { code: "example", displayName: "Example" },
  navigationPresentation: "tree" as const,
  navigation: [{ id: "work", label: "Work", items: [{ id: "home", label: "Home", path: "/example" }] }],
  routes: [{ id: "home", path: "/example" }]
};

const runtime = resolveApplicationRuntime(registration);
```

`resolveApplicationRuntime` fills the safe defaults:

| Missing input | Result |
| --- | --- |
| Layout template, or an unknown id | `classic-sidebar` |
| Theme | `eaos-admin-default` |
| Branding | The registered display name |
| Navigation | The shared empty-navigation state, still inside the shell |
| Right panel | Omitted |
| Permissions or entitlements | Empty lists. Hiding a menu item is not authorization. |

Application-specific registrations are owned by the application composition (for example, `src/clients/web/application/src/shell/application-registration.ts`). The shared `@eaos/ui/runtime` package supplies only the neutral registration contract and fallback; it does not maintain a product registry.

Tenant ids and application-instance ids stay strings. Do not convert them to GUIDs.

## Host URL

Leave `VITE_EAOS_HOST_URL` empty in development. `resolveApiBaseUrl` uses the page origin, and the Vite dev server forwards `/api` to the EAOS host. Set an absolute URL only when the API is not on that origin. An empty base is not passed to `new URL`.
