namespace EAOS.Contracts.Metadata;

/// <summary>
/// Copies a definition set and populates omitted numeric declarations from
/// <see cref="NumericFieldDeclaration"/>. The caller's objects are not changed.
/// </summary>
public static class MetadataDeclarationNormalizer
{
    public static MetadataDefinitionSet Copy(MetadataDefinitionSet source)
    {
        return new MetadataDefinitionSet
        {
            Scope = source.Scope,
            PluginSetOwner = source.PluginSetOwner,
            ApplicationSetOwner = source.ApplicationSetOwner,
            InstanceSetOwner = source.InstanceSetOwner,
            DeclaredNamespaces = source.DeclaredNamespaces.ToArray(),
            Definitions = source.Definitions.Select(CopyDefinition).ToArray(),
            InstanceMetadataVersion = source.InstanceMetadataVersion,
            ConnectionString = source.ConnectionString,
            TenantDatabaseName = source.TenantDatabaseName,
            PluginSchemaCompatibility = source.PluginSchemaCompatibility,
        };
    }

    private static MetadataDefinitionRecord CopyDefinition(MetadataDefinitionRecord source) => new()
    {
        Id = source.Id,
        Owner = source.Owner,
        Scope = source.Scope,
        Namespace = source.Namespace,
        OwningPlugin = source.OwningPlugin,
        ApplicationContext = source.ApplicationContext,
        ApplicationVersion = source.ApplicationVersion,
        InstanceContext = source.InstanceContext,
        SchemaVersion = source.SchemaVersion,
        DefinitionVersion = source.DefinitionVersion,
        InstanceMetadataVersion = source.InstanceMetadataVersion,
        Category = source.Category,
        TargetCategory = source.TargetCategory,
        Entity = source.Entity is null ? null : CopyEntity(source.Entity),
        Field = source.Field is null ? null : CopyField(source.Field),
        Relationship = source.Relationship is null ? null : CopyRelationship(source.Relationship),
        Form = source.Form is null ? null : CopyForm(source.Form),
        ListTable = source.ListTable is null ? null : CopyListTable(source.ListTable),
        CustomizationTarget = source.CustomizationTarget,
        ExpectedTargetVersions = source.ExpectedTargetVersions,
        BrowserSuppliedPlugin = source.BrowserSuppliedPlugin,
        ConnectionString = source.ConnectionString,
        TenantDatabaseName = source.TenantDatabaseName,
        LayerRecords = source.LayerRecords.Select(CopyLayer).ToArray(),
    };

    private static FormPayload CopyForm(FormPayload source) => new()
    {
        SchemaVersion = source.SchemaVersion,
        Entity = source.Entity is null ? null : CopyReference(source.Entity),
        Sections = CopyList(source.Sections, section => new FormSectionDeclaration
        {
            Id = section.Id,
            Label = section.Label,
            Tab = section.Tab,
            Order = section.Order,
            Fields = CopyList(section.Fields, CopyReference),
            ActionIds = section.ActionIds?.ToArray(),
        }),
    };

    private static ListTablePayload CopyListTable(ListTablePayload source) => new()
    {
        SchemaVersion = source.SchemaVersion,
        Entity = source.Entity is null ? null : CopyReference(source.Entity),
        Columns = CopyList(source.Columns, column => new ListColumnDeclaration
        {
            Field = column.Field is null ? null : CopyReference(column.Field),
            Order = column.Order,
            Searchable = column.Searchable,
            Sortable = column.Sortable,
            Filterable = column.Filterable,
        }),
        AvailableColumns = CopyList(source.AvailableColumns, CopyReference),
        DefaultSortField = source.DefaultSortField is null ? null : CopyReference(source.DefaultSortField),
        DefaultDirection = source.DefaultDirection,
        PrimaryField = source.PrimaryField is null ? null : CopyReference(source.PrimaryField),
        MobileSecondary = CopyList(source.MobileSecondary, CopyReference),
        MobileStatus = CopyList(source.MobileStatus, CopyReference),
        MobileValue = source.MobileValue is null ? null : CopyReference(source.MobileValue),
        Groupable = CopyList(source.Groupable, CopyReference),
        Search = source.Search,
        Filter = source.Filter,
        PageSize = source.PageSize,
        RowActions = source.RowActions?.ToArray(),
        BulkActions = source.BulkActions?.ToArray(),
        AllowCreate = source.AllowCreate,
        AllowView = source.AllowView,
        AllowEdit = source.AllowEdit,
        AllowDelete = source.AllowDelete,
        AllowClone = source.AllowClone,
        DeletePermission = source.DeletePermission,
    };

    private static EntityPayload CopyEntity(EntityPayload source) => new()
    {
        Id = source.Id,
        Name = source.Name,
        Description = source.Description,
        OwningPlugin = source.OwningPlugin,
        SchemaVersion = source.SchemaVersion,
        DefinitionVersion = source.DefinitionVersion,
        Fields = CopyList(source.Fields, CopyField),
        Relationships = CopyList(source.Relationships, CopyRelationship),
        Lookups = CopyList(source.Lookups, CopyReference),
        Validations = CopyList(source.Validations, CopyReference),
        Calculations = CopyList(source.Calculations, CopyReference),
        Permissions = CopyList(source.Permissions, CopyReference),
        PresentationDeclarations = source.PresentationDeclarations?.ToArray(),
        FormPresentation = source.FormPresentation is null ? null : CopyPresentation(source.FormPresentation),
        Workflow = source.Workflow is null ? null : CopyReference(source.Workflow),
    };

