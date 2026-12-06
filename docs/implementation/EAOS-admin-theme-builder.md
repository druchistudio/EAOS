# EAOS Visual Treatment System — Implementation Work Package

**Objective:** Implement a reusable, production-oriented Visual Treatment System for DruChi Elements, DruChi Studio and the Admin Theme Designer.

**Delivery expectation:** Working code, live browser previews, functional controls, reusable presets, saved settings and visual evidence. This is an implementation task, not a documentation-only exercise.

---

## 1. Project context

Repository:

`D:\GitHub\EAOS\DruChi-EAOS`

Approved technology baseline:

- Backend: ASP.NET Core / .NET 10
- Frontend: React + TypeScript
- Desktop shell: Tauri 2
- Mobile shell: Tauri 2 with Capacitor
- Database: SQL Server Express
- Architecture: Modular monolith
- UI foundation: DruChi Elements
- Design tokens: Existing canonical `@eaos/design-tokens` package
- Public UI package: Existing `@eaos/ui` package

Preserve the existing EAOS architecture and package boundaries.

Do not create a duplicate design-token package or another independent UI component framework.

## 2. Product requirements

The Visual Treatment System must serve two editors.

### A. DruChi Studio — General Visual Composition

Provide a comprehensive visual styling experience for website and application elements.

Users should be able to:

- Select an element on the canvas.
- Select a visual treatment preset.
- Customize surface, background, border, shadow, glow and decoration properties.
- Preview changes immediately.
- Save custom presets.
- Reuse treatments across elements.
- Copy and apply treatments to other compatible elements.
- Reset individual properties or the complete treatment.
- See responsive previews.
- Configure hover, focus and transition behavior.

Studio should support the complete visual treatment capability, subject to the supported component API.

### B. Admin Theme Designer — Controlled Application-wide Styling

Provide controlled styling for EAOS applications.

Administrators should be able to:

- Select an application theme.
- Choose an approved visual treatment preset.
- Configure application-wide surface, background, border and elevation styles.
- Configure approved component-level overrides.
- Preview the theme across representative admin components.
- Save and restore theme settings.
- Switch between light and dark modes where supported.

The Admin Theme Designer must not expose unrestricted arbitrary CSS or unrestricted component overrides.

Use the existing Admin Theme Designer context and theme persistence mechanism. Preserve its isolation from CMS Theme Designer.

---

## 3. Repository discovery before implementation

First inspect the actual repository and identify:

1. `@eaos/design-tokens` implementation and public exports.
2. `@eaos/ui` public API, Button, DataTable, Forms and ThemeProvider implementations.
3. Existing theme resolver and token precedence.
4. Admin Theme Designer implementation.
5. DruChi Studio implementation and element selection/property inspector architecture.
6. Existing theme configuration and persistence.
7. Existing CSS architecture, stylesheets and Tailwind integration.
8. Existing test, typecheck, lint and build commands.
9. Existing visual preview/gallery implementation.

Do not assume paths or create parallel implementations.

Identify reusable code and extend the existing architecture.

After discovery, proceed directly with implementation. Do not stop to request approval for ordinary engineering decisions.

### Working-tree protection

- Record branch, HEAD and working-tree state.
- Preserve every existing tracked and untracked change.
- Do not reset, clean, stash, discard, overwrite, revert or delete existing work.
- Do not commit or push.
- Do not replace existing package manifests or lockfiles.
- Do not make unrelated refactors.
- Do not change accepted DEV-003 functionality unless a necessary compatibility fix is identified and documented.

If an implementation conflict arises, preserve existing work and choose a non-destructive integration approach.

---

## 4. Visual Treatment Engine

Implement a reusable treatment engine with a strongly typed TypeScript API.

The engine should separate:

1. Design tokens.
2. Effect tokens.
3. Treatment definitions.
4. Treatment presets.
5. Component treatment resolution.
6. Editor-specific configuration and permissions.
7. Rendering and CSS variable generation.

### 4.1 Surface treatments

Support:

- Solid surfaces.
- Transparent surfaces.
- Translucent surfaces.
- Glass surfaces.
- Frosted glass surfaces.
- Gradient surfaces.
- Layered surfaces.
- Raised surfaces.
- Inset surfaces.

Properties:

- Background color.
- Background opacity.
- Background gradient.
- Surface overlay.
- Backdrop blur.
- Surface highlight.
- Surface radius.
- Surface elevation.

