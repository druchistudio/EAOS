using ApplicationId = EAOS.Contracts.Identity.ApplicationId;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;
using EAOS.Contracts.Plugins;
using EAOS.Metadata;
using EAOS.PluginPlatform.Registration;

namespace EAOS.Host.PlatformAuthoring;

public sealed partial class PlatformAuthoringService
{
    public PluginMetadataOutcome ListPluginRelationships(string? pluginId)
    {
        var owner = ResolveMetadataOwner(pluginId);
        if (owner is null)
            return PluginMetadataOutcome.NotFound("PLUGIN_NOT_FOUND");
        var definitions = ListPluginDefinitions(owner.Value.PluginId)
            .Where(item => item.Category == MetadataCategory.Relationship)
            .ToArray();
        return PluginMetadataOutcome.Opened(definitions);
    }

    public PluginMetadataOutcome ListPluginForms(string? pluginId)
    {
        var owner = ResolveMetadataOwner(pluginId);
        if (owner is null)
            return PluginMetadataOutcome.NotFound("PLUGIN_NOT_FOUND");
        var definitions = ListPluginDefinitions(owner.Value.PluginId)
            .Where(item => item.Category == MetadataCategory.Form)
            .ToArray();
        return PluginMetadataOutcome.Opened(definitions);
    }

    public PluginMetadataOutcome ListPluginLists(string? pluginId)
    {
        var owner = ResolveMetadataOwner(pluginId);
        if (owner is null)
            return PluginMetadataOutcome.NotFound("PLUGIN_NOT_FOUND");
        var definitions = ListPluginDefinitions(owner.Value.PluginId)
            .Where(item => item.Category == MetadataCategory.ListTable)
            .ToArray();
        return PluginMetadataOutcome.Opened(definitions);
    }

    public PluginMetadataOutcome SavePluginForm(string? pluginId, SaveFormMetadataRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var diagnostics = new List<AuthoringDiagnostic>();
        var definitionId = ParseId(request.DefinitionId, "definitionId", "Metadata definition id", MetadataDefinitionId.Parse, diagnostics);
        var entityId = ParseId(request.EntityId, "entityId", "Entity id", EntityId.Parse, diagnostics);
        var schema = ParseVersion(request.SchemaVersion, "schemaVersion", "Metadata schema version", MetadataSchemaVersion.Parse, diagnostics);
        var version = ParseVersion(request.DefinitionVersion, "definitionVersion", "Metadata definition version", MetadataDefinitionVersion.Parse, diagnostics);
        if (request.Sections is null || request.Sections.Count == 0)
            diagnostics.Add(Diagnostic("MissingMember", "form", "sections", "A form requires at least one section."));
        if (diagnostics.Count > 0 || definitionId is null || entityId is null || schema is null || version is null)
            return PluginMetadataOutcome.Rejected(diagnostics);

        var owner = ResolveMetadataOwner(pluginId);
        if (owner is null)
            return PluginMetadataOutcome.NotFound("PLUGIN_NOT_FOUND");
        var current = ListPluginDefinitions(owner.Value.PluginId).ToList();
        var entity = current.SingleOrDefault(item => item.Category == MetadataCategory.Entity && item.Entity?.Id == entityId.Value);
        if (entity?.Entity is null)
            return PluginMetadataOutcome.NotFound("ENTITY_NOT_FOUND");

        var sections = new List<FormSectionDeclaration>();
        for (var i = 0; i < request.Sections!.Count; i++)
        {
            var section = request.Sections[i];
            var path = "sections[" + i + "]";
            if (string.IsNullOrWhiteSpace(section.Id) || string.IsNullOrWhiteSpace(section.Label) || Unsafe(section.Label))
            {
                diagnostics.Add(Diagnostic("MissingMember", "form", path, "Each section requires a safe id and label."));
                continue;
            }
            var fields = ResolveFieldReferences(entity, section.FieldIds, path + ".fieldIds", diagnostics);
            sections.Add(new FormSectionDeclaration
            {
                Id = section.Id.Trim(),
                Label = section.Label.Trim(),
                Tab = string.IsNullOrWhiteSpace(section.Tab) ? null : section.Tab.Trim(),
                Order = section.Order,
                Fields = fields,
                ActionIds = section.ActionIds?.Select(value => value?.Trim() ?? "").ToArray() ?? []
            });
        }
        if (diagnostics.Count > 0)
            return PluginMetadataOutcome.Rejected(diagnostics);

        var record = new MetadataDefinitionRecord
        {
            Id = definitionId.Value,
            Owner = entity.Owner,
            Scope = MetadataScope.PluginBase,
            Namespace = entity.Namespace,
            OwningPlugin = owner.Value.Plugin,
            SchemaVersion = schema.Value,
            DefinitionVersion = version.Value,
            Category = MetadataCategory.Form,
            Form = new FormPayload
            {
                Entity = EntityReference(entity),
                Sections = sections
            }
        };
        return ValidateAndSaveLayout(owner.Value, current, record, entity);
    }

