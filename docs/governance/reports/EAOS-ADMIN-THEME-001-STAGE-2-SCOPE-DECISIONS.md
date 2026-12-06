# EAOS-ADMIN-THEME-001 — Stage 2 Scope Decisions

**Date:** 4 December 2026  
**Owner Decision:** Final  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD:** `608cd1d21f935731c1464775a8e578d8105db046`

No additional conditions were supplied. D1–D10 are unchanged. No source file was edited. Stage 3 and later stages are not authorized.

These decisions close the ambiguities in `docs/governance/reports/EAOS-ADMIN-THEME-001-GOV-02-REPORT.md`. Stage 2 remains authorized. Source implementation has not started.

## Decisions

1. Component set: ACCEPT — Existing `@eaos/ui` exports only.
2. D5 components (Card, Dialog, Tabs, Badge, Alert, Dropdown, Tooltip): DEFER — Do not create them in Stage 2.
3. Density, radius, elevation and motion: ACCEPT — Standardize existing consumption only; new designer settings and treatment integration remain Stage 6.
4. Typography: ACCEPT — Compliance assessment only; full role-to-component/page mapping remains Stage 7.
5. Accessibility: ACCEPT — Record and test existing accessibility behavior; contrast engine and motion authoring remain Stage 9.
6. Navigation and Footer: DEFER — Exclude Admin shell regions from Stage 2.
7. Component states: ACCEPT — Standardize supported existing states; record unsupported states as compliance gaps without inventing behavior.

## Approved Stage 2 boundary

Stage 2 covers the DruChi Elements already exported by `@eaos/ui`: Button, Input, Textarea, Select, Checkbox, RadioGroup, Switch, DatePicker, TimePicker, DateRangePicker, FileUpload, Label, Description, ErrorMessage, form composition, DataTable, and ThemeProvider.

In scope:

- A compliance matrix and automated checks for those exports.
- Existing semantic-token and typography-role consumption, assessed against the Stage 1 contract. Typography work records compliance. It does not map every role onto every component or page.
- Existing density, radius, elevation, and motion consumption. New designer controls and visual-treatment integration stay in Stage 6.
- Existing accessibility behavior, recorded and tested. The contrast engine and motion authoring stay in Stage 9.
- Supported states that those components already have. Unsupported states are compliance gaps. New state behavior is not added.

Out of scope:

- Creating Card, Dialog, Tabs, Badge, Alert, Dropdown, or Tooltip.
- Admin shell navigation and footer.
- Stage 3 storage and tenant ownership.
- Stage 4 palette editing.
- Stage 5 navigation authoring.
- Stage 6 designer settings and treatment integration.
- Stage 7 role-to-page mapping.
- Stage 8 Light/Dark authoring.
- Stage 9 contrast engine, motion authoring, and live preview.
- Stage 10 publishing.

The first implementation increment is the compliance matrix and its test for the existing exports. That increment was later recorded as EAOS-ADMIN-THEME-001-S2-I1, Implementation Complete — Pending Owner Review. These seven decisions were not changed. Evidence: `docs/governance/reports/EAOS-ADMIN-THEME-001-STAGE-2-INCREMENT-1-REPORT.md`.
