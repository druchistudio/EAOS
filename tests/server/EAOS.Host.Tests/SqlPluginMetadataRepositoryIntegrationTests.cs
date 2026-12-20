using EAOS.Contracts.Metadata;
using EAOS.Host.PlatformAuthoring;
using EAOS.Host.PlatformFoundation;
using EAOS.Infrastructure.AppConfiguration;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.Tests;

[Trait("Category", "SqlIntegration")]
public sealed class SqlPluginMetadataRepositoryIntegrationTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-sql-metadata-" + Guid.NewGuid().ToString("N"));
    private readonly SqlPluginMetadataRepository _repository =
        new(() => new SqlConnection(SaaSManagementConnection.Resolve()), Path.Combine(Path.GetTempPath(), "eaos-legacy-metadata-" + Guid.NewGuid().ToString("N")));

    [Fact]
    public void Sql_authoring_persists_entity_form_list_and_relationship_and_refreshes_runtime_catalogue()
    {
        if (string.Equals(Environment.GetEnvironmentVariable("EAOS_SKIP_SQL_INTEGRATION_TEST_BOOTSTRAP"), "true", StringComparison.OrdinalIgnoreCase))
            return;

        HostPluginRegistration.RegisterContributions();
        var previous = _repository.List("gst").ToArray();
        try
        {
            // OnboardingService initializes the authoritative catalogue schema before authoring uses SQL.
            _ = new OnboardingService(_directory, metadataRepository: _repository);
            var authoring = new PlatformAuthoringService(
                new AuthoringDraftStore(_directory),
                new PluginCatalogueStore(Path.Combine(_directory, "plugins")),
                _repository);

            var suffix = Guid.NewGuid().ToString("N")[..8];
            var sourceEntityId = "phase5-source-" + suffix;
            var targetEntityId = "phase5-target-" + suffix;
            var sourceDefinitionId = "gst-phase5-source-" + suffix;
            var targetDefinitionId = "gst-phase5-target-" + suffix;

            Assert.Equal(AuthoringOutcomeKind.Saved, authoring.SavePluginEntity("gst", new DefineEntityRequest
            {
                DefinitionId = sourceDefinitionId,
                EntityId = sourceEntityId,
                Name = "Phase 5 Source",
                PluginId = "gst",
                SchemaVersion = "1.0.0",
                DefinitionVersion = "1.0.0",
                Fields = [new AuthoringFieldRequest
                {
                    DeclarationId = sourceDefinitionId + "-code",
                    FieldId = "source-code",
                    DisplayLabel = "Source Code",
                    DataType = "Text",
                    Required = true,
                    Nullable = false
                }]
            }).Kind);

            Assert.Equal(AuthoringOutcomeKind.Saved, authoring.SavePluginEntity("gst", new DefineEntityRequest
            {
                DefinitionId = targetDefinitionId,
                EntityId = targetEntityId,
                Name = "Phase 5 Target",
                PluginId = "gst",
                SchemaVersion = "1.0.0",
                DefinitionVersion = "1.0.0",
                Fields = [new AuthoringFieldRequest
                {
                    DeclarationId = targetDefinitionId + "-code",
                    FieldId = "target-code",
                    DisplayLabel = "Target Code",
                    DataType = "Text",
                    Required = true,
                    Nullable = false
                }]
            }).Kind);

            var formId = "gst-phase5-form-" + suffix;
            Assert.Equal(AuthoringOutcomeKind.Saved, authoring.SavePluginForm("gst", new SaveFormMetadataRequest
            {
                DefinitionId = formId,
                EntityId = sourceEntityId,
                SchemaVersion = "1.0.0",
                DefinitionVersion = "1.0.0",
                Sections = [new FormSectionRequest { Id = "general", Label = "General", FieldIds = ["source-code"] }]
            }).Kind);

            var listId = "gst-phase5-list-" + suffix;
            Assert.Equal(AuthoringOutcomeKind.Saved, authoring.SavePluginListTable("gst", new SaveListTableMetadataRequest
            {
                DefinitionId = listId,
                EntityId = sourceEntityId,
                SchemaVersion = "1.0.0",
                DefinitionVersion = "1.0.0",
                Columns = [new ListColumnRequest { FieldId = "source-code", Order = 0, Searchable = true, Sortable = true }],
                DefaultSortFieldId = "source-code",
                PrimaryFieldId = "source-code",
                PageSize = 25
            }).Kind);

            var relationshipId = "gst-phase5-relationship-" + suffix;
            Assert.Equal(AuthoringOutcomeKind.Saved, authoring.SavePluginRelationship("gst", new SaveRelationshipMetadataRequest
            {
                DefinitionId = relationshipId,
                RelationshipId = "gst-phase5-link-" + suffix,
                SourceEntityId = sourceEntityId,
                SourceFieldId = "source-code",
                TargetEntityId = targetEntityId,
                TargetFieldId = "target-code",
                SchemaVersion = "1.0.0",
                DefinitionVersion = "1.0.0",
                Cardinality = "OneToMany",
                Ownership = "SourceOwnsTarget",
                ParentChild = true,
                OnDelete = "Restrict",
                OnUpdate = "Cascade",
                LookupEligible = true,
                ProjectionEligible = true
            }).Kind);

            var persisted = _repository.List("gst");
            Assert.Contains(persisted, item => item.Id.Value == sourceDefinitionId);
            Assert.Contains(persisted, item => item.Id.Value == targetDefinitionId);
            Assert.Contains(persisted, item => item.Category == MetadataCategory.Form && item.Id.Value == formId);
            Assert.Contains(persisted, item => item.Category == MetadataCategory.ListTable && item.Id.Value == listId);
            Assert.Contains(persisted, item => item.Category == MetadataCategory.Relationship && item.Id.Value == relationshipId);

            Assert.Contains(RuntimeMetadataCatalogue.CanonicalDefinitions, item => item.Id.Value == sourceDefinitionId);
            Assert.Contains(RuntimeMetadataCatalogue.CanonicalDefinitions, item => item.Id.Value == targetDefinitionId);
            Assert.Contains(RuntimeMetadataCatalogue.CanonicalDefinitions, item => item.Category == MetadataCategory.Form && item.Id.Value == formId);
            Assert.Contains(RuntimeMetadataCatalogue.CanonicalDefinitions, item => item.Category == MetadataCategory.ListTable && item.Id.Value == listId);
            Assert.Contains(RuntimeMetadataCatalogue.CanonicalDefinitions, item => item.Category == MetadataCategory.Relationship && item.Id.Value == relationshipId);
        }
        finally
        {
            _repository.Save("gst", previous);
        }
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        new OnboardingStore(_directory).DeleteStore();
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}
