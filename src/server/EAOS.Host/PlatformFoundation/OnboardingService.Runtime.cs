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
        if (entity.Id == "inventory.valuation")
            return Present(entity, ValuationRecord(instanceId, applicationCode));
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
        GuardProductDetails(instanceId, applicationCode, user, entity, request);
        GuardStockPost(instanceId, applicationCode, user, entity, request);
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
            if (IsMetadataDocument(entity))
                saved = SaveMetadata(instanceId, applicationCode, entity, request, recordId);
            else if (entity.Completeness == "foundation")
                saved = SaveFoundation(instanceId, applicationCode, entity, request);
            else if (entity.SaveCommand is not null)
                saved = DispatchCommand(instanceId, applicationCode, entity, entity.SaveCommand, request, recordId);
            else
                saved = entity.Id switch
                {
                    "product-catalogue.product" => SaveProductRecord(instanceId, applicationCode, request, recordId),
                    "product-catalogue.category" => SaveNamed(instanceId, applicationCode, request, recordId, true, SaveCategory),
                    "product-catalogue.brand" => SaveNamed(instanceId, applicationCode, request, recordId, false, SaveBrand),
                    "product-catalogue.unit" => SaveUnitRecord(instanceId, applicationCode, request, recordId),
                    "product-catalogue.attribute" => SaveNamed(instanceId, applicationCode, request, recordId, false, SaveAttribute),
                    "inventory.location" => SaveLocationRecord(instanceId, applicationCode, request, recordId),
                    _ => throw new RuntimeValidationException("read-only", "This entity has no save operation.")
                };
            return Present(entity, saved);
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
            if (entity.Id == "product-catalogue.product")
            {
                var current = RuntimeRecord(instanceId, applicationCode, routeKey, recordId, actor);
                if (string.Equals(current.Values.GetValueOrDefault("status"), "archived", StringComparison.OrdinalIgnoreCase))
                    throw new RuntimeValidationException("already-archived", "This product is already archived.");
                return Present(entity, ToProduct(ArchiveProduct(instanceId, applicationCode, recordId)));
            }

            throw new RuntimeValidationException("delete-not-supported", "This record cannot be deleted.");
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
        GuardCommand(instanceId, applicationCode, user, routeKey, commandId, request);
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
        var values = request.Values ?? [];
        return commandId switch
        {
            "inventory.post-stock" => PostStockRecord(instanceId, applicationCode, values),
            "inventory.set-valuation" => SaveValuation(instanceId, applicationCode, values),
            "product-catalogue.archive" => ToProduct(ArchiveProduct(instanceId, applicationCode, Required(values, recordId, "id"))),
            "product-catalogue.add-barcode" => ToProduct(AddBarcode(instanceId, applicationCode, Required(values, recordId, "id"), new BarcodeInput
            {
                Code = Required(values, null, "code"),
                IsPrimary = RuntimeValues.Flag(values, "isPrimary")
            })),
            "product-catalogue.save-variant" => ToProduct(SaveVariant(instanceId, applicationCode, Required(values, recordId, "id"), VariantFrom(new RuntimeDetailInput
            {
                Id = RuntimeValues.Read(values, "variantId"),
                Values = new Dictionary<string, string?>(values),
                Details = request.Details
            }, ListAttributes(instanceId, applicationCode)))),
            "entity.save" => RuntimeSave(instanceId, applicationCode, entity.RouteKeys[0], recordId, request),
            "warehouse-management.deactivate" => DeactivateMetadata(instanceId, applicationCode, entity, request, recordId),
            _ => throw new OnboardingException(404, "command-not-found", "That command is not registered.")
        };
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
            "write" => raw.Id == "inventory.stock-post" ? null : raw.CreatePermission ?? raw.UpdatePermission ?? raw.Permission,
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

    private void GuardProductDetails(string? instanceId, string? applicationCode, AccessActor actor, RuntimeEntity entity, RuntimeSaveRequest request)
    {
        if (entity.Id != "product-catalogue.product" || request.Details is null)
            return;
        var instance = Ready(instanceId, applicationCode);
        if (request.Details.ContainsKey("barcodes"))
            DemandInstance(instance, actor, "write", "product.barcode.manage", null, true, entity.PluginId);
        if (request.Details.ContainsKey("variants"))
            DemandInstance(instance, actor, "write", "product.variant.manage", null, true, entity.PluginId);
    }

    private void GuardStockPost(string? instanceId, string? applicationCode, AccessActor actor, RuntimeEntity entity, RuntimeSaveRequest request)
    {
        if (entity.Id != "inventory.stock-post" && entity.SaveCommand != "inventory.post-stock")
            return;
        var permission = PermissionCatalogue.StockPostPermission(RuntimeValues.Read(request.Values, "kind"))
            ?? throw new RuntimeValidationException("invalid-field", "The stock movement kind is not valid.");
        DemandInstance(Ready(instanceId, applicationCode), actor, "write", permission, null, true, "inventory");
    }

    private void GuardCommand(string? instanceId, string? applicationCode, AccessActor actor, string? routeKey, string? commandId, RuntimeSaveRequest request)
    {
        var raw = RuntimeMetadataCatalogue.Contributions.SelectMany(item => item.Entities).FirstOrDefault(item => item.RouteKeys.Contains(routeKey ?? ""));
        var action = raw?.Actions.FirstOrDefault(item => item.CommandId == commandId);
        if (raw is null || action is null)
            return;
        DemandInstance(Ready(instanceId, applicationCode), actor, "write", action.Permission, action.Entitlement, true, raw.PluginId);
        if (commandId is "sales.bulk-discount" or "sales.advanced-discount")
            throw new RuntimeValidationException("foundation", "This sales workflow is not complete.");
        if (commandId == "inventory.post-stock")
            GuardStockPost(instanceId, applicationCode, actor, raw, request);
    }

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
        if (IsMetadataDocument(entity))
            return ListMetadata(instanceId, applicationCode, entity);
        if (entity.Completeness == "foundation")
            return ListRecords(instanceId, entity.PluginId, applicationCode).Where(row => row.Kind == entity.RecordKind).Select(ToFoundation).ToList();
        return entity.Id switch
        {
            "product-catalogue.product" => ProductRows(instanceId, applicationCode),
            "product-catalogue.category" => ListCategories(instanceId, applicationCode).Select(row => NamedRecord(row.Id, row.Version, row.Name, row.Status, ("parentId", row.ParentId))).ToList(),
            "product-catalogue.brand" => ListBrands(instanceId, applicationCode).Select(row => NamedRecord(row.Id, row.Version, row.Name, row.Status)).ToList(),
            "product-catalogue.unit" => ListUnits(instanceId, applicationCode).Select(row => new RuntimeRecord
            {
                Id = row.Id,
                Version = row.Version,
                Values = new Dictionary<string, string?> { ["code"] = row.Code, ["name"] = row.Name, ["quantityPrecision"] = row.QuantityPrecision.ToString(System.Globalization.CultureInfo.InvariantCulture), ["version"] = row.Version.ToString(System.Globalization.CultureInfo.InvariantCulture) }
            }).ToList(),
            "product-catalogue.attribute" => ListAttributes(instanceId, applicationCode).Select(row => NamedRecord(row.Id, row.Version, row.Name, row.Status)).ToList(),
            "product-catalogue.variant" => ListProducts(instanceId, applicationCode).SelectMany(product => product.Variants.Select(variant => VariantRecord(product, variant))).ToList(),
            "product-catalogue.barcode" => ListProducts(instanceId, applicationCode).SelectMany(product => product.Barcodes.Select(barcode => new RuntimeRecord
            {
                Id = barcode.Id,
                Values = new Dictionary<string, string?> { ["code"] = barcode.Code, ["isPrimary"] = barcode.IsPrimary ? "true" : "false" }
            })).ToList(),
            "inventory.location" => ListLocations(instanceId, applicationCode).Select(row => NamedRecord(row.Id, row.Version, row.Name, row.Status, ("code", row.Code))).ToList(),
            "inventory.stock-lot" => Stock(instanceId, applicationCode).Select(ToLot).ToList(),
            "inventory.movement" => StockMovements(instanceId, applicationCode).Select(ToMovement).ToList(),
            "inventory.stock-post" => [],
            "inventory.valuation" => [ValuationRecord(instanceId, applicationCode)],
            "inventory.report" or "inventory.valuation-analysis" => StockReport(instanceId, applicationCode).Valuation.Select(ToValuationLine).ToList(),
            "sales.profit-analysis" => [],
            "inventory.low-stock" => StockReport(instanceId, applicationCode).LowStock.Select(row => new RuntimeRecord
            {
                Id = row.ProductId,
                Values = new Dictionary<string, string?>
                {
                    ["sku"] = row.Sku,
                    ["name"] = row.Name,
                    ["onHand"] = RuntimeValues.Text(row.OnHand, 4),
                    ["reorderLevel"] = RuntimeValues.Text(row.ReorderLevel, 4)
                }
            }).ToList(),
            _ => throw new OnboardingException(404, "entity-not-found", "That entity has no query.")
        };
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

    private List<RuntimeRecord> ProductRows(string? instanceId, string? applicationCode)
    {
        var attributes = ListAttributes(instanceId, applicationCode);
        return ListProducts(instanceId, applicationCode).Select(product => ToProduct(product, attributes)).ToList();
    }

    private RuntimeRecord SaveProductRecord(string? instanceId, string? applicationCode, RuntimeSaveRequest request, string? recordId)
    {
        var values = request.Values ?? [];
        var attributes = ListAttributes(instanceId, applicationCode);
        var barcodes = (request.Details?.GetValueOrDefault("barcodes") ?? [])
            .Where(row => string.IsNullOrWhiteSpace(row.Id))
            .Select(row => new BarcodeInput { Code = RuntimeValues.Read(row.Values, "code"), IsPrimary = RuntimeValues.Flag(row.Values, "isPrimary") })
            .ToArray();
        var variants = (request.Details?.GetValueOrDefault("variants") ?? []).Select(row => VariantFrom(row, attributes)).ToArray();
        var saved = SaveProductGraph(instanceId, applicationCode, new ProductInput
        {
            Id = recordId,
            Sku = RuntimeValues.Read(values, "sku"),
            Name = RuntimeValues.Read(values, "name"),
            Description = RuntimeValues.Read(values, "description"),
            ProductType = RuntimeValues.Read(values, "productType"),
            CategoryId = RuntimeValues.Read(values, "categoryId"),
            BrandId = RuntimeValues.Read(values, "brandId"),
            UnitId = RuntimeValues.Read(values, "unitId"),
            Hsn = RuntimeValues.Read(values, "hsn"),
            TaxClass = RuntimeValues.Read(values, "taxClass"),
            Mrp = RuntimeValues.Decimal(values, "mrp", 2),
            SellingPrice = RuntimeValues.Decimal(values, "sellingPrice", 2),
            PurchasePrice = RuntimeValues.Decimal(values, "purchasePrice", 2),
            CostPrice = PreservedCost(instanceId, applicationCode, values, recordId),
            ReorderLevel = RuntimeValues.Decimal(values, "reorderLevel", 4),
            ImageRef = RuntimeValues.Read(values, "imageRef"),
            Version = request.Version == 0 ? null : request.Version
        }, barcodes, variants);
        return ToProduct(saved, attributes);
    }

    private decimal PreservedCost(string? instanceId, string? applicationCode, IReadOnlyDictionary<string, string?> values, string? recordId)
    {
        if (recordId is not null && !values.ContainsKey("costPrice"))
        {
            var existing = ListProducts(instanceId, applicationCode).FirstOrDefault(item => item.Id == recordId);
            if (existing is not null)
                return existing.CostPrice;
        }

        return RuntimeValues.Decimal(values, "costPrice", 2);
    }

    private RuntimeRecord SaveNamed(string? instanceId, string? applicationCode, RuntimeSaveRequest request, string? recordId, bool parent, Func<string?, string?, NamedInput, CategoryView> save)
    {
        var saved = save(instanceId, applicationCode, NamedInputFrom(request, recordId, parent));
        return NamedRecord(saved.Id, saved.Version, saved.Name, saved.Status, parent ? ("parentId", saved.ParentId) : null);
    }

    private RuntimeRecord SaveNamed(string? instanceId, string? applicationCode, RuntimeSaveRequest request, string? recordId, bool parent, Func<string?, string?, NamedInput, BrandView> save)
    {
        var saved = save(instanceId, applicationCode, NamedInputFrom(request, recordId, false));
        return NamedRecord(saved.Id, saved.Version, saved.Name, saved.Status);
    }

    private RuntimeRecord SaveNamed(string? instanceId, string? applicationCode, RuntimeSaveRequest request, string? recordId, bool parent, Func<string?, string?, NamedInput, AttributeView> save)
    {
        var saved = save(instanceId, applicationCode, NamedInputFrom(request, recordId, false));
        return NamedRecord(saved.Id, saved.Version, saved.Name, saved.Status);
    }

    private RuntimeRecord SaveUnitRecord(string? instanceId, string? applicationCode, RuntimeSaveRequest request, string? recordId)
    {
        var values = request.Values ?? [];
        var saved = SaveUnit(instanceId, applicationCode, new NamedInput
        {
            Id = recordId,
            Code = RuntimeValues.Read(values, "code"),
            Name = RuntimeValues.Read(values, "name"),
            QuantityPrecision = RuntimeValues.Integer(values, "quantityPrecision"),
            Version = request.Version == 0 ? null : request.Version
        });
        return new RuntimeRecord
        {
            Id = saved.Id,
            Version = saved.Version,
            Values = new Dictionary<string, string?>
            {
                ["code"] = saved.Code,
                ["name"] = saved.Name,
                ["quantityPrecision"] = saved.QuantityPrecision.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["version"] = saved.Version.ToString(System.Globalization.CultureInfo.InvariantCulture)
            }
        };
    }

    private RuntimeRecord SaveLocationRecord(string? instanceId, string? applicationCode, RuntimeSaveRequest request, string? recordId)
    {
        var values = request.Values ?? [];
        var saved = SaveLocation(instanceId, applicationCode, new NamedInput
        {
            Id = recordId,
            Code = RuntimeValues.Read(values, "code"),
            Name = RuntimeValues.Read(values, "name"),
            Version = request.Version == 0 ? null : request.Version
        });
        return NamedRecord(saved.Id, saved.Version, saved.Name, saved.Status, ("code", saved.Code));
    }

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
        try
        {
            PostDocumentStock(instanceId, applicationCode, entity, values, saved.Id);
        }
        catch
        {
            DeletePluginDocument(instanceId, applicationCode, entity.PluginId, saved.Id);
            throw;
        }

        return ToFoundation(saved);
    }

    private RuntimeRecord SaveValuation(string? instanceId, string? applicationCode, IReadOnlyDictionary<string, string?> values)
    {
        SetValuation(instanceId, applicationCode, new ValuationInput
        {
            Method = RuntimeValues.Read(values, "method"),
            AllowNegativeStock = RuntimeValues.Flag(values, "allowNegativeStock")
        });
        return ValuationRecord(instanceId, applicationCode);
    }

    private RuntimeRecord PostStockRecord(string? instanceId, string? applicationCode, IReadOnlyDictionary<string, string?> values)
    {
        var key = RuntimeValues.Read(values, "idempotencyKey");
        if (string.IsNullOrWhiteSpace(key))
            key = "run-" + Guid.NewGuid().ToString("N")[..12];
        var variant = RuntimeValues.Read(values, "variantId");
        var counter = RuntimeValues.Read(values, "counterLocationId");
        var posted = PostStock(instanceId, applicationCode, new StockPostInput
        {
            Kind = RuntimeValues.Read(values, "kind"),
            ProductId = RuntimeValues.Read(values, "productId"),
            VariantId = string.IsNullOrWhiteSpace(variant) ? null : variant,
            LocationId = RuntimeValues.Read(values, "locationId"),
            CounterLocationId = string.IsNullOrWhiteSpace(counter) ? null : counter,
            Quantity = RuntimeValues.Decimal(values, "quantity", 4),
            Mrp = RuntimeValues.Decimal(values, "mrp", 2),
            UnitCost = RuntimeValues.Decimal(values, "unitCost", 2),
            BatchReference = RuntimeValues.Read(values, "batchReference"),
            SerialNumber = RuntimeValues.Read(values, "serialNumber"),
            Note = RuntimeValues.Read(values, "note"),
            IdempotencyKey = key
        });
        return new RuntimeRecord
        {
            Id = posted.IdempotencyKey,
            Values = new Dictionary<string, string?>
            {
                ["kind"] = posted.Kind,
                ["idempotencyKey"] = posted.IdempotencyKey,
                ["quantity"] = RuntimeValues.Text(posted.Movements.Sum(item => item.Quantity), 4)
            }
        };
    }

    private RuntimeRecord ValuationRecord(string? instanceId, string? applicationCode)
    {
        var current = Valuation(instanceId, applicationCode);
        return new RuntimeRecord
        {
            Id = "current",
            Version = 1,
            Values = new Dictionary<string, string?>
            {
                ["method"] = current.Method,
                ["allowNegativeStock"] = current.AllowNegativeStock ? "true" : "false"
            }
        };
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

    private static NamedInput NamedInputFrom(RuntimeSaveRequest request, string? recordId, bool parent) => new()
    {
        Id = recordId,
        Name = RuntimeValues.Read(request.Values, "name"),
        ParentId = parent ? EmptyToNull(RuntimeValues.Read(request.Values, "parentId")) : null,
        Version = request.Version == 0 ? null : request.Version
    };

    private VariantInput VariantFrom(RuntimeDetailInput row, IReadOnlyList<AttributeView> attributes)
    {
        var pairs = (row.Details?.GetValueOrDefault("attributeValues") ?? []).Select(item =>
        {
            var id = RuntimeValues.Read(item.Values, "attributeId") ?? "";
            var match = attributes.FirstOrDefault(attribute => attribute.Id == id) ?? attributes.FirstOrDefault(attribute => string.Equals(attribute.Name, id, StringComparison.OrdinalIgnoreCase));
            return new AttributeValueInput { Name = match?.Name ?? id, Value = RuntimeValues.Read(item.Values, "value") };
        }).ToList();
        return new VariantInput
        {
            Id = string.IsNullOrWhiteSpace(row.Id) ? null : row.Id,
            Sku = RuntimeValues.Read(row.Values, "sku"),
            Name = RuntimeValues.Read(row.Values, "name"),
            Attributes = pairs,
            Version = row.Version == 0 ? null : row.Version
        };
    }

    private RuntimeRecord ToProduct(ProductView product, IReadOnlyList<AttributeView>? attributes = null)
    {
        var known = attributes?.ToList();
        return new RuntimeRecord
        {
            Id = product.Id,
            Version = product.Version,
            Values = new Dictionary<string, string?>
            {
                ["sku"] = product.Sku,
                ["name"] = product.Name,
                ["description"] = product.Description,
                ["productType"] = product.ProductType,
                ["categoryId"] = product.CategoryId,
                ["brandId"] = product.BrandId,
                ["unitId"] = product.UnitId,
                ["hsn"] = product.Hsn,
                ["taxClass"] = product.TaxClass,
                ["mrp"] = RuntimeValues.Text(product.Mrp, 2),
                ["sellingPrice"] = RuntimeValues.Text(product.SellingPrice, 2),
                ["purchasePrice"] = RuntimeValues.Text(product.PurchasePrice, 2),
                ["costPrice"] = RuntimeValues.Text(product.CostPrice, 2),
                ["reorderLevel"] = RuntimeValues.Text(product.ReorderLevel, 4),
                ["imageRef"] = product.ImageRef,
                ["status"] = product.Status,
                ["version"] = product.Version.ToString(System.Globalization.CultureInfo.InvariantCulture)
            },
            Details = new Dictionary<string, List<RuntimeRecord>>
            {
                ["barcodes"] = product.Barcodes.Select(row => new RuntimeRecord
                {
                    Id = row.Id,
                    Values = new Dictionary<string, string?> { ["code"] = row.Code, ["isPrimary"] = row.IsPrimary ? "true" : "false" }
                }).ToList(),
                ["variants"] = product.Variants.Select(row => VariantRecord(product, row, known)).ToList()
            }
        };
    }

    private static RuntimeRecord VariantRecord(ProductView product, VariantView variant, List<AttributeView>? attributes = null) => new()
    {
        Id = variant.Id,
        Version = variant.Version,
        Values = new Dictionary<string, string?>
        {
            ["sku"] = variant.Sku,
            ["name"] = variant.Name,
            ["productId"] = product.Id,
            ["version"] = variant.Version.ToString(System.Globalization.CultureInfo.InvariantCulture)
        },
        Details = new Dictionary<string, List<RuntimeRecord>>
        {
            ["attributeValues"] = variant.Attributes.Select(pair => new RuntimeRecord
            {
                Id = pair.Name ?? "",
                Values = new Dictionary<string, string?>
                {
                    ["attributeId"] = attributes?.FirstOrDefault(item => string.Equals(item.Name, pair.Name, StringComparison.OrdinalIgnoreCase))?.Id ?? pair.Name,
                    ["value"] = pair.Value
                }
            }).ToList()
        }
    };

    private static RuntimeRecord ToLot(StockLotView lot) => new()
    {
        Id = lot.LotId,
        Values = new Dictionary<string, string?>
        {
            ["productName"] = lot.ProductName,
            ["variantName"] = lot.VariantName,
            ["locationName"] = lot.LocationName,
            ["quantity"] = RuntimeValues.Text(lot.Quantity, 4),
            ["mrp"] = RuntimeValues.Text(lot.Mrp, 2),
            ["purchaseCost"] = RuntimeValues.Text(lot.PurchaseCost, 2),
            ["batchReference"] = lot.BatchReference,
            ["serialNumber"] = lot.SerialNumber
        }
    };

    private static RuntimeRecord ToMovement(MovementView movement) => new()
    {
        Id = movement.Id,
        Values = new Dictionary<string, string?>
        {
            ["kind"] = movement.Kind,
            ["quantity"] = RuntimeValues.Text(movement.Quantity, 4),
            ["mrp"] = RuntimeValues.Text(movement.Mrp, 2),
            ["unitCost"] = RuntimeValues.Text(movement.UnitCost, 2),
            ["createdAtUtc"] = movement.CreatedAtUtc.ToString("O")
        }
    };

    private static RuntimeRecord ToValuationLine(ValuationLineView line) => new()
    {
        Id = line.ProductId + ":" + line.LocationId,
        Values = new Dictionary<string, string?>
        {
            ["sku"] = line.Sku,
            ["name"] = line.Name,
            ["locationName"] = line.LocationName,
            ["quantity"] = RuntimeValues.Text(line.Quantity, 4),
            ["unitCost"] = RuntimeValues.Text(line.UnitCost, 2),
            ["value"] = RuntimeValues.Text(line.Value, 2)
        }
    };

    private static RuntimeRecord ToFoundation(PluginRecordView record)
    {
        var values = ReadPayload(record.Payload);
        values["title"] = record.Title;
        values["referenceId"] = record.ReferenceId;
        values["amount"] = record.Amount is decimal amount ? RuntimeValues.Text(amount, 2) : "";
        return new RuntimeRecord { Id = record.Id, Values = values };
    }

    private static RuntimeRecord NamedRecord(string id, int version, string name, string status, (string Key, string? Value)? extra = null)
    {
        var values = new Dictionary<string, string?>
        {
            ["name"] = name,
            ["status"] = status,
            ["version"] = version.ToString(System.Globalization.CultureInfo.InvariantCulture)
        };
        if (extra is not null)
            values[extra.Value.Key] = extra.Value.Value;
        return new RuntimeRecord { Id = id, Version = version, Values = values };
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

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    public RuntimeDashboard RuntimeDashboard(string? instanceId, string? applicationCode, AccessActor? actor = null)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "read");
        var events = new List<RuntimeDashboardEvent>();
        var products = 0;
        var lowStock = 0;
        var stockValue = 0m;
        var valuation = "";
        if (instance.ApplicationCode == PlatformCatalogue.Commerce && instance.PluginIds.Contains("product-catalogue"))
            products = ListProducts(instance.Id, instance.ApplicationCode).Count;
        if (instance.ApplicationCode == PlatformCatalogue.Commerce && instance.PluginIds.Contains("inventory"))
        {
            var report = StockReport(instance.Id, instance.ApplicationCode);
            lowStock = report.LowStock.Count;
            stockValue = report.Valuation.Sum(line => line.Value);
            valuation = report.ValuationMethod;
            foreach (var movement in report.Movements.TakeLast(5))
                events.Add(new RuntimeDashboardEvent { Source = "Inventory", Title = movement.Kind, Detail = RuntimeValues.Text(movement.Quantity, 4) });
        }

        var purchase = SumDocuments(instance, "purchase", events, "Purchase");
        var sales = SumDocuments(instance, "sales", events, "Sales");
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
            ValuationMethod = valuation,
            ProductCount = products,
            LowStockCount = lowStock,
            StockValue = RuntimeValues.Text(stockValue, 2),
            PurchaseCount = purchase.Count,
            PurchaseAmount = RuntimeValues.Text(purchase.Amount, 2),
            SalesCount = sales.Count,
            SalesAmount = RuntimeValues.Text(sales.Amount, 2),
            Recent = events
        };
    }

    private (int Count, decimal Amount) SumDocuments(StoredInstance instance, string pluginId, List<RuntimeDashboardEvent> events, string source)
    {
        if (!instance.PluginIds.Contains(pluginId))
            return (0, 0m);
        var records = ListRecords(instance.Id, pluginId, instance.ApplicationCode);
        foreach (var record in records.TakeLast(5))
            events.Add(new RuntimeDashboardEvent { Source = source, Title = record.Title, Detail = record.Amount is decimal amount ? RuntimeValues.Text(amount, 2) : record.Kind });
        return (records.Count, records.Sum(record => record.Amount ?? 0m));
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

    private void DeletePluginDocument(string? instanceId, string? applicationCode, string pluginId, string recordId)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = ReadyInstance(state, instanceId, applicationCode);
            _sql.Delete(DatabaseName(instance), pluginId, recordId);
        }
    }

    private void PostDocumentStock(string? instanceId, string? applicationCode, RuntimeEntity entity, IReadOnlyDictionary<string, string?> values, string recordId)
    {
        var kind = entity.Id switch
        {
            "purchase.goods-receipt" or "sales.return" => "receipt",
            "purchase.return" or "sales.invoice" => "issue",
            _ => null
        };
        if (kind is null)
            return;
        var product = RuntimeValues.Read(values, "productId");
        var location = RuntimeValues.Read(values, "locationId");
        var quantity = RuntimeValues.Read(values, "quantity");
        var supplied = !string.IsNullOrWhiteSpace(product) || !string.IsNullOrWhiteSpace(location) || !string.IsNullOrWhiteSpace(quantity);
        if (!supplied)
            return;
        if (string.IsNullOrWhiteSpace(product) || string.IsNullOrWhiteSpace(location) || string.IsNullOrWhiteSpace(quantity))
            throw new RuntimeValidationException("invalid-stock", "Product, location, and quantity are required to post stock.",
                [new RuntimeFieldError("productId", "Product, location, and quantity are required to post stock.")]);
        var variant = RuntimeValues.Read(values, "variantId");
        PostStock(instanceId, applicationCode, new StockPostInput
        {
            Kind = kind == "receipt" && entity.Id == "sales.return" ? "return" : kind,
            ProductId = product,
            VariantId = string.IsNullOrWhiteSpace(variant) ? null : variant,
            LocationId = location,
            Quantity = RuntimeValues.Decimal(values, "quantity", 4),
            Mrp = BlankMoney(values, "mrp"),
            UnitCost = BlankMoney(values, "unitCost"),
            SerialNumber = RuntimeValues.Read(values, "serialNumber"),
            Note = RuntimeValues.Read(values, "title"),
            IdempotencyKey = "doc-" + recordId
        });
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

    private static decimal? BlankMoney(IReadOnlyDictionary<string, string?> values, string key)
    {
        var text = RuntimeValues.Read(values, key);
        return string.IsNullOrWhiteSpace(text) || text == "0" || text == "0.00" ? null : RuntimeValues.Decimal(values, key, 2);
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
