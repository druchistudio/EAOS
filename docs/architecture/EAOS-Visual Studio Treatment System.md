# DruChi Studio — Visual Studio Treatment System

**Document ID:** EAOS-STUDIO-VISUAL-TREATMENT-001  
**Product:** DruChi Studio  
**Platform:** EAOS — Enterprise Application Operating System  
**Version:** 1.0  
**Documentation Status:** Implementation Reference  
**Implementation Milestones:** EAOS-VISUAL-TREATMENT-001, EAOS-VISUAL-TREATMENT-001A  
**Last Updated:** 4 December 2026

---

# 1. Overview

## 1.1 Purpose

DruChi Studio Visual Studio is a general-purpose visual composition and treatment editor.

It enables users to customize the visual appearance of supported UI elements through a visual inspector, preview the result, save reusable treatment presets, and apply the same treatment to another element.

The system provides visual customization without requiring users to write CSS or modify component source code.

It supports advanced visual treatments including:

- Glassmorphism.
- Frosted glass.
- Neumorphism.
- Inset neumorphism.
- Gradient surfaces.
- Gradient borders.
- Ambient glow.
- Shadow and elevation.
- Decorative overlays.
- Interaction effects.

The system is designed to separate component functionality from visual appearance.

A UI component defines its structure and behavior. A visual treatment defines how that component looks.

## 1.2 Product responsibility

Visual Studio is intended for:

- General visual composition.
- Visual experimentation.
- Element-level customization.
- Creating reusable visual treatments.
- Applying treatments to supported elements.
- Exploring different visual styles.
- Developing visual designs for reuse.

It is not the application-wide theme configuration interface.

Application-wide customization belongs to the separate **Admin Theme Designer**.

## 1.3 Core principle

Visual Studio treatments must remain independent of:

- Admin Theme configuration.
- Design-token configuration.
- CMS theme configuration.
- Application layout configuration.

Changing a Visual Studio treatment must not silently modify these other configurations.

---

# 2. Architecture

## 2.1 Shared treatment infrastructure

The implementation uses a shared treatment schema and renderer.

The shared runtime is:

`@eaos/ui/treatment`

It provides the common treatment infrastructure used by the Studio and the application theme runtime.

The treatment architecture separates:

1. Treatment data.
2. Treatment editing.
3. Treatment rendering.
4. Component capabilities.
5. Persistence.
6. Preview and application.

The same treatment representation can be interpreted by the shared runtime without requiring each consumer to implement its own visual-effect engine.

## 2.2 Architectural responsibilities

| Layer | Responsibility |
|---|---|
| Treatment schema | Defines the treatment configuration structure |
| Treatment editor | Provides controls to edit treatment properties |
| Treatment renderer | Converts supported treatment properties into rendered visual styles |
| Component capability boundary | Restricts treatment properties to supported component capabilities |
| Preset management | Saves and retrieves reusable treatments |
| Preview | Displays the selected treatment on supported UI elements |
| Persistence | Stores the Visual Studio treatment independently |

## 2.3 Component and treatment separation

The design follows these principles:

- Components own their structure.
- Components own their functional behavior.
- Treatments own visual presentation.
- The renderer applies visual treatments.
- Unsupported visual properties must not be assumed to work on every component.
- Interactive focus and accessibility behavior must remain usable.

A treatment must not replace the underlying component implementation.

## 2.4 Shared runtime boundary

The shared runtime is intended to prevent separate implementations of treatment rendering across Studio and application consumers.

The Visual Studio editor remains responsible for the general visual-composition workflow.

The Admin Theme Designer uses the shared runtime for application-theme rendering, but its configuration and persistence remain separate.

---

# 3. Visual Studio Workspace

## 3.1 Main layout

The Visual Studio workspace is organized into three principal areas.

### A. Main toolbar

Provides:

- Light mode.
- Dark mode.
- Compact density.
- Regular density.
- Wide density.
- Undo.
- Redo.
- Treatment preset selection.

The toolbar also displays the current undo/redo availability.

### B. Visual composition area

Displays the available treatment presets as visual preview cards.

The user can select a treatment to inspect and edit its appearance.

The composition area responds to the selected display mode and density.

### C. Treatment inspector

The inspector contains grouped controls for customizing the selected treatment.

The implemented inspector groups include:

1. Surface.
2. Border.
3. Shadow and glow.
4. Decorations.
5. Interactions.
6. Advanced.

Each group exposes controls appropriate to that visual category.

## 3.2 Preset preview cards

The preview gallery demonstrates different visual treatments using representative content.

