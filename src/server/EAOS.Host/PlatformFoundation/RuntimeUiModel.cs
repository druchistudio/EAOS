using System.Globalization;
using EAOS.Contracts.Metadata;
using EAOS.PluginPlatform.Contributions;
using System.Text.RegularExpressions;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Runtime menu, list, and form metadata owned by plugins.
/// Core UI engines render these definitions. They do not own commerce fields.
/// </summary>
public sealed class RuntimeDocument
{
    public string ApplicationCode { get; init; } = "";
    public IReadOnlyList<string> ActivePlugins { get; init; } = [];
    public IReadOnlyList<string> Permissions { get; init; } = [];
    public IReadOnlyList<string> Entitlements { get; init; } = [];
    public IReadOnlyList<RuntimeMenu> Menus { get; init; } = [];
    public IReadOnlyList<RuntimeEntity> Entities { get; init; } = [];
}

public sealed class RuntimeMenu
{
    public string Id { get; init; } = "";
    public string PluginId { get; init; } = "";
    public string Label { get; init; } = "";
    public string? ParentId { get; init; }
    public int Order { get; init; }
    public string? Icon { get; init; }
    public string? RouteKey { get; init; }
    public string? EntityId { get; init; }
    public string Open { get; init; } = "list";
    public string? Permission { get; init; }
    public string? Entitlement { get; init; }
    public string? AccessOutcome { get; init; }
    public string? AccessMessage { get; init; }
}

public sealed class RuntimeOption
{
    public string Value { get; init; } = "";
    public string Label { get; init; } = "";
}

public sealed class RuntimeField
{
    public string Id { get; init; } = "";
    public string Label { get; init; } = "";
    public string? Description { get; init; }
    public string Component { get; init; } = "text";
    public bool Required { get; init; }
    public bool ReadOnly { get; init; }
    public int? MaxLength { get; init; }
    public int? Precision { get; init; }
    public int? Scale { get; init; }
    public decimal? Minimum { get; init; }
    public decimal? Maximum { get; init; }
    public string? DefaultValue { get; init; }
    public string? LookupEntityId { get; init; }
    public IReadOnlyList<RuntimeOption> Options { get; init; } = [];
    public bool Searchable { get; init; }
    public bool Sortable { get; init; }
    public bool Filterable { get; init; }
    public string Responsive { get; init; } = "always";
    public string? VisibleWhen { get; init; }
    public string? EnabledWhen { get; init; }
    public string CreateMode { get; init; } = "editable";
    public string EditMode { get; init; } = "editable";
    public string ViewMode { get; init; } = "readonly";
    public string? Permission { get; init; }
}

public sealed class RuntimeSection
{
    public string Id { get; init; } = "";
    public string Label { get; init; } = "";
    public string? Tab { get; init; }
    public IReadOnlyList<string> FieldIds { get; init; } = [];
    public IReadOnlyList<string> ActionIds { get; init; } = [];
}

public sealed class RuntimeDetail
{
    public string Id { get; init; } = "";
    public string Label { get; init; } = "";
    public string ChildEntityId { get; init; } = "";
    public string Presentation { get; init; } = "inline";
    public IReadOnlyList<string> Columns { get; init; } = [];
    public bool AllowAdd { get; init; } = true;
    public bool AllowEdit { get; init; } = true;
    public bool AllowDelete { get; init; }
}

public sealed class RuntimeRelationship
{
    public string Id { get; init; } = "";
    public string SourceMetadataEntityId { get; init; } = "";
    public string SourceFieldId { get; init; } = "";
    public string TargetMetadataEntityId { get; init; } = "";
    public string TargetFieldId { get; init; } = "";
    public string Cardinality { get; init; } = "";
    public string Ownership { get; init; } = "";
    public bool ParentChild { get; init; }
    public string OnDelete { get; init; } = "";
    public string OnUpdate { get; init; } = "";
    public bool LookupEligible { get; init; }
    public bool ProjectionEligible { get; init; }
}

public sealed class RuntimeAction
{
    public string Id { get; init; } = "";
    public string Label { get; init; } = "";
    public string CommandId { get; init; } = "";
    public string Placement { get; init; } = "form";
    public IReadOnlyList<string> Modes { get; init; } = ["create", "edit"];
    public string? Permission { get; init; }
    public string? Entitlement { get; init; }
    public bool Confirm { get; init; }
    public string? VisibleWhen { get; init; }
    public string? OpensEntityId { get; init; }
}

public sealed class RuntimeList
{
    public int SchemaVersion { get; init; } = 1;
    public IReadOnlyList<string> Columns { get; init; } = [];
    public string? DefaultSort { get; init; }
    public string DefaultDirection { get; init; } = "asc";
    public bool Search { get; init; } = true;
    public bool Filter { get; init; }
    public int PageSize { get; init; } = 25;
    public IReadOnlyList<string> RowActions { get; init; } = [];
    public IReadOnlyList<string> BulkActions { get; init; } = [];
    public bool AllowCreate { get; init; } = true;
    public bool AllowView { get; init; } = true;
    public bool AllowEdit { get; init; } = true;
    public string? PrimaryField { get; init; }
    public IReadOnlyList<string> AvailableColumns { get; init; } = [];
    public IReadOnlyList<string> MobileSecondary { get; init; } = [];
    public IReadOnlyList<string> MobileStatus { get; init; } = [];
    public string? MobileValue { get; init; }
    public IReadOnlyList<string> Groupable { get; init; } = [];
    public bool AllowClone { get; init; }
    public bool AllowDelete { get; init; }
    public IReadOnlyList<string> CloneOmit { get; init; } = [];
    public string? DeletePermission { get; init; }
}