    private static EntityFormPresentationMetadata CopyPresentation(EntityFormPresentationMetadata source) => new()
    {
        SchemaVersion = source.SchemaVersion,
        Defaults = CopyOperation(source.Defaults),
        Create = CopyOperation(source.Create),
        Edit = CopyOperation(source.Edit),
        View = CopyOperation(source.View),
        Extensions = source.Extensions is null ? null : new Dictionary<string, string>(source.Extensions, StringComparer.Ordinal),
    };

    private static OperationFormPresentation? CopyOperation(OperationFormPresentation? source)
    {
        if (source is null)
            return null;
        return new OperationFormPresentation
        {
            Mode = source.Mode,
            Target = source.Target,
            ReusePolicy = source.ReusePolicy,
            Chrome = source.Chrome is null ? null : new FormChromeMetadata
            {
                Sidebar = source.Chrome.Sidebar,
                ApplicationHeader = source.Chrome.ApplicationHeader,
                InformationBar = source.Chrome.InformationBar,
                Breadcrumb = source.Chrome.Breadcrumb,
                WorkspaceTabs = source.Chrome.WorkspaceTabs,
            },
            Window = source.Window is null ? null : new WorkspaceWindowMetadata
            {
                State = source.Window.State,
                SizeProfile = source.Window.SizeProfile,
                Width = source.Window.Width,
                Height = source.Window.Height,
                MinWidth = source.Window.MinWidth,
                MinHeight = source.Window.MinHeight,
                MaxWidth = source.Window.MaxWidth is null ? null : new SpecifiedInt { Value = source.Window.MaxWidth.Value },
                MaxHeight = source.Window.MaxHeight is null ? null : new SpecifiedInt { Value = source.Window.MaxHeight.Value },
                Resizable = source.Window.Resizable,
                RememberState = source.Window.RememberState,
            },
            Mobile = source.Mobile is null ? null : new MobilePresentationMetadata
            {
                Presentation = source.Mobile.Presentation,
                InformationBar = source.Mobile.InformationBar,
                Actions = source.Mobile.Actions,
            },
            PlatformOverrides = source.PlatformOverrides is null ? null : new PlatformPresentationOverrides
            {
                Web = CopyOperation(source.PlatformOverrides.Web),
                Desktop = CopyOperation(source.PlatformOverrides.Desktop),
                Mobile = CopyOperation(source.PlatformOverrides.Mobile),
            },
        };
    }

    private static FieldPayload CopyField(FieldPayload source)
    {
        var copy = new FieldPayload
        {
            DeclarationId = source.DeclarationId,
            Id = source.Id,
            DisplayLabel = source.DisplayLabel,
            DataType = source.DataType,
            Required = source.Required,
            Nullable = source.Nullable,
            DefaultDeclaration = source.DefaultDeclaration,
            Calculated = source.Calculated,
            ReadOnly = source.ReadOnly,
            Financial = source.Financial,
            Numeric = source.Numeric,
            Spatial = source.Spatial,
            Lookup = source.Lookup is null ? null : CopyReference(source.Lookup),
            RelationshipAssociation = source.RelationshipAssociation is null ? null : CopyReference(source.RelationshipAssociation),
            ValidationReferences = source.ValidationReferences.Select(CopyReference).ToArray(),
            CalculationReferences = source.CalculationReferences.Select(CopyReference).ToArray(),
            PermissionReferences = source.PermissionReferences.Select(CopyReference).ToArray(),
        };
        PopulateNumeric(copy);
        return copy;
    }

    private static void PopulateNumeric(FieldPayload field)
    {
        if (field.DataType is not (MetadataFieldType.Decimal or MetadataFieldType.Float or MetadataFieldType.Double))
            return;
        if (field.Numeric is { } existing && existing.Type != field.DataType)
            return;

        var precision = field.Numeric?.Precision;
        var scale = field.Numeric?.Scale;
        var policy = field.Numeric?.RoundingPolicy;
        field.Numeric = NumericFieldDeclaration.Create(field.DataType, precision, scale, policy);
    }

    private static RelationshipPayload CopyRelationship(RelationshipPayload source) => new()
    {
        DeclarationId = source.DeclarationId,
        Id = source.Id,
        SourceEntity = source.SourceEntity is null ? null : CopyReference(source.SourceEntity),
        SourceField = source.SourceField is null ? null : CopyReference(source.SourceField),
        TargetEntity = source.TargetEntity is null ? null : CopyReference(source.TargetEntity),
        TargetField = source.TargetField is null ? null : CopyReference(source.TargetField),
        Cardinality = source.Cardinality,
        Ownership = source.Ownership,
        ParentChild = source.ParentChild,
        OnDelete = source.OnDelete,
        OnUpdate = source.OnUpdate,
        LookupEligible = source.LookupEligible,
        ProjectionEligible = source.ProjectionEligible,
    };

    private static MetadataReference CopyReference(MetadataReference source) => new()
    {
        DeclarationId = source.DeclarationId,
        ExpectedCategory = source.ExpectedCategory,
        Owner = source.Owner,
        Namespace = source.Namespace,
        RequiresPayload = source.RequiresPayload,
    };

    private static MetadataLayerRecord CopyLayer(MetadataLayerRecord source) => new()
    {
        Layer = source.Layer,
        PropertyName = source.PropertyName,
        Value = source.Value,
    };

    private static IReadOnlyList<T>? CopyList<T>(IReadOnlyList<T>? values, Func<T, T> copy) =>
        values is null ? null : values.Select(copy).ToArray();
}