The implementation screenshots demonstrate these named treatments:

- Glass Neon.
- Aurora.
- Frosted Glass.
- Soft Neumorphic.
- Inset Neumorphic.
- Gradient Pro.
- Midnight Glow.
- Minimal Elevation.
- Crystal.
- Enterprise Minimal.

The implementation reports describe a preset library of 12 treatments. The names above are the treatments explicitly visible in the supplied implementation screenshots; the remaining preset names are not established in this document.

A separate Reuse Target card is shown as an example of applying a treatment to another element. It is not an additional treatment preset.

---

# 4. Display Modes and Density

## 4.1 Light mode

Light mode provides a light composition surface for treatment preview and editing.

Treatments must preserve their intended appearance and readable foreground content when rendered in light mode.

## 4.2 Dark mode

Dark mode provides a dark composition surface.

It allows treatments such as Midnight Glow, Glass Neon and Aurora to demonstrate their dark-surface appearance.

## 4.3 Density modes

Three density options are implemented:

| Density | Purpose |
|---|---|
| Compact | Reduced visual spacing |
| Regular | Standard spacing |
| Wide | More spacious presentation |

Density selection is part of the Visual Studio workspace presentation and treatment-preview workflow.

It must not be confused with a separate application-wide Admin Theme layout configuration.

---

# 5. Treatment Inspector

## 5.1 Surface

The Surface group controls the visual background and surface appearance.

Implemented controls include:

| Property | Purpose |
|---|---|
| Surface type | Selects the surface rendering style |
| Background color | Defines the surface background color |
| Opacity | Controls surface transparency |
| Backdrop blur | Controls background blur |
| Surface radius | Controls surface corner rounding |
| Background gradient | Adds background gradient configuration |
| Add gradient | Adds gradient configuration |
| Mesh gradient | Enables the mesh-gradient composition workflow |

The surface type selector includes glass as a demonstrated option.

The treatment gallery also demonstrates solid, glass, gradient and neumorphic visual styles.

### Surface behavior

- The renderer must preserve the selected surface appearance.
- Opacity and blur must be reflected in the preview.
- Gradient settings must be reflected in the preview.
- Unsupported effects must not be presented as successfully applied.
- Light and dark composition modes must retain readable content.

## 5.2 Border

The Border group controls border appearance.

Implemented controls include:

| Property | Purpose |
|---|---|
| Border type | Selects border rendering style |
| Border width | Controls border thickness |
| Border color | Controls border color |
| Border gradient | Configures gradient border stops |
| Gradient stop color | Defines an individual gradient color |
| Gradient stop position | Defines the position of a gradient stop |
| Add color stop | Adds a gradient stop |
| Remove color stop | Removes a gradient stop |
| Gradient angle | Controls gradient direction |
| Border radius | Controls border corner rounding |
| Per-side width | Controls individual side border widths |

The demonstrated border types include gradient borders.

Gradient borders support multiple color stops and configurable positions.

Per-side border controls allow different widths for the top, right, bottom and left edges.

## 5.3 Shadow and glow

The Shadow and Glow group controls depth and ambient lighting.

Implemented controls include:

| Property | Purpose |
|---|---|
| Elevation | Controls shadow elevation |
| X offset | Controls horizontal shadow offset |
| Y offset | Controls vertical shadow offset |
| Blur | Controls shadow blur |
| Spread | Controls shadow spread |
| Shadow color | Controls shadow color |
| Glow color | Controls glow color |
| Glow intensity | Controls glow strength |
| Inner glow | Enables inner glow |
| Outer glow | Enables outer glow |
| Neumorphic shadow | Enables the neumorphic shadow option |

The inspector supports independent configuration of shadow and glow appearance.

These controls are used to create visual styles such as:

- Soft elevation.
- Neumorphic surfaces.
- Inset surfaces.
- Ambient glow.
- Neon-style highlights.

## 5.4 Decorations

The Decorations group provides additional visual composition options.

Implemented controls include:

- Gradient overlay.
- Noise texture.
- Inner highlight.
- Decorative shape.
- Decoration opacity.

The demonstrated decorative shape option includes an orb.

Decorations are intended to enhance the visual presentation without replacing the component's content or functional behavior.

## 5.5 Interactions

The Interactions group controls visual interaction effects.

Implemented controls include:

| Property | Purpose |
|---|---|
| Hover preset | Selects a hover effect |
| Transition duration | Controls animation duration |
| Easing | Selects the transition easing |
| Hover lift | Controls hover translation/lift |

The demonstrated hover presets include:

