# DruChi Elements — Stage 2.6 Internal Source Verification of Non-Public Foundations

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-6  
**Version:** 1.0  
**Status:** Documentation-only verification; no implementation changes  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Base commit:** `239eb0c8ff45af1ee1f845852c80cb6a3f4f3659`  
**Public package boundary:** `src/shared/frontend/ui/src/index.ts` (`@eaos/ui`)

## 1. Purpose and scope

Stage 2.6 verifies the highest-priority non-public foundations identified in Stage 2.5. It distinguishes internal source that already exists from a public DruChi Elements API, and separates presentation primitives from engine or application behavior.

Inspected areas:

- Dialog and overlay foundations.
- Navigation presentation and shell hosting.
- Surface and Visual Treatment infrastructure.
- Icon usage and navigation icon handling.
- Feedback/status presentation.
- Media/file presentation boundary.

This is source inspection only. Tests were not executed, browser behavior was not exercised, and no source, test, configuration, dependency, export or runtime behavior was changed.

## 2. Findings summary

| Area | Exact source evidence | Current classification | Public `@eaos/ui` status | Decision |
|---|---|---|---|---|
| Dialog | `src/shared/frontend/ui/src/dialog.tsx` | Existing internal modal implementation | Not root-exported | Do not expose yet; accessibility and API preflight required |
| Popover | `src/shared/frontend/ui/src/foundation/popover.tsx` | Internal Radix adapter | Not root-exported | Keep internal; Lookup dependency only |
| Command | `src/shared/frontend/ui/src/foundation/command.tsx` | Internal cmdk adapter | Not root-exported | Keep internal; Lookup dependency only |
| Navigation | `src/shared/frontend/ui/src/navigation.tsx` | Existing internal navigation presentation implementation | Not root-exported | Keep behavior owned by Navigation Engine; assess presentation adapter separately |
| Navigation host | `src/clients/web/application/src/shell/navigation-host.tsx` | Application shell integration | Not an element | Preserve shell hosting boundary |
| Surface | `src/shared/frontend/ui/src/treatment/surface.tsx` | Existing Visual Treatment rendering composition | Separate `@eaos/ui/treatment` entry | Reuse treatment subsystem; not a generic Card |
| Icons | Navigation-local SVG path map; Studio imports `lucide-react` in components | Local usage, not a shared icon contract | No shared icon export confirmed | Do not create a parallel icon library; public wrapper requires owner/API decision |
| Status banner | `src/clients/web/druchi-studio/src/components/StatusBanner.tsx` | Studio-private feedback component | Not a shared element | Reuse locally; shared export requires neutral contract and migration plan |
| Media | `src/shared/frontend/ui/src/file-upload.tsx` | Local file selection control | Public `FileUpload` already exists | Keep selection separate from upload, storage and media gallery |

## 3. Dialog and overlay verification

### 3.1 Dialog

**Source:** `src/shared/frontend/ui/src/dialog.tsx`

Verified implementation characteristics:

- React component accepts `open`, `title`, `onClose` and children.
- Uses `createPortal` to render into `document.body`.
- Renders `role="dialog"` and `aria-modal="true"`.
- Uses the supplied title as the dialog accessible name through `aria-label`.
- Escape invokes the latest `onClose` callback.
- Backdrop mouse-down closes only when the backdrop itself is the event target.
- Attempts to focus the first enabled input, select, textarea or button on open.
- Restores focus to the previously active HTMLElement during effect cleanup.
- Copies selected theme CSS variables from an admin shell or DataTable ancestor into the panel.
- Panel has viewport-bounded height and internal scrolling.

**Verified limitations in source:**

- No focus-trap implementation is present. Tab/Shift+Tab are not constrained to the dialog.
- No explicit background inertness or focus isolation is implemented.
- No document/body scroll lock is present.
- Initial focus selector does not include links or arbitrary focusable elements.
- The title is associated by `aria-label`, not by `aria-labelledby` referencing the visible heading.
- No explicit close control is rendered by Dialog itself; the caller must supply one in children if required.
- No size, placement, description, footer, alert-dialog or controlled/uncontrolled variants are exposed.
- No direct shared Dialog test file was found in the inspected repository tree. The Studio `confirmation-dialog.test.tsx` tests a separate Studio component, not this shared Dialog.

**Decision:** Existing internal implementation, not a verified public-ready Dialog API. Do not add it to root `index.ts` or bind catalogue Dialog/Modal/Confirmation names to it yet. A future accessibility/API review must define focus containment, focus restoration edge cases, scroll behavior, accessible title/description, close semantics, nested modal behavior and test coverage before public exposure.

### 3.2 Popover and Command

**Sources:**
- `src/shared/frontend/ui/src/foundation/popover.tsx`
- `src/shared/frontend/ui/src/foundation/command.tsx`

Verified:

