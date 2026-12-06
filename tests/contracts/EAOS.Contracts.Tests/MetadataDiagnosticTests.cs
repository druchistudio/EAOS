using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;

namespace EAOS.Contracts.Tests;

public class MetadataDiagnosticTests
{
    [Fact]
    public void Orders_diagnostics_by_code_identity_path_and_message()
    {
        var instance = ApplicationInstanceId.Parse("instance-001");
        var first = Customization("beta-custom", "beta-target");
        var second = Customization("alpha-custom", "alpha-target");
        var forward = MetadataSchemaValidator.Validate(Set(instance, first, second), [Descriptor("shared")]);
        var reverse = MetadataSchemaValidator.Validate(Set(instance, second, first), [Descriptor("shared")]);
        Assert.Equal(forward.Diagnostics.Select(item => (item.Code, item.ScopeIdentity, item.Path, item.Message)), reverse.Diagnostics.Select(item => (item.Code, item.ScopeIdentity, item.Path, item.Message)));
        Assert.NotEmpty(forward.Diagnostics);
    }

    [Fact]
    public void Maps_descriptor_failures_to_the_approved_codes()
    {
        var instance = ApplicationInstanceId.Parse("instance-001");
        var customization = Customization("invoice-custom", "invoice-definition");
        var missing = MetadataSchemaValidator.Validate(Set(instance, customization), []);
        Assert.Contains(missing.Diagnostics, item => item.Code == MetadataDiagnosticCode.UnresolvedReference);

        var left = Descriptor("invoice-definition");
        var right = Descriptor("invoice-definition");
        right.ActualDefinitionVersion = MetadataDefinitionVersion.Parse("8.0.0");
        var duplicate = MetadataSchemaValidator.Validate(Set(instance, customization), [left, right]);
        Assert.Contains(duplicate.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidCombination);

        customization.TargetCategory = MetadataCategory.Lookup;
        var category = MetadataSchemaValidator.Validate(Set(instance, customization), [Descriptor("invoice-definition")]);
        Assert.Contains(category.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidCategory);

        customization.TargetCategory = MetadataCategory.Entity;
        customization.ExpectedTargetVersions = new TargetVersionClaims(MetadataSchemaVersion.Parse("8.0.0"), MetadataSamples.DefinitionVersion);
        var schema = MetadataSchemaValidator.Validate(Set(instance, customization), [Descriptor("invoice-definition")]);
        Assert.Contains(schema.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidSchemaVersion);

        var otherOwner = Descriptor("invoice-definition", MetadataSamples.OtherPlugin);
        customization.ExpectedTargetVersions = new TargetVersionClaims(MetadataSamples.Schema, MetadataSamples.DefinitionVersion);
        customization.CustomizationTarget = new CustomizationTargetIdentity(
            MetadataDefinitionId.Parse("invoice-definition"),
            DefinitionOwner.ForPlugin(MetadataSamples.OtherPlugin),
            MetadataSamples.OtherNamespace);
        var owner = MetadataSchemaValidator.Validate(Set(instance, customization), [otherOwner]);
        Assert.Contains(owner.Diagnostics, item => item.Code is MetadataDiagnosticCode.InvalidOwnership or MetadataDiagnosticCode.InvalidReference);
    }

