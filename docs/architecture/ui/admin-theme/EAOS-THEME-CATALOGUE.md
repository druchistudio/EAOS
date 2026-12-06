# Admin Theme Catalogue

EAOS-ADMIN-THEME-004. The catalogue is the server authority for Admin Theme Definitions. It is not AppConfiguration, not a browser store, and not the file-based platform authoring store.

## Persistence

SQL Server database `SaaSManagementDB`, schema `saas`, context `SaaSManagementDbContext`. Migration `20261205031520_AdminThemeCatalogue`.

| Table | Role |
| --- | --- |
| `ThemeDefinition` | Logical theme. Owner type is constrained to `EAOS`. Publishing scope is constrained to `Global`. |
| `ThemeVersion` | One row per draft, validated, published, or archived revision. Payload is the complete Theme Definition, including Light and Dark. |
| `ThemeAssignment` | The platform owner's selected published Admin theme. |
| `ThemeAudit` | Append-only lifecycle events. The detail is a short sentence. The theme payload is not stored here. |

`CK_AppConfiguration_PlatformOwner` is unchanged. Theme rows are not AppConfiguration rows.

`ThemeVersion` rejects changes to a published or archived payload, and rejects deletion of those rows, through `TR_ThemeVersion_ImmutablePublished` and the context save guard. `ThemeAudit` rejects update and delete through `TR_ThemeAudit_AppendOnly` and the same save guard. Drafts use the existing rowversion ETag and `If-Match`.

## Identity

The actor is the existing development platform execution context: server-configured `ActorId` and `PlatformOwnerId`. There is no ASP.NET authentication middleware and no trusted tenant context. A missing context returns 401. A browser `tenantId`, `ownerType: tenant`, `scope: tenant`, or `X-Tenant-Id` returns 501. The catalogue does not invent a tenant resolver.

Another platform owner receives 404 for a theme it does not own. The response does not describe another owner's themes.

## Lifecycle

`Draft → Validated → Published → Archived → Published` through an explicit Reactivate operation.

- Drafts are editable. Saving a draft clears a previous validation.
- Validate stores the result on that version. Warnings stay distinct from blocking errors. Contrast warnings name the profile and pair. They are not a WCAG conformance claim, and they do not change colors.
- Publish requires the validated ETag. A later edit makes that ETag stale and publish fails.
- Publishing does not rewrite older versions.
- Saving a published theme creates the next draft. The published row stays immutable.
- Archive changes the theme lifecycle to Archived. It does not change the published version status or payload. An archived theme cannot be newly selected. If it was the assignment, the assignment moves to another published Admin theme, or is cleared when none remains.
- Reactivate is allowed only from Archived, and only when a published version still exists. It sets the lifecycle back to Published and does not modify the published payload or automatically restore the previous assignment. The user selects the theme again in Admin Settings.
- Destructive unpublish is not implemented.
- Delete requires `confirm: true` and removes only a draft theme that has no published or archived version and is not the current assignment.
- An archived theme cannot be edited until it is reactivated.

## Identity integration point

`IPlatformExecutionContextAccessor` is the only actor source. Development platform identity remains Development-only through `DevelopmentIdentityPolicy.EnsureSafe`. A future EAOS identity system should supply the same accessor from the authenticated platform principal. It must not accept an owner id, tenant id, or scope from the browser. Until a trusted tenant execution context exists, tenant-owned catalogue operations return 501.

## API

Host: `EAOS.SaaSManagement.Host`. Collection: `/api/v1/admin-themes`.

| Method | Path | Behavior |
| --- | --- | --- |
| GET | `/api/v1/admin-themes` | Themes visible to the authenticated platform owner. |
| GET | `/api/v1/admin-themes/{themeKey}` | One theme and its versions. |
| POST | `/api/v1/admin-themes` | Create a draft. Body: `{ "definition": <Theme Definition> }`. |
| PUT | `/api/v1/admin-themes/{themeKey}/draft` | Update the draft, or create the next draft from a published theme. Requires `If-Match`. |
| POST | `/api/v1/admin-themes/{themeKey}/clone` | New EAOS-owned draft. Tenant clones are not enabled. |
| POST | `/api/v1/admin-themes/{themeKey}/delete-draft` | Body: `{ "confirm": true }`. |
| POST | `/api/v1/admin-themes/{themeKey}/validate` | Requires `If-Match`. |
| POST | `/api/v1/admin-themes/{themeKey}/publish` | Requires the validation ETag. |
| POST | `/api/v1/admin-themes/{themeKey}/archive` | Archive a published theme without rewriting its published version. |
| POST | `/api/v1/admin-themes/{themeKey}/reactivate` | Restore selection eligibility. The published payload is not modified. |
| GET | `/api/v1/admin-themes/audit` | Recent lifecycle events for this platform owner. Payloads are not included. |
| GET | `/api/v1/admin-themes/assignment` | Current published selection. |
| PUT | `/api/v1/admin-themes/assignment` | Body: `{ "themeKey": "<published admin theme>" }`. |

Successful documents use `kind: "admin-theme-catalogue"`. Errors use the existing problem document. The response does not include connection strings or secrets.

## Runtime

Admin Settings remains the only Theme Mode and Admin Theme selector. The shell resolves the selected published version through the existing Admin `ThemeProvider`. A draft is not applied to the shell. Theme Designer preview stays inside `.admin-theme-preview`.

If the catalogue is unreachable, the shell keeps the built-in EAOS Admin Default so the page still has a theme. That fallback is not a second catalogue. When the catalogue is available and the selection is archived or missing, the shell uses another eligible published theme, or the built-in default when none remains.

Light, Dark, and System continue to select a profile of the published definition. System still follows `prefers-color-scheme`. The browser preference still stores the mode and typography scale for this browser. It is not the authority for the Theme Definition.
