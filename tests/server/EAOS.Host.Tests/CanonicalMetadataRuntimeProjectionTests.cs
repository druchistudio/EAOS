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
                Id = EntityId.Parse("gst.registration"),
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
    public void Canonical_metadata_for_another_plugin_does_not_overlay_runtime_entity()
    {
        var runtime = new RuntimeEntity { Id = "gst.registration", PluginId = "gst", Name = "Original" };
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
                Id = EntityId.Parse("gst.registration"),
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