    [Fact]
    public void Schema_compatibility_does_not_make_definition_versions_compatible()
    {
        Assert.True(MetadataCompatibilityPolicy.SchemaIsSatisfied(MetadataSamples.Compatibility, MetadataSamples.Schema));
        Assert.False(MetadataCompatibilityPolicy.SchemaIsSatisfied(MetadataSamples.Compatibility, MetadataSchemaVersion.Parse("2.0.0")));
        Assert.True(MetadataCompatibilityPolicy.ExactTargetDefinitionVersionMatches(MetadataSamples.DefinitionVersion, MetadataDefinitionVersion.Parse("1.2.0")));
        Assert.False(MetadataCompatibilityPolicy.DefinitionVersionsAreCompatible(MetadataSamples.DefinitionVersion, MetadataSamples.DefinitionVersion));
        Assert.False(MetadataCompatibilityPolicy.ApplicationVersionReplacesPluginVersion(ApplicationDefinitionVersion.Parse("1.0.0"), PluginVersion.Parse("1.0.0")));
        Assert.False(MetadataCompatibilityPolicy.CompositionVersionReplacesInstanceMetadataVersion(CompositionVersion.Parse("1.0.0"), InstanceMetadataVersion.Parse("1.0.0")));

        var record = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        record.SchemaVersion = MetadataSchemaVersion.Parse("2.0.0");
        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(record));
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidSchemaVersion);
    }

    [Fact]
    public void Higher_layers_may_carry_only_the_presentation_allow_list()
    {
        var record = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        record.LayerRecords =
        [
            new MetadataLayerRecord { Layer = MetadataLayer.ApplicationDefaults, PropertyName = "Display label", Value = "Invoice" },
            new MetadataLayerRecord { Layer = MetadataLayer.InstanceCustomization, PropertyName = "Data type", Value = "Text" },
        ];
        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(record));
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.ProhibitedOverride && item.Path == "layer.Data type");
        Assert.DoesNotContain(result.Diagnostics, item => item.Path == "layer.Display label");

        var conflict = MetadataLayerRules.DescribeSameLayer(
            new MetadataLayerRecord { Layer = MetadataLayer.UserPresentation, PropertyName = "Visibility", Value = "hidden" },
            new MetadataLayerRecord { Layer = MetadataLayer.UserPresentation, PropertyName = "Visibility", Value = "shown" });
        Assert.True(conflict.Deferred);
        Assert.Null(conflict.Winner);
        Assert.False(MetadataLayerRules.OverrideIsAllowed(MetadataLayer.UserPresentation, "Permission"));
        Assert.True(MetadataLayerRules.OverrideIsAllowed(MetadataLayer.UserPresentation, "Presentation hint"));
    }

    private static MetadataDefinitionRecord Customization(string id, string target) => new()
    {
        Id = MetadataDefinitionId.Parse(id),
        Owner = DefinitionOwner.ForPlugin(MetadataSamples.Plugin),
        Scope = MetadataScope.InstanceCustomization,
        Namespace = MetadataSamples.Namespace,
        OwningPlugin = MetadataSamples.Plugin,
        InstanceContext = ApplicationInstanceId.Parse("instance-001"),
        SchemaVersion = MetadataSamples.Schema,
        DefinitionVersion = MetadataDefinitionVersion.Parse("3.0.0"),
        InstanceMetadataVersion = InstanceMetadataVersion.Parse("1.0.0"),
        Category = MetadataCategory.Entity,
        TargetCategory = MetadataCategory.Entity,
        CustomizationTarget = new CustomizationTargetIdentity(MetadataDefinitionId.Parse(target), DefinitionOwner.ForPlugin(MetadataSamples.Plugin), MetadataSamples.Namespace),
        ExpectedTargetVersions = new TargetVersionClaims(MetadataSamples.Schema, MetadataSamples.DefinitionVersion),
    };

    private static MetadataDefinitionSet Set(ApplicationInstanceId instance, params MetadataDefinitionRecord[] records) => new()
    {
        Scope = MetadataScope.InstanceCustomization,
        InstanceSetOwner = instance,
        InstanceMetadataVersion = InstanceMetadataVersion.Parse("1.0.0"),
        DeclaredNamespaces = [MetadataSamples.Namespace],
        Definitions = records,
        PluginSchemaCompatibility = MetadataSamples.Compatibility,
    };

    private static TrustedTargetDescriptor Descriptor(string id, PluginId? plugin = null)
    {
        var owner = plugin ?? MetadataSamples.Plugin;
        return new TrustedTargetDescriptor
        {
            DefinitionId = MetadataDefinitionId.Parse(id),
            Owner = DefinitionOwner.ForPlugin(owner),
            Namespace = PluginMetadataNamespace.Derive(owner),
            Category = MetadataCategory.Entity,
            ActualSchemaVersion = MetadataSamples.Schema,
            ActualDefinitionVersion = MetadataSamples.DefinitionVersion,
        };
    }
}
