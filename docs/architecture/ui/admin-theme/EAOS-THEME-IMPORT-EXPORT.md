# Theme import and export

Export is the current Theme Definition as JSON in the Theme export field. The document is schema version 1 and includes both Light and Dark appearances.

Import parses that JSON. It rejects text that is not JSON, a document that is not schema version 1, and a document that fails `validateThemeDefinition` with a blocking issue. A warning-only result can import. If the id already exists, import keeps the existing session theme until Replace a theme with the same id is checked.

Import does not write `theme.admin` or a visual-treatment key. It does not round a legacy typography scale. It does not replace a saved Admin Theme document.
