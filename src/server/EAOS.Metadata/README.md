# EAOS.Metadata

Canonical metadata persistence contract and repository validation.

- `IPluginMetadataRepository` is the plugin-scoped canonical metadata persistence contract.
- Production host registration uses `SqlPluginMetadataRepository` in the SaaS Management control database.
- The SQL repository stores one versioned canonical definition document per plugin in `control.PluginMetadataDefinition`.
- Existing file-backed canonical documents are imported on first access and retained as recovery copies; subsequent writes are SQL-authoritative.
- `FilePluginMetadataRepository` remains available for isolated tests and migration-source compatibility.
- Plugin ownership, plugin-base scope, derived namespace, definition identity, category/payload alignment, and Form/List references are checked on read and write.
- Metadata contract validation remains in `EAOS.Contracts.Metadata.MetadataSchemaValidator`; this project does not duplicate the schema validator.
- Runtime UI models are projections and are not the canonical authoring source.
