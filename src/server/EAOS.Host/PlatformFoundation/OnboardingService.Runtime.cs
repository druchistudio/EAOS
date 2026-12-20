using EAOS.PluginPlatform.Contributions;

namespace EAOS.Host.PlatformFoundation;

public sealed partial class OnboardingService
{
    public RuntimeDocument RuntimeMetadata(string? instanceId, string? applicationCode, AccessActor? actor = null)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "read");
        return Compose(instance, user);
    }

    public RuntimePage RuntimeRecords(string? instanceId, string? applicationCode, string? routeKey, RuntimeListRequest request, AccessActor? actor = null)
    {
        var user = Normalize(actor);
        var entity = RequireEntity(instanceId, applicationCode, routeKey, user, "read");
        var page = RuntimeListEngine.Apply(entity, Load(instanceId, applicationCode, entity), request);
        return new RuntimePage
        {
            Items = page.Items.Select(row => Present(entity, row)).ToArray(),
            Total = page.Total,
            Page = page.Page,
            PageSize = page.PageSize
        };
    }

    public RuntimeRecord RuntimeRecord(string? instanceId, string? applicationCode, string? routeKey, string? recordId, AccessActor? actor = null)
    {
        var user = Normalize(actor);
        var entity = RequireEntity(instanceId, applicationCode, routeKey, user, "read");
        var match = Load(instanceId, applicationCode, entity).FirstOrDefault(row => row.Id == recordId);
        return match is null
            ? throw new OnboardingException(404, "record-not-found", "The record does not exist in this application.")
            : Present(entity, match);
    }

    public RuntimeRecord RuntimeSave(string? instanceId, string? applicationCode, string? routeKey, string? recordId, RuntimeSaveRequest request, AccessActor? actor = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = Normalize(actor);
        var entity = RequireEntity(instanceId, applicationCode, routeKey, user, recordId is null ? "write" : "update");
        if (entity.Persistence != "service")
            throw new RuntimeValidationException("parent-owned", "This record is saved with its parent.");
        if (recordId is not null && !entity.List.AllowEdit && entity.SaveCommand is null)
            throw new RuntimeValidationException("read-only", "This record cannot be edited.");
        if (recordId is null && !entity.List.AllowCreate && entity.SaveCommand is null)
            throw new RuntimeValidationException("read-only", "This record cannot be created.");
        CheckValues(entity, request.Values, recordId is not null);
        try
        {
            RuntimeRecord saved;
            if (PluginContributionRegistry.TryGetHandler(entity.Id, out var handler))
                saved = SaveContributed(instanceId, applicationCode, entity, handler, request, recordId);
            else if (IsMetadataDocument(entity))
                saved = SaveMetadata(instanceId, applicationCode, entity, request, recordId);
            else if (entity.Completeness == "foundation")
                saved = SaveFoundation(instanceId, applicationCode, entity, request);
            else if (entity.SaveCommand is not null)
                saved = DispatchCommand(instanceId, applicationCode, entity, entity.SaveCommand, request, recordId);
            else
                throw new RuntimeValidationException("read-only", "This entity has no save operation.");
            return Present(entity, saved);
        }
        catch (PluginEntityException exception)
        {
            throw new RuntimeValidationException(exception.Code, exception.Message);
        }
        catch (OnboardingException exception)
        {
            throw Map(exception);
        }
    }

    public IReadOnlyList<RuntimeLookupItem> RuntimeLookups(string? instanceId, string? applicationCode, string? routeKey, string? fieldId, AccessActor? actor = null)
    {
        var document = RuntimeMetadata(instanceId, applicationCode, actor);
        var entity = RuntimeMetadataResolver.Find(document, routeKey)
            ?? throw new OnboardingException(404, "entity-not-found", "That entity is not available for the active plugins.");
        var field = entity.Fields.FirstOrDefault(item => item.Id == fieldId)
            ?? throw new OnboardingException(404, "field-not-found", "That field is not on this entity.");
        if (field.LookupEntityId is null)
            throw new OnboardingException(400, "invalid-field", "That field is not a lookup.");
        var target = document.Entities.FirstOrDefault(item => item.Id == field.LookupEntityId)
            ?? throw new OnboardingException(409, "plugin-not-active", "The lookup source is not active for this application.");
        return LookupItems(instanceId, applicationCode, target);
    }

    public ListViewPreference? ReadListPreference(string? instanceId, string? applicationCode, string? routeKey, AccessActor? actor = null)
    {
        var user = Normalize(actor);
        var entity = RequireEntity(instanceId, applicationCode, routeKey, user, "read");
        var instance = Ready(instanceId, applicationCode);
        var database = DatabaseName(instance);
        var fromSql = ReadListPreferenceFromUserSetting(database, user.UserId, entity.Id);
        if (fromSql is not null)
            return fromSql;
        var fromFile = _listPreferences.Read(user.UserId, instance.Id, entity.Id);
        if (fromFile is not null)
        {
            try
            {
                MirrorListPreferenceToUserSetting(database, user.UserId, entity.Id, fromFile);
            }
            catch (OnboardingException)
            {
                // Compatibility read still returns the file-backed preference.
            }
        }

        return fromFile;
    }

    public ListViewPreference SaveListPreference(string? instanceId, string? applicationCode, string? routeKey, ListViewPreference preference, AccessActor? actor = null)
    {
        ArgumentNullException.ThrowIfNull(preference);
        var user = Normalize(actor);
        var entity = RequireEntity(instanceId, applicationCode, routeKey, user, "read");
        ListPreferenceStore.Validate(entity, preference);
        var instance = Ready(instanceId, applicationCode);
        var database = DatabaseName(instance);
        MirrorListPreferenceToUserSetting(database, user.UserId, entity.Id, preference);
        _listPreferences.Write(user.UserId, instance.Id, entity.Id, preference);
        return preference;
    }

    public RuntimeRecord RuntimeDelete(string? instanceId, string? applicationCode, string? routeKey, string? recordId, AccessActor? actor = null)
    {
        var user = Normalize(actor);
        var entity = RequireEntity(instanceId, applicationCode, routeKey, user, "delete");
        var raw = RuntimeMetadataCatalogue.Contributions.SelectMany(item => item.Entities).First(item => item.Id == entity.Id);
        if (!raw.List.AllowDelete)
            throw new RuntimeValidationException("delete-not-supported", "This record cannot be deleted.");
        if (string.IsNullOrWhiteSpace(recordId))
            throw new RuntimeValidationException("invalid-record", "A record id is required.");
        try
        {
            if (!PluginContributionRegistry.TryGetHandler(entity.Id, out var handler))
                throw new RuntimeValidationException("delete-not-supported", "This record cannot be deleted.");
            var instance = Ready(instanceId, applicationCode);
            var session = EntitySession(instance, entity.PluginId);
            var current = handler.List(session).FirstOrDefault(row => row.Id == recordId)
                ?? throw new PluginEntityException("record-not-found", "The record does not exist in this application.");
            handler.Delete(session, recordId);
            return Present(entity, ToPluginRecord(current));
        }
        catch (PluginEntityException exception)
        {
            throw new RuntimeValidationException(exception.Code, exception.Message);
        }
        catch (OnboardingException exception)
        {
            throw Map(exception);
        }
    }

    public RuntimeRecord RuntimeCommand(string? instanceId, string? applicationCode, string? routeKey, string? commandId, RuntimeSaveRequest request, AccessActor? actor = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        var user = Normalize(actor);
        var entity = RequireEntity(instanceId, applicationCode, routeKey, user, "read");
        GuardCommand(instanceId, applicationCode, user, routeKey, commandId);
        if (string.IsNullOrWhiteSpace(commandId) || entity.Actions.All(action => action.CommandId != commandId) && entity.SaveCommand != commandId)
            throw new OnboardingException(404, "command-not-found", "That command is not registered for this entity.");
        try
        {
            return DispatchCommand(instanceId, applicationCode, entity, commandId, request, RuntimeValues.Read(request.Values, "id"));
        }
        catch (OnboardingException exception)
        {
            throw Map(exception);
        }
    }

    private RuntimeRecord DispatchCommand(string? instanceId, string? applicationCode, RuntimeEntity entity, string commandId, RuntimeSaveRequest request, string? recordId)
    {
        if (commandId == "entity.save")
            return RuntimeSave(instanceId, applicationCode, entity.RouteKeys[0], recordId, request);
        if (commandId == entity.PluginId + ".deactivate" && IsMetadataDocument(entity))
            return DeactivateMetadata(instanceId, applicationCode, entity, request, recordId);
        throw new OnboardingException(404, "command-not-found", "That command is not registered.");
    }

    private RuntimeEntity RequireEntity(string? instanceId, string? applicationCode, string? routeKey, AccessActor actor, string operation)
    {
        var instance = Ready(instanceId, applicationCode);
        var raw = RuntimeMetadataCatalogue.Contributions.SelectMany(item => item.Entities).FirstOrDefault(item => item.RouteKeys.Contains(routeKey ?? ""));
        if (raw is null)
            throw new OnboardingException(404, "entity-not-found", "That entity is not available for the active plugins.");
        var permission = operation switch
        {
            "update" => raw.UpdatePermission ?? raw.CreatePermission ?? raw.Permission,
            "write" => raw.CreatePermission ?? raw.UpdatePermission ?? raw.Permission,
            "delete" => raw.List.DeletePermission ?? raw.UpdatePermission ?? raw.Permission,
            _ => raw.Permission
        };
        DemandInstance(instance, actor, operation == "read" ? "read" : "write", permission, raw.Entitlement, true, raw.PluginId);
        return RuntimeMetadataResolver.Find(Compose(instance, actor), routeKey)
            ?? throw new OnboardingException(404, "entity-not-found", "That entity is not available for the active plugins.");
    }

    private StoredInstance Ready(string? instanceId, string? applicationCode)
    {
        if (string.IsNullOrWhiteSpace(applicationCode))
            throw new OnboardingException(400, "application-required", "The application code is required.");
        lock (_gate)
        {
            using var plane = _store.AcquireLock();
            var state = _store.Load();
            var instance = ReadyInstance(state, instanceId, applicationCode);
            PrepareDatabase(state, instance);
            return instance;
        }
    }

    private RuntimeDocument Compose(StoredInstance instance, AccessActor actor)
    {
        var permissions = EffectiveFor(instance, actor);
        var access = LoadAccess();
        var entitlements = new HashSet<string>(StringComparer.Ordinal);
        foreach (var feature in PlatformCatalogue.Features.Where(item => item.ApplicationCode == instance.ApplicationCode))
        {
            var enabled = access.FeatureToggles.All(item => item.InstanceId != instance.Id || item.FeatureId != feature.Id || item.Enabled);
            if (instance.PluginIds.Contains(feature.PluginId) && enabled && (feature.MinimumLevel is null || instance.NumericLevel >= feature.MinimumLevel))
                entitlements.Add(feature.Id);
        }

        return AddLockedMenus(RuntimeMetadataResolver.Resolve(instance.ApplicationCode, instance.PluginIds, permissions, entitlements), instance, permissions, access);
    }

    private void GuardCommand(string? instanceId, string? applicationCode, AccessActor actor, string? routeKey, string? commandId)
    {
        var raw = RuntimeMetadataCatalogue.Contributions.SelectMany(item => item.Entities).FirstOrDefault(item => item.RouteKeys.Contains(routeKey ?? ""));
        var action = raw?.Actions.FirstOrDefault(item => item.CommandId == commandId);
        if (raw is null || action is null)
            return;
        DemandInstance(Ready(instanceId, applicationCode), actor, "write", action.Permission, action.Entitlement, true, raw.PluginId);
        if (raw.Completeness == "foundation")
            throw new RuntimeValidationException("foundation", "This workflow is not complete.");
    }

    private RuntimeRecord SaveContributed(string? instanceId, string? applicationCode, RuntimeEntity entity, IPluginEntityHandler handler, RuntimeSaveRequest request, string? recordId)
    {
        var instance = Ready(instanceId, applicationCode);
        var saved = handler.Save(EntitySession(instance, entity.PluginId), recordId, request.Version, request.Values ?? new Dictionary<string, string?>());
        return ToPluginRecord(saved);
    }

    private PluginEntitySession EntitySession(StoredInstance instance, string pluginId) =>
        new(
            _sql.TenantConnectionString(DatabaseName(instance)),
            DatabaseName(instance),
            TenantDatabaseNames.SchemaForPlugin(pluginId),
            instance.TenantId,
            instance.Id,
            instance.ApplicationCode);

    private static RuntimeRecord ToPluginRecord(PluginRuntimeRecord record) => new()
    {
        Id = record.Id,
        Version = record.Version,
        Values = record.Values ?? []
    };

    private static RuntimeRecord Present(RuntimeEntity entity, RuntimeRecord record)
    {
        var allowed = entity.Fields.Select(field => field.Id).ToHashSet(StringComparer.Ordinal);
        return new RuntimeRecord
        {
            Id = record.Id,
            Version = record.Version,
            Values = record.Values.Where(pair => allowed.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value),
            Details = record.Details
        };
    }

    private List<RuntimeRecord> Load(string? instanceId, string? applicationCode, RuntimeEntity entity)
    {
        if (PluginContributionRegistry.TryGetHandler(entity.Id, out var handler))
        {
            var instance = Ready(instanceId, applicationCode);
            return handler.List(EntitySession(instance, entity.PluginId)).Select(ToPluginRecord).ToList();
        }

        if (IsMetadataDocument(entity))
            return ListMetadata(instanceId, applicationCode, entity);
        if (entity.Completeness == "foundation")
            return ListRecords(instanceId, entity.PluginId, applicationCode).Where(row => row.Kind == entity.RecordKind).Select(ToFoundation).ToList();
        if (string.IsNullOrWhiteSpace(entity.RecordKind))
            return [];
        throw new OnboardingException(404, "entity-not-found", "That entity has no query.");
    }

    private IReadOnlyList<RuntimeLookupItem> LookupItems(string? instanceId, string? applicationCode, RuntimeEntity target) =>
        Load(instanceId, applicationCode, target).Select(row => new RuntimeLookupItem
        {
            Id = row.Id,
            Label = RuntimeValues.Read(row.Values, "name")
                ?? RuntimeValues.Read(row.Values, "title")
                ?? RuntimeValues.Read(row.Values, "sku")
                ?? RuntimeValues.Read(row.Values, "code")
                ?? row.Id
        }).ToArray();

    private RuntimeRecord SaveFoundation(string? instanceId, string? applicationCode, RuntimeEntity entity, RuntimeSaveRequest request)
    {
        var values = request.Values ?? [];
        var amountText = RuntimeValues.Read(values, "amount");
        decimal? amount = string.IsNullOrWhiteSpace(amountText) || amountText == "0" || amountText == "0.00" ? null : RuntimeValues.Decimal(values, "amount", 2);
        var saved = SavePluginDocument(instanceId, applicationCode, entity, new PluginRecordInput
        {
            Kind = entity.RecordKind,
            Title = RuntimeValues.Read(values, "title"),
            ReferenceId = RuntimeValues.Read(values, "referenceId"),
            Amount = amount
        }, values, null);
        return ToFoundation(saved);
    }

    private static void CheckValues(RuntimeEntity entity, IReadOnlyDictionary<string, string?>? values, bool editing)
    {
        foreach (var key in values?.Keys ?? [])
        {
            if (key == "id")
                continue;
            if (entity.Fields.All(field => field.Id != key))
                throw new RuntimeValidationException("invalid-field", $"Unknown field '{key}'.", [new RuntimeFieldError(key, "This field is not defined.")]);
        }

        foreach (var field in entity.Fields.Where(item => item.Required))
        {
            var mode = editing ? field.EditMode : field.CreateMode;
            if (mode == "hidden")
                continue;
            if (string.IsNullOrWhiteSpace(RuntimeValues.Read(values, field.Id)))
                throw new RuntimeValidationException("required", $"{field.Label} is required.", [new RuntimeFieldError(field.Id, $"{field.Label} is required.")]);
        }
    }

    private static RuntimeRecord ToFoundation(PluginRecordView record)
    {
        var values = ReadPayload(record.Payload);
        values["title"] = record.Title;
        values["referenceId"] = record.ReferenceId;
        values["amount"] = record.Amount is decimal amount ? RuntimeValues.Text(amount, 2) : "";
        return new RuntimeRecord { Id = record.Id, Values = values };
    }

    private static string Required(IReadOnlyDictionary<string, string?> values, string? fallback, string key)
    {
        var value = RuntimeValues.Read(values, key);
        if (string.IsNullOrWhiteSpace(value))
            value = fallback;
        if (string.IsNullOrWhiteSpace(value))
            throw new RuntimeValidationException("required", $"{key} is required.", [new RuntimeFieldError(key, $"{key} is required.")]);
        return value;
    }

    public RuntimeDashboard RuntimeDashboard(string? instanceId, string? applicationCode, AccessActor? actor = null)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "read");
        var events = new List<RuntimeDashboardEvent>();
        var profile = ApplicationConfiguration(instance.Id);
        string? plan = null;
        if (!string.IsNullOrWhiteSpace(profile))
        {
            using var json = System.Text.Json.JsonDocument.Parse(profile);
            if (json.RootElement.TryGetProperty("planName", out var planName))
                plan = planName.GetString();
        }

        return new RuntimeDashboard
        {
            ApplicationCode = instance.ApplicationCode,
            PlanName = plan,
            ValuationMethod = "",
            ProductCount = 0,
            LowStockCount = 0,
            StockValue = RuntimeValues.Text(0m, 2),
            PurchaseCount = 0,
            PurchaseAmount = RuntimeValues.Text(0m, 2),
            SalesCount = 0,
            SalesAmount = RuntimeValues.Text(0m, 2),
            Recent = events
        };
    }

    private static bool IsMetadataDocument(RuntimeEntity entity) =>
        entity.Completeness == "operational" && !string.IsNullOrWhiteSpace(entity.RecordKind);

    private List<RuntimeRecord> ListMetadata(string? instanceId, string? applicationCode, RuntimeEntity entity) =>
        ListRecords(instanceId, entity.PluginId, applicationCode).Where(row => row.Kind == entity.RecordKind).Select(ToMetadata).ToList();

    private RuntimeRecord SaveMetadata(string? instanceId, string? applicationCode, RuntimeEntity entity, RuntimeSaveRequest request, string? recordId)
    {
        var values = new Dictionary<string, string?>(request.Values ?? [], StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(RuntimeValues.Read(values, "isActive")))
            values["isActive"] = "true";
        var codeField = entity.Fields.First(field => field.Id.EndsWith("Code", StringComparison.Ordinal)).Id;
        var nameField = entity.Fields.First(field => field.Id.EndsWith("Name", StringComparison.Ordinal)).Id;
        var code = RuntimeValues.Read(values, codeField) ?? "";
        var saved = SavePluginDocument(instanceId, applicationCode, entity, new PluginRecordInput
        {
            Kind = entity.RecordKind,
            Title = RuntimeValues.Read(values, nameField),
            ReferenceId = RuntimeValues.Read(values, "warehouseId")
        }, values, recordId, codeField, code);
        return ToMetadata(saved);
    }

    private RuntimeRecord DeactivateMetadata(string? instanceId, string? applicationCode, RuntimeEntity entity, RuntimeSaveRequest request, string? recordId)
    {
        var id = Required(request.Values ?? [], recordId, "id");
        var current = ListMetadata(instanceId, applicationCode, entity).FirstOrDefault(row => row.Id == id)
            ?? throw new OnboardingException(404, "record-not-found", "The record does not exist in this application.");
        var values = new Dictionary<string, string?>(current.Values, StringComparer.Ordinal) { ["isActive"] = "false" };
        return SaveMetadata(instanceId, applicationCode, entity, new RuntimeSaveRequest { Version = current.Version, Values = values }, id);
    }

    private PluginRecordView SavePluginDocument(string? instanceId, string? applicationCode, RuntimeEntity entity, PluginRecordInput input, IReadOnlyDictionary<string, string?> values, string? recordId, string? uniqueField = null, string? uniqueValue = null)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = ReadyInstance(state, instanceId, applicationCode);
            var plugin = ActivePlugin(instance, entity.PluginId);
            ValidateWorkflow(instance, plugin, input.Kind ?? "", input);
            var existing = _sql.List(DatabaseName(instance), plugin.Id).Where(row => row.Kind == input.Kind).ToList();
            StoredRecord? current = null;
            if (!string.IsNullOrWhiteSpace(recordId))
            {
                current = existing.FirstOrDefault(row => row.Id == recordId)
                    ?? throw new OnboardingException(404, "record-not-found", "The record does not exist in this application.");
                var storedVersion = VersionOf(ReadPayload(current.Payload));
                var sent = VersionOf(values);
                if (storedVersion != 0 && sent != 0 && sent != storedVersion)
                    throw new OnboardingException(409, "version-conflict", "This record was changed by someone else.");
            }

            if (!string.IsNullOrWhiteSpace(uniqueField) && !string.IsNullOrWhiteSpace(uniqueValue))
            {
                var duplicate = existing.Any(row => row.Id != recordId && string.Equals(RuntimeValues.Read(ReadPayload(row.Payload), uniqueField), uniqueValue, StringComparison.OrdinalIgnoreCase));
                if (duplicate)
                    throw new RuntimeValidationException("duplicate-code", "That code is already used.", [new RuntimeFieldError(uniqueField, "That code is already used.")]);
            }

            var nextVersion = current is null ? 1 : VersionOf(ReadPayload(current.Payload)) + 1;
            var payloadValues = values.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
            payloadValues["version"] = nextVersion.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var record = new StoredRecord
            {
                Id = current?.Id ?? "rec-" + Guid.NewGuid().ToString("N")[..8],
                Kind = input.Kind ?? "",
                Title = (input.Title ?? "").Trim(),
                ReferenceId = string.IsNullOrWhiteSpace(input.ReferenceId) ? null : input.ReferenceId.Trim(),
                Amount = input.Amount,
                Payload = System.Text.Json.JsonSerializer.Serialize(payloadValues)
            };
            if (record.Title.Length is < 1 or > 200)
                throw new OnboardingException(400, "invalid-record", "A title is required.");
            if (current is null)
                _sql.Insert(DatabaseName(instance), plugin.Id, record);
            else
                _sql.Update(DatabaseName(instance), plugin.Id, record);
            return ToView(plugin.Id, record);
        }
    }

    private static RuntimeRecord ToMetadata(PluginRecordView record)
    {
        var values = ReadPayload(record.Payload);
        if (!values.ContainsKey("warehouseId") && !string.IsNullOrWhiteSpace(record.ReferenceId))
            values["warehouseId"] = record.ReferenceId;
        return new RuntimeRecord { Id = record.Id, Version = VersionOf(values), Values = values };
    }

    private static Dictionary<string, string?> ReadPayload(string? payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
            return new Dictionary<string, string?>(StringComparer.Ordinal);
        var parsed = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string?>>(payload);
        return parsed is null
            ? new Dictionary<string, string?>(StringComparer.Ordinal)
            : new Dictionary<string, string?>(parsed, StringComparer.Ordinal);
    }

    private static int VersionOf(IReadOnlyDictionary<string, string?> values)
    {
        var text = RuntimeValues.Read(values, "version");
        return int.TryParse(text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var version) ? version : 0;
    }

    private static RuntimeValidationException Map(OnboardingException exception)
    {
        var field = exception.Code switch
        {
            "sku-taken" or "invalid-product" => "sku",
            "barcode-taken" or "invalid-barcode" => "code",
            "version-conflict" => "version",
            "attribute-unknown" or "attribute-required" => "attributeId",
            "invalid-category" or "category-taken" => "name",
            "invalid-unit" => "quantityPrecision",
            "invalid-valuation" => "method",
            "invalid-variant" => "sku",
            _ => ""
        };
        IReadOnlyList<RuntimeFieldError> fields = field.Length == 0 ? [] : [new RuntimeFieldError(field, exception.Message)];
        return new RuntimeValidationException(exception.Code, exception.Message, fields);
    }
}