- Brighten.
- Glow.

The inspector also demonstrates configurable transition duration and easing.

Interaction effects must not interfere with keyboard focus or component functionality.

## 5.6 Advanced

The Advanced group provides additional rendering parameters.

The demonstrated controls include:

- Dark surface color.
- Compact blur.
- Wide radius.

These properties support more specialized visual adjustments.

Advanced properties must remain subject to renderer validation and component capability restrictions.

---

# 6. Preset Management and Reuse

## 6.1 Preset selection

The user can select a treatment from the preset gallery.

Selecting a preset makes it available for inspection and editing.

The editor must show the current selected preset.

## 6.2 Save preset

The inspector provides:

- Preset name.
- Save preset.

This allows a customized treatment to be saved under a named preset.

## 6.3 Copy treatment

The inspector provides a Copy Treatment operation.

It copies the current treatment configuration for reuse.

## 6.4 Apply copied treatment

The inspector provides Apply Copied Treatment.

This supports reusing the copied treatment on another eligible element.

The operation is intended to preserve the treatment configuration rather than recreate each visual property manually.

## 6.5 Reuse target

The gallery demonstrates a separate Reuse Target preview.

This represents the workflow of applying the selected treatment to another element.

The target component must support the properties being applied.

## 6.6 Reset operations

The editor provides:

- Reset surface.
- Reset border.
- Reset shadow and glow.
- Reset decorations.
- Reset interactions.
- Reset complete treatment.
- Reset Studio document.

Section-level reset operations must not unintentionally reset unrelated sections.

The complete treatment reset restores the treatment to its default state.

The Studio document reset is a broader operation and must be treated separately from a single-treatment reset.

## 6.7 Undo and redo

The main toolbar provides Undo and Redo.

The interface displays whether an undo or redo operation is available.

Undo and redo are editor operations and should preserve the sequence of treatment changes.

---

# 7. Component Capability Restrictions

Visual treatments are not unrestricted CSS overrides.

The implementation establishes a component-capability boundary.

A component should only receive treatment properties that it can safely support.

Examples:

- A card can support surface, border, shadow and decoration treatments.
- A button can support selected surface, border, typography and interaction treatments.
- A DataTable must preserve its data and table behavior while applying supported visual treatments.
- A component must retain keyboard focus visibility.
- A visual effect must not obscure functional content.

The inspector should not imply that a property has been applied if the component cannot render it.

This boundary is important for maintaining consistency across DruChi Elements.

---

# 8. Rendering and Visual Behavior

## 8.1 Shared renderer

The shared treatment runtime interprets treatment configuration and applies supported presentation properties.

The editor should not depend on each component implementing its own independent visual-effect logic.

## 8.2 Light Glass Neon behavior

The initial implementation exposed a readability problem in Light Glass Neon.

The light highlight made the foreground content difficult to read.

EAOS-VISUAL-TREATMENT-001A corrected the treatment rendering so that Light Glass Neon preserves:

- Dark glass fill.
- Cyan-to-violet gradient border.
- Glow.
- Readable white foreground text.

A renderer issue was also corrected: a solid color declared with `padding-box` was being dropped by the browser, preventing the intended fill from painting.

The corrected rendering preserves the surface fill and gradient border.

## 8.3 Dark mode behavior

Dark mode demonstrates the neon rim and ambient glow more clearly.

The supplied screenshots show Glass Neon, Aurora, Frosted Glass and other treatments rendered against a dark composition background.

## 8.4 DataTable treatment

EAOS-VISUAL-TREATMENT-001A extended the treatment rendering so that DataTable rows follow the applied theme treatment.

The table's data and functional behavior remain separate from its visual presentation.

## 8.5 Accessibility

Visual treatment must not make interactive controls unusable.

The implementation work includes:

- Preserving focus visibility.
- Maintaining readable foreground content.
- Avoiding visual effects that obscure controls.
- Maintaining dialog focus behavior where applicable to the integrated Studio shell.

---

# 9. Persistence and Storage Isolation

Visual Studio treatment data is stored separately from Admin Theme and other theme documents.

The implementation explicitly preserves independent browser-storage boundaries.

| Configuration | Responsibility |
|---|---|
| Visual Studio treatment store | General visual treatments and Studio editing |
| Admin visual treatment store | Admin-specific visual treatment state |
| Theme-token store | Design-token configuration |
| CMS treatment store | CMS visual configuration |
| Admin layout store | Admin layout configuration |

The browser key:

`eaos.admin.visualTreatment.v1`

