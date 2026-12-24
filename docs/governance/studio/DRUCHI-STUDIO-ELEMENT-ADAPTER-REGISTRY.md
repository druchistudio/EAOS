# DruChi Studio Element Adapter Registry

**Status:** Initial source-controlled registry implemented; runtime/build verification pending  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Date:** 2026-12-24

## Purpose

The Element Catalogue is a governed registry of reusable, source-controlled UI components. It is not a general-purpose component authoring tool and does not ask EAOS employees to recreate controls that already exist in `@eaos/ui`.

A component export is not automatically a Studio Element. An export becomes eligible only when all of the following exist and agree:

1. A maintained implementation in the approved UI package.
2. A source-controlled adapter registered by exact, case-sensitive `exportId`.
3. An explicit property contract and safe rendering behavior.
4. Server-side validation that accepts only the registered adapter contract.
5. Public renderer support for that adapter and its declared property schema.
6. Compatibility/version governance for published references.

Unknown adapter identifiers must fail closed. No dynamic import, arbitrary component path, HTML, CSS, script, or tenant-supplied executable content is permitted.

## Initial repository audit

The public `@eaos/ui` entry point already exports reusable controls including Button, DataTable, Input, DatePicker, TimePicker, DateRangePicker, FileUpload, Textarea, Select, Lookup, Checkbox, RadioGroup, Switch, Slider, Label, Description, ErrorMessage, RequiredIndicator, FormField, Form, FieldGroup, FieldArray, FormSection and FormWizard.

However, the current SaaS Management Element validator's source-controlled allowlist contains only `eaos.ui.Button`. The other exports must not be advertised as available Studio Elements merely because they are exported from the package. Their public-site rendering adapters and server property contracts have not been established by this audit.

## Initial registry implementation

The shared UI package now exposes:

- `ELEMENT_ADAPTERS`: read-only list of adapters registered in this source build.
- `getElementAdapter(exportId)`: exact identifier lookup; returns null for unknown identifiers.
- `ElementAdapterDefinition`: adapter metadata and a safe preview renderer.

Initial registered adapter:

| Export ID | Package component | Category | Properties |
|---|---|---|---|
| `eaos.ui.Button` | `@eaos/ui` / Button | Actions | content, variant, size, disabled, type |

The Element Catalogue preview now resolves the adapter through this registry rather than maintaining a separate hard-coded Button conditional. An unknown adapter displays an explicit unavailable message.

## Ownership

| Work | Owner |
|---|---|
| Implement reusable React component | EAOS UI engineering |
| Implement and maintain adapter | EAOS UI / Studio runtime engineering |
| Define and verify server property contract | EAOS platform engineering |
| Register, publish and retire approved Element versions | Authorised platform administrators under catalogue governance |
| Compose Blocks, Sections and Templates | Authorised Studio template authors |
| Edit text, images, videos and permitted content | Tenant website editors |

Employees who manage the catalogue should not be expected to implement UI components or write adapter code.

## Candidate standard library

These are candidates, not claims of current Studio support. Each candidate requires a renderer adapter, schema contract, validation and tests before it can be marked available.

| Group | Candidate Elements |
|---|---|
| Actions | Button, Icon Button, Link |
| Text | Heading, Paragraph, Label, Rich Text |
| Forms | Input, Textarea, Select, Checkbox, Radio, Switch |
| Media | Image, Video, Icon |
| Layout | Container, Grid, Stack, Divider |
| Navigation | Menu, Breadcrumb, Tabs |
| Data | Table, List, Badge |
| Feedback | Alert, Tooltip, Modal |

## Implementation sequence

1. Establish the source-controlled adapter registry and exact lookup. **Initial Button-only registry implemented.**
2. Keep the server validator and public renderer allowlists aligned with the registry contract. Do not broaden server acceptance before the corresponding runtime adapter exists.
3. Add adapter contract tests: unknown ID rejection, property validation, defaults, compatibility and deterministic rendering.
4. Add further standard Elements in small groups only after each server and public renderer adapter is complete.
5. Seed/register the approved definitions through a controlled platform-owned catalogue provisioning process; avoid tenant-side or employee-authored reimplementation.
6. Expose catalogue management actions (inspect, preview, publish, deprecate) without turning the UI into a component code editor.

## Verification boundary

The source changes in this increment have not yet been typechecked, built, unit-tested or browser-tested. The registry is an initial shared frontend registry and does not, by itself, prove that the public website renderer uses this TypeScript registry. Server-side Element validation currently remains independently constrained to the Button export. A later cross-layer parity step must keep these contracts synchronized without allowing unsupported exports.