### 4.2 Gradient engine

Support:

- Linear gradients.
- Radial gradients.
- Conic gradients.
- Multiple gradient layers.
- Gradient overlays.
- Configurable angle and position.
- Multiple color stops.
- Color-stop positions.
- Optional mesh-style gradient backgrounds.

Use structured gradient definitions. Validate color values and positions.

### 4.3 Border engine

Support:

- Solid borders.
- Dashed borders.
- Dotted borders.
- Gradient borders.
- Transparent borders.
- Directional gradient borders.
- Configurable width.
- Per-side border settings where appropriate.
- Independent corner radius.

Gradient border rendering must work with rounded corners and surface backgrounds.

Use reliable CSS techniques such as layered backgrounds or pseudo-elements where appropriate. Do not make component content inaccessible or unclickable.

### 4.4 Shadow and glow engine

Support:

- Standard elevation shadows.
- Multiple shadow layers.
- Inner shadows.
- Outer shadows.
- Ambient glow.
- Colored glow.
- Inner glow.
- Configurable offset, blur and spread.
- Separate light and dark treatment values.

### 4.5 Neumorphism engine

Support:

- Raised neumorphic surfaces.
- Inset neumorphic surfaces.
- Soft dual-shadow treatment.
- Light neumorphism.
- Dark neumorphism.
- Adjustable shadow direction, distance, blur and intensity.

Use background-aware calculations and avoid hardcoded white-only assumptions.

### 4.6 Decoration engine

Support optional:

- Gradient overlays.
- Surface highlights.
- Subtle noise or texture overlays.
- Decorative gradient shapes.
- Background accent layers.
- Inner highlights.

Decorations must not obstruct text, focus indicators or pointer interaction.

### 4.7 Interaction treatments

Support:

- Hover treatment.
- Focus-visible treatment.
- Active treatment.
- Selected treatment.
- Disabled treatment.
- Transition duration and easing.
- Optional subtle transform effects.
- Reduced-motion behavior.

Do not animate large expensive blur or filter effects continuously.

---

## 5. Treatment preset library

Create a reusable, typed preset catalogue.

Include at least these initial presets:

| Preset | Definition |
|---|---|
| Glass Neon | Glass surface + gradient border + ambient glow |
| Aurora | Dark gradient + colored glow + translucent surface |
| Frosted Glass | Blur + transparency + subtle border |
| Soft Neumorphic | Raised surface + dual shadows |
| Inset Neumorphic | Inset surface + inner shadows |
| Gradient Pro | Gradient background + gradient border |
| Midnight Glow | Dark surface + violet/cyan glow |
| Minimal Elevation | Solid surface + subtle shadow |
| Crystal | Translucent surface + inner highlight + blur |
| Aurora Mesh | Multilayer gradient + soft color transitions |
| Enterprise Minimal | Neutral surface + restrained border and elevation |
| Soft Light | Pale surface + subtle gradients + soft elevation |

Presets must be editable and reusable.

A preset must not be a hardcoded CSS class tied to a single component.

The same preset definition should work across compatible components.

Provide preset metadata:

- Stable ID.
- Name.
- Description.
- Category.
- Supported component types.
- Light/dark compatibility.
- Default values.
- Optional thumbnail or preview metadata.

Use deterministic IDs. Avoid random identifiers generated during rendering.

---

## 6. Visual Treatment Inspector

Implement a functional property inspector using the existing DruChi Studio inspector architecture wherever possible.

The inspector should contain the following sections.

### Surface

- Treatment preset selector.
- Surface type.
- Background color.
- Gradient editor.
- Opacity.
- Backdrop blur.
- Overlay settings.
- Surface radius.

### Border

- Border type.
- Border width.
- Border color.
- Gradient color stops.
- Gradient angle.
- Border radius.

### Shadow & Glow

- Shadow preset.
- X offset.
- Y offset.
- Blur.
- Spread.
- Shadow color.
- Glow color.
- Glow intensity.
- Inner glow.
- Outer glow.

### Decorations

- Gradient overlay.
- Noise/texture option.
- Inner highlight.
- Decorative shape.
- Decoration opacity.

### Interactions

- Hover preset.
- Focus preset.
- Active state.
- Transition duration.
- Easing.
- Transform.

### Advanced

