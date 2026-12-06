using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;

namespace EAOS.Contracts.Tests;

public class MetadataDefinitionTests
{
    [Fact]
    public void Accepts_a_valid_entity_and_keeps_defaults_as_declarations()
    {
        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice())));
        Assert.True(result.IsValid);
        Assert.False(result.ExposesAcceptedSubset);
        Assert.Equal("0", result.IsValid ? MetadataSamples.Invoice().Fields![0].DefaultDeclaration : null);
        Assert.True(MetadataSamples.Invoice().Fields![0].Required);
        Assert.True(MetadataSamples.Invoice().Fields![0].Nullable);
        Assert.True(MetadataSamples.Invoice().Fields![0].Calculated);
        Assert.False(MetadataSamples.Invoice().Fields![0].ReadOnly);
    }

    [Fact]
    public void Rejects_a_missing_required_member_and_an_unknown_category()
    {
        var entity = MetadataSamples.Invoice();
        entity.Fields = null;
        var missing = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", entity)));
        Assert.Contains(missing.Diagnostics, item => item.Code == MetadataDiagnosticCode.MissingMember);

        var unknown = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        unknown.Category = (MetadataCategory)99;
        var rejected = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(unknown));
        Assert.Contains(rejected.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidCategory);
        Assert.False(rejected.ExposesAcceptedSubset);
    }

    [Fact]
    public void Duplicate_rules_apply_inside_one_call_only()
    {
        var first = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        var second = MetadataSamples.EntityRecord("invoice-copy", MetadataSamples.Invoice());
        var duplicate = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(first, second));
        Assert.Contains(duplicate.Diagnostics, item => item.Code == MetadataDiagnosticCode.DuplicateEntity);

        var otherNamespace = MetadataSamples.Invoice();
        otherNamespace.OwningPlugin = MetadataSamples.OtherPlugin;
        var separated = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(
            MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice()),
            MetadataSamples.EntityRecord("inventory-invoice", otherNamespace, plugin: MetadataSamples.OtherPlugin)));
        Assert.DoesNotContain(separated.Diagnostics, item => item.Code == MetadataDiagnosticCode.DuplicateEntity);

        var once = MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice()));
        var again = MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice()));
        Assert.True(MetadataSchemaValidator.Validate(once).IsValid);
        Assert.True(MetadataSchemaValidator.Validate(again).IsValid);

        var repeated = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(first, first));
        Assert.Contains(repeated.Diagnostics, item => item.Code == MetadataDiagnosticCode.DuplicateEntity);
    }

    [Fact]
    public void Field_identity_is_not_the_display_label_and_duplicates_are_per_entity()
    {
        var repeated = MetadataSamples.Invoice(
            MetadataSamples.AmountField(),
            MetadataSamples.AmountField(declaration: "amount-again"));
        var duplicate = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", repeated)));
        Assert.Contains(duplicate.Diagnostics, item => item.Code == MetadataDiagnosticCode.DuplicateField);

        var other = MetadataSamples.Invoice(MetadataSamples.AmountField(declaration: "other-amount"));
        other.Id = EntityId.Parse("payment");
        var distinct = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(
            MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice()),
            MetadataSamples.EntityRecord("payment-definition", other)));
        Assert.DoesNotContain(distinct.Diagnostics, item => item.Code == MetadataDiagnosticCode.DuplicateField);
        Assert.Equal("Amount", MetadataSamples.AmountField().DisplayLabel);
        Assert.Equal("amount", MetadataSamples.AmountField().Id.Value);
    }

    [Fact]
    public void Deferred_declarations_are_references_and_not_payload_targets()
    {
        var lookup = Deferred("tax-lookup", MetadataCategory.Lookup);
        var entity = MetadataSamples.Invoice();
        entity.Lookups = [MetadataSamples.Reference("tax-lookup", MetadataCategory.Lookup)];
        var valid = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", entity), lookup));
        Assert.True(valid.IsValid);

        entity.Lookups = [MetadataSamples.Reference("missing-lookup", MetadataCategory.Lookup)];
        var missing = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", entity)));
        Assert.Contains(missing.Diagnostics, item => item.Code == MetadataDiagnosticCode.UnresolvedReference);

        var wrong = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(
            MetadataSamples.EntityRecord("invoice-definition", WithLookup("tax-lookup", MetadataCategory.Validation)),
            lookup));
        Assert.Contains(wrong.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidCategory);

        var alone = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(lookup));
        Assert.True(alone.IsValid);
    }

    [Fact]
    public void Plugin_namespace_comes_from_the_trusted_plugin_id()
    {
        var record = MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice());
        record.Namespace = MetadataSamples.ApplicationNamespace;
        record.BrowserSuppliedPlugin = MetadataSamples.OtherPlugin;
        var rejected = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(record));
        Assert.Contains(rejected.Diagnostics, item => item.Code is MetadataDiagnosticCode.InvalidReference or MetadataDiagnosticCode.InvalidOwnership);
        Assert.Throws<ArgumentException>(() => PluginMetadataNamespace.Derive(default));

        var application = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("app-invoice"),
            Owner = DefinitionOwner.ForApplication(MetadataSamples.Application),
            Scope = MetadataScope.ApplicationContext,
            Namespace = MetadataSamples.ApplicationNamespace,
            ApplicationContext = MetadataSamples.Application,
            ApplicationVersion = ApplicationDefinitionVersion.Parse("1.0.0"),
            SchemaVersion = MetadataSamples.Schema,
            DefinitionVersion = MetadataSamples.DefinitionVersion,
            Category = MetadataCategory.Entity,
            Entity = MetadataSamples.Invoice(),
        };
        var set = new MetadataDefinitionSet
        {
            Scope = MetadataScope.ApplicationContext,
            ApplicationSetOwner = MetadataSamples.Application,
            DeclaredNamespaces = [MetadataSamples.ApplicationNamespace],
            Definitions = [application],
        };
        Assert.True(MetadataSchemaValidator.Validate(set).IsValid);
    }

    [Fact]
    public void Instance_customization_keeps_target_owner_and_compares_exact_versions()
    {
        var instance = ApplicationInstanceId.Parse("instance-001");
        var target = MetadataDefinitionId.Parse("invoice-definition");
        var customization = Customization(instance, target, MetadataSamples.Schema, MetadataSamples.DefinitionVersion);
        var descriptor = Descriptor(target, MetadataSamples.Schema, MetadataSamples.DefinitionVersion);
        var set = InstanceSet(instance, customization);
        Assert.True(MetadataSchemaValidator.Validate(set, [descriptor]).IsValid);

        customization.DefinitionVersion = MetadataDefinitionVersion.Parse("9.0.0");
        Assert.True(MetadataSchemaValidator.Validate(InstanceSet(instance, customization), [descriptor]).IsValid);
        Assert.False(MetadataCompatibilityPolicy.DefinitionVersionsAreCompatible(MetadataSamples.DefinitionVersion, MetadataDefinitionVersion.Parse("9.0.0")));
        Assert.False(MetadataCompatibilityPolicy.PluginUpgradeMakesCustomizationCompatible(PluginVersion.Parse("1.0.0"), PluginVersion.Parse("2.0.0")));
        Assert.False(MetadataCompatibilityPolicy.MigrationEstablishesDefinitionCompatibility(DatabaseMigrationVersion.Parse("20261203120000_Metadata")));
        Assert.NotEqual(typeof(MetadataSchemaVersion), typeof(MetadataDefinitionVersion));
        Assert.NotEqual(typeof(InstanceMetadataVersion), typeof(MetadataDefinitionVersion));

        customization.ExpectedTargetVersions = new TargetVersionClaims(MetadataSamples.Schema, MetadataDefinitionVersion.Parse("9.9.9"));
        var mismatch = MetadataSchemaValidator.Validate(InstanceSet(instance, customization), [descriptor]);
        Assert.Contains(mismatch.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidReference);

        var otherInstance = Customization(ApplicationInstanceId.Parse("instance-002"), target, MetadataSamples.Schema, MetadataSamples.DefinitionVersion);
        var wrongInstance = MetadataSchemaValidator.Validate(InstanceSet(instance, otherInstance), [descriptor]);
        Assert.Contains(wrongInstance.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidOwnership);
    }

    [Fact]
    public void Two_plugin_namespaces_in_one_instance_are_not_a_duplicate()
    {
        var instance = ApplicationInstanceId.Parse("instance-001");
        var commerce = Customization(instance, MetadataDefinitionId.Parse("invoice-definition"), MetadataSamples.Schema, MetadataSamples.DefinitionVersion);
        var inventory = Customization(instance, MetadataDefinitionId.Parse("stock-definition"), MetadataSamples.Schema, MetadataSamples.DefinitionVersion, MetadataSamples.OtherPlugin);
        var set = new MetadataDefinitionSet
        {
            Scope = MetadataScope.InstanceCustomization,
            InstanceSetOwner = instance,
            InstanceMetadataVersion = InstanceMetadataVersion.Parse("1.0.0"),
            DeclaredNamespaces = [MetadataSamples.Namespace, MetadataSamples.OtherNamespace],
            Definitions = [commerce, inventory],
            PluginSchemaCompatibility = MetadataSamples.Compatibility,
        };
        var descriptors = new[]
        {
            Descriptor(MetadataDefinitionId.Parse("invoice-definition"), MetadataSamples.Schema, MetadataSamples.DefinitionVersion),
            Descriptor(MetadataDefinitionId.Parse("stock-definition"), MetadataSamples.Schema, MetadataSamples.DefinitionVersion, MetadataSamples.OtherPlugin),
        };
        Assert.True(MetadataSchemaValidator.Validate(set, descriptors).IsValid);
    }

    [Fact]
    public void Rejects_storage_identifiers_and_a_plugin_publishing_another_owners_entity()
    {
        var set = MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice()));
        set.ConnectionString = "Server=local";
        Assert.Contains(MetadataSchemaValidator.Validate(set).Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidCombination);

        var foreign = MetadataSamples.Invoice();
        foreign.OwningPlugin = MetadataSamples.OtherPlugin;
        var published = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(
            MetadataSamples.EntityRecord("invoice-definition", foreign, plugin: MetadataSamples.Plugin)));
        Assert.Contains(published.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidOwnership);
    }

    private static MetadataDefinitionRecord Deferred(string id, MetadataCategory category) => new()
    {
        Id = MetadataDefinitionId.Parse(id),
        Owner = DefinitionOwner.ForPlugin(MetadataSamples.Plugin),
        Scope = MetadataScope.PluginBase,
        Namespace = MetadataSamples.Namespace,
        OwningPlugin = MetadataSamples.Plugin,
        SchemaVersion = MetadataSamples.Schema,
        DefinitionVersion = MetadataSamples.DefinitionVersion,
        Category = category,
    };

    private static EntityPayload WithLookup(string id, MetadataCategory category)
    {
        var entity = MetadataSamples.Invoice();
        entity.Lookups = [MetadataSamples.Reference(id, category)];
        return entity;
    }

    private static MetadataDefinitionRecord Customization(
        ApplicationInstanceId instance,
        MetadataDefinitionId target,
        MetadataSchemaVersion schema,
        MetadataDefinitionVersion version,
        PluginId? plugin = null)
    {
        var ownerPlugin = plugin ?? MetadataSamples.Plugin;
        var ns = PluginMetadataNamespace.Derive(ownerPlugin);
        return new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse(target.Value + "-custom"),
            Owner = DefinitionOwner.ForPlugin(ownerPlugin),
            Scope = MetadataScope.InstanceCustomization,
            Namespace = ns,
            OwningPlugin = ownerPlugin,
            InstanceContext = instance,
            SchemaVersion = MetadataSamples.Schema,
            DefinitionVersion = MetadataDefinitionVersion.Parse("3.0.0"),
            InstanceMetadataVersion = InstanceMetadataVersion.Parse("1.0.0"),
            Category = MetadataCategory.Entity,
            TargetCategory = MetadataCategory.Entity,
            CustomizationTarget = new CustomizationTargetIdentity(target, DefinitionOwner.ForPlugin(ownerPlugin), ns),
            ExpectedTargetVersions = new TargetVersionClaims(schema, version),
        };
    }

    private static MetadataDefinitionSet InstanceSet(ApplicationInstanceId instance, MetadataDefinitionRecord customization) => new()
    {
        Scope = MetadataScope.InstanceCustomization,
        InstanceSetOwner = instance,
        InstanceMetadataVersion = InstanceMetadataVersion.Parse("1.0.0"),
        DeclaredNamespaces = [customization.Namespace],
        Definitions = [customization],
        PluginSchemaCompatibility = MetadataSamples.Compatibility,
    };

    private static TrustedTargetDescriptor Descriptor(
        MetadataDefinitionId id,
        MetadataSchemaVersion schema,
        MetadataDefinitionVersion version,
        PluginId? plugin = null)
    {
        var ownerPlugin = plugin ?? MetadataSamples.Plugin;
        return new TrustedTargetDescriptor
        {
            DefinitionId = id,
            Owner = DefinitionOwner.ForPlugin(ownerPlugin),
            Namespace = PluginMetadataNamespace.Derive(ownerPlugin),
            Category = MetadataCategory.Entity,
            ActualSchemaVersion = schema,
            ActualDefinitionVersion = version,
        };
    }
}