public sealed class RuntimeEntity
{
    public string Id { get; init; } = "";
    public string? MetadataEntityId { get; init; }
    public string PluginId { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public string? Notice { get; init; }
    public IReadOnlyList<string> RouteKeys { get; init; } = [];
    public string Completeness { get; init; } = "operational";
    public string Persistence { get; init; } = "service";
    public string? RecordKind { get; init; }
    public string? SaveCommand { get; init; }
    public bool Offline { get; init; }
    public string? Permission { get; init; }
    public string? CreatePermission { get; init; }
    public string? UpdatePermission { get; init; }
    public string? Entitlement { get; init; }
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> RouteDefaults { get; init; } = new Dictionary<string, IReadOnlyDictionary<string, string>>();
    public IReadOnlyList<RuntimeField> Fields { get; init; } = [];
    public RuntimeList List { get; init; } = new();
    public IReadOnlyList<RuntimeSection> Sections { get; init; } = [];
    public IReadOnlyList<RuntimeDetail> Details { get; init; } = [];
    public IReadOnlyList<RuntimeRelationship> Relationships { get; init; } = [];
    public IReadOnlyList<RuntimeAction> Actions { get; init; } = [];
}

public sealed class RuntimeContribution
{
    public string PluginId { get; init; } = "";
    public IReadOnlyList<string> Applications { get; init; } = [];
    public string? OwnershipNote { get; init; }
    public IReadOnlyList<RuntimeMenu> Menus { get; init; } = [];
    public IReadOnlyList<RuntimeEntity> Entities { get; init; } = [];
}

public sealed class RuntimeRecord
{
    public string Id { get; init; } = "";
    public int Version { get; init; }
    public Dictionary<string, string?> Values { get; init; } = [];
    public Dictionary<string, List<RuntimeRecord>> Details { get; init; } = [];
}

public sealed class RuntimePage
{
    public IReadOnlyList<RuntimeRecord> Items { get; init; } = [];
    public int Total { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
}

public sealed class RuntimeDashboard
{
    public string ApplicationCode { get; init; } = "";
    public string? PlanName { get; init; }
    public string ValuationMethod { get; init; } = "";
    public int ProductCount { get; init; }
    public int LowStockCount { get; init; }
    public string StockValue { get; init; } = "0.00";
    public int PurchaseCount { get; init; }
    public string PurchaseAmount { get; init; } = "0.00";
    public int SalesCount { get; init; }
    public string SalesAmount { get; init; } = "0.00";
    public IReadOnlyList<RuntimeDashboardEvent> Recent { get; init; } = [];
}

public sealed class RuntimeDashboardEvent
{
    public string Source { get; init; } = "";
    public string Title { get; init; } = "";
    public string? Detail { get; init; }
}

public sealed class RuntimeLookupItem
{
    public string Id { get; init; } = "";
    public string Label { get; init; } = "";
}

public sealed class RuntimeDetailInput
{
    public string? Id { get; set; }
    public int Version { get; set; }
    public Dictionary<string, string?>? Values { get; set; }
    public Dictionary<string, List<RuntimeDetailInput>>? Details { get; set; }
}

public sealed class RuntimeSaveRequest
{
    public int Version { get; set; }
    public Dictionary<string, string?>? Values { get; set; }
    public Dictionary<string, List<RuntimeDetailInput>>? Details { get; set; }
}

public readonly record struct RuntimeSort(string Field, string Direction);

public sealed class RuntimeListRequest
{
    public string? Search { get; init; }
    public string? Sort { get; init; }
    public string? Direction { get; init; }
    public string? Group { get; init; }
    public IReadOnlyList<RuntimeSort> Sorts { get; init; } = [];
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;
    public IReadOnlyDictionary<string, string?> Filters { get; init; } = new Dictionary<string, string?>();
}

public sealed class MetadataRegistrationException : Exception
{
    public MetadataRegistrationException(string message) : base(message)
    {
    }
}

public sealed class RuntimeValidationException : Exception
{
    public RuntimeValidationException(string code, string message, IReadOnlyList<RuntimeFieldError>? fields = null) : base(message)
    {
        Code = code;
        Fields = fields ?? [];
    }

    public string Code { get; }
    public IReadOnlyList<RuntimeFieldError> Fields { get; }
}

public sealed record RuntimeFieldError(string FieldId, string Message);

internal static class RuntimeMetadataCatalogue
{
    private static readonly string[] Components = ["text", "multiline", "number", "decimal", "boolean", "select", "lookup", "barcode", "date"];
    private static readonly string[] Modes = ["editable", "readonly", "hidden"];
    private const string SaveCommandId = "entity.save";

    private static bool IsRegisteredCommand(RuntimeEntity entity, string? commandId) =>
        commandId == SaveCommandId
        || (!string.IsNullOrWhiteSpace(commandId) && commandId.StartsWith(entity.PluginId + ".", StringComparison.Ordinal));

    private static IReadOnlyList<RuntimeContribution>? _contributions;
    private static IReadOnlyList<MetadataDefinitionRecord> _canonicalDefinitions = [];

    public static IReadOnlyList<RuntimeContribution> Contributions =>
        _contributions ?? throw new InvalidOperationException("Plugin metadata has not been loaded from the database.");

    public static IReadOnlyList<MetadataDefinitionRecord> CanonicalDefinitions => _canonicalDefinitions;

    internal static void SetCanonicalDefinitions(IReadOnlyList<MetadataDefinitionRecord> definitions) =>
        _canonicalDefinitions = definitions ?? [];

    public static void Bind(IReadOnlyList<RuntimeContribution> contributions, IReadOnlyList<MetadataDefinitionRecord>? canonicalDefinitions = null)
    {
        Validate(contributions);
        _contributions = contributions;
        _canonicalDefinitions = canonicalDefinitions ?? [];
    }

    public static void Validate(IReadOnlyList<RuntimeContribution>? contributions) =>
        Validate(contributions, null);

    internal static void Validate(IReadOnlyList<RuntimeContribution>? contributions, CatalogueSnapshot? catalogue)
    {
        PluginSeed? FindPlugin(string? pluginId) => catalogue is null
            ? PlatformCatalogue.FindPlugin(pluginId)
            : catalogue.Plugins.SingleOrDefault(plugin => plugin.Id == pluginId);

        bool IsApplication(string? code)
        {
            var normalized = (code ?? "").Trim();
            if (catalogue is null)
                return PlatformCatalogue.IsApplication(normalized);
            return catalogue.Applications.Any(application =>
                application.Status == "active" && application.CustomerOnboarding && application.Code == normalized);
        }

        if (contributions is null || contributions.Count == 0)
            throw new MetadataRegistrationException("Plugin metadata is required.");

        var entityIds = new HashSet<string>(StringComparer.Ordinal);
        var menuIds = new HashSet<string>(StringComparer.Ordinal);
        var routeKeys = new HashSet<string>(StringComparer.Ordinal);
        var entities = new List<RuntimeEntity>();
        foreach (var contribution in contributions)
        {
            if (contribution is null || string.IsNullOrWhiteSpace(contribution.PluginId))
                throw new MetadataRegistrationException("Plugin metadata requires a plugin id.");
            if (FindPlugin(contribution.PluginId) is null)
                throw new MetadataRegistrationException($"Plugin '{contribution.PluginId}' is not in the catalogue.");
            if (contribution.Applications.Count == 0 || contribution.Applications.Any(item => !IsApplication(item)))
                throw new MetadataRegistrationException($"Plugin '{contribution.PluginId}' metadata names an unknown application.");
            foreach (var entity in contribution.Entities)
            {
                if (!entityIds.Add(entity.Id))
                    throw new MetadataRegistrationException($"Duplicate entity id '{entity.Id}'.");
                if (!entity.Id.StartsWith(contribution.PluginId + ".", StringComparison.Ordinal))
                    throw new MetadataRegistrationException($"Entity '{entity.Id}' is not owned by '{contribution.PluginId}'.");
                entities.Add(entity);
                ValidateEntity(entity, routeKeys);
            }

            foreach (var menu in contribution.Menus)
            {
                if (!menuIds.Add(menu.Id))
                    throw new MetadataRegistrationException($"Duplicate menu id '{menu.Id}'.");
                if (menu.PluginId != contribution.PluginId)
                    throw new MetadataRegistrationException($"Menu '{menu.Id}' is owned by a different plugin.");
                if (menu.Open is not ("list" or "create"))
                    throw new MetadataRegistrationException($"Menu '{menu.Id}' has an unsupported open mode.");
            }
        }

        var byId = entities.ToDictionary(item => item.Id, StringComparer.Ordinal);
        foreach (var entity in entities)
        {
            foreach (var field in entity.Fields.Where(item => item.LookupEntityId is not null))
            {
                if (!byId.TryGetValue(field.LookupEntityId!, out var target))
                    throw new MetadataRegistrationException($"Field '{entity.Id}.{field.Id}' looks up missing entity '{field.LookupEntityId}'.");
                if (!CanReference(entity.PluginId, target.PluginId, FindPlugin))
                    throw new MetadataRegistrationException($"'{entity.PluginId}' cannot reference '{target.PluginId}' from '{field.Id}'.");
            }

            foreach (var detail in entity.Details)
            {
                if (!byId.ContainsKey(detail.ChildEntityId))
                    throw new MetadataRegistrationException($"Detail '{entity.Id}.{detail.Id}' references missing entity '{detail.ChildEntityId}'.");
            }
        }

        foreach (var contribution in contributions)
        {
            foreach (var menu in contribution.Menus)
            {
                if (menu.ParentId is not null && !menuIds.Contains(menu.ParentId))
                    throw new MetadataRegistrationException($"Menu '{menu.Id}' references missing parent '{menu.ParentId}'.");
                if (menu.EntityId is not null && !byId.ContainsKey(menu.EntityId))
                    throw new MetadataRegistrationException($"Menu '{menu.Id}' references missing entity '{menu.EntityId}'.");
                if (menu.RouteKey is not null && !byId.Values.Any(entity => entity.RouteKeys.Contains(menu.RouteKey)))
                    throw new MetadataRegistrationException($"Menu '{menu.Id}' references missing route '{menu.RouteKey}'.");
            }
        }
    }