    public PluginMetadataOutcome SavePluginListTable(string? pluginId, SaveListTableMetadataRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var diagnostics = new List<AuthoringDiagnostic>();
        var definitionId = ParseId(request.DefinitionId, "definitionId", "Metadata definition id", MetadataDefinitionId.Parse, diagnostics);
        var entityId = ParseId(request.EntityId, "entityId", "Entity id", EntityId.Parse, diagnostics);
        var schema = ParseVersion(request.SchemaVersion, "schemaVersion", "Metadata schema version", MetadataSchemaVersion.Parse, diagnostics);
        var version = ParseVersion(request.DefinitionVersion, "definitionVersion", "Metadata definition version", MetadataDefinitionVersion.Parse, diagnostics);
        if (request.Columns is null || request.Columns.Count == 0)
            diagnostics.Add(Diagnostic("MissingMember", "listTable", "columns", "A list table requires at least one column."));
        if (diagnostics.Count > 0 || definitionId is null || entityId is null || schema is null || version is null)
            return PluginMetadataOutcome.Rejected(diagnostics);

        var owner = ResolveMetadataOwner(pluginId);
        if (owner is null)
            return PluginMetadataOutcome.NotFound("PLUGIN_NOT_FOUND");
        var current = ListPluginDefinitions(owner.Value.PluginId).ToList();
        var entity = current.SingleOrDefault(item => item.Category == MetadataCategory.Entity && item.Entity?.Id == entityId.Value);
        if (entity?.Entity is null)
            return PluginMetadataOutcome.NotFound("ENTITY_NOT_FOUND");

        var columns = new List<ListColumnDeclaration>();
        for (var i = 0; i < request.Columns!.Count; i++)
        {
            var column = request.Columns[i];
            var field = ResolveFieldReference(entity, column.FieldId, "columns[" + i + "].fieldId", diagnostics);
            if (field is not null)
                columns.Add(new ListColumnDeclaration { Field = field, Order = column.Order, Searchable = column.Searchable, Sortable = column.Sortable, Filterable = column.Filterable });
        }
        MetadataReference? Optional(string? value, string path) => string.IsNullOrWhiteSpace(value) ? null : ResolveFieldReference(entity, value, path, diagnostics);
        var available = ResolveFieldReferences(entity, request.AvailableColumnFieldIds, "availableColumnFieldIds", diagnostics);
        var secondary = ResolveFieldReferences(entity, request.MobileSecondaryFieldIds, "mobileSecondaryFieldIds", diagnostics);
        var status = ResolveFieldReferences(entity, request.MobileStatusFieldIds, "mobileStatusFieldIds", diagnostics);
        var groupable = ResolveFieldReferences(entity, request.GroupableFieldIds, "groupableFieldIds", diagnostics);
        var sort = Optional(request.DefaultSortFieldId, "defaultSortFieldId");
        var primary = Optional(request.PrimaryFieldId, "primaryFieldId");
        var mobileValue = Optional(request.MobileValueFieldId, "mobileValueFieldId");
        if (diagnostics.Count > 0)
            return PluginMetadataOutcome.Rejected(diagnostics);

        var record = new MetadataDefinitionRecord
        {
            Id = definitionId.Value,
            Owner = entity.Owner,
            Scope = MetadataScope.PluginBase,
            Namespace = entity.Namespace,
            OwningPlugin = owner.Value.Plugin,
            SchemaVersion = schema.Value,
            DefinitionVersion = version.Value,
            Category = MetadataCategory.ListTable,
            ListTable = new ListTablePayload
            {
                Entity = EntityReference(entity),
                Columns = columns,
                AvailableColumns = available,
                DefaultSortField = sort,
                DefaultDirection = request.DefaultDirection,
                PrimaryField = primary,
                MobileSecondary = secondary,
                MobileStatus = status,
                MobileValue = mobileValue,
                Groupable = groupable,
                Search = request.Search,
                Filter = request.Filter,
                PageSize = request.PageSize,
                RowActions = request.RowActions ?? [],
                BulkActions = request.BulkActions ?? [],
                AllowCreate = request.AllowCreate,
                AllowView = request.AllowView,
                AllowEdit = request.AllowEdit,
                AllowDelete = request.AllowDelete,
                AllowClone = request.AllowClone,
                DeletePermission = request.DeletePermission
            }
        };
        return ValidateAndSaveLayout(owner.Value, current, record, entity);
    }