- Popover is an adapter over `@radix-ui/react-popover`.
- Command is an adapter over `cmdk`.
- The adapters provide EAOS class names and surface/input styling.
- Their own source comments explicitly identify them as internal and prohibit direct consumer use.
- The canonical public Lookup composes these adapters in `lookup.tsx`.

**Decision:** Keep both internal. They are implementation foundations for Lookup, not additional catalogue exports. Do not expose generic Popover, Command, Combobox, SearchInput or LookupField as parallel public APIs. If a different public overlay control is needed, it must have a separate semantic contract and pass accessibility review.

## 4. Navigation presentation verification

**Source:** `src/shared/frontend/ui/src/navigation.tsx`

Verified capabilities in the internal source:

- Navigation item/group/access metadata types.
- Stable ordering and nested item handling.
- Visibility, permission and entitlement filtering.
- Active-item matching by exact or prefix path.
- Sidebar/tree and horizontal navigation rendering paths.
- Expand/collapse state and nested overlay rendering through portals.
- Keyboard movement with arrow keys, Home and End in applicable menus.
- Escape and outside-pointer handling for horizontal overlays.
- Focus movement to menu items and return to trigger in defined close paths.
- Item disabled state, badges, tooltip/description and external marker support.
- Navigation placement context for sidebar, rail and horizontal layouts.

**Boundary findings:**

- The file is not exported from `@eaos/ui` root `index.ts`.
- The application shell provides a separate integration boundary through `src/clients/web/application/src/shell/navigation-host.tsx`.
- Navigation Engine remains the owner of navigation/routing resolution and behavior. The internal UI source is a presentation/runtime implementation, not authorization enforcement.
- Permission/entitlement filtering in UI metadata must not replace server-side authorization.
- The inspected source includes local icon rendering and overlay positioning; those do not establish a reusable icon or general-purpose Popover public API.
- The repository tree includes `src/clients/web/application/src/engines/navigation-engine.test.tsx`, but that path is engine test evidence, not proof that the internal `navigation.tsx` implementation has direct component-level coverage. No direct navigation component test file was identified in the inspected tree.

**Decision:** Existing internal navigation presentation, not a public DruChi Element. Preserve the Navigation Engine and shell ownership boundaries. Do not export it as a generic navigation widget until owner confirms a stable presentation-only contract and tests cover keyboard, nested menus, responsive placement, permissions-as-visibility, focus and route-change behavior.

## 5. Card and surface verification

**Source:** `src/shared/frontend/ui/src/treatment/surface.tsx`

Verified:

- `Surface` renders a native `div`, `button` or `section`.
- It accepts a `TreatmentDefinition`, component kind, mode, viewport, optional page color, selected state, class and children.
- It resolves treatment through `useRenderedTreatment` and applies generated treatment variables.
- It emits treatment scope and preset data attributes.
- Treatment CSS is emitted through `TreatmentStyles`.

**Boundary findings:**

- This source belongs to the separate `@eaos/ui/treatment` subsystem, not the root public element inventory.
- It is a treatment-aware surface composition, not a semantic Card component with header/body/footer, link/action, media, selection or accessibility contracts.
- The Stage 2.5 catalogue's glass panel, gradient-border card, spotlight card, bento tile and similar visual references should not be bound to Surface as if it implemented all those semantic behaviors.
- The Visual Treatment engine has a dedicated test suite at `src/clients/web/druchi-studio/src/visual-treatment/treatment-engine.test.tsx`. The inspected tests cover preset validation, safe gradient handling, rendering, reduced-motion CSS presence, token separation and integration with Button/DataTable. Test presence is not execution evidence.

**Decision:** Reuse the existing Visual Treatment subsystem for appearance. No verified generic public Card family was found in the inspected root exports or targeted paths. Card/Tile remains a gap-to-verify for semantic presentation, not an instruction to build one now. Do not create a second treatment registry or renderer.

## 6. Icon infrastructure verification

Verified evidence:

- `navigation.tsx` contains a small local `NAVIGATION_ICON_PATHS` map for two named paths and a generic fallback SVG.
- Navigation items may also receive a caller-supplied ReactNode icon.
- `src/clients/web/druchi-studio/src/components/StatusBanner.tsx` imports `X` directly from `lucide-react`.
- No shared icon component or icon catalogue export is present in the inspected `@eaos/ui` root `index.ts`.

**Decision:** Existing local icon usage only. This does not establish a canonical shared icon registry, icon picker, name-to-icon resolver, or complete icon family. Do not add a second icon source. Any shared icon API must specify the approved icon package/version, naming contract, accessibility defaults, size/stroke rules, tree-shaking and prohibition on arbitrary SVG/HTML payloads.

## 7. Feedback and status presentation verification

**Source:** `src/clients/web/druchi-studio/src/components/StatusBanner.tsx`

Verified:

- Studio-private `StatusBanner` supports neutral, success, warning and error tones.
- Uses `role="alert"` for error and `role="status"` for other tones.
- Supports optional action and dismiss callback.
- Dismissal is local component state; a changed message resets hidden state.
- Uses a direct Lucide `X` import for dismissal.

