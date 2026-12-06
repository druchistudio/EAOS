# Theme persistence

Authoritative Theme Definition persistence is not implemented. The builder holds drafts in React state. Refreshing the page drops those drafts unless the user has copied the export. Browser localStorage is not the theme database.

Existing stores stay in place:

- `theme.admin` remains the platform-owned Visual Treatment document in AppConfiguration.
- `eaos.admin.visualTreatment.v1` remains the browser treatment store.
- `eaos.studio.themeTokens.prototype.v1` remains the prototype Theme Designer store.

Save draft changes the in-memory status to `draft`. It does not call the AppConfiguration API and does not replace a saved treatment. No migration of saved treatments into Theme Definitions was run.
