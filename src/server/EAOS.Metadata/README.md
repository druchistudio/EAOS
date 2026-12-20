# EAOS.Metadata

Canonical metadata persistence and repository abstractions.

- IPluginMetadataRepository is the plugin-scoped metadata persistence contract.
- FilePluginMetadataRepository stores canonical MetadataDefinitionRecord values in a versioned, plugin-owned envelope.
- Plugin ownership, plugin-base scope, and derived namespace are checked on both write and read.
- Metadata contract validation remains in EAOS.Contracts.Metadata.MetadataSchemaValidator; this project does not duplicate the schema validator.
- Runtime UI models are projections and are not the canonical authoring source.