Test evidence:
- `src/clients/web/druchi-studio/src/components/confirmation-dialog.test.tsx` includes a StatusBanner test proving that dismissing one rendered banner does not clear another and calls the corresponding dismiss callback once.
- The same test file covers the Studio-specific destructive confirmation dialog. It does not test the shared `@eaos/ui` Dialog source.

**Boundary findings:**

- StatusBanner is under the DruChi Studio client, not the shared UI package.
- It does not establish a global notification/toast service, queue, timer, portal, persistence, cross-route lifecycle or application-wide event contract.
- Its current class names and styling are Studio-specific.

**Decision:** Existing Studio-private feedback component. Do not bind it directly as a shared Badge/Alert/Toast/Notification element. A shared feedback primitive requires a product-neutral visual contract; notification orchestration remains outside a presentation primitive.

## 8. Media and file presentation verification

**Source:** `src/shared/frontend/ui/src/file-upload.tsx`

Verified public behavior:

- Single selection value is `File | null`; multiple selection is a readonly `File[]`.
- Supports controlled value and FieldBinding.
- Native input selection is captured and reset.
- Selected file names are rendered in a polite live region.
- Multiple selections support per-file removal; both modes support clearing.
- Exposes pending/invalid/disabled/required presentation.
- Source comments explicitly state that the control does not read file contents, create object URLs or upload.
- Server-side validation belongs to the consuming application.

**Decision:** FileUpload is an existing public selection element only. It is not an image/video/audio previewer, gallery, media manager, upload queue, remote asset picker, storage provider or deletion API. Media storage and authorization remain separate server-side capabilities. The planned provider-neutral storage adapter (Backblaze B2 as initial provider) must not be represented as implemented based on this UI source.

## 9. Catalogue item classification after Stage 2.6

| Catalogue capability | Current evidence | Classification | Next action |
|---|---|---|---|
| Modal / Dialog | Internal shared Dialog | Existing internal; public readiness gap | Accessibility/API preflight |
| Popover | Internal Radix adapter used by Lookup | Internal foundation | Keep internal |
| Command / Combobox internals | Internal cmdk adapter used by Lookup | Internal foundation | Keep internal; canonical Lookup remains public |
| Navigation menu/tree | Internal Navigation implementation plus Navigation Engine and shell host | Engine-owned behavior + internal presentation | Define boundary; no new engine |
| Card / Panel / Tile | Treatment Surface exists; semantic Card not verified | Surface treatment + semantic gap-to-verify | Inspect other existing surface usages before design |
| Icon | Local SVG and direct Lucide imports | Local usage; shared contract gap-to-verify | Confirm owner and approved shared API |
| Alert / Status banner | Studio-private StatusBanner | Studio-specific existing component | Do not duplicate until shared requirements established |
| Toast / Notification | No shared orchestration evidence in inspected paths | Gap-to-verify | Inspect app notification services before proposal |
| Image / Video / Audio / Gallery | FileUpload only for file selection in shared UI | Gap-to-verify | Inspect media services and app-specific presentation separately |
| Skeleton / Progress / Rating | No public root exports confirmed | Gap-to-verify | Internal-source search required before declaring missing |

## 10. Non-regression and implementation gates

Any later implementation proposal must preserve:

1. The `@eaos/ui` root export as the explicit public component boundary.
2. Canonical Lookup and its internal-only Command/Popover foundation.
3. Navigation Engine ownership of navigation resolution and application behavior.
4. Existing shell navigation host integration.
5. Visual Treatment ownership of treatment definitions, validation, presets, rendering and persistence.
6. DataTable and Form View/Form Engine contracts.
7. Server-side authorization and media validation; UI visibility or browser picker hints are not security controls.
8. No arbitrary module imports, HTML, CSS, JavaScript or executable catalogue payloads.
9. Backward-compatible public API changes and explicit tests for keyboard, focus, accessibility, state and responsive behavior.

## 11. Stage 2.6 outcome and change record

- Branch head verified before work: `239eb0c8ff45af1ee1f845852c80cb6a3f4f3659`.
- Internal Dialog, Navigation, Popover, Command and Surface sources inspected.
- Navigation shell host inspected.
- Studio StatusBanner and its test inspected.
- Visual Treatment test source inspected.
- FileUpload source and prior public API evidence reconciled.
- Source code changed: none.
- Tests/builds run: none.
- Dependencies/configuration/runtime behavior changed: none.
- Only this governance document is intended to be committed.

**Stage 2.6 conclusion:** Dialog and Navigation already have internal implementations but are not public-ready evidence. Popover and Command are deliberately internal Lookup foundations. Surface belongs to Visual Treatment and is not a generic Card. StatusBanner is Studio-private. FileUpload remains selection-only. The next stage should consolidate the implementation gaps and acceptance gates into an owner-reviewable implementation plan; it should not start creating new elements without that approval.