belongs to the Admin-specific visual treatment configuration. It is not the Visual Studio treatment document.

The Studio treatment document and its storage must remain independent.

## 9.1 Persistence limitation

The Visual Studio treatment implementation described by EAOS-VISUAL-TREATMENT-001 and 001A uses browser-local persistence.

It does not establish server-side persistence for general Visual Studio treatments.

Do not confuse the subsequent Admin Theme AppConfiguration integration with Visual Studio treatment persistence.

## 9.2 Storage isolation requirements

- Visual Studio edits must not modify the Admin Theme configuration.
- Admin Theme changes must not modify Visual Studio treatments.
- Visual Studio edits must not modify theme tokens.
- Visual Studio edits must not modify CMS treatment configuration.
- Visual Studio edits must not modify Admin layout configuration.

These boundaries are part of the implementation's intended separation.

---

# 10. Relationship with Admin Theme Designer

Visual Studio and Admin Theme Designer share treatment infrastructure but have different responsibilities.

| Area | Visual Studio | Admin Theme Designer |
|---|---|---|
| Primary purpose | General visual composition | Application-wide appearance |
| Main workflow | Edit and reuse visual treatments | Customize application theme |
| Scope | Selected visual elements | Entire application |
| Preset usage | General visual treatments | Approved application theme configurations |
| Customization | Treatment properties | Semantic design tokens and controlled application styling |
| Preview | Treatment gallery and selected elements | Representative application workspace |
| Persistence | Independent Studio browser storage | AppConfiguration-backed Admin Theme document |
| CMS configuration | Not modified | Not modified by Admin Theme |
| Runtime | Shared treatment renderer | Shared treatment renderer and application theme runtime |

The two products must not become competing editors for the same configuration.

A treatment created in Visual Studio may be useful as a visual reference or reusable treatment, but it must not silently become the application's Admin Theme.

---

# 11. Implementation Milestones

## 11.1 EAOS-VISUAL-TREATMENT-001

The initial milestone delivered:

- Shared treatment schema and renderer.
- Visual Studio treatment gallery.
- Treatment preset selection.
- Treatment editing.
- Treatment reuse workflow.
- Surface inspector.
- Border inspector.
- Shadow and glow inspector.
- Decorations inspector.
- Interactions inspector.
- Advanced inspector.
- Light and dark preview modes.
- Compact, regular and wide density options.
- Undo and redo controls.
- Treatment reset operations.
- Copy treatment.
- Apply copied treatment.
- Save preset workflow.
- Independent Visual Studio treatment storage.

### Initial verification reported

- Studio Vitest: 26 files, 201 tests passed.
- Application Vitest: 4 files, 15 tests passed.
- Typecheck passed.
- Lint passed.
- Production build passed.

The milestone was reported as pending owner review, not owner accepted.

## 11.2 EAOS-VISUAL-TREATMENT-001A

This milestone addressed rendering and integration defects.

Implemented improvements:

1. Corrected Light Glass Neon surface rendering.
2. Preserved dark glass fill in light mode.
3. Preserved cyan-to-violet gradient border.
4. Preserved glow and foreground readability.
5. Corrected the `padding-box` solid-fill rendering issue.
6. Applied treatments to DataTable rows.
7. Applied the saved Admin Theme to the DruChi Studio shell.
8. Added dialog focus trapping.

The canonical primary color remained:

`--color-primary: #2563eb`

### Verification reported

- Studio Vitest: 207 tests passed.
- Application Vitest: 15 tests passed.
- Typecheck passed.
- Lint passed.
- Production build passed.

Browser screenshots were captured from the running application at:

`http://localhost:5173/`

Evidence directory:

`docs/governance/reports/evidence/EAOS-VISUAL-TREATMENT-001A/`

Implementation report:

`docs/governance/reports/EAOS-VISUAL-TREATMENT-001A-IMPLEMENTATION-REPORT.md`

The milestone was reported as implementation complete and pending owner review, not owner accepted.

## 11.3 Subsequent shared runtime integration

The later EAOS-VISUAL-TREATMENT-002 work used the shared runtime:

`@eaos/ui/treatment`

It integrated the saved Admin Theme treatment into the tenant application.

This work belongs to the Admin Theme and tenant-runtime integration history. It does not mean Visual Studio gained server-side persistence or that the complete Admin Theme Designer was implemented.

---

# 12. Evidence and Verification

## 12.1 Visual evidence

The implementation evidence includes:

