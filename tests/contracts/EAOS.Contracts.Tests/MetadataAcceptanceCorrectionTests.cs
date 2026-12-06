using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;

namespace EAOS.Contracts.Tests;

public class MetadataAcceptanceCorrectionTests
{
    [Fact]
    public void Same_owner_plugin_definition_uses_the_owner_namespace()
    {
        var record = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        record.OwningPlugin = default;
        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(record));
        Assert.True(result.IsValid);
        Assert.NotNull(result.NormalizedSet);
        Assert.Equal(record.Owner.Plugin, PluginId.Parse("commerce"));
        Assert.Equal(PluginMetadataNamespace.Derive(record.Owner.Plugin), result.NormalizedSet!.Definitions[0].Namespace);
    }

    [Fact]
    public void Instance_set_owner_differs_from_the_target_definition_owner()
    {
        var instance = ApplicationInstanceId.Parse("instance-001");
        var customization = Customization(instance, "invoice-definition");
        var result = MetadataSchemaValidator.Validate(InstanceSet(instance, customization), [Descriptor("invoice-definition")]);
        Assert.True(result.IsValid);
        Assert.NotEqual(customization.Owner.Identity, "instance:" + instance.Value);
        Assert.Equal(instance, result.NormalizedSet!.InstanceSetOwner);
        Assert.Equal(customization.Owner, result.NormalizedSet.Definitions[0].Owner);
    }

    [Fact]
    public void Definition_owner_and_payload_plugin_identity_must_match()
    {
        var record = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        record.OwningPlugin = MetadataSamples.OtherPlugin;
        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(record));
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidOwnership && item.Path == "owningPlugin");
        Assert.DoesNotContain(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidReference);
        Assert.Equal(MetadataSamples.Namespace, record.Namespace);
        Assert.Null(result.NormalizedSet);
    }

    [Fact]
    public void Namespace_derived_from_another_plugin_is_rejected()
    {
        var record = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        record.Namespace = MetadataSamples.OtherNamespace;
        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(record));
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidReference && item.Path == "namespace");
        Assert.DoesNotContain(result.Diagnostics, item => item.Path == "owningPlugin");
        Assert.Null(result.NormalizedSet);
    }

    [Fact]
    public void Payload_plugin_cannot_claim_another_plugin_namespace()
    {
        var record = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        record.Namespace = MetadataSamples.OtherNamespace;
        record.BrowserSuppliedPlugin = MetadataSamples.OtherPlugin;
        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(record));
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidReference && item.Path == "namespace");
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidOwnership && item.Path == "browserPlugin");
        Assert.Equal(MetadataSamples.Plugin, record.Owner.Plugin);
        Assert.Null(result.NormalizedSet);
    }

    [Fact]
    public void Unassigned_browser_plugin_remains_valid()
    {
        var record = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        record.BrowserSuppliedPlugin = default;
        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(record));
        Assert.False(record.BrowserSuppliedPlugin.IsAssigned);
        Assert.True(result.IsValid);
        Assert.NotNull(result.NormalizedSet);
    }

    [Fact]
    public void Matching_browser_plugin_is_invalid_ownership()
    {
        var record = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        record.BrowserSuppliedPlugin = MetadataSamples.Plugin;
        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(record));
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidOwnership && item.Path == "browserPlugin");
        Assert.DoesNotContain(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidReference);
        Assert.Equal(PluginMetadataNamespace.Derive(record.Owner.Plugin), record.Namespace);
        Assert.Null(result.NormalizedSet);
        Assert.False(result.ExposesAcceptedSubset);
    }

    [Fact]
    public void Other_browser_plugin_is_invalid_ownership()
    {
        var record = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        record.BrowserSuppliedPlugin = MetadataSamples.OtherPlugin;
        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(record));
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidOwnership && item.Path == "browserPlugin");
        Assert.DoesNotContain(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidReference);
        Assert.Equal(MetadataSamples.Namespace, record.Namespace);
        Assert.Null(result.NormalizedSet);
    }

    [Fact]
    public void Browser_identity_diagnostics_are_independent_of_input_order()
    {
        var matchingBrowser = MetadataSamples.EntityRecord("alpha-definition", MetadataSamples.Invoice());
        matchingBrowser.BrowserSuppliedPlugin = MetadataSamples.Plugin;
        var foreignNamespace = MetadataSamples.EntityRecord("beta-definition", MetadataSamples.Invoice());
        foreignNamespace.Namespace = MetadataSamples.OtherNamespace;
        foreignNamespace.BrowserSuppliedPlugin = MetadataSamples.OtherPlugin;
        var forward = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(matchingBrowser, foreignNamespace));
        var reverse = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(foreignNamespace, matchingBrowser));
        Assert.Equal(Signatures(forward), Signatures(reverse));
        Assert.Contains(forward.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidOwnership && item.Path == "browserPlugin");
        Assert.Contains(forward.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidReference && item.Path == "namespace");
        Assert.Null(forward.NormalizedSet);
    }

    [Fact]
    public void Namespace_ownership_diagnostics_are_independent_of_input_order()
    {
        var namespaceMismatch = MetadataSamples.EntityRecord("alpha-definition", MetadataSamples.Invoice());
        namespaceMismatch.Namespace = MetadataSamples.OtherNamespace;
        var ownerMismatch = MetadataSamples.EntityRecord("beta-definition", MetadataSamples.Invoice());
        ownerMismatch.OwningPlugin = MetadataSamples.OtherPlugin;
        var forward = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(namespaceMismatch, ownerMismatch));
        var reverse = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(ownerMismatch, namespaceMismatch));
        Assert.Equal(Signatures(forward), Signatures(reverse));
        Assert.Contains(forward.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidReference);
        Assert.Contains(forward.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidOwnership);
    }

    [Theory]
    [InlineData(MetadataFieldType.Decimal, 38)]
    [InlineData(MetadataFieldType.Float, 7)]
    [InlineData(MetadataFieldType.Double, 15)]
    public void Omitted_numeric_declaration_is_populated_without_changing_the_input(MetadataFieldType type, int precision)
    {
        var field = NumericField(type);
        field.Numeric = null;
        var result = MetadataSchemaValidator.Validate(PluginFieldSet(field));
        Assert.True(result.IsValid);
        Assert.Null(field.Numeric);
        var stored = result.NormalizedSet!.Definitions[0].Entity!.Fields![0].Numeric!.Value;
        Assert.Equal(type, stored.Type);
        Assert.Equal(precision, stored.Precision);
        Assert.Equal(6, stored.Scale);
        Assert.Equal(MetadataRoundingPolicy.AwayFromZero, stored.RoundingPolicy);
        Assert.NotSame(field, result.NormalizedSet.Definitions[0].Entity!.Fields![0]);
    }

    [Theory]
    [InlineData(MetadataFieldType.Decimal, 12, 38)]
    [InlineData(MetadataFieldType.Float, 5, 7)]
    [InlineData(MetadataFieldType.Double, 9, 15)]
    public void Omitted_individual_numeric_members_keep_the_canonical_defaults(MetadataFieldType type, int precision, int defaultPrecision)
    {
        var withPrecision = NumericFieldDeclaration.Create(type, precision, null, null);
        var withScale = NumericFieldDeclaration.Create(type, null, 2, null);
        var withPolicy = NumericFieldDeclaration.Create(type, null, null, MetadataRoundingPolicy.ToEven);
        Assert.Equal(precision, withPrecision.Precision);
        Assert.Equal(6, withPrecision.Scale);
        Assert.Equal(MetadataRoundingPolicy.AwayFromZero, withPrecision.RoundingPolicy);
        Assert.Equal(defaultPrecision, withScale.Precision);
        Assert.Equal(2, withScale.Scale);
        Assert.Equal(defaultPrecision, withPolicy.Precision);
        Assert.Equal(MetadataRoundingPolicy.ToEven, withPolicy.RoundingPolicy);

        var field = NumericField(type);
        field.Numeric = withPrecision;
        var result = MetadataSchemaValidator.Validate(PluginFieldSet(field));
        var stored = result.NormalizedSet!.Definitions[0].Entity!.Fields![0].Numeric!.Value;
        Assert.Equal(withPrecision, stored);
        Assert.Equal(withPrecision, field.Numeric);
    }

    [Fact]
    public void Explicit_numeric_overrides_and_invalid_combinations_follow_the_canonical_declaration()
    {
        var field = NumericField(MetadataFieldType.Decimal);
        field.Numeric = NumericFieldDeclaration.Create(MetadataFieldType.Decimal, 20, 4, MetadataRoundingPolicy.TowardZero);
        var result = MetadataSchemaValidator.Validate(PluginFieldSet(field));
        Assert.Equal(field.Numeric, result.NormalizedSet!.Definitions[0].Entity!.Fields![0].Numeric);

        Assert.Throws<ArgumentOutOfRangeException>(() => NumericFieldDeclaration.Create(MetadataFieldType.Decimal, 39, 6));
        Assert.Throws<ArgumentOutOfRangeException>(() => NumericFieldDeclaration.Create(MetadataFieldType.Float, 8, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => NumericFieldDeclaration.Create(MetadataFieldType.Double, 16, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => NumericFieldDeclaration.Create(MetadataFieldType.Decimal, 10, 12));
        Assert.Throws<ArgumentOutOfRangeException>(() => NumericFieldDeclaration.Create(
            MetadataFieldType.Decimal,
            10,
            2,
            (MetadataRoundingPolicy)99));
        Assert.Null(NumericField(MetadataFieldType.Decimal).Numeric);
    }

    [Fact]
    public void Integer_fields_are_not_given_a_numeric_declaration()
    {
        var field = NumericField(MetadataFieldType.Integer);
        field.Financial = false;
        var result = MetadataSchemaValidator.Validate(PluginFieldSet(field));
        Assert.True(result.IsValid);
        Assert.Null(field.Numeric);
        Assert.Null(result.NormalizedSet!.Definitions[0].Entity!.Fields![0].Numeric);
    }

    [Fact]
    public void Financial_binary_fields_are_rejected_and_do_not_change_the_input()
    {
        var field = NumericField(MetadataFieldType.Float);
        field.Financial = true;
        field.Numeric = null;
        var result = MetadataSchemaValidator.Validate(PluginFieldSet(field));
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidCombination && item.Path.EndsWith(".financial", StringComparison.Ordinal));
        Assert.Null(field.Numeric);
        Assert.Null(result.NormalizedSet);
        Assert.False(result.ExposesAcceptedSubset);
    }

    [Fact]
    public void Mismatched_numeric_declaration_type_is_an_invalid_combination()
    {
        var field = NumericField(MetadataFieldType.Decimal);
        field.Numeric = NumericFieldDeclaration.Create(MetadataFieldType.Float);
        var result = MetadataSchemaValidator.Validate(PluginFieldSet(field));
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidCombination && item.Path.EndsWith(".numeric", StringComparison.Ordinal));
        Assert.Equal(MetadataFieldType.Float, field.Numeric!.Value.Type);
        Assert.Null(result.NormalizedSet);
    }

    [Fact]
    public void Exact_descriptor_identity_is_accepted()
    {
        var instance = ApplicationInstanceId.Parse("instance-001");
        var customization = Customization(instance, "invoice-definition");
        var result = MetadataSchemaValidator.Validate(InstanceSet(instance, customization), [Descriptor("invoice-definition")]);
        Assert.True(result.IsValid);
        Assert.Empty(result.Diagnostics);
        Assert.False(result.ExposesAcceptedSubset);
        Assert.NotNull(result.NormalizedSet);
    }

    [Fact]
    public void Owner_only_descriptor_mismatch_is_invalid_ownership()
    {
        var instance = ApplicationInstanceId.Parse("instance-001");
        var customization = Customization(instance, "invoice-definition");
        customization.CustomizationTarget = new CustomizationTargetIdentity(
            MetadataDefinitionId.Parse("invoice-definition"),
            DefinitionOwner.ForPlugin(MetadataSamples.OtherPlugin),
            MetadataSamples.Namespace);
        var result = MetadataSchemaValidator.Validate(InstanceSet(instance, customization), [Descriptor("invoice-definition")]);
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidOwnership && item.Path == "target.owner");
        Assert.DoesNotContain(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.UnresolvedReference);
        Assert.DoesNotContain(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidReference);
    }

    [Fact]
    public void Namespace_only_descriptor_mismatch_is_invalid_reference()
    {
        var instance = ApplicationInstanceId.Parse("instance-001");
        var customization = Customization(instance, "invoice-definition");
        customization.CustomizationTarget = new CustomizationTargetIdentity(
            MetadataDefinitionId.Parse("invoice-definition"),
            DefinitionOwner.ForPlugin(MetadataSamples.Plugin),
            MetadataSamples.OtherNamespace);
        var result = MetadataSchemaValidator.Validate(InstanceSet(instance, customization), [Descriptor("invoice-definition")]);
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidReference && item.Path == "target.namespace");
        Assert.DoesNotContain(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.UnresolvedReference);
        Assert.DoesNotContain(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidOwnership);
    }

    [Fact]
    public void Owner_and_namespace_descriptor_mismatches_are_both_reported()
    {
        var instance = ApplicationInstanceId.Parse("instance-001");
        var customization = Customization(instance, "invoice-definition");
        customization.CustomizationTarget = new CustomizationTargetIdentity(
            MetadataDefinitionId.Parse("invoice-definition"),
            DefinitionOwner.ForPlugin(MetadataSamples.OtherPlugin),
            MetadataSamples.OtherNamespace);
        var result = MetadataSchemaValidator.Validate(InstanceSet(instance, customization), [Descriptor("invoice-definition")]);
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidOwnership && item.Path == "target.owner");
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidReference && item.Path == "target.namespace");
        Assert.DoesNotContain(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.UnresolvedReference);
    }

    [Fact]
    public void Missing_descriptor_definition_identity_is_unresolved()
    {
        var instance = ApplicationInstanceId.Parse("instance-001");
        var customization = Customization(instance, "invoice-definition");
        var result = MetadataSchemaValidator.Validate(InstanceSet(instance, customization), [Descriptor("other-definition")]);
        Assert.Equal([MetadataDiagnosticCode.UnresolvedReference], result.Diagnostics.Select(item => item.Code));
    }

    [Fact]
    public void Category_and_version_mismatches_keep_their_codes()
    {
        var instance = ApplicationInstanceId.Parse("instance-001");
        var categoryRecord = Customization(instance, "invoice-definition");
        categoryRecord.TargetCategory = MetadataCategory.Lookup;
        var category = MetadataSchemaValidator.Validate(InstanceSet(instance, categoryRecord), [Descriptor("invoice-definition")]);
        Assert.Contains(category.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidCategory && item.Path == "target.category");
        Assert.DoesNotContain(category.Diagnostics, item => item.Code is MetadataDiagnosticCode.UnresolvedReference or MetadataDiagnosticCode.InvalidOwnership);

        var schemaRecord = Customization(instance, "invoice-definition");
        schemaRecord.ExpectedTargetVersions = new TargetVersionClaims(MetadataSchemaVersion.Parse("8.0.0"), MetadataSamples.DefinitionVersion);
        var schema = MetadataSchemaValidator.Validate(InstanceSet(instance, schemaRecord), [Descriptor("invoice-definition")]);
        Assert.Contains(schema.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidSchemaVersion && item.Path == "target.schemaVersion");

        var versionRecord = Customization(instance, "invoice-definition");
        versionRecord.ExpectedTargetVersions = new TargetVersionClaims(MetadataSamples.Schema, MetadataDefinitionVersion.Parse("9.9.9"));
        var version = MetadataSchemaValidator.Validate(InstanceSet(instance, versionRecord), [Descriptor("invoice-definition")]);
        Assert.Contains(version.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidReference && item.Path == "target.definitionVersion");
        Assert.DoesNotContain(version.Diagnostics, item => item.Path == "target.namespace");
    }

    [Fact]
    public void Cross_plugin_reference_is_rejected()
    {
        var entity = MetadataSamples.Invoice();
        entity.Lookups =
        [
            MetadataSamples.Reference("stock-item", MetadataCategory.Entity, MetadataSamples.OtherPlugin, MetadataSamples.OtherNamespace),
        ];
        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", entity)));
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidReference && item.Path == "entity.lookups");
        Assert.Null(result.NormalizedSet);
        Assert.False(result.ExposesAcceptedSubset);
    }

    [Fact]
    public void Descriptor_mismatch_order_does_not_change_diagnostics()
    {
        var instance = ApplicationInstanceId.Parse("instance-001");
        var ownerMismatch = Customization(instance, "alpha-definition");
        ownerMismatch.CustomizationTarget = new CustomizationTargetIdentity(
            MetadataDefinitionId.Parse("alpha-definition"),
            DefinitionOwner.ForPlugin(MetadataSamples.OtherPlugin),
            MetadataSamples.Namespace);
        var namespaceMismatch = Customization(instance, "beta-definition");
        namespaceMismatch.CustomizationTarget = new CustomizationTargetIdentity(
            MetadataDefinitionId.Parse("beta-definition"),
            DefinitionOwner.ForPlugin(MetadataSamples.Plugin),
            MetadataSamples.OtherNamespace);
        var descriptors = new[] { Descriptor("alpha-definition"), Descriptor("beta-definition") };
        var forward = MetadataSchemaValidator.Validate(InstanceSet(instance, ownerMismatch, namespaceMismatch), descriptors);
        var reverse = MetadataSchemaValidator.Validate(InstanceSet(instance, namespaceMismatch, ownerMismatch), descriptors);
        Assert.Equal(Signatures(forward), Signatures(reverse));
    }

    [Fact]
    public void Customization_replacement_payloads_are_prohibited_overrides()
    {
        var instance = ApplicationInstanceId.Parse("instance-001");
        var entity = Customization(instance, "entity-definition");
        entity.Entity = MetadataSamples.Invoice();
        var field = Customization(instance, "field-definition");
        field.Category = MetadataCategory.Field;
        field.Field = NumericField(MetadataFieldType.Text);
        var relationship = Customization(instance, "relationship-definition");
        relationship.Category = MetadataCategory.Relationship;
        relationship.Relationship = new RelationshipPayload();
        var descriptors = new[]
        {
            Descriptor("entity-definition"),
            Descriptor("field-definition"),
            Descriptor("relationship-definition"),
        };

        var entityResult = MetadataSchemaValidator.Validate(InstanceSet(instance, entity), descriptors);
        var fieldResult = MetadataSchemaValidator.Validate(InstanceSet(instance, field), descriptors);
        var relationshipResult = MetadataSchemaValidator.Validate(InstanceSet(instance, relationship), descriptors);
        Assert.Contains(entityResult.Diagnostics, item => item.Code == MetadataDiagnosticCode.ProhibitedOverride && item.Path == "payload");
        Assert.Contains(fieldResult.Diagnostics, item => item.Code == MetadataDiagnosticCode.ProhibitedOverride && item.Path == "payload");
        Assert.Contains(relationshipResult.Diagnostics, item => item.Code == MetadataDiagnosticCode.ProhibitedOverride && item.Path == "payload");
        Assert.False(entityResult.ExposesAcceptedSubset);
        Assert.False(fieldResult.ExposesAcceptedSubset);
        Assert.False(relationshipResult.ExposesAcceptedSubset);
        Assert.Null(entityResult.NormalizedSet);
        Assert.Null(fieldResult.NormalizedSet);
        Assert.Null(relationshipResult.NormalizedSet);
    }

    [Fact]
    public void Allowed_presentation_override_remains_valid()
    {
        var instance = ApplicationInstanceId.Parse("instance-001");
        var customization = Customization(instance, "invoice-definition");
        customization.LayerRecords =
        [
            new MetadataLayerRecord { Layer = MetadataLayer.InstanceCustomization, PropertyName = "Display label", Value = "Bill" },
            new MetadataLayerRecord { Layer = MetadataLayer.UserPresentation, PropertyName = "Format hint", Value = "currency" },
            new MetadataLayerRecord { Layer = MetadataLayer.UserPresentation, PropertyName = "Display hint", Value = "right" },
            new MetadataLayerRecord { Layer = MetadataLayer.UserPresentation, PropertyName = "Visibility", Value = "visible" },
            new MetadataLayerRecord { Layer = MetadataLayer.UserPresentation, PropertyName = "Presentation hint", Value = "emphasis" },
        ];
        var result = MetadataSchemaValidator.Validate(InstanceSet(instance, customization), [Descriptor("invoice-definition")]);
        Assert.True(result.IsValid);
        Assert.False(result.ExposesAcceptedSubset);
        var sameLayer = MetadataLayerRules.DescribeSameLayer(
            new MetadataLayerRecord { Layer = MetadataLayer.UserPresentation, PropertyName = "Visibility", Value = "hidden" },
            new MetadataLayerRecord { Layer = MetadataLayer.UserPresentation, PropertyName = "Visibility", Value = "shown" });
        Assert.True(sameLayer.Deferred);
        Assert.Null(sameLayer.Winner);
    }

    [Fact]
    public void Prohibited_payload_diagnostics_are_independent_of_input_order()
    {
        var instance = ApplicationInstanceId.Parse("instance-001");
        var entity = Customization(instance, "beta-definition");
        entity.Entity = MetadataSamples.Invoice();
        var field = Customization(instance, "alpha-definition");
        field.Field = NumericField(MetadataFieldType.Text);
        var descriptors = new[] { Descriptor("beta-definition"), Descriptor("alpha-definition") };
        var forward = MetadataSchemaValidator.Validate(InstanceSet(instance, entity, field), descriptors);
        var reverse = MetadataSchemaValidator.Validate(InstanceSet(instance, field, entity), descriptors);
        Assert.Equal(Signatures(forward), Signatures(reverse));
        Assert.Equal(2, forward.Diagnostics.Count(item => item.Code == MetadataDiagnosticCode.ProhibitedOverride));
        Assert.False(forward.ExposesAcceptedSubset);
        Assert.Null(forward.NormalizedSet);
    }

    private static IEnumerable<(MetadataDiagnosticCode Code, string Scope, string Path, string Message)> Signatures(MetadataValidationResult result) =>
        result.Diagnostics.Select(item => (item.Code, item.ScopeIdentity, item.Path, item.Message));

    private static FieldPayload NumericField(MetadataFieldType type) => new()
    {
        DeclarationId = MetadataDefinitionId.Parse("amount-field"),
        Id = FieldId.Parse("amount"),
        DisplayLabel = "Amount",
        DataType = type,
        Required = true,
        Nullable = true,
        Financial = type == MetadataFieldType.Decimal,
    };

    private static MetadataDefinitionSet PluginFieldSet(FieldPayload field)
    {
        var entity = MetadataSamples.Invoice(field);
        return MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", entity));
    }

    private static MetadataDefinitionRecord Customization(ApplicationInstanceId instance, string target) => new()
    {
        Id = MetadataDefinitionId.Parse(target + "-custom"),
        Owner = DefinitionOwner.ForPlugin(MetadataSamples.Plugin),
        Scope = MetadataScope.InstanceCustomization,
        Namespace = MetadataSamples.Namespace,
        OwningPlugin = MetadataSamples.Plugin,
        InstanceContext = instance,
        SchemaVersion = MetadataSamples.Schema,
        DefinitionVersion = MetadataDefinitionVersion.Parse("3.0.0"),
        InstanceMetadataVersion = InstanceMetadataVersion.Parse("1.0.0"),
        Category = MetadataCategory.Entity,
        TargetCategory = MetadataCategory.Entity,
        CustomizationTarget = new CustomizationTargetIdentity(
            MetadataDefinitionId.Parse(target),
            DefinitionOwner.ForPlugin(MetadataSamples.Plugin),
            MetadataSamples.Namespace),
        ExpectedTargetVersions = new TargetVersionClaims(MetadataSamples.Schema, MetadataSamples.DefinitionVersion),
    };

    private static MetadataDefinitionSet InstanceSet(ApplicationInstanceId instance, params MetadataDefinitionRecord[] records) => new()
    {
        Scope = MetadataScope.InstanceCustomization,
        InstanceSetOwner = instance,
        InstanceMetadataVersion = InstanceMetadataVersion.Parse("1.0.0"),
        DeclaredNamespaces = [MetadataSamples.Namespace, MetadataSamples.OtherNamespace],
        Definitions = records,
        PluginSchemaCompatibility = MetadataSamples.Compatibility,
    };

    private static TrustedTargetDescriptor Descriptor(string id, MetadataCategory category = MetadataCategory.Entity) => new()
    {
        DefinitionId = MetadataDefinitionId.Parse(id),
        Owner = DefinitionOwner.ForPlugin(MetadataSamples.Plugin),
        Namespace = MetadataSamples.Namespace,
        Category = category,
        ActualSchemaVersion = MetadataSamples.Schema,
        ActualDefinitionVersion = MetadataSamples.DefinitionVersion,
    };
}
