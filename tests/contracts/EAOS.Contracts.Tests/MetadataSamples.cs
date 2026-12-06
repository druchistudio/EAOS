using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;

namespace EAOS.Contracts.Tests;

internal static class MetadataSamples
{
    public static PluginId Plugin { get; } = PluginId.Parse("commerce");

    public static PluginId OtherPlugin { get; } = PluginId.Parse("inventory");

    public static EAOS.Contracts.Identity.ApplicationId Application { get; } = EAOS.Contracts.Identity.ApplicationId.Parse("druchi");

    public static MetadataNamespace Namespace { get; } = PluginMetadataNamespace.Derive(Plugin);

    public static MetadataNamespace OtherNamespace { get; } = PluginMetadataNamespace.Derive(OtherPlugin);

    public static MetadataNamespace ApplicationNamespace { get; } = MetadataNamespace.Parse("druchi");

    public static MetadataSchemaVersion Schema { get; } = MetadataSchemaVersion.Parse("1.0.0");

    public static MetadataDefinitionVersion DefinitionVersion { get; } = MetadataDefinitionVersion.Parse("1.2.0");

    public static MetadataSchemaCompatibility Compatibility { get; } = new(SemanticVersionRange.Parse("^1.0.0"));

    public static FieldPayload AmountField(string id = "amount", string declaration = "amount-field") => new()
    {
        DeclarationId = MetadataDefinitionId.Parse(declaration),
        Id = FieldId.Parse(id),
        DisplayLabel = "Amount",
        DataType = MetadataFieldType.Decimal,
        Required = true,
        Nullable = true,
        Financial = true,
        Numeric = NumericFieldDeclaration.Create(MetadataFieldType.Decimal),
        DefaultDeclaration = "0",
        Calculated = true,
        ReadOnly = false,
    };

    public static EntityPayload Invoice(params FieldPayload[] fields) => new()
    {
        Id = EntityId.Parse("invoice"),
        OwningPlugin = Plugin,
        SchemaVersion = Schema,
        DefinitionVersion = DefinitionVersion,
        Fields = fields.Length == 0 ? [AmountField()] : fields,
        Relationships = [],
        Lookups = [],
        Validations = [],
        Calculations = [],
        Permissions = [],
        PresentationDeclarations = ["Display label"],
    };

    public static MetadataDefinitionRecord EntityRecord(
        string id,
        EntityPayload entity,
        MetadataNamespace? ns = null,
        PluginId? plugin = null) 
    {
        var owner = plugin ?? entity.OwningPlugin;
        return new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse(id),
            Owner = DefinitionOwner.ForPlugin(owner),
            Scope = MetadataScope.PluginBase,
            Namespace = ns ?? PluginMetadataNamespace.Derive(owner),
            OwningPlugin = owner,
            SchemaVersion = Schema,
            DefinitionVersion = DefinitionVersion,
            Category = MetadataCategory.Entity,
            Entity = entity,
        };
    }

    public static MetadataDefinitionSet PluginSet(params MetadataDefinitionRecord[] definitions) => new()
    {
        Scope = MetadataScope.PluginBase,
        PluginSetOwner = definitions.Length == 0 ? Plugin : definitions[0].Owner.Plugin,
        DeclaredNamespaces = definitions.Select(item => item.Namespace).Distinct().ToArray(),
        Definitions = definitions,
        PluginSchemaCompatibility = Compatibility,
    };

    public static MetadataReference Reference(
        string declarationId,
        MetadataCategory category,
        PluginId? plugin = null,
        MetadataNamespace? ns = null,
        bool payload = false) => new()
    {
        DeclarationId = MetadataDefinitionId.Parse(declarationId),
        ExpectedCategory = category,
        Owner = DefinitionOwner.ForPlugin(plugin ?? Plugin),
        Namespace = ns ?? Namespace,
        RequiresPayload = payload,
    };
}