    private static void ValidateEntity(RuntimeEntity entity, HashSet<string> routeKeys)
    {
        if (entity.Completeness is not ("operational" or "foundation"))
            throw new MetadataRegistrationException($"Entity '{entity.Id}' has an unsupported completeness value.");
        if (entity.Persistence is not ("service" or "parent"))
            throw new MetadataRegistrationException($"Entity '{entity.Id}' has an unsupported persistence value.");
        if (entity.Completeness == "foundation" && string.IsNullOrWhiteSpace(entity.RecordKind))
            throw new MetadataRegistrationException($"Foundation entity '{entity.Id}' requires a record kind.");
        if (entity.RouteKeys.Count == 0)
            throw new MetadataRegistrationException($"Entity '{entity.Id}' requires a route key.");
        var fields = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in entity.Fields)
        {
            if (!fields.Add(field.Id))
                throw new MetadataRegistrationException($"Duplicate field '{entity.Id}.{field.Id}'.");
            if (!Components.Contains(field.Component))
                throw new MetadataRegistrationException($"Field '{entity.Id}.{field.Id}' uses unsupported component '{field.Component}'.");
            if (!Modes.Contains(field.CreateMode) || !Modes.Contains(field.EditMode) || !Modes.Contains(field.ViewMode))
                throw new MetadataRegistrationException($"Field '{entity.Id}.{field.Id}' has an unsupported mode.");
            if (field.Component == "lookup" && string.IsNullOrWhiteSpace(field.LookupEntityId))
                throw new MetadataRegistrationException($"Lookup field '{entity.Id}.{field.Id}' requires a lookup entity.");
            if (field.Component == "select" && field.Options.Count == 0)
                throw new MetadataRegistrationException($"Select field '{entity.Id}.{field.Id}' requires options.");
            if (field.Component != "select" && field.Options.Count > 0)
                throw new MetadataRegistrationException($"Field '{entity.Id}.{field.Id}' cannot carry select options.");
            if (field.Scale is < 0 or > 6 || field.Precision is < 1 or > 38)
                throw new MetadataRegistrationException($"Field '{entity.Id}.{field.Id}' has invalid precision or scale.");
            CheckCondition(entity, field.VisibleWhen);
            CheckCondition(entity, field.EnabledWhen);
        }

        foreach (var key in entity.RouteKeys)
        {
            if (!Regex.IsMatch(key, "^[a-z0-9][a-z0-9-]{1,40}$"))
                throw new MetadataRegistrationException($"Route '{key}' is not a stable identifier.");
            if (!routeKeys.Add(key))
                throw new MetadataRegistrationException($"Duplicate route key '{key}'.");
        }

        if (entity.List.SchemaVersion != 1)
            throw new MetadataRegistrationException($"List '{entity.Id}' uses unsupported schema version {entity.List.SchemaVersion}.");
        var available = entity.List.AvailableColumns.Count == 0 ? entity.List.Columns : entity.List.AvailableColumns;
        foreach (var column in available)
        {
            if (!fields.Contains(column))
                throw new MetadataRegistrationException($"List '{entity.Id}' references missing column '{column}'.");
        }

        foreach (var column in entity.List.Columns)
        {
            if (!fields.Contains(column))
                throw new MetadataRegistrationException($"List '{entity.Id}' references missing column '{column}'.");
            if (!available.Contains(column, StringComparer.Ordinal))
                throw new MetadataRegistrationException($"List '{entity.Id}' default column '{column}' is not available.");
        }

        RequireListField(entity, fields, entity.List.PrimaryField, "primary field");
        RequireListField(entity, fields, entity.List.MobileValue, "mobile value");
        foreach (var column in entity.List.MobileSecondary.Concat(entity.List.MobileStatus).Concat(entity.List.CloneOmit))
            RequireListField(entity, fields, column, "list field");
        foreach (var column in entity.List.Groupable)
        {
            RequireListField(entity, fields, column, "grouping field");
            if (!entity.Fields.Any(field => field.Id == column && field.Sortable))
                throw new MetadataRegistrationException($"List '{entity.Id}' grouping field '{column}' is not sortable.");
        }

        if (entity.List.DefaultSort is not null && !entity.Fields.Any(field => field.Id == entity.List.DefaultSort && field.Sortable))
            throw new MetadataRegistrationException($"List '{entity.Id}' default sort is not a sortable field.");
        var actionIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var action in entity.Actions)
        {
            if (!actionIds.Add(action.Id))
                throw new MetadataRegistrationException($"Duplicate action '{entity.Id}.{action.Id}'.");
            if (!IsRegisteredCommand(entity, action.CommandId))
                throw new MetadataRegistrationException($"Action '{entity.Id}.{action.Id}' references unregistered command '{action.CommandId}'.");
            if (action.Placement is not ("form" or "section" or "row" or "bulk" or "detail"))
                throw new MetadataRegistrationException($"Action '{entity.Id}.{action.Id}' has an unsupported placement.");
            CheckCondition(entity, action.VisibleWhen);
        }