- Light/dark overrides.
- Responsive overrides.
- Component-specific restrictions.
- Reset controls.

Requirements:

- Live preview after each change.
- Sensible defaults.
- Clear property labels and values.
- Color controls and numeric inputs.
- Sliders where useful.
- Collapsible sections.
- Reset section.
- Reset complete treatment.
- Preset save and reuse.
- Undo/redo integration if the existing editor supports it.
- Keyboard-accessible controls.

Do not build inert controls. Every visible control must change the preview or be clearly disabled with a reason.

---

## 7. DruChi Elements integration

Integrate the treatment engine with the existing public `@eaos/ui` API.

Provide a consistent treatment contract that compatible components can consume.

At minimum, demonstrate integration with:

1. Button.
2. Card/surface container.
3. Panel.
4. Dialog or drawer, if the existing implementation supports it.
5. Form controls.
6. DataTable container.

Do not expose internal third-party implementation types in the public API.

Avoid forcing every component to support every visual property. Define component capabilities and validate treatment compatibility.

Existing components must continue to work without specifying a treatment.

The default appearance must preserve existing behavior.

Use the existing ThemeProvider and token resolver. Respect the approved theme precedence and context isolation.

---

## 8. Admin Theme Designer integration

Integrate the treatment system into the actual Admin Theme Designer.

Provide:

- Theme-level visual treatment settings.
- Approved preset selection.
- Application-wide background and surface controls.
- Card and panel appearance controls.
- Border and elevation settings.
- Controlled component overrides.
- Light/dark previews where supported.
- Representative admin component preview.
- Save and restore behavior.

Admin Theme Designer must use the Admin theme context.

Do not allow Admin settings to modify CMS theme settings.

Use existing persistence if available. If the current persistence is browser-local storage, preserve and extend the existing mechanism with versioned configuration and safe migration behavior.

Do not invent a backend persistence API merely to complete this task.

---

## 9. DruChi Studio integration

Integrate the same engine into the actual Studio editor.

Provide:

- Selectable preview elements.
- Element-level treatment inspector.
- Preset gallery.
- Editable surface, border and shadow properties.
- Gradient editor.
- Live canvas preview.
- Custom preset saving.
- Treatment copy/apply functionality.
- Responsive preview behavior.

The Studio editor must use the same treatment schema and engine as Admin Theme Designer.

However, Studio can expose more capabilities and custom styling options.

Do not fork the rendering engine or create a separate set of effect definitions for Studio.

---

## 10. Configuration contract and persistence

Create a versioned, serializable treatment configuration.

The configuration should support:

- Treatment ID.
- Preset reference.
- Surface properties.
- Gradient properties.
- Border properties.
- Shadow/glow properties.
- Decoration properties.
- Interaction properties.
- Light/dark overrides.
- Responsive overrides.
- Component compatibility information.

Requirements:

- Strong TypeScript types.
- Runtime validation at configuration boundaries.
- Schema version.
- Default values.
- Safe handling of unknown or unsupported properties.
- Backward-compatible configuration evolution.
- No arbitrary JavaScript or executable configuration.
- No arbitrary CSS injection.

Separate the treatment definition from its editor metadata.

Do not serialize generated CSS as the source of truth. Persist structured configuration and generate CSS variables/styles at runtime.

Use the existing persistence and configuration conventions. Preserve existing theme settings.

---

## 11. Security, accessibility and performance

Implement industry-standard safeguards.

### Security

- Validate colors, gradients, numeric values and supported CSS-related inputs.
- Restrict supported CSS properties.
- Reject executable values and arbitrary CSS injection.
- Do not use `eval` or dynamic code execution.
- Do not allow user-controlled URLs in CSS without explicit validation and a supported asset policy.

### Accessibility

- Maintain readable text contrast.
- Preserve keyboard focus visibility.
- Do not hide focus indicators with decorative borders or glow.
- Respect `prefers-reduced-motion`.
- Do not communicate status through color alone.
- Ensure decorations do not interfere with assistive technology.
- Provide fallbacks for unsupported backdrop-filter features.

### Performance

- Avoid unnecessary React re-renders.
- Avoid generating new style objects unnecessarily.
- Use CSS variables for reusable runtime styling.
- Avoid continuous large-area filters and expensive animations.
- Keep default rendering lightweight.
- Verify the effect system works with representative dashboard component counts.