    private (PluginId Plugin, string PluginId)? ResolveMetadataOwner(string? pluginId)
    {
        if (string.IsNullOrWhiteSpace(pluginId))
            return null;
        try
        {
            var trusted = PluginId.Parse(pluginId.Trim());
            return FindPlugin(trusted.Value) is null ? null : (trusted, trusted.Value);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static MetadataReference EntityReference(MetadataDefinitionRecord entity) => new()
    {
        DeclarationId = entity.Id,
        ExpectedCategory = MetadataCategory.Entity,
        Owner = entity.Owner,
        Namespace = entity.Namespace,
        RequiresPayload = true
    };

    private static MetadataReference? ResolveFieldReference(
        MetadataDefinitionRecord entity,
        string? fieldId,
        string path,
        List<AuthoringDiagnostic> diagnostics)
    {
        if (string.IsNullOrWhiteSpace(fieldId))
        {
            diagnostics.Add(Diagnostic("MissingMember", "metadata", path, "A field id is required."));
            return null;
        }
        FieldId parsed;
        try
        {
            parsed = FieldId.Parse(fieldId.Trim());
        }
        catch (ArgumentException)
        {
            diagnostics.Add(Diagnostic("InvalidIdentifier", "metadata", path, "The field id is not a valid field identifier."));
            return null;
        }
        var field = (entity.Entity?.Fields ?? []).SingleOrDefault(item => item.Id == parsed);
        if (field is null)
        {
            diagnostics.Add(Diagnostic("UnresolvedReference", "metadata", path, "The field id does not belong to the referenced entity."));
            return null;
        }
        return new MetadataReference
        {
            DeclarationId = field.DeclarationId,
            ExpectedCategory = MetadataCategory.Field,
            Owner = entity.Owner,
            Namespace = entity.Namespace,
            RequiresPayload = true
        };
    }

    private static IReadOnlyList<MetadataReference> ResolveFieldReferences(
        MetadataDefinitionRecord entity,
        IReadOnlyList<string>? fieldIds,
        string path,
        List<AuthoringDiagnostic> diagnostics)
    {
        var references = new List<MetadataReference>();
        if (fieldIds is null)
            return references;
        for (var i = 0; i < fieldIds.Count; i++)
        {
            var reference = ResolveFieldReference(entity, fieldIds[i], path + "[" + i + "]", diagnostics);
            if (reference is not null)
                references.Add(reference);
        }
        return references;
    }

    public PluginMetadataOutcome SavePluginRelationship(string? pluginId, SaveRelationshipMetadataRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var diagnostics = new List<AuthoringDiagnostic>();
        var definitionId = ParseId(request.DefinitionId, "definitionId", "Metadata definition id", MetadataDefinitionId.Parse, diagnostics);
        var relationshipId = ParseId(request.RelationshipId, "relationshipId", "Relationship id", RelationshipId.Parse, diagnostics);
        var sourceEntityId = ParseId(request.SourceEntityId, "sourceEntityId", "Source entity id", EntityId.Parse, diagnostics);
        var targetEntityId = ParseId(request.TargetEntityId, "targetEntityId", "Target entity id", EntityId.Parse, diagnostics);
        var schema = ParseVersion(request.SchemaVersion, "schemaVersion", "Metadata schema version", MetadataSchemaVersion.Parse, diagnostics);
        var version = ParseVersion(request.DefinitionVersion, "definitionVersion", "Metadata definition version", MetadataDefinitionVersion.Parse, diagnostics);

        RelationshipCardinality cardinality = default;
        RelationshipOwnership ownership = default;
        RelationshipReferentialAction onDelete = default;
        RelationshipReferentialAction onUpdate = default;
        if (!Enum.TryParse(request.Cardinality, out cardinality) || !Enum.IsDefined(cardinality))
            diagnostics.Add(Diagnostic("InvalidRelationship", "relationship", "cardinality", "Cardinality must be OneToOne, OneToMany, ManyToOne, or ManyToMany."));
        if (!Enum.TryParse(request.Ownership, out ownership) || !Enum.IsDefined(ownership))
            diagnostics.Add(Diagnostic("InvalidRelationship", "relationship", "ownership", "Ownership must be SourceOwnsTarget, TargetOwnsSource, or None."));
        if (!Enum.TryParse(request.OnDelete, out onDelete) || !Enum.IsDefined(onDelete))
            diagnostics.Add(Diagnostic("InvalidRelationship", "relationship", "onDelete", "OnDelete must be Restrict, Cascade, SetNull, or NoAction."));
        if (!Enum.TryParse(request.OnUpdate, out onUpdate) || !Enum.IsDefined(onUpdate))
            diagnostics.Add(Diagnostic("InvalidRelationship", "relationship", "onUpdate", "OnUpdate must be Restrict, Cascade, SetNull, or NoAction."));
        if (diagnostics.Count > 0 || definitionId is null || relationshipId is null || sourceEntityId is null || targetEntityId is null || schema is null || version is null)
            return PluginMetadataOutcome.Rejected(diagnostics);

        var owner = ResolveMetadataOwner(pluginId);
        if (owner is null)
            return PluginMetadataOutcome.NotFound("PLUGIN_NOT_FOUND");
        var current = ListPluginDefinitions(owner.Value.PluginId).ToList();
        var sourceEntity = current.SingleOrDefault(item => item.Category == MetadataCategory.Entity && item.Entity?.Id == sourceEntityId.Value);
        var targetEntity = current.SingleOrDefault(item => item.Category == MetadataCategory.Entity && item.Entity?.Id == targetEntityId.Value);
        if (sourceEntity?.Entity is null || targetEntity?.Entity is null)
            return PluginMetadataOutcome.NotFound("ENTITY_NOT_FOUND");

        var sourceField = ResolveFieldReference(sourceEntity, request.SourceFieldId, "sourceFieldId", diagnostics);
        var targetField = ResolveFieldReference(targetEntity, request.TargetFieldId, "targetFieldId", diagnostics);
        if (diagnostics.Count > 0 || sourceField is null || targetField is null)
            return PluginMetadataOutcome.Rejected(diagnostics);

        var record = new MetadataDefinitionRecord
        {
            Id = definitionId.Value,
            Owner = sourceEntity.Owner,
            Scope = MetadataScope.PluginBase,
            Namespace = sourceEntity.Namespace,
            OwningPlugin = owner.Value.Plugin,
            SchemaVersion = schema.Value,
            DefinitionVersion = version.Value,
            Category = MetadataCategory.Relationship,
            Relationship = new RelationshipPayload
            {
                DeclarationId = definitionId.Value,
                Id = relationshipId.Value,
                SourceEntity = EntityReference(sourceEntity),
                SourceField = sourceField,
                TargetEntity = EntityReference(targetEntity),
                TargetField = targetField,
                Cardinality = cardinality,
                Ownership = ownership,
                ParentChild = request.ParentChild,
                OnDelete = onDelete,
                OnUpdate = onUpdate,
                LookupEligible = request.LookupEligible,
                ProjectionEligible = request.ProjectionEligible
            }
        };
        return ValidateAndSaveLayout(owner.Value, current, record, sourceEntity);
    }

    private PluginMetadataOutcome ValidateAndSaveLayout(
        (PluginId Plugin, string PluginId) owner,
        List<MetadataDefinitionRecord> current,
        MetadataDefinitionRecord record,
        MetadataDefinitionRecord entity)
    {
        if (current.Any(item => item.Id == record.Id && item.Category != record.Category))
            return PluginMetadataOutcome.Rejected([Diagnostic("InvalidCombination", "metadata", "definitionId", "The definition id is already used by another metadata category.")]);
        current.RemoveAll(item => item.Category == record.Category && item.Id == record.Id);
        current.Add(record);
        var plugin = FindPlugin(owner.PluginId)!;
        try
        {
            new FirstPartyPluginRegistry().Register(BuildManifest(plugin));
            var compatibility = new MetadataSchemaCompatibility(SemanticVersionRange.Parse(plugin.SchemaCompatibility));
            var set = new MetadataDefinitionSet
            {
                Scope = MetadataScope.PluginBase,
                PluginSetOwner = owner.Plugin,
                DeclaredNamespaces = [PluginMetadataNamespace.Derive(owner.Plugin), entity.Namespace],
                Definitions = current,
                PluginSchemaCompatibility = compatibility
            };
            var validation = MetadataSchemaValidator.Validate(set);
            if (!validation.IsValid || validation.NormalizedSet is null)
                return PluginMetadataOutcome.Rejected(validation.Diagnostics.Select(item =>
                    new AuthoringDiagnostic(item.Code.ToString(), item.ScopeIdentity, item.Path, item.Message)).ToArray());
            var normalized = validation.NormalizedSet.Definitions.ToArray();
            _metadata.Save(owner.PluginId, normalized);
            return PluginMetadataOutcome.Saved(normalized);
        }
        catch (ArgumentException exception)
        {
            return PluginMetadataOutcome.Rejected([ContractDiagnostic(exception, "schemaCompatibility")]);
        }
    }
}