        if (entity.SaveCommand is not null && !IsRegisteredCommand(entity, entity.SaveCommand))
            throw new MetadataRegistrationException($"Entity '{entity.Id}' save command is not registered.");
        foreach (var section in entity.Sections)
        {
            foreach (var fieldId in section.FieldIds)
            {
                if (!fields.Contains(fieldId))
                    throw new MetadataRegistrationException($"Section '{entity.Id}.{section.Id}' references missing field '{fieldId}'.");
            }
        }

        var detailIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var detail in entity.Details)
        {
            if (!detailIds.Add(detail.Id))
                throw new MetadataRegistrationException($"Duplicate detail '{entity.Id}.{detail.Id}'.");
            if (detail.Presentation is not ("inline" or "popup"))
                throw new MetadataRegistrationException($"Detail '{entity.Id}.{detail.Id}' has an unsupported presentation.");
        }
    }

    private static void CheckCondition(RuntimeEntity entity, string? condition)
    {
        if (condition is null)
            return;
        var match = Regex.Match(condition, "^([A-Za-z][A-Za-z0-9]*)(=|!=)([^&]+)$");
        if (!match.Success || entity.Fields.All(field => field.Id != match.Groups[1].Value))
            throw new MetadataRegistrationException($"Entity '{entity.Id}' has invalid condition '{condition}'.");
    }

    private static bool CanReference(string owner, string target, Func<string?, PluginSeed?> findPlugin)
    {
        if (owner == target)
            return true;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var pending = new Stack<string>();
        pending.Push(owner);
        while (pending.Count > 0)
        {
            var current = pending.Pop();
            if (!seen.Add(current))
                continue;
            var plugin = findPlugin(current);
            if (plugin is null)
                continue;
            foreach (var dependency in plugin.Dependencies)
            {
                if (dependency == target)
                    return true;
                pending.Push(dependency);
            }
        }

        return false;
    }

    private static void RequireListField(RuntimeEntity entity, HashSet<string> fields, string? fieldId, string role)
    {
        if (string.IsNullOrEmpty(fieldId))
            return;
        if (!fields.Contains(fieldId))
            throw new MetadataRegistrationException($"List '{entity.Id}' {role} '{fieldId}' is not a field.");
    }
}

internal static class RuntimeMetadataResolver
{
    public static RuntimeDocument Resolve(
        string applicationCode,
        IReadOnlyList<string> activePluginIds,
        IReadOnlySet<string> permissions,
        IReadOnlySet<string> entitlements)
    {
        var active = activePluginIds.ToHashSet(StringComparer.Ordinal);
        var entities = new List<RuntimeEntity>();
        var menus = new List<RuntimeMenu>();
        foreach (var contribution in RuntimeMetadataCatalogue.Contributions)
        {
            if (!contribution.Applications.Contains(applicationCode) || !active.Contains(contribution.PluginId))
                continue;
            foreach (var entity in contribution.Entities)
            {
                if (!Allows(entity.Permission, entity.Entitlement, permissions, entitlements))
                    continue;
                entities.Add(Project(RuntimeMetadataProjector.Apply(entity, RuntimeMetadataCatalogue.CanonicalDefinitions), permissions, entitlements));
            }

            foreach (var menu in contribution.Menus)
            {
                if (Allows(menu.Permission, menu.Entitlement, permissions, entitlements))
                    menus.Add(menu);
            }
        }

        // Canonical metadata is an independent runtime registration source. Only entities with
        // an explicitly registered plugin handler are exposed; the host never invents CRUD behavior.
        var canonicalEntities = RuntimeMetadataProjector.CreateCanonicalEntities(
            RuntimeMetadataCatalogue.CanonicalDefinitions,
            active,
            entities,
            PluginContributionRegistry.PermissionContributions().SelectMany(source =>
                source.Permissions.Select(permission => (PluginId: source.PluginId, Permission: permission))).ToArray(),
            entityId => PluginContributionRegistry.TryGetHandler(entityId, out _));
        foreach (var entity in canonicalEntities)
        {
            if (!Allows(entity.Permission, entity.Entitlement, permissions, entitlements))
                continue;
            entities.Add(Project(entity, permissions, entitlements));
            menus.Add(new RuntimeMenu
            {
                Id = entity.PluginId + ".metadata." + entity.Id,
                PluginId = entity.PluginId,
                Label = entity.Name,
                Order = 500,
                RouteKey = entity.RouteKeys[0],
                EntityId = entity.Id,
                Open = "list",
                Permission = entity.Permission
            });
        }

        var entityIds = entities.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        var routeKeys = entities.SelectMany(item => item.RouteKeys).ToHashSet(StringComparer.Ordinal);
        menus = menus.Where(menu =>
            (menu.EntityId is null || entityIds.Contains(menu.EntityId))
            && (menu.RouteKey is null || routeKeys.Contains(menu.RouteKey))).ToList();
        var visible = menus.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        bool changed;
        do
        {
            changed = false;
            foreach (var menu in menus.Where(item => item.RouteKey is null).ToArray())
            {
                if (menus.Any(item => item.ParentId == menu.Id && visible.Contains(item.Id)))
                    continue;
                if (visible.Remove(menu.Id))
                    changed = true;
            }
        }
        while (changed);

        return new RuntimeDocument
        {
            ApplicationCode = applicationCode,
            ActivePlugins = activePluginIds.Where(active.Contains).Distinct(StringComparer.Ordinal).ToArray(),
            Permissions = permissions.Order(StringComparer.Ordinal).ToArray(),
            Entitlements = entitlements.Order(StringComparer.Ordinal).ToArray(),
            Menus = menus.Where(item => visible.Contains(item.Id)).OrderBy(item => item.Order).ThenBy(item => item.Label, StringComparer.Ordinal).ToArray(),
            Entities = entities
        };
    }

    public static RuntimeEntity? Find(RuntimeDocument document, string? routeKey) =>
        document.Entities.FirstOrDefault(entity => entity.RouteKeys.Contains(routeKey ?? ""));

    private static bool Allows(string? permission, string? entitlement, IReadOnlySet<string> permissions, IReadOnlySet<string> entitlements) =>
        (permission is null || permissions.Contains(permission)) && (entitlement is null || entitlements.Contains(entitlement));

