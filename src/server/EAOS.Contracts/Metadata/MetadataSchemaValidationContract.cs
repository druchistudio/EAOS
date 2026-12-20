using EAOS.Contracts.Identity;

namespace EAOS.Contracts.Metadata;

/// <summary>D7 diagnostic codes. These names are not <c>DependencyDiagnosticCode</c>.</summary>
public enum MetadataDiagnosticCode
{
    MissingMember = 1,
    DuplicateEntity = 2,
    DuplicateField = 3,
    DuplicateRelationship = 4,
    InvalidIdentifier = 5,
    InvalidCategory = 6,
    InvalidSchemaVersion = 7,
    UnsupportedSchema = 8,
    InvalidOwnership = 9,
    InvalidReference = 10,
    UnresolvedReference = 11,
    InvalidRelationship = 12,
    InvalidCombination = 13,
    ProhibitedOverride = 14,
}

/// <summary>One error diagnostic. B-04 does not emit another severity.</summary>
public sealed record MetadataDiagnostic(
    MetadataDiagnosticCode Code,
    string ScopeIdentity,
    string Path,
    string Message)
{
    public string Severity => "Error";
}

/// <summary>
/// Pure structural validation result. Any error rejects the whole set.
/// The result does not expose an accepted subset and does not merge layers.
/// </summary>
public sealed class MetadataValidationResult
{
    private MetadataValidationResult(IReadOnlyList<MetadataDiagnostic> diagnostics, MetadataDefinitionSet? normalizedSet)
    {
        Diagnostics = diagnostics;
        NormalizedSet = normalizedSet;
    }

    public bool IsValid => Diagnostics.Count == 0;

    public bool ExposesAcceptedSubset => false;

    public IReadOnlyList<MetadataDiagnostic> Diagnostics { get; }

    /// <summary>
    /// Copy of the set after numeric defaults are populated. Present only when the whole set is valid.
    /// </summary>
    public MetadataDefinitionSet? NormalizedSet { get; }

    public static MetadataValidationResult From(
        IReadOnlyList<MetadataDiagnostic> diagnostics,
        MetadataDefinitionSet? normalizedSet)
    {
        var ordered = diagnostics
            .OrderBy(static item => item.Code.ToString(), StringComparer.Ordinal)
            .ThenBy(static item => item.ScopeIdentity, StringComparer.Ordinal)
            .ThenBy(static item => item.Path, StringComparer.Ordinal)
            .ThenBy(static item => item.Message, StringComparer.Ordinal)
            .ToArray();
        return new MetadataValidationResult(ordered, ordered.Length == 0 ? normalizedSet : null);
    }
}

/// <summary>
/// Structural metadata validator. It does not persist, merge layers, load plugins, or authorize callers.
/// Trusted descriptors are compared as supplied. This method does not decide their provenance.
/// </summary>
public static class MetadataSchemaValidator
{
    public static MetadataValidationResult Validate(
        MetadataDefinitionSet set,
        IReadOnlyList<TrustedTargetDescriptor>? trustedDescriptors = null)
    {
        ArgumentNullException.ThrowIfNull(set);
        var diagnostics = new List<MetadataDiagnostic>();
        trustedDescriptors ??= [];
        var normalized = MetadataDeclarationNormalizer.Copy(set);
        ValidateSet(normalized, diagnostics);
        ValidateDescriptors(trustedDescriptors, diagnostics);

        var byId = IndexDeclarations(normalized);
        var seenDefinitionIds = new HashSet<string>(StringComparer.Ordinal);
        var seenEntities = new HashSet<string>(StringComparer.Ordinal);
        foreach (var definition in normalized.Definitions)
        {
            ValidateDefinition(normalized, definition, byId, seenDefinitionIds, seenEntities, trustedDescriptors, diagnostics);
        }

        return MetadataValidationResult.From(diagnostics, normalized);
    }