- Visual Studio light-mode gallery.
- Visual Studio dark-mode gallery.
- Glass Neon.
- Aurora.
- Frosted Glass.
- Soft Neumorphic.
- Inset Neumorphic.
- Gradient Pro.
- Midnight Glow.
- Minimal Elevation.
- Crystal.
- Enterprise Minimal.
- Treatment inspector controls.
- Admin Theme integration screenshots.

The 001A evidence is stored at:

`docs/governance/reports/evidence/EAOS-VISUAL-TREATMENT-001A/`

## 12.2 Verification history

| Milestone | Studio tests | Application tests | Other verification |
|---|---:|---:|---|
| 001 | 201 | 15 | Typecheck, lint, build |
| 001A | 207 | 15 | Typecheck, lint, build |
| Subsequent 002 integration | 209 | 17 | AppConfiguration tests: 38; typecheck, lint, build |

These are reported milestone results, not a claim that every historical test run was independently repeated during documentation.

## 12.3 Known limitations

The following limitations must remain explicit:

1. General Visual Studio treatment persistence is browser-based.
2. Server-side persistence for general Visual Studio treatments is not established by these milestones.
3. The Admin Theme Designer is a separate product workflow and was not complete as of 4 December 2026.
4. The later Admin Theme AppConfiguration integration does not provide tenant-owned configuration.
5. Not every possible treatment property is supported by every DruChi Element.
6. The visual gallery is not proof of complete production integration with every application component.
7. No claim is made that every browser, device or GPU renders every advanced effect identically.

---

# 13. Functional Definition of Done

The implemented Visual Studio treatment capability is considered demonstrable when a user can:

1. Open Visual Studio.
2. Select a treatment preset.
3. Switch between light and dark preview modes.
4. Switch between compact, regular and wide density.
5. Customize surface properties.
6. Customize border properties.
7. Customize shadow and glow.
8. Customize decorations.
9. Customize interaction effects.
10. Adjust advanced treatment properties.
11. Reset an individual treatment section.
12. Reset the complete treatment.
13. Undo and redo editing operations.
14. Save a named preset.
15. Copy a treatment.
16. Apply a copied treatment to another eligible element.
17. See the result in the actual preview.
18. Verify that unrelated theme configuration stores remain unchanged.

---

# 14. Future Enhancements — Not Claimed as Implemented

The following are potential future capabilities and must not be represented as completed features of EAOS-VISUAL-TREATMENT-001 or 001A:

- Server-side Visual Studio treatment persistence.
- Cross-user treatment libraries.
- Organization-wide shared preset marketplace.
- Full import/export package management.
- Treatment version history.
- Collaborative editing.
- Advanced multi-element selection and batch application.
- Responsive per-breakpoint treatment overrides.
- Complete visual-diff comparison.
- Third-party treatment plugin marketplace.
- Comprehensive application-wide component coverage.
- AI-assisted treatment generation.
- Public treatment SDK.

These enhancements require separate implementation and verification.

---

# 15. Architectural Rules

1. Keep treatment configuration declarative.
2. Keep the shared renderer reusable.
3. Do not duplicate the treatment engine in Studio and tenant applications.
4. Keep component behavior separate from visual presentation.
5. Respect component treatment capabilities.
6. Do not permit arbitrary executable CSS or JavaScript.
7. Preserve focus and accessibility behavior.
8. Keep Visual Studio, Admin Theme, theme-token, CMS and layout persistence independent.
9. Do not treat a browser-local document as server persistence.
10. Do not mark implementation complete solely because tests or builds pass.
11. Preserve actual browser evidence and implementation reports.
12. Do not replace accepted DruChi Elements functionality with a parallel treatment-specific component library.

---

# 16. Final Summary

DruChi Studio Visual Studio provides a general-purpose visual treatment editor backed by shared treatment infrastructure.

It supports visual preset selection, editing, preview, reusable treatments, surface customization, gradient borders, shadows, glow, decorations, interactions, density modes, light/dark preview, undo/redo and reset operations.

EAOS-VISUAL-TREATMENT-001 established the treatment editor and its initial visual controls.

EAOS-VISUAL-TREATMENT-001A improved rendering correctness, DataTable styling and Studio shell integration.

The subsequent shared runtime integration enabled Admin Theme treatment rendering in the tenant application, but did not turn Visual Studio into the application-wide Admin Theme Designer.

**The essential architectural distinction is:**

- Visual Studio composes and reuses visual treatments.
- Admin Theme Designer customizes the controlled visual identity of an application.
- Both reuse shared treatment infrastructure.
- Their configurations and persistence remain independent.

This document records the implemented Visual Studio treatment capability and its known limitations as of 4 December 2026.