    private static RuntimeEntity Project(RuntimeEntity entity, IReadOnlySet<string> permissions, IReadOnlySet<string> entitlements)
    {
        var canCreate = Has(entity.CreatePermission, permissions);
        var canEdit = Has(entity.UpdatePermission ?? entity.CreatePermission, permissions);
        var fields = entity.Fields.Where(field => Allows(field.Permission, null, permissions, entitlements)).ToArray();
        var fieldIds = fields.Select(field => field.Id).ToHashSet(StringComparer.Ordinal);
        var actions = entity.Actions.Where(action => Allows(action.Permission, action.Entitlement, permissions, entitlements)).ToArray();
        var actionIds = actions.Select(action => action.Id).ToHashSet(StringComparer.Ordinal);
        var available = (entity.List.AvailableColumns.Count == 0 ? entity.List.Columns : entity.List.AvailableColumns).Where(fieldIds.Contains).ToArray();
        var list = new RuntimeList
        {
            SchemaVersion = entity.List.SchemaVersion,
            Columns = entity.List.Columns.Where(fieldIds.Contains).Where(available.Contains).ToArray(),
            DefaultSort = entity.List.DefaultSort,
            DefaultDirection = entity.List.DefaultDirection,
            Search = entity.List.Search,
            Filter = entity.List.Filter,
            PageSize = entity.List.PageSize,
            RowActions = entity.List.RowActions,
            BulkActions = entity.List.BulkActions.Where(actionIds.Contains).ToArray(),
            AllowCreate = entity.List.AllowCreate && canCreate && (entity.Persistence == "service" || entity.SaveCommand is not null),
            AllowView = entity.List.AllowView,
            AllowEdit = entity.List.AllowEdit && canEdit && (entity.Persistence == "service" || entity.SaveCommand is not null),
            PrimaryField = fieldIds.Contains(entity.List.PrimaryField ?? "") ? entity.List.PrimaryField : null,
            AvailableColumns = available,
            MobileSecondary = entity.List.MobileSecondary.Where(fieldIds.Contains).ToArray(),
            MobileStatus = entity.List.MobileStatus.Where(fieldIds.Contains).ToArray(),
            MobileValue = fieldIds.Contains(entity.List.MobileValue ?? "") ? entity.List.MobileValue : null,
            Groupable = entity.List.Groupable.Where(fieldIds.Contains).ToArray(),
            AllowClone = entity.List.AllowClone && canCreate && (entity.Persistence == "service" || entity.SaveCommand is not null),
            AllowDelete = entity.List.AllowDelete && Has(entity.List.DeletePermission ?? entity.UpdatePermission, permissions),
            CloneOmit = entity.List.CloneOmit,
            DeletePermission = entity.List.DeletePermission
        };
        return new RuntimeEntity
        {
            Id = entity.Id,
            MetadataEntityId = entity.MetadataEntityId,
            PluginId = entity.PluginId,
            Name = entity.Name,
            Description = entity.Description,
            Notice = entity.Notice,
            RouteKeys = entity.RouteKeys,
            Completeness = entity.Completeness,
            Persistence = entity.Persistence,
            RecordKind = entity.RecordKind,
            SaveCommand = canCreate || canEdit ? entity.SaveCommand : null,
            Offline = entity.Offline,
            Permission = entity.Permission,
            CreatePermission = entity.CreatePermission,
            UpdatePermission = entity.UpdatePermission,
            Entitlement = entity.Entitlement,
            RouteDefaults = entity.RouteDefaults,
            Fields = fields,
            List = list,
            Sections = entity.Sections.Select(section => new RuntimeSection
            {
                Id = section.Id,
                Label = section.Label,
                Tab = section.Tab,
                FieldIds = section.FieldIds.Where(fieldIds.Contains).ToArray(),
                ActionIds = section.ActionIds
            }).Where(section => section.FieldIds.Count > 0).ToArray(),
            Details = entity.Details,
            Relationships = entity.Relationships,
            Actions = actions
        };
    }

    private static bool Has(string? permission, IReadOnlySet<string> permissions) =>
        !string.IsNullOrEmpty(permission) && permissions.Contains(permission);
}

internal static class RuntimeListEngine
{
    public static bool CanGroup(RuntimeEntity entity, string fieldId)
    {
        var field = entity.Fields.FirstOrDefault(item => item.Id == fieldId);
        if (field is null || !field.Sortable)
            return false;
        return entity.List.Groupable.Count == 0 || entity.List.Groupable.Contains(fieldId, StringComparer.Ordinal);
    }

    public static RuntimePage Apply(RuntimeEntity entity, IReadOnlyList<RuntimeRecord> rows, RuntimeListRequest request)
    {
        var sorts = ResolveSorts(entity, request);
        foreach (var sort in sorts)
        {
            if (entity.Fields.All(field => field.Id != sort.Field || !field.Sortable))
                throw new RuntimeValidationException("invalid-query", $"'{sort.Field}' cannot be sorted.");
        }

        if (!string.IsNullOrWhiteSpace(request.Group) && !CanGroup(entity, request.Group))
            throw new RuntimeValidationException("invalid-query", $"'{request.Group}' cannot group this list.");
        foreach (var filter in request.Filters)
        {
            var field = entity.Fields.FirstOrDefault(item => item.Id == filter.Key);
            if (field is null || !field.Filterable)
                throw new RuntimeValidationException("invalid-query", $"'{filter.Key}' cannot be filtered.");
        }

        IEnumerable<RuntimeRecord> query = rows;
        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var term = request.Search.Trim();
            var searchable = entity.Fields.Where(field => field.Searchable).Select(field => field.Id).ToArray();
            query = query.Where(row => searchable.Any(field => (row.Values.GetValueOrDefault(field) ?? "").Contains(term, StringComparison.OrdinalIgnoreCase)));
        }

        foreach (var filter in request.Filters)
        {
            if (string.IsNullOrWhiteSpace(filter.Value))
                continue;
            var key = filter.Key;
            var expected = filter.Value;
            var field = entity.Fields.First(item => item.Id == key);
            if (field.Component is "text" or "multiline" or "barcode")
                query = query.Where(row => (row.Values.GetValueOrDefault(key) ?? "").Contains(expected, StringComparison.OrdinalIgnoreCase));
            else if (field.Component is "number" or "decimal")
                query = query.Where(row => NumbersEqual(row.Values.GetValueOrDefault(key), expected));
            else
                query = query.Where(row => string.Equals(row.Values.GetValueOrDefault(key) ?? "", expected, StringComparison.OrdinalIgnoreCase));
        }

