# EAOS-DEV-004 Metadata Schema

Optional `EntityPayload.FormPresentation`. Schema version 1. Omitted presentation stays on popup behaviour. `PresentationDeclarations` is unchanged.

Supported values match the architecture specification: popup/workspace, chrome, window state `auto | normal | maximized | remember`, size profile `compact | standard | large | auto`, and platform overrides for web, desktop, and mobile.

Invalid dimensions, a nested platform override, a target that does not belong to that platform, mobile `informationBar: expanded`, schema versions other than 1, and extension keys `tenantId`, `accessToken`, `refreshToken`, `connectionString`, `password`, and `authorization` are rejected by `EntityFormPresentationValidator` and the TypeScript `validatePresentation` function.

Resolution order is built-in defaults, application defaults, entity defaults, the operation, then the platform override. Explicit hidden is a set value. A missing value is inherited. `sidebar: inherit` uses the application sidebar, then hidden.

Desktop boxes: compact 750×550, standard 1000×700, large 1200×850. Auto profile uses grids, transaction layout, panels, tabs, and sections, not field count alone. Remembered rectangles that fall outside the work area are discarded.