---

## 12. Required working demonstration

Build an actual visual demonstration in DruChi Studio and Admin Theme Designer.

### Demo A — Treatment gallery

Display the same analytics card in at least these variants:

1. Glass Neon.
2. Aurora.
3. Frosted Glass.
4. Soft Neumorphic.
5. Inset Neumorphic.
6. Gradient Pro.
7. Midnight Glow.
8. Minimal Elevation.
9. Crystal.
10. Enterprise Minimal.

Use representative Indian currency formatting and realistic dashboard-style content.

Use consistent dimensions and content so visual differences are easy to compare.

### Demo B — Live inspector

Select a card and change:

- Preset.
- Background.
- Gradient colors.
- Opacity.
- Blur.
- Border.
- Shadow.
- Glow.

The preview must update immediately.

Save a custom preset and reapply it to another compatible element.

### Demo C — Admin theme preview

Demonstrate a complete representative admin screen with:

- Sidebar.
- Top navigation.
- KPI cards.
- Chart/panel area.
- DataTable.
- Form controls.
- Buttons.
- Dialog or dropdown if supported.

Switch between at least two visual treatment configurations and verify that the application theme changes consistently.

### Demo D — Studio/Admin isolation

Verify that changing the Studio treatment does not silently alter the Admin theme and vice versa.

Verify that both editors use the shared rendering engine and shared treatment schema.

---

## 13. Tests and verification

Add meaningful tests for:

- Treatment configuration validation.
- Default values.
- Preset resolution.
- Gradient serialization and validation.
- Border rendering configuration.
- Shadow and glow configuration.
- Light/dark resolution.
- Theme precedence.
- Component compatibility.
- Unknown configuration handling.
- Admin/CMS/Studio context isolation.
- Persistence and restoration.
- Reduced-motion behavior where testable.

Run the actual repository commands for:

- Unit tests.
- Typecheck.
- Lint.
- Production build.

Also launch the relevant application and verify the real UI.

Do not report tests as passing unless they were actually executed.

Distinguish:

- Tests executed and passed.
- Tests executed and failed.
- Tests not executed.
- Visual behavior verified manually.
- Visual behavior not verified.

---

## 14. Required visual evidence

Capture actual browser screenshots of:

1. Treatment preset gallery.
2. Glass Neon card.
3. Gradient border and ambient glow.
4. Neumorphic cards.
5. Live treatment inspector.
6. Admin Theme Designer.
7. DruChi Studio.
8. Complete themed admin dashboard.
9. Light/dark comparison if supported.

Screenshots must come from the running implementation, not generated mockups.

Record the local URL and launch command.

---

## 15. Delivery and handoff

Deliver working code first.

At completion, provide a concise implementation report containing:

1. What was implemented.
2. Exact files changed.
3. Public API added or modified.
4. Treatment presets delivered.
5. Studio integration.
6. Admin Theme Designer integration.
7. Persistence behavior.
8. Tests and build results.
9. Browser launch instructions.
10. Screenshot locations.
11. Known limitations.
12. Any remaining work.

Update only the necessary existing implementation/governance records. Do not create a large documentation package.

Do not mark the work owner-accepted. It remains pending owner review until the actual running UI is reviewed.

---

## 16. Execution strategy

Execute in this order:

1. Inspect repository and preserve working-tree state.
2. Identify actual integration points.
3. Implement the shared typed treatment schema and engine.
4. Implement the preset catalogue.
5. Integrate the engine into DruChi Elements.
6. Implement the live visual inspector.
7. Integrate DruChi Studio.
8. Integrate Admin Theme Designer.
9. Implement persistence and configuration versioning.
10. Add the gallery and dashboard demonstration.
11. Run tests, typecheck, lint and production build.
12. Launch the application and capture actual screenshots.
13. Provide the implementation report.

Use established engineering conventions and make reasonable implementation decisions without requesting routine approvals.

If the complete scope is too large for one safe change, deliver the first working vertical slice and continue in the stated order. Do not replace working features with placeholders to claim completion.

**Final success criterion:** I must be able to open DruChi Studio, select an element, apply and customize a visual treatment, preview it live, save it, and reuse it. I must also be able to open Admin Theme Designer, configure the controlled application theme, preview the resulting admin dashboard and save the theme independently.

Proceed with implementation. Do not stop after repository inspection or a design proposal.