        var orderedSorts = string.IsNullOrWhiteSpace(request.Group)
            ? sorts
            : new[] { new RuntimeSort(request.Group, "asc") }.Concat(sorts.Where(sort => sort.Field != request.Group)).ToArray();
        var filtered = query.ToList();
        if (orderedSorts.Count > 0)
            filtered.Sort((left, right) => CompareRecords(entity, left, right, orderedSorts));
        var pageSize = request.PageSize is < 1 or > 100 ? entity.List.PageSize : request.PageSize;
        var page = request.Page < 1 ? 1 : request.Page;
        return new RuntimePage
        {
            Items = filtered.Skip((page - 1) * pageSize).Take(pageSize).ToArray(),
            Total = filtered.Count,
            Page = page,
            PageSize = pageSize
        };
    }

    private static IReadOnlyList<RuntimeSort> ResolveSorts(RuntimeEntity entity, RuntimeListRequest request)
    {
        if (request.Sorts.Count > 0)
            return request.Sorts;
        if (!string.IsNullOrWhiteSpace(request.Sort))
            return [new RuntimeSort(request.Sort, string.IsNullOrWhiteSpace(request.Direction) ? "asc" : request.Direction)];
        if (string.IsNullOrWhiteSpace(entity.List.DefaultSort))
            return [];
        var direction = string.IsNullOrWhiteSpace(request.Direction) ? entity.List.DefaultDirection : request.Direction;
        return [new RuntimeSort(entity.List.DefaultSort, string.IsNullOrWhiteSpace(direction) ? "asc" : direction)];
    }

    private static int CompareRecords(RuntimeEntity entity, RuntimeRecord left, RuntimeRecord right, IReadOnlyList<RuntimeSort> sorts)
    {
        foreach (var sort in sorts)
        {
            var field = entity.Fields.First(item => item.Id == sort.Field);
            var compared = CompareField(field, left.Values.GetValueOrDefault(sort.Field), right.Values.GetValueOrDefault(sort.Field), sort.Direction.Equals("desc", StringComparison.OrdinalIgnoreCase));
            if (compared != 0)
                return compared;
        }

        return string.Compare(left.Id, right.Id, StringComparison.Ordinal);
    }

    private static int CompareField(RuntimeField field, string? left, string? right, bool descending)
    {
        if (field.Component is "number" or "decimal")
        {
            var leftBlank = string.IsNullOrWhiteSpace(left);
            var rightBlank = string.IsNullOrWhiteSpace(right);
            if (leftBlank && rightBlank)
                return 0;
            if (leftBlank)
                return 1;
            if (rightBlank)
                return -1;
            if (decimal.TryParse(left, NumberStyles.Number, CultureInfo.InvariantCulture, out var leftNumber)
                && decimal.TryParse(right, NumberStyles.Number, CultureInfo.InvariantCulture, out var rightNumber))
            {
                var numeric = leftNumber.CompareTo(rightNumber);
                return descending ? -numeric : numeric;
            }
        }

        var text = string.Compare(left ?? "", right ?? "", StringComparison.OrdinalIgnoreCase);
        return descending ? -text : text;
    }

    private static bool NumbersEqual(string? actual, string expected)
    {
        if (!decimal.TryParse(actual, NumberStyles.Number, CultureInfo.InvariantCulture, out var left))
            return false;
        if (!decimal.TryParse(expected, NumberStyles.Number, CultureInfo.InvariantCulture, out var right))
            return false;
        return left == right;
    }
}

internal static class RuntimeValues
{
    public static string Text(decimal value, int scale) =>
        value.ToString(scale == 0 ? "0" : "0." + new string('0', scale), CultureInfo.InvariantCulture);

    public static string? Read(IReadOnlyDictionary<string, string?>? values, string key) =>
        values is not null && values.TryGetValue(key, out var value) ? value : null;

