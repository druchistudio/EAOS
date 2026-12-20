using EAOS.Host.PlatformAuthoring;
using EAOS.Host.PlatformFoundation;
using EAOS.Metadata;

namespace EAOS.Host.Tests;

public sealed class PlatformAuthoringFormListTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-form-list-authoring-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void Form_and_list_metadata_are_saved_against_server_resolved_entity_fields()
    {
        HostPluginRegistration.RegisterContributions();
        var catalogue = new PluginCatalogueStore(Path.Combine(_directory, "plugins"));
        var metadata = new FilePluginMetadataRepository(Path.Combine(_directory, "metadata-definitions"));
        var service = new PlatformAuthoringService(new AuthoringDraftStore(_directory), catalogue, metadata);

        var entity = service.SavePluginEntity("gst", new DefineEntityRequest
        {
            DefinitionId = "gst-registration",
            EntityId = "gst-registration",
            Name = "GST Registration",
            PluginId = "gst",
            SchemaVersion = "1.0.0",
            DefinitionVersion = "1.0.0",
            Fields =
            [
                new AuthoringFieldRequest
                {
                    DeclarationId = "gst-registration-field-gstin",
                    FieldId = "gstin",
                    DisplayLabel = "GSTIN",
                    DataType = "Text",
                    Required = true,
                    Nullable = false
                }
            ]
        });
        Assert.Equal(AuthoringOutcomeKind.Saved, entity.Kind);

        var form = service.SavePluginForm("gst", new SaveFormMetadataRequest
        {
            DefinitionId = "gst-registration-form",
            EntityId = "gst-registration",
            SchemaVersion = "1.0.0",
            DefinitionVersion = "1.0.0",
            Sections =
            [
                new FormSectionRequest
                {
                    Id = "general",
                    Label = "General",
                    Order = 0,
                    FieldIds = ["gstin"]
                }
            ]
        });
        Assert.Equal(AuthoringOutcomeKind.Saved, form.Kind);

        var list = service.SavePluginListTable("gst", new SaveListTableMetadataRequest
        {
            DefinitionId = "gst-registration-list",
            EntityId = "gst-registration",
            SchemaVersion = "1.0.0",
            DefinitionVersion = "1.0.0",
            Columns =
            [
                new ListColumnRequest
                {
                    FieldId = "gstin",
                    Order = 0,
                    Searchable = true,
                    Sortable = true,
                    Filterable = true
                }
            ],
            DefaultSortFieldId = "gstin",
            DefaultDirection = "asc",
            PageSize = 25
        });
        Assert.Equal(AuthoringOutcomeKind.Saved, list.Kind);

        Assert.Equal(3, metadata.List("gst").Count);
        var forms = service.ListPluginForms("gst");
        var lists = service.ListPluginLists("gst");
        Assert.Equal(AuthoringOutcomeKind.Opened, forms.Kind);
        Assert.Equal(AuthoringOutcomeKind.Opened, lists.Kind);
        Assert.Single(forms.Definitions);
        Assert.Single(lists.Definitions);
        var entityList = service.ListPluginEntities("gst");
        Assert.Equal(AuthoringOutcomeKind.Opened, entityList.Kind);
        Assert.Single(entityList.Entities);
    }

    [Fact]
    public void Form_authoring_rejects_field_ids_that_do_not_belong_to_the_entity()
    {
        HostPluginRegistration.RegisterContributions();
        var catalogue = new PluginCatalogueStore(Path.Combine(_directory, "plugins"));
        var metadata = new FilePluginMetadataRepository(Path.Combine(_directory, "metadata-definitions"));
        var service = new PlatformAuthoringService(new AuthoringDraftStore(_directory), catalogue, metadata);

        var entity = service.SavePluginEntity("gst", new DefineEntityRequest
        {
            DefinitionId = "gst-registration",
            EntityId = "gst-registration",
            Name = "GST Registration",
            PluginId = "gst",
            SchemaVersion = "1.0.0",
            DefinitionVersion = "1.0.0",
            Fields =
            [
                new AuthoringFieldRequest
                {
                    DeclarationId = "gst-registration-field-gstin",
                    FieldId = "gstin",
                    DisplayLabel = "GSTIN",
                    DataType = "Text"
                }
            ]
        });
        Assert.Equal(AuthoringOutcomeKind.Saved, entity.Kind);

        var form = service.SavePluginForm("gst", new SaveFormMetadataRequest
        {
            DefinitionId = "gst-registration-form",
            EntityId = "gst-registration",
            SchemaVersion = "1.0.0",
            DefinitionVersion = "1.0.0",
            Sections =
            [
                new FormSectionRequest
                {
                    Id = "general",
                    Label = "General",
                    FieldIds = ["not-a-field"]
                }
            ]
        });

        Assert.Equal(AuthoringOutcomeKind.Rejected, form.Kind);
        Assert.Contains(form.Diagnostics, item => item.Code == "UnresolvedReference");
        Assert.DoesNotContain(metadata.List("gst"), item => item.Category == EAOS.Contracts.Metadata.MetadataCategory.Form);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}