    private static void ValidateSet(MetadataDefinitionSet set, List<MetadataDiagnostic> diagnostics)
    {
        if (!Enum.IsDefined(set.Scope))
            Add(diagnostics, MetadataDiagnosticCode.InvalidCategory, "set", "scope", "The definition-set scope is not an approved scope.");
        if (set.DeclaredNamespaces.Count == 0)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, "set", "declaredNamespaces", "A definition set requires its declared namespace list.");
        if (set.Scope == MetadataScope.PluginBase && !set.PluginSetOwner.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, "set", "pluginSetOwner", "A plugin base set requires its plugin definition-set owner.");
        if (set.Scope == MetadataScope.ApplicationContext && !set.ApplicationSetOwner.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, "set", "applicationSetOwner", "An application set requires its application definition-set owner.");
        if (set.Scope == MetadataScope.InstanceCustomization && !set.InstanceSetOwner.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, "set", "instanceSetOwner", "An instance customization set requires its instance definition-set owner.");
        if (set.ConnectionString is not null || set.TenantDatabaseName is not null)
            Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, "set", "storage", "A definition set must not carry a connection string or a tenant database name.");
    }

    private static void ValidateDescriptors(
        IReadOnlyList<TrustedTargetDescriptor> descriptors,
        List<MetadataDiagnostic> diagnostics)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var descriptor in descriptors)
        {
            var identity = descriptor.TargetIdentity.IsAssigned ? descriptor.TargetIdentity.Identity : "";
            if (!seen.Add(identity))
            {
                Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, "descriptor:" + identity, "targetIdentity", "Two trusted descriptors share one composite target identity.");
            }
        }
    }

    private static Dictionary<string, DeclarationSite> IndexDeclarations(MetadataDefinitionSet set)
    {
        var index = new Dictionary<string, DeclarationSite>(StringComparer.Ordinal);
        foreach (var definition in set.Definitions)
        {
            if (!definition.Id.IsAssigned)
                continue;
            index[definition.Id.Value] = new DeclarationSite(definition, definition.Category, definition.Owner, definition.Namespace, HasPayload(definition));
            if (definition.Entity is not null)
            {
                foreach (var field in definition.Entity.Fields ?? [])
                {
                    if (field.DeclarationId.IsAssigned)
                        index[field.DeclarationId.Value] = new DeclarationSite(definition, MetadataCategory.Field, definition.Owner, definition.Namespace, true);
                }

                foreach (var relationship in definition.Entity.Relationships ?? [])
                {
                    if (relationship.DeclarationId.IsAssigned)
                        index[relationship.DeclarationId.Value] = new DeclarationSite(definition, MetadataCategory.Relationship, definition.Owner, definition.Namespace, true);
                }
            }
        }

        return index;
    }

    private static void ValidateDefinition(
        MetadataDefinitionSet set,
        MetadataDefinitionRecord definition,
        Dictionary<string, DeclarationSite> byId,
        HashSet<string> seenDefinitionIds,
        HashSet<string> seenEntities,
        IReadOnlyList<TrustedTargetDescriptor> descriptors,
        List<MetadataDiagnostic> diagnostics)
    {
        var scope = Scope(definition);
        if (!definition.Id.IsAssigned)
        {
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "id", "A metadata definition requires its stable identity.");
            return;
        }

        if (!seenDefinitionIds.Add(definition.Id.Value))
        {
            var code = definition.Category == MetadataCategory.Entity
                ? MetadataDiagnosticCode.DuplicateEntity
                : MetadataDiagnosticCode.InvalidCombination;
            Add(diagnostics, code, scope, "id", "The same definition identity appears twice in one set.");
        }

        if (!Enum.IsDefined(definition.Category))
            Add(diagnostics, MetadataDiagnosticCode.InvalidCategory, scope, "category", "The category is outside the approved sixteen names.");
        if (!definition.Owner.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.InvalidOwnership, scope, "owner", "The definition owner is missing or is not a plugin or application owner.");
        if (!definition.Namespace.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "namespace", "The definition namespace is required.");
        else if (!set.DeclaredNamespaces.Contains(definition.Namespace))
            Add(diagnostics, MetadataDiagnosticCode.InvalidReference, scope, "namespace", "The definition namespace is not in the set's declared namespace list.");
        if (!definition.SchemaVersion.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "schemaVersion", "The definition requires its own metadata schema version.");
        if (!definition.DefinitionVersion.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "definitionVersion", "The definition requires its own metadata definition version.");
        if (!string.IsNullOrEmpty(definition.ConnectionString) || !string.IsNullOrEmpty(definition.TenantDatabaseName))
            Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, "storage", "A metadata definition must not carry a connection string or a tenant database name.");

        ValidateScope(set, definition, diagnostics);
        ValidatePluginNamespace(definition, diagnostics);
        ValidateSchemaCompatibility(set, definition, diagnostics);
        ValidateCategoryPayload(definition, byId, seenEntities, diagnostics);
        ValidateLayers(definition, diagnostics);
        if (definition.Scope == MetadataScope.InstanceCustomization)
            ValidateCustomization(set, definition, descriptors, diagnostics);
    }

    private static void ValidateScope(MetadataDefinitionSet set, MetadataDefinitionRecord definition, List<MetadataDiagnostic> diagnostics)
    {
        var scope = Scope(definition);
        if (definition.Scope != set.Scope && definition.Scope != default)
            Add(diagnostics, MetadataDiagnosticCode.InvalidOwnership, scope, "scope", "The definition scope does not match the definition set.");

        if (definition.Scope == MetadataScope.PluginBase)
        {
            if (!definition.Owner.IsPlugin || (set.PluginSetOwner.IsAssigned && definition.Owner.Plugin != set.PluginSetOwner))
                Add(diagnostics, MetadataDiagnosticCode.InvalidOwnership, scope, "owner", "A plugin base definition owner must be the trusted plugin id.");
            if (definition.InstanceContext.IsAssigned)
                Add(diagnostics, MetadataDiagnosticCode.InvalidOwnership, scope, "instanceContext", "A plugin base definition does not take an instance owner.");
        }

        if (definition.Scope == MetadataScope.ApplicationContext)
        {
            if (!definition.Owner.IsApplication || (set.ApplicationSetOwner.IsAssigned && definition.Owner.Application != set.ApplicationSetOwner))
                Add(diagnostics, MetadataDiagnosticCode.InvalidOwnership, scope, "owner", "An application-owned definition owner must be the application id.");
            if (definition.Namespace.IsAssigned && set.DeclaredNamespaces.Count > 0 && definition.Owner.IsApplication && !set.DeclaredNamespaces.Contains(definition.Namespace))
                Add(diagnostics, MetadataDiagnosticCode.InvalidReference, scope, "namespace", "An application-owned definition must use a declared application namespace.");
        }

        if (definition.Scope == MetadataScope.InstanceCustomization)
        {
            if (!definition.InstanceContext.IsAssigned)
                Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "instanceContext", "An instance customization requires its application instance id.");
            else if (set.InstanceSetOwner.IsAssigned && definition.InstanceContext != set.InstanceSetOwner)
                Add(diagnostics, MetadataDiagnosticCode.InvalidOwnership, scope, "instanceContext", "The customization record's application instance id differs from the set.");
            if (definition.InstanceContext.IsAssigned && definition.Owner.IsAssigned && definition.Owner.Identity == "instance:" + definition.InstanceContext.Value)
                Add(diagnostics, MetadataDiagnosticCode.InvalidOwnership, scope, "owner", "An application instance id must not replace the target definition owner.");
        }
    }

    private static void ValidatePluginNamespace(MetadataDefinitionRecord definition, List<MetadataDiagnostic> diagnostics)
    {
        if (!definition.Owner.IsPlugin || !definition.Namespace.IsAssigned)
            return;

        var trusted = definition.Owner.Plugin;
        if (definition.OwningPlugin.IsAssigned && definition.OwningPlugin != trusted)
        {
            Add(diagnostics, MetadataDiagnosticCode.InvalidOwnership, Scope(definition), "owningPlugin", "The trusted plugin identity is the definition owner. A different plugin identity does not establish the namespace.");
        }

        var derived = PluginMetadataNamespace.Derive(trusted);
        if (definition.Namespace != derived)
        {
            Add(diagnostics, MetadataDiagnosticCode.InvalidReference, Scope(definition), "namespace", "A plugin-owned namespace must be derived from the definition owner's trusted plugin id.");
        }

        if (definition.BrowserSuppliedPlugin.IsAssigned)
        {
            Add(diagnostics, MetadataDiagnosticCode.InvalidOwnership, Scope(definition), "browserPlugin", "A browser-supplied plugin id is not a trusted namespace source.");
        }
    }

    private static void ValidateSchemaCompatibility(
        MetadataDefinitionSet set,
        MetadataDefinitionRecord definition,
        List<MetadataDiagnostic> diagnostics)
    {
        if (!definition.Owner.IsPlugin || !definition.SchemaVersion.IsAssigned)
            return;
        if (set.PluginSchemaCompatibility is null || !set.PluginSchemaCompatibility.Value.IsAssigned)
        {
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, Scope(definition), "schemaCompatibility", "A plugin-owned definition requires the owning plugin schema compatibility.");
            return;
        }

        if (!MetadataCompatibilityPolicy.SchemaIsSatisfied(set.PluginSchemaCompatibility.Value, definition.SchemaVersion))
            Add(diagnostics, MetadataDiagnosticCode.InvalidSchemaVersion, Scope(definition), "schemaVersion", "The metadata schema version is outside the owning plugin schema compatibility.");
    }

    private static void ValidateCategoryPayload(
        MetadataDefinitionRecord definition,
        Dictionary<string, DeclarationSite> byId,
        HashSet<string> seenEntities,
        List<MetadataDiagnostic> diagnostics)
    {
        var payloadCategory = definition.Category is MetadataCategory.Entity or MetadataCategory.Field or MetadataCategory.Relationship or MetadataCategory.Form or MetadataCategory.ListTable;
        var matchingPayload = definition.Category switch
        {
            MetadataCategory.Entity => definition.Entity is not null && definition.Field is null && definition.Relationship is null && definition.Form is null && definition.ListTable is null,
            MetadataCategory.Field => definition.Field is not null && definition.Entity is null && definition.Relationship is null && definition.Form is null && definition.ListTable is null,
            MetadataCategory.Relationship => definition.Relationship is not null && definition.Entity is null && definition.Field is null && definition.Form is null && definition.ListTable is null,
            MetadataCategory.Form => definition.Form is not null && definition.Entity is null && definition.Field is null && definition.Relationship is null && definition.ListTable is null,
            MetadataCategory.ListTable => definition.ListTable is not null && definition.Entity is null && definition.Field is null && definition.Relationship is null && definition.Form is null,
            _ => false
        };
        if (!Enum.IsDefined(definition.Category))
            return;
        if (definition.Scope == MetadataScope.InstanceCustomization)
        {
            if (HasPayload(definition))
                Add(diagnostics, MetadataDiagnosticCode.ProhibitedOverride, Scope(definition), "payload", "An instance customization must not replace an entity, field, or relationship payload.");
            return;
        }

        if (payloadCategory)
        {
            if (!matchingPayload)
                Add(diagnostics, MetadataDiagnosticCode.InvalidCategory, Scope(definition), "payload", "A metadata definition must carry exactly one payload matching its category.");
            if (!HasPayload(definition))
                Add(diagnostics, MetadataDiagnosticCode.MissingMember, Scope(definition), "payload", "Entity, field, and relationship definitions require a payload.");
        }
        else if (HasPayload(definition))
        {
            Add(diagnostics, MetadataDiagnosticCode.InvalidCategory, Scope(definition), "payload", "A deferred category declaration must not carry a payload target.");
        }

        if (definition.Entity is not null)
            ValidateEntity(definition, definition.Entity, byId, seenEntities, diagnostics);
        if (definition.Field is not null)
            ValidateField(definition, definition.Field, byId, "field", diagnostics);
        if (definition.Relationship is not null)
            ValidateRelationship(definition, definition.Relationship, byId, diagnostics);
        if (definition.Form is not null)
            ValidateForm(definition, definition.Form, byId, diagnostics);
        if (definition.ListTable is not null)
            ValidateListTable(definition, definition.ListTable, byId, diagnostics);

        if (definition.Owner.IsPlugin && definition.Entity is not null && definition.Entity.OwningPlugin.IsAssigned && definition.Entity.OwningPlugin != definition.Owner.Plugin)
        {
            Add(diagnostics, MetadataDiagnosticCode.InvalidOwnership, Scope(definition), "entity.owningPlugin", "A plugin must not publish an entity definition it does not own.");
        }
    }

    private static void ValidateEntity(
        MetadataDefinitionRecord definition,
        EntityPayload entity,
        Dictionary<string, DeclarationSite> byId,
        HashSet<string> seenEntities,
        List<MetadataDiagnostic> diagnostics)
    {
        var scope = Scope(definition);
        if (!entity.Id.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "entity.id", "An entity payload requires its entity id.");
        else if (definition.Namespace.IsAssigned && definition.Owner.IsAssigned)
        {
            var entityKey = definition.Owner.Identity + "|" + definition.Namespace.Value + "|" + entity.Id.Value;
            if (!seenEntities.Add(entityKey))
                Add(diagnostics, MetadataDiagnosticCode.DuplicateEntity, entityKey, "entity.id", "The same entity identity appears twice in one definition set.");
        }
        if (!entity.OwningPlugin.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "entity.owningPlugin", "An entity payload requires its owning plugin.");
        if (!entity.SchemaVersion.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "entity.schemaVersion", "An entity payload requires its schema version.");
        if (!entity.DefinitionVersion.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "entity.definitionVersion", "An entity payload requires its definition version.");
        RequireList(diagnostics, scope, "entity.fields", entity.Fields);
        RequireList(diagnostics, scope, "entity.relationships", entity.Relationships);
        RequireList(diagnostics, scope, "entity.lookups", entity.Lookups);
        RequireList(diagnostics, scope, "entity.validations", entity.Validations);
        RequireList(diagnostics, scope, "entity.calculations", entity.Calculations);
        RequireList(diagnostics, scope, "entity.permissions", entity.Permissions);
        RequireList(diagnostics, scope, "entity.presentation", entity.PresentationDeclarations);

        var fieldIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in entity.Fields ?? [])
        {
            if (field.Id.IsAssigned && !fieldIds.Add(field.Id.Value))
                Add(diagnostics, MetadataDiagnosticCode.DuplicateField, scope, "entity.fields." + field.Id.Value, "The same field identifier appears twice on one entity.");
            ValidateField(definition, field, byId, "entity.fields." + FieldScope(field), diagnostics);
        }

        var relationshipIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var relationship in entity.Relationships ?? [])
        {
            if (relationship.Id.IsAssigned && !relationshipIds.Add(relationship.Id.Value))
                Add(diagnostics, MetadataDiagnosticCode.DuplicateRelationship, scope, "entity.relationships." + relationship.Id.Value, "The same relationship identifier appears twice in one owning entity.");
            ValidateRelationship(definition, relationship, byId, diagnostics);
        }

        foreach (var reference in entity.Lookups ?? [])
            ValidateReference(definition, reference, byId, "entity.lookups", payloadRequired: false, diagnostics);
        foreach (var reference in entity.Validations ?? [])
            ValidateReference(definition, reference, byId, "entity.validations", payloadRequired: false, diagnostics);
        foreach (var reference in entity.Calculations ?? [])
            ValidateReference(definition, reference, byId, "entity.calculations", payloadRequired: false, diagnostics);
        foreach (var reference in entity.Permissions ?? [])
            ValidateReference(definition, reference, byId, "entity.permissions", payloadRequired: false, diagnostics);
        if (entity.Workflow is not null)
            ValidateReference(definition, entity.Workflow, byId, "entity.workflow", payloadRequired: false, diagnostics);
        EntityFormPresentationValidator.Validate(entity.FormPresentation, scope, diagnostics);
    }

    private static void ValidateField(
        MetadataDefinitionRecord definition,
        FieldPayload field,
        Dictionary<string, DeclarationSite> byId,
        string path,
        List<MetadataDiagnostic> diagnostics)
    {
        var scope = Scope(definition);
        if (!field.Id.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, path + ".id", "A field payload requires its field id.");
        if (!field.DeclarationId.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, path + ".declarationId", "A field payload requires its declaration identity.");
        if (string.IsNullOrWhiteSpace(field.DisplayLabel))
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, path + ".displayLabel", "A field payload requires a display label, and the label is not the field identity.");
        if (!Enum.IsDefined(field.DataType))
            Add(diagnostics, MetadataDiagnosticCode.InvalidCategory, scope, path + ".dataType", "The field data type is outside the closed catalog.");
        if (field.Calculated && field.ReadOnly)
            Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, path + ".calculated", "A calculated field marked read-only is invalid.");
        if (field.Financial && field.DataType is MetadataFieldType.Float or MetadataFieldType.Double)
            Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, path + ".financial", "Float and Double are prohibited for currency and financial amounts.");
        if (field.DataType is MetadataFieldType.Decimal or MetadataFieldType.Float or MetadataFieldType.Double)
        {
            if (field.Numeric is null)
                Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, path + ".numeric", "A numeric field requires the canonical declaration populated from the approved defaults.");
            else if (field.Numeric.Value.Type != field.DataType)
                Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, path + ".numeric", "The numeric declaration type must match the field type.");
        }
        if (field.DataType == MetadataFieldType.Spatial && field.Spatial is null)
            Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, path + ".spatial", "A Spatial field requires geometry type, SRID, dimensionality, axis order, and validity policy.");
        if (field.Lookup is not null)
            ValidateReference(definition, field.Lookup, byId, path + ".lookup", payloadRequired: false, diagnostics);
        if (field.RelationshipAssociation is not null)
            ValidateReference(definition, field.RelationshipAssociation, byId, path + ".relationship", payloadRequired: true, diagnostics);
        foreach (var reference in field.ValidationReferences)
            ValidateReference(definition, reference, byId, path + ".validation", payloadRequired: false, diagnostics);
        foreach (var reference in field.CalculationReferences)
            ValidateReference(definition, reference, byId, path + ".calculation", payloadRequired: false, diagnostics);
        foreach (var reference in field.PermissionReferences)
            ValidateReference(definition, reference, byId, path + ".permission", payloadRequired: false, diagnostics);
    }

    private static void ValidateRelationship(
        MetadataDefinitionRecord definition,
        RelationshipPayload relationship,
        Dictionary<string, DeclarationSite> byId,
        List<MetadataDiagnostic> diagnostics)
    {
        var scope = Scope(definition);
        var path = "relationship." + (relationship.Id.IsAssigned ? relationship.Id.Value : "missing");
        if (!relationship.Id.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, path + ".id", "A relationship payload requires its relationship id.");
        if (!relationship.DeclarationId.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, path + ".declarationId", "A relationship payload requires its declaration identity.");
        if (!Enum.IsDefined(relationship.Cardinality) || !Enum.IsDefined(relationship.Ownership))
            Add(diagnostics, MetadataDiagnosticCode.InvalidRelationship, scope, path + ".cardinality", "Cardinality and ownership must use the approved enumerations.");
        if (!Enum.IsDefined(relationship.OnDelete) || !Enum.IsDefined(relationship.OnUpdate))
            Add(diagnostics, MetadataDiagnosticCode.InvalidRelationship, scope, path + ".action", "Delete and update actions must use the approved enumerations.");
        if (relationship.ParentChild && (relationship.Ownership == RelationshipOwnership.None || relationship.Cardinality is RelationshipCardinality.OneToOne or RelationshipCardinality.ManyToMany || !Enum.IsDefined(relationship.Cardinality)))
            Add(diagnostics, MetadataDiagnosticCode.InvalidRelationship, scope, path + ".parentChild", "Parent/child is valid only when ownership is not None and cardinality is OneToMany or ManyToOne.");

        ValidateEndpoint(definition, relationship.SourceEntity, byId, path + ".sourceEntity", MetadataCategory.Entity, diagnostics);
        ValidateEndpoint(definition, relationship.SourceField, byId, path + ".sourceField", MetadataCategory.Field, diagnostics);
        ValidateEndpoint(definition, relationship.TargetEntity, byId, path + ".targetEntity", MetadataCategory.Entity, diagnostics);
        ValidateEndpoint(definition, relationship.TargetField, byId, path + ".targetField", MetadataCategory.Field, diagnostics);
        if (relationship.OnDelete == RelationshipReferentialAction.SetNull || relationship.OnUpdate == RelationshipReferentialAction.SetNull)
            ValidateSetNull(definition, relationship, byId, path, diagnostics);
    }

    private static void ValidateEndpoint(
        MetadataDefinitionRecord definition,
        MetadataReference? reference,
        Dictionary<string, DeclarationSite> byId,
        string path,
        MetadataCategory expected,
        List<MetadataDiagnostic> diagnostics)
    {
        if (reference is null)
        {
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, Scope(definition), path, "A relationship endpoint requires a payload reference.");
            return;
        }

        if (reference.ExpectedCategory != expected)
            Add(diagnostics, MetadataDiagnosticCode.InvalidRelationship, Scope(definition), path, "The relationship endpoint category does not match its role.");
        ValidateReference(definition, reference, byId, path, payloadRequired: true, diagnostics);
    }

    private static void ValidateSetNull(
        MetadataDefinitionRecord definition,
        RelationshipPayload relationship,
        Dictionary<string, DeclarationSite> byId,
        string path,
        List<MetadataDiagnostic> diagnostics)
    {
        foreach (var fieldReference in new[] { relationship.SourceField, relationship.TargetField })
        {
            if (fieldReference is null || !fieldReference.DeclarationId.IsAssigned)
                continue;
            if (!byId.TryGetValue(fieldReference.DeclarationId.Value, out var site))
                continue;
            var field = FindField(site.Definition, fieldReference.DeclarationId);
            if (field is not null && !field.Nullable)
            {
                Add(diagnostics, MetadataDiagnosticCode.InvalidRelationship, Scope(definition), path + ".setNull", "SetNull is invalid when the affected field cannot be nullable.");
                return;
            }
        }
    }

    private static void ValidateReference(
        MetadataDefinitionRecord definition,
        MetadataReference reference,
        Dictionary<string, DeclarationSite> byId,
        string path,
        bool payloadRequired,
        List<MetadataDiagnostic> diagnostics)
    {
        var scope = Scope(definition);
        if (!reference.DeclarationId.IsAssigned)
        {
            Add(diagnostics, MetadataDiagnosticCode.UnresolvedReference, scope, path, "The referenced declaration identity is absent from the set.");
            return;
        }

        if (definition.Owner.IsPlugin && reference.Owner.IsPlugin && reference.Owner.Plugin != definition.Owner.Plugin)
        {
            Add(diagnostics, MetadataDiagnosticCode.InvalidReference, scope, path, "A cross-plugin entity, field, or relationship reference is rejected.");
            return;
        }

        if (!byId.TryGetValue(reference.DeclarationId.Value, out var site))
        {
            Add(diagnostics, MetadataDiagnosticCode.UnresolvedReference, scope, path, "The referenced declaration identity is absent from the set.");
            return;
        }

        if (site.Category != reference.ExpectedCategory)
            Add(diagnostics, MetadataDiagnosticCode.InvalidCategory, scope, path, "The referenced declaration category is not the expected category.");
        if (site.Owner.IsAssigned && reference.Owner.IsAssigned && site.Owner != reference.Owner)
            Add(diagnostics, MetadataDiagnosticCode.InvalidOwnership, scope, path, "The referenced definition owner does not match the reference.");
        if (site.Namespace.IsAssigned && reference.Namespace.IsAssigned && site.Namespace != reference.Namespace)
            Add(diagnostics, MetadataDiagnosticCode.InvalidReference, scope, path, "The referenced definition namespace does not match the reference.");
        if (payloadRequired && !site.HasPayload)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, path, "The reference requires a payload target and the declaration has none.");
        if (!payloadRequired && site.Category is MetadataCategory.Lookup or MetadataCategory.Validation or MetadataCategory.Calculation or MetadataCategory.Permission or MetadataCategory.Workflow && site.HasPayload)
            Add(diagnostics, MetadataDiagnosticCode.InvalidCategory, scope, path, "A deferred declaration is not a payload target.");
    }

    private static void ValidateForm(
        MetadataDefinitionRecord definition,
        FormPayload form,
        Dictionary<string, DeclarationSite> byId,
        List<MetadataDiagnostic> diagnostics)
    {
        var scope = Scope(definition);
        if (form.SchemaVersion != FormPayload.SupportedSchemaVersion)
            Add(diagnostics, MetadataDiagnosticCode.UnsupportedSchema, scope, "form.schemaVersion", "Form schema version 1 is the supported version.");
        DeclarationSite? entitySite = null;
        if (form.Entity is null)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "form.entity", "A form definition requires its owning entity reference.");
        else
        {
            ValidateReference(definition, form.Entity, byId, "form.entity", payloadRequired: true, diagnostics);
            byId.TryGetValue(form.Entity.DeclarationId.Value ?? "", out entitySite);
        }
        RequireList(diagnostics, scope, "form.sections", form.Sections);
        var sectionIds = new HashSet<string>(StringComparer.Ordinal);
        var allFieldIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var section in form.Sections ?? [])
        {
            if (string.IsNullOrWhiteSpace(section.Id) || !sectionIds.Add(section.Id))
                Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, "form.sections.id", "Form section ids must be non-empty and unique.");
            if (string.IsNullOrWhiteSpace(section.Label))
                Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "form.sections.label", "A form section requires a label.");
            if (section.Order < 0)
                Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, "form.sections.order", "Form section order cannot be negative.");
            RequireList(diagnostics, scope, "form.sections." + section.Id + ".fields", section.Fields);
            foreach (var field in section.Fields ?? [])
            {
                var fieldId = field.DeclarationId.Value ?? "";
                if (!allFieldIds.Add(fieldId))
                    Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, "form.sections." + section.Id + ".fields", "A field can appear only once across a form definition.");
                ValidateReference(definition, field, byId, "form.sections." + section.Id + ".fields", payloadRequired: true, diagnostics);
                if (field.ExpectedCategory != MetadataCategory.Field)
                    Add(diagnostics, MetadataDiagnosticCode.InvalidCategory, scope, "form.sections." + section.Id + ".fields", "Form section entries must reference field declarations.");
                if (entitySite is not null && byId.TryGetValue(fieldId, out var fieldSite) && fieldSite.Definition.Id != entitySite.Definition.Id)
                    Add(diagnostics, MetadataDiagnosticCode.InvalidReference, scope, "form.sections." + section.Id + ".fields", "A form section field must belong to the form's referenced entity.");
            }
        }
    }

    private static void ValidateListTable(
        MetadataDefinitionRecord definition,
        ListTablePayload list,
        Dictionary<string, DeclarationSite> byId,
        List<MetadataDiagnostic> diagnostics)
    {
        var scope = Scope(definition);
        if (list.SchemaVersion != ListTablePayload.SupportedSchemaVersion)
            Add(diagnostics, MetadataDiagnosticCode.UnsupportedSchema, scope, "listTable.schemaVersion", "List table schema version 1 is the supported version.");
        DeclarationSite? entitySite = null;
        if (list.Entity is null)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "listTable.entity", "A list table definition requires its owning entity reference.");
        else
        {
            ValidateReference(definition, list.Entity, byId, "listTable.entity", payloadRequired: true, diagnostics);
            byId.TryGetValue(list.Entity.DeclarationId.Value ?? "", out entitySite);
        }
        RequireList(diagnostics, scope, "listTable.columns", list.Columns);
        if (list.PageSize is < 1 or > 200)
            Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, "listTable.pageSize", "Page size must be from 1 through 200.");
        if (list.DefaultDirection is not ("asc" or "desc"))
            Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, "listTable.defaultDirection", "Default direction must be asc or desc.");

        var columns = new Dictionary<string, ListColumnDeclaration>(StringComparer.Ordinal);
        foreach (var column in list.Columns ?? [])
        {
            if (column.Field is null)
            {
                Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "listTable.columns.field", "A list column requires a field reference.");
                continue;
            }
            var id = column.Field.DeclarationId.Value ?? "";
            if (id.Length == 0 || !columns.TryAdd(id, column))
                Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, "listTable.columns.field", "List column field references must be assigned and unique.");
            if (column.Order < 0)
                Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, "listTable.columns.order", "List column order cannot be negative.");
            ValidateReference(definition, column.Field, byId, "listTable.columns.field", payloadRequired: true, diagnostics);
            if (column.Field.ExpectedCategory != MetadataCategory.Field)
                Add(diagnostics, MetadataDiagnosticCode.InvalidCategory, scope, "listTable.columns.field", "List columns must reference field declarations.");
            if (entitySite is not null && byId.TryGetValue(id, out var fieldSite) && fieldSite.Definition.Id != entitySite.Definition.Id)
                Add(diagnostics, MetadataDiagnosticCode.InvalidReference, scope, "listTable.columns.field", "A list column field must belong to the list's referenced entity.");
        }

        void ValidateFieldReference(MetadataReference? reference, string path)
        {
            if (reference is null)
                return;
            ValidateReference(definition, reference, byId, path, payloadRequired: true, diagnostics);
            if (reference.ExpectedCategory != MetadataCategory.Field)
                Add(diagnostics, MetadataDiagnosticCode.InvalidCategory, scope, path, "List table field settings must reference field declarations.");
            if (entitySite is not null && byId.TryGetValue(reference.DeclarationId.Value ?? "", out var fieldSite) && fieldSite.Definition.Id != entitySite.Definition.Id)
                Add(diagnostics, MetadataDiagnosticCode.InvalidReference, scope, path, "A list table field setting must belong to the list's referenced entity.");
        }

        ValidateFieldReference(list.DefaultSortField, "listTable.defaultSortField");
        ValidateFieldReference(list.PrimaryField, "listTable.primaryField");
        ValidateFieldReference(list.MobileValue, "listTable.mobileValue");
        foreach (var reference in list.AvailableColumns ?? [])
            ValidateFieldReference(reference, "listTable.availableColumns");
        foreach (var reference in list.MobileSecondary ?? [])
            ValidateFieldReference(reference, "listTable.mobileSecondary");
        foreach (var reference in list.MobileStatus ?? [])
            ValidateFieldReference(reference, "listTable.mobileStatus");
        foreach (var reference in list.Groupable ?? [])
            ValidateFieldReference(reference, "listTable.groupable");

        if (list.DefaultSortField is not null)
        {
            if (!columns.TryGetValue(list.DefaultSortField.DeclarationId.Value ?? "", out var sortColumn))
                Add(diagnostics, MetadataDiagnosticCode.InvalidReference, scope, "listTable.defaultSortField", "Default sort field must be one of the declared list columns.");
            else if (!sortColumn.Sortable)
                Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, "listTable.defaultSortField", "Default sort field must be a sortable list column.");
        }
    }

    private static void ValidateLayers(MetadataDefinitionRecord definition, List<MetadataDiagnostic> diagnostics)
    {
        foreach (var record in definition.LayerRecords)
        {
            if (!Enum.IsDefined(record.Layer))
            {
                Add(diagnostics, MetadataDiagnosticCode.InvalidCategory, Scope(definition), "layer", "The metadata layer is not one of the four approved layers.");
                continue;
            }

            if (record.Layer == MetadataLayer.PluginBase)
                continue;
            if (!MetadataLayerRules.OverrideIsAllowed(record.Layer, record.PropertyName))
            {
                Add(diagnostics, MetadataDiagnosticCode.ProhibitedOverride, Scope(definition), "layer." + record.PropertyName, "A higher layer must not change a protected metadata property.");
            }
        }
    }

    private static void ValidateCustomization(
        MetadataDefinitionSet set,
        MetadataDefinitionRecord definition,
        IReadOnlyList<TrustedTargetDescriptor> descriptors,
        List<MetadataDiagnostic> diagnostics)
    {
        var scope = Scope(definition);
        if (!definition.CustomizationTarget.IsAssigned)
        {
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "customizationTarget", "An instance customization requires its composite target identity.");
            return;
        }

        if (!definition.ExpectedTargetVersions.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "expectedTargetVersions", "An instance customization requires the expected target schema and definition versions.");
        if (!definition.InstanceMetadataVersion.IsAssigned && !set.InstanceMetadataVersion.IsAssigned)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "instanceMetadataVersion", "Instance metadata version is the instance-context version, not the customization's own version.");
        var target = definition.CustomizationTarget;
        var candidates = descriptors
            .Where(item => item.DefinitionId.IsAssigned && item.DefinitionId == target.DefinitionId)
            .OrderBy(item => item.TargetIdentity.Identity, StringComparer.Ordinal)
            .ToArray();
        if (candidates.Length == 0)
        {
            Add(diagnostics, MetadataDiagnosticCode.UnresolvedReference, scope, "trustedDescriptor", "The trusted-input parameter has no descriptor for the customization target.");
            return;
        }

        var exact = candidates.FirstOrDefault(item => item.Owner == target.Owner && item.Namespace == target.Namespace);
        if (exact is not null)
        {
            CompareDescriptorAttributes(definition, exact, diagnostics);
            return;
        }

        var sameOwner = candidates.FirstOrDefault(item => item.Owner == target.Owner);
        var sameNamespace = candidates.FirstOrDefault(item => item.Namespace == target.Namespace);
        TrustedTargetDescriptor selected;
        if (sameOwner is not null)
        {
            Add(diagnostics, MetadataDiagnosticCode.InvalidReference, scope, "target.namespace", "The target namespace differs from the trusted descriptor.");
            selected = sameOwner;
        }
        else if (sameNamespace is not null)
        {
            Add(diagnostics, MetadataDiagnosticCode.InvalidOwnership, scope, "target.owner", "The target owner differs from the trusted descriptor.");
            selected = sameNamespace;
        }
        else
        {
            Add(diagnostics, MetadataDiagnosticCode.InvalidOwnership, scope, "target.owner", "The target owner differs from the trusted descriptor.");
            Add(diagnostics, MetadataDiagnosticCode.InvalidReference, scope, "target.namespace", "The target namespace differs from the trusted descriptor.");
            selected = candidates[0];
        }

        CompareDescriptorAttributes(definition, selected, diagnostics);
    }

    private static void CompareDescriptorAttributes(
        MetadataDefinitionRecord definition,
        TrustedTargetDescriptor descriptor,
        List<MetadataDiagnostic> diagnostics)
    {
        var scope = Scope(definition);
        if (!Enum.IsDefined(definition.TargetCategory))
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, "target.category", "An instance customization requires the target category attribute.");
        else if (descriptor.Category != definition.TargetCategory)
            Add(diagnostics, MetadataDiagnosticCode.InvalidCategory, scope, "target.category", "The target category differs from the trusted descriptor.");
        if (definition.ExpectedTargetVersions.IsAssigned && descriptor.ActualSchemaVersion.IsAssigned && !descriptor.ActualSchemaVersion.Equals(definition.ExpectedTargetVersions.ExpectedSchemaVersion))
            Add(diagnostics, MetadataDiagnosticCode.InvalidSchemaVersion, scope, "target.schemaVersion", "The expected target schema version differs from the actual schema version.");
        if (definition.ExpectedTargetVersions.IsAssigned && descriptor.ActualDefinitionVersion.IsAssigned && !MetadataCompatibilityPolicy.ExactTargetDefinitionVersionMatches(definition.ExpectedTargetVersions.ExpectedDefinitionVersion, descriptor.ActualDefinitionVersion))
            Add(diagnostics, MetadataDiagnosticCode.InvalidReference, scope, "target.definitionVersion", "The expected target definition version differs from the actual definition version.");
        if (definition.Owner.IsAssigned && descriptor.Owner.IsAssigned && definition.Owner != descriptor.Owner)
            Add(diagnostics, MetadataDiagnosticCode.InvalidOwnership, scope, "ownershipReference", "The customization ownership reference must remain the target owner.");
    }

    private static FieldPayload? FindField(MetadataDefinitionRecord definition, MetadataDefinitionId id)
    {
        if (definition.Field is not null && definition.Field.DeclarationId == id)
            return definition.Field;
        return definition.Entity?.Fields?.FirstOrDefault(field => field.DeclarationId == id);
    }

    private static bool HasPayload(MetadataDefinitionRecord definition) =>
        definition.Entity is not null || definition.Field is not null || definition.Relationship is not null || definition.Form is not null || definition.ListTable is not null;

    private static void RequireList<T>(List<MetadataDiagnostic> diagnostics, string scope, string path, IReadOnlyList<T>? values)
    {
        if (values is null)
            Add(diagnostics, MetadataDiagnosticCode.MissingMember, scope, path, "A required member is missing.");
    }

    private static string Scope(MetadataDefinitionRecord definition) =>
        definition.Id.IsAssigned ? definition.Id.Value : "definition";

    private static string FieldScope(FieldPayload field) =>
        field.Id.IsAssigned ? field.Id.Value : "field";

    private static void Add(
        List<MetadataDiagnostic> diagnostics,
        MetadataDiagnosticCode code,
        string scope,
        string path,
        string message) =>
        diagnostics.Add(new MetadataDiagnostic(code, scope, path, message));

    private sealed record DeclarationSite(
        MetadataDefinitionRecord Definition,
        MetadataCategory Category,
        DefinitionOwner Owner,
        MetadataNamespace Namespace,
        bool HasPayload);
}