    public static decimal Decimal(IReadOnlyDictionary<string, string?>? values, string key, int scale)
    {
        var text = Read(values, key);
        if (string.IsNullOrWhiteSpace(text))
            return 0;
        if (!decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
            throw new RuntimeValidationException("invalid-field", $"{key} must be a number.", [new RuntimeFieldError(key, $"{key} must be a number.")]);
        if (decimal.Round(value, scale, MidpointRounding.AwayFromZero) != value)
            throw new RuntimeValidationException("invalid-field", $"{key} allows at most {scale} decimal places.", [new RuntimeFieldError(key, $"{key} allows at most {scale} decimal places.")]);
        return value;
    }

    public static int Integer(IReadOnlyDictionary<string, string?>? values, string key)
    {
        var text = Read(values, key);
        if (string.IsNullOrWhiteSpace(text))
            return 0;
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
            throw new RuntimeValidationException("invalid-field", $"{key} must be a whole number.", [new RuntimeFieldError(key, $"{key} must be a whole number.")]);
        return value;
    }

    public static bool Flag(IReadOnlyDictionary<string, string?>? values, string key) =>
        string.Equals(Read(values, key), "true", StringComparison.OrdinalIgnoreCase);
}

internal static class RuntimeMetadataProjector
{
    public static IReadOnlyList<RuntimeEntity> CreateCanonicalEntities(
        IReadOnlyList<MetadataDefinitionRecord> definitions,
        IReadOnlySet<string> activePluginIds,
        IReadOnlyList<RuntimeEntity> existingEntities,
        IReadOnlyList<(string PluginId, PluginPermissionDescriptor Permission)> permissionContributions,
        Func<string, bool> hasHandler)
    {
        var output = new List<RuntimeEntity>();
        foreach (var definition in definitions.Where(item =>
                     item.Category == MetadataCategory.Entity &&
                     item.Scope == MetadataScope.PluginBase &&
                     item.Owner.IsPlugin &&
                     activePluginIds.Contains(item.Owner.Plugin.Value) &&
                     item.Entity is not null))
        {
            var payload = definition.Entity!;
            var pluginId = definition.Owner.Plugin.Value;
            if (existingEntities.Any(existing =>
                    existing.PluginId == pluginId &&
                    (existing.Id == payload.Id.Value || existing.MetadataEntityId == payload.Id.Value)))
                continue;
            if (existingEntities.Any(existing =>
                    existing.Id == payload.Id.Value || existing.RouteKeys.Contains(payload.Id.Value, StringComparer.Ordinal)) ||
                output.Any(existing => existing.Id == payload.Id.Value || existing.RouteKeys.Contains(payload.Id.Value, StringComparer.Ordinal)))
                throw new MetadataRegistrationException($"Canonical entity id or route '{payload.Id.Value}' is already registered by another runtime entity.");

            // Canonical metadata defines the UI contract. A plugin-owned handler supplies
            // persistence and business behavior; a schema alone never implies CRUD behavior.
            if (!hasHandler(payload.Id.Value))
                continue;

            var routeKey = payload.Id.Value;
            if (!Regex.IsMatch(routeKey, "^[a-z0-9][a-z0-9-]{1,40}$"))
                throw new MetadataRegistrationException($"Canonical entity '{routeKey}' cannot be used as a runtime route key.");

            var permissionDescriptors = permissionContributions
                .Where(item => string.Equals(item.PluginId, pluginId, StringComparison.Ordinal))
                .Select(item => item.Permission)
                .ToArray();
            string? PermissionFor(string action) => permissionDescriptors
                .Where(item => string.Equals(item.Resource, pluginId, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(item.Resource, routeKey, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(item.Resource, pluginId + "." + routeKey, StringComparison.OrdinalIgnoreCase))
                .FirstOrDefault(item => string.Equals(item.Action, action, StringComparison.OrdinalIgnoreCase))?.Id;

            var readPermission = PermissionFor("read");
            if (readPermission is null)
                continue;

            var fields = (payload.Fields ?? []).Select(field =>
                CopyRuntimeField(null, field, LookupEntityId(field, definitions) ?? "")).ToArray();
            var fieldByDeclaration = (payload.Fields ?? []).ToDictionary(item => item.DeclarationId.Value, StringComparer.Ordinal);
            var formDefinition = definitions.FirstOrDefault(item =>
                item.Category == MetadataCategory.Form &&
                item.Scope == MetadataScope.PluginBase &&
                item.Owner == definition.Owner &&
                item.Form?.Entity?.DeclarationId == definition.Id);
            IReadOnlyList<RuntimeSection> sections = formDefinition?.Form?.Sections is { } authoredSections
                ? authoredSections.OrderBy(item => item.Order).Select(section => new RuntimeSection
                {
                    Id = section.Id,
                    Label = section.Label,
                    Tab = section.Tab,
                    FieldIds = (section.Fields ?? []).Select(reference => FieldId(reference, fieldByDeclaration)).Where(id => id.Length > 0).ToArray(),
                    ActionIds = section.ActionIds ?? []
                }).ToArray()
                : fields.Length == 0 ? Array.Empty<RuntimeSection>() : [new RuntimeSection { Id = "general", Label = "General", FieldIds = fields.Select(item => item.Id).ToArray() }];

            var listDefinition = definitions.FirstOrDefault(item =>
                item.Category == MetadataCategory.ListTable &&
                item.Scope == MetadataScope.PluginBase &&
                item.Owner == definition.Owner &&
                item.ListTable?.Entity?.DeclarationId == definition.Id);
            var list = listDefinition?.ListTable is { } authoredList
                ? ProjectList(authoredList, fieldByDeclaration, new RuntimeList())
                : new RuntimeList
                {
                    Columns = fields.Select(item => item.Id).ToArray(),
                    AvailableColumns = fields.Select(item => item.Id).ToArray(),
                    Search = true,
                    PageSize = 25,
                    AllowCreate = PermissionFor("create") is not null,
                    AllowEdit = PermissionFor("update") is not null
                };

            output.Add(new RuntimeEntity
            {
                Id = routeKey,
                MetadataEntityId = routeKey,
                PluginId = pluginId,
                Name = string.IsNullOrWhiteSpace(payload.Name) ? routeKey : payload.Name,
                Description = payload.Description ?? "",
                RouteKeys = [routeKey],
                Completeness = "operational",
                Persistence = "service",
                Permission = readPermission,
                CreatePermission = PermissionFor("create"),
                UpdatePermission = PermissionFor("update") ?? pluginId + ".metadata-update-disabled",
                Fields = fields,
                List = list,
                Sections = sections,
                Relationships = ProjectRelationships(definition, definitions)
            });
        }

        return output;
    }

    private static IReadOnlyList<RuntimeRelationship> ProjectRelationships(
        MetadataDefinitionRecord sourceEntityDefinition,
        IReadOnlyList<MetadataDefinitionRecord> definitions)
    {
        var result = new List<RuntimeRelationship>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        void AddRelationship(RelationshipPayload relationship)
        {
            if (!seen.Add(relationship.Id.Value))
                return;
            var targetReference = relationship.TargetEntity;
            if (targetReference is null)
                return;
            var targetEntity = definitions.FirstOrDefault(item =>
                item.Category == MetadataCategory.Entity &&
                item.Owner == sourceEntityDefinition.Owner &&
                item.Id == targetReference.DeclarationId);
            if (targetEntity?.Entity is null)
                return;

            result.Add(new RuntimeRelationship
            {
                Id = relationship.Id.Value,
                SourceMetadataEntityId = sourceEntityDefinition.Entity!.Id.Value,
                SourceFieldId = ResolveFieldId(relationship.SourceField, definitions),
                TargetMetadataEntityId = targetEntity.Entity.Id.Value,
                TargetFieldId = ResolveFieldId(relationship.TargetField, definitions),
                Cardinality = relationship.Cardinality.ToString(),
                Ownership = relationship.Ownership.ToString(),
                ParentChild = relationship.ParentChild,
                OnDelete = relationship.OnDelete.ToString(),
                OnUpdate = relationship.OnUpdate.ToString(),
                LookupEligible = relationship.LookupEligible,
                ProjectionEligible = relationship.ProjectionEligible
            });
        }

        foreach (var embedded in sourceEntityDefinition.Entity?.Relationships ?? [])
            AddRelationship(embedded);

        foreach (var definition in definitions.Where(item =>
                     item.Category == MetadataCategory.Relationship &&
                     item.Scope == MetadataScope.PluginBase &&
                     item.Owner == sourceEntityDefinition.Owner &&
                     item.Relationship?.SourceEntity?.DeclarationId == sourceEntityDefinition.Id))
        {
            AddRelationship(definition.Relationship!);
        }

        return result;
    }

    private static string ResolveFieldId(MetadataReference? reference, IReadOnlyList<MetadataDefinitionRecord> definitions)
    {
        if (reference is null)
            return "";
        foreach (var definition in definitions)
        {
            if (definition.Field is { } standalone && definition.Id == reference.DeclarationId)
                return standalone.Id.Value;
            var embedded = definition.Entity?.Fields?.FirstOrDefault(field => field.DeclarationId == reference.DeclarationId);
            if (embedded is not null)
                return embedded.Id.Value;
        }

        return "";
    }

    public static RuntimeEntity Apply(RuntimeEntity runtimeEntity, IReadOnlyList<MetadataDefinitionRecord> definitions)
    {
        var entityDefinition = definitions.FirstOrDefault(item =>
            item.Category == MetadataCategory.Entity &&
            item.Scope == MetadataScope.PluginBase &&
            item.Owner.IsPlugin &&
            item.Owner.Plugin.Value == runtimeEntity.PluginId &&
            item.Entity?.Id.Value == (string.IsNullOrWhiteSpace(runtimeEntity.MetadataEntityId) ? runtimeEntity.Id : runtimeEntity.MetadataEntityId));
        if (entityDefinition?.Entity is not { } entity)
            return runtimeEntity;

        var fieldByDeclaration = (entity.Fields ?? []).ToDictionary(item => item.DeclarationId.Value, StringComparer.Ordinal);
        var existingFields = runtimeEntity.Fields.ToDictionary(item => item.Id, StringComparer.Ordinal);
        var canonicalFields = (entity.Fields ?? []).Select(canonical =>
        {
            existingFields.TryGetValue(canonical.Id.Value, out var existing);
            var lookupEntityId = LookupEntityId(canonical, definitions) ?? existing?.LookupEntityId ?? "";
            return CopyRuntimeField(existing, canonical, lookupEntityId);
        }).ToArray();
        var canonicalFieldIds = canonicalFields.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        var fields = canonicalFields.Concat(runtimeEntity.Fields.Where(item => !canonicalFieldIds.Contains(item.Id))).ToArray();

        var formDefinition = definitions.FirstOrDefault(item =>
            item.Category == MetadataCategory.Form &&
            item.Scope == MetadataScope.PluginBase &&
            item.Owner == entityDefinition.Owner &&
            item.Form?.Entity?.DeclarationId == entityDefinition.Id);
        var sections = formDefinition?.Form?.Sections is { } authoredSections
            ? authoredSections.OrderBy(item => item.Order).Select(section => new RuntimeSection
            {
                Id = section.Id,
                Label = section.Label,
                Tab = section.Tab,
                FieldIds = (section.Fields ?? []).Select(reference => FieldId(reference, fieldByDeclaration)).Where(id => id.Length > 0).ToArray(),
                ActionIds = section.ActionIds ?? []
            }).ToArray()
            : runtimeEntity.Sections;
        if (formDefinition is null && sections.Count == 0 && fields.Length > 0)
        {
            sections = [new RuntimeSection { Id = "general", Label = "General", FieldIds = fields.Select(item => item.Id).ToArray() }];
        }

        var listDefinition = definitions.FirstOrDefault(item =>
            item.Category == MetadataCategory.ListTable &&
            item.Scope == MetadataScope.PluginBase &&
            item.Owner == entityDefinition.Owner &&
            item.ListTable?.Entity?.DeclarationId == entityDefinition.Id);
        var list = listDefinition?.ListTable is { } authoredList
            ? ProjectList(authoredList, fieldByDeclaration, runtimeEntity.List)
            : runtimeEntity.List;

        return new RuntimeEntity
        {
            Id = runtimeEntity.Id,
            MetadataEntityId = runtimeEntity.MetadataEntityId,
            PluginId = runtimeEntity.PluginId,
            Name = string.IsNullOrWhiteSpace(entity.Name) ? runtimeEntity.Name : entity.Name,
            Description = string.IsNullOrWhiteSpace(entity.Description) ? runtimeEntity.Description : entity.Description,
            Notice = runtimeEntity.Notice,
            RouteKeys = runtimeEntity.RouteKeys,
            Completeness = runtimeEntity.Completeness,
            Persistence = runtimeEntity.Persistence,
            RecordKind = runtimeEntity.RecordKind,
            SaveCommand = runtimeEntity.SaveCommand,
            Offline = runtimeEntity.Offline,
            Permission = runtimeEntity.Permission,
            CreatePermission = runtimeEntity.CreatePermission,
            UpdatePermission = runtimeEntity.UpdatePermission,
            Entitlement = runtimeEntity.Entitlement,
            RouteDefaults = runtimeEntity.RouteDefaults,
            Fields = fields,
            List = list,
            Sections = sections,
            Details = runtimeEntity.Details,
            Relationships = ProjectRelationships(entityDefinition, definitions),
            Actions = runtimeEntity.Actions
        };
    }

    private static RuntimeList ProjectList(ListTablePayload source, IReadOnlyDictionary<string, FieldPayload> fields, RuntimeList existing)
    {
        var columns = (source.Columns ?? []).OrderBy(item => item.Order)
            .Select(item => FieldId(item.Field, fields)).Where(id => id.Length > 0).ToArray();
        var available = source.AvailableColumns is null
            ? columns
            : source.AvailableColumns.Select(item => FieldId(item, fields)).Where(id => id.Length > 0).ToArray();
        return new RuntimeList
        {
            SchemaVersion = ListTablePayload.SupportedSchemaVersion,
            Columns = columns,
            DefaultSort = source.DefaultSortField is null ? null : FieldId(source.DefaultSortField, fields),
            DefaultDirection = source.DefaultDirection,
            Search = source.Search,
            Filter = source.Filter,
            PageSize = source.PageSize,
            RowActions = source.RowActions ?? [],
            BulkActions = source.BulkActions ?? [],
            AllowCreate = source.AllowCreate,
            AllowView = source.AllowView,
            AllowEdit = source.AllowEdit,
            AllowDelete = source.AllowDelete,
            PrimaryField = source.PrimaryField is null ? null : FieldId(source.PrimaryField, fields),
            AvailableColumns = available,
            MobileSecondary = (source.MobileSecondary ?? []).Select(item => FieldId(item, fields)).Where(id => id.Length > 0).ToArray(),
            MobileStatus = (source.MobileStatus ?? []).Select(item => FieldId(item, fields)).Where(id => id.Length > 0).ToArray(),
            MobileValue = source.MobileValue is null ? null : FieldId(source.MobileValue, fields),
            Groupable = (source.Groupable ?? []).Select(item => FieldId(item, fields)).Where(id => id.Length > 0).ToArray(),
            AllowClone = source.AllowClone,
            DeletePermission = source.DeletePermission,
            CloneOmit = existing.CloneOmit
        };
    }

    private static string LookupEntityId(FieldPayload field, IReadOnlyList<MetadataDefinitionRecord> definitions)
    {
        if (field.Lookup is null)
            return "";
        return definitions.FirstOrDefault(item => item.Id == field.Lookup.DeclarationId && item.Entity is not null)?.Entity?.Id.Value ?? "";
    }

    private static string FieldId(MetadataReference? reference, IReadOnlyDictionary<string, FieldPayload> fields) =>
        reference is not null && fields.TryGetValue(reference.DeclarationId.Value ?? "", out var field) ? field.Id.Value : "";

    private static RuntimeField CopyRuntimeField(RuntimeField? existing, FieldPayload canonical, string lookupEntityId)
    {
        var component = Component(canonical, existing?.Component);
        return new RuntimeField
        {
            Id = canonical.Id.Value,
            Label = canonical.DisplayLabel ?? existing?.Label ?? canonical.Id.Value,
            Description = existing?.Description,
            Component = component,
            Required = canonical.Required,
            ReadOnly = canonical.ReadOnly,
            MaxLength = existing?.MaxLength,
            Precision = canonical.Numeric?.Precision ?? existing?.Precision,
            Scale = canonical.Numeric?.Scale ?? existing?.Scale,
            Minimum = existing?.Minimum,
            Maximum = existing?.Maximum,
            DefaultValue = existing?.DefaultValue,
            LookupEntityId = lookupEntityId.Length == 0 ? null : lookupEntityId,
            Options = existing?.Options ?? [],
            Searchable = existing?.Searchable ?? false,
            Sortable = existing?.Sortable ?? false,
            Filterable = existing?.Filterable ?? false,
            Responsive = existing?.Responsive ?? "always",
            VisibleWhen = existing?.VisibleWhen,
            EnabledWhen = existing?.EnabledWhen,
            CreateMode = existing?.CreateMode ?? "editable",
            EditMode = existing?.EditMode ?? "editable",
            ViewMode = existing?.ViewMode ?? "readonly",
            Permission = existing?.Permission
        };
    }

    private static string Component(FieldPayload field, string? existing) => field.Lookup is not null
        ? "lookup"
        : field.DataType switch
        {
            MetadataFieldType.Text or MetadataFieldType.Identifier => existing is "select" or "barcode" or "multiline" ? existing : "text",
            MetadataFieldType.Integer => "number",
            MetadataFieldType.Decimal or MetadataFieldType.Float or MetadataFieldType.Double => "decimal",
            MetadataFieldType.Boolean => "boolean",
            MetadataFieldType.Date or MetadataFieldType.DateTime => "date",
            _ when existing is not null => existing,
            _ => throw new MetadataRegistrationException($"Metadata field '{field.Id.Value}' uses a type with no registered runtime control mapping.")
        };
}
