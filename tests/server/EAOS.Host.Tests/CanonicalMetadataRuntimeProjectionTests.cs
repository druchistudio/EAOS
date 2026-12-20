using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;
using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class CanonicalMetadataRuntimeProjectionTests
{
    [Fact]
    public void Canonical_entity_and_field_metadata_overrides_matching_runtime_field_attributes()
    {
        var plugin = PluginId.Parse("gst");
        var schema = MetadataSchemaVersion.Parse("1.0.0");
        var version = MetadataDefinitionVersion.Parse("1.0.0");
        var definition = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("gst-registration"),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = PluginMetadataNamespace.Derive(plugin),
            OwningPlugin = plugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.Entity,
            Entity = new EntityPayload
            {
                Id = EntityId.Parse("gst-registration"),
                Name = "GST Registration",
                Description = "Canonical description",
                OwningPlugin = plugin,
                SchemaVersion = schema,
                DefinitionVersion = version,
                Fields =
                [
                    new FieldPayload
                    {
                        DeclarationId = MetadataDefinitionId.Parse("gst-registration-field-gstin"),
                        Id = FieldId.Parse("gstin"),
                        DisplayLabel = "GST Identification Number",
                        DataType = MetadataFieldType.Text,
                        Required = true,
                        Nullable = false,
                        ReadOnly = true
                    }
                ]
            }
        };
        var runtime = new RuntimeEntity
        {
            Id = "gst.registration",
            MetadataEntityId = "gst-registration",
            PluginId = "gst",
            Name = "Old name",
            Description = "Old description",
            Fields =
            [
                new RuntimeField { Id = "gstin", Label = "GSTIN", Required = false, ReadOnly = false, Component = "text" },
                new RuntimeField { Id = "stateCode", Label = "State code", Required = false, Component = "text" }
            ]
        };

        var projected = RuntimeMetadataProjector.Apply(runtime, [definition]);

        Assert.Equal("GST Registration", projected.Name);
        Assert.Equal("Canonical description", projected.Description);
        Assert.Equal("GST Identification Number", projected.Fields[0].Label);
        Assert.True(projected.Fields[0].Required);
        Assert.True(projected.Fields[0].ReadOnly);
        Assert.Equal("stateCode", projected.Fields[1].Id);
        Assert.Same(runtime.Fields[1], projected.Fields[1]);
    }


    [Fact]
    public void Canonical_form_and_list_definitions_drive_runtime_sections_and_columns()
    {
        var plugin = PluginId.Parse("gst");
        var schema = MetadataSchemaVersion.Parse("1.0.0");
        var version = MetadataDefinitionVersion.Parse("1.0.0");
        var entityDefinition = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("gst-registration"),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = PluginMetadataNamespace.Derive(plugin),
            OwningPlugin = plugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.Entity,
            Entity = new EntityPayload
            {
                Id = EntityId.Parse("gst-registration"),
                Name = "GST Registration",
                OwningPlugin = plugin,
                SchemaVersion = schema,
                DefinitionVersion = version,
                Fields =
                [
                    new FieldPayload
                    {
                        DeclarationId = MetadataDefinitionId.Parse("gst-registration-field-gstin"),
                        Id = FieldId.Parse("gstin"),
                        DisplayLabel = "GSTIN",
                        DataType = MetadataFieldType.Text,
                        Required = true,
                        Nullable = false
                    }
                ]
            }
        };
        var entityReference = Reference("gst-registration", MetadataCategory.Entity, plugin);
        var fieldReference = Reference("gst-registration-field-gstin", MetadataCategory.Field, plugin);
        var formDefinition = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("gst-registration-form"),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = PluginMetadataNamespace.Derive(plugin),
            OwningPlugin = plugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.Form,
            Form = new FormPayload
            {
                Entity = entityReference,
                Sections =
                [
                    new FormSectionDeclaration
                    {
                        Id = "registration",
                        Label = "Registration",
                        Order = 0,
                        Fields = [fieldReference],
                        ActionIds = []
                    }
                ]
            }
        };
        var listDefinition = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("gst-registration-list"),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = PluginMetadataNamespace.Derive(plugin),
            OwningPlugin = plugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.ListTable,
            ListTable = new ListTablePayload
            {
                Entity = entityReference,
                Columns = [new ListColumnDeclaration { Field = fieldReference, Order = 0, Sortable = true }],
                AvailableColumns = [fieldReference],
                DefaultSortField = fieldReference,
                DefaultDirection = "desc",
                PrimaryField = fieldReference,
                PageSize = 50,
                Search = true,
                Filter = true
            }
        };
        var runtime = new RuntimeEntity
        {
            Id = "gst.registration",
            MetadataEntityId = "gst-registration",
            PluginId = "gst",
            Fields = [new RuntimeField { Id = "legacy", Label = "Legacy", Component = "text" }]
        };

        var projected = RuntimeMetadataProjector.Apply(runtime, [entityDefinition, formDefinition, listDefinition]);

        Assert.Equal(new[] { "gstin", "legacy" }, projected.Fields.Select(item => item.Id));
        Assert.Equal(new[] { "gstin" }, Assert.Single(projected.Sections).FieldIds);
        Assert.Equal(new[] { "gstin" }, projected.List.Columns);
        Assert.Equal("gstin", projected.List.DefaultSort);
        Assert.Equal("desc", projected.List.DefaultDirection);
        Assert.Equal(50, projected.List.PageSize);
    }

    [Fact]
    public void Explicit_metadata_entity_binding_supports_distinct_runtime_and_canonical_entity_ids()
    {
        var plugin = PluginId.Parse("gst");
        var schema = MetadataSchemaVersion.Parse("1.0.0");
        var version = MetadataDefinitionVersion.Parse("1.0.0");
        var definition = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("gst-registration"),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = PluginMetadataNamespace.Derive(plugin),
            OwningPlugin = plugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.Entity,
            Entity = new EntityPayload
            {
                Id = EntityId.Parse("gst-registration"),
                Name = "GST Registration",
                OwningPlugin = plugin,
                SchemaVersion = schema,
                DefinitionVersion = version,
                Fields =
                [
                    new FieldPayload
                    {
                        DeclarationId = MetadataDefinitionId.Parse("gst-registration-field-gstin"),
                        Id = FieldId.Parse("gstin"),
                        DisplayLabel = "GST Identification Number",
                        DataType = MetadataFieldType.Text,
                        Required = true,
                        Nullable = false
                    }
                ]
            }
        };
        var runtime = new RuntimeEntity
        {
            Id = "gst.registration",
            MetadataEntityId = "gst-registration",
            PluginId = "gst",
            Name = "Runtime name"
        };

        var projected = RuntimeMetadataProjector.Apply(runtime, [definition]);

        Assert.Equal("gst.registration", projected.Id);
        Assert.Equal("GST Registration", projected.Name);
        Assert.Contains(projected.Fields, item => item.Id == "gstin" && item.Required);
    }

    private static MetadataReference Reference(string id, MetadataCategory category, PluginId plugin) => new()
    {
        DeclarationId = MetadataDefinitionId.Parse(id),
        ExpectedCategory = category,
        Owner = DefinitionOwner.ForPlugin(plugin),
        Namespace = PluginMetadataNamespace.Derive(plugin),
        RequiresPayload = true
    };

    [Fact]
    public void Canonical_metadata_for_another_plugin_does_not_overlay_runtime_entity()
    {
        var runtime = new RuntimeEntity { Id = "gst.registration", MetadataEntityId = "gst-registration", PluginId = "gst", Name = "Original" };
        var otherPlugin = PluginId.Parse("academy");
        var schema = MetadataSchemaVersion.Parse("1.0.0");
        var version = MetadataDefinitionVersion.Parse("1.0.0");
        var definition = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("registration"),
            Owner = DefinitionOwner.ForPlugin(otherPlugin),
            Scope = MetadataScope.PluginBase,
            Namespace = PluginMetadataNamespace.Derive(otherPlugin),
            OwningPlugin = otherPlugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.Entity,
            Entity = new EntityPayload
            {
                Id = EntityId.Parse("gst-registration"),
                Name = "Must not apply",
                OwningPlugin = otherPlugin,
                SchemaVersion = schema,
                DefinitionVersion = version
            }
        };

        var projected = RuntimeMetadataProjector.Apply(runtime, [definition]);

        Assert.Same(runtime, projected);
        Assert.Equal("Original", projected.Name);
    }
}
