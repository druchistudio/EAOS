using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class RuntimeMetadataTests
{
    [Fact]
    public void Plugins_own_distinct_metadata_and_catalogue_does_not_own_stock()
    {
        RuntimeMetadataCatalogue.Validate(RuntimeMetadataCatalogue.Contributions);
        var catalogue = RuntimeMetadataCatalogue.Contributions.Single(item => item.PluginId == "product-catalogue");
        Assert.DoesNotContain(catalogue.Entities, entity => entity.Id.Contains("stock", StringComparison.Ordinal) || entity.Id.Contains("inventory", StringComparison.Ordinal));
        Assert.Contains(catalogue.Entities, entity => entity.Id == "product-catalogue.product");
        Assert.Equal("accounts", RuntimeMetadataCatalogue.Contributions.Single(item => item.PluginId == "accounts").PluginId);
        Assert.Contains("supplier", RuntimeMetadataCatalogue.PartyOwnership, StringComparison.OrdinalIgnoreCase);
        Assert.All(RuntimeMetadataCatalogue.Contributions.Single(item => item.PluginId == "purchase").Entities, entity =>
        {
            Assert.Equal("foundation", entity.Completeness);
            Assert.Null(entity.SaveCommand);
            Assert.DoesNotContain(entity.Actions, action => action.CommandId == "inventory.post-stock");
        });
    }

    [Fact]
    public void Duplicate_entity_and_invalid_field_and_relationship_are_rejected()
    {
        var catalogue = RuntimeMetadataCatalogue.Contributions.Single(item => item.PluginId == "product-catalogue");
        var duplicate = Assert.Throws<MetadataRegistrationException>(() => RuntimeMetadataCatalogue.Validate([catalogue, catalogue]));
        Assert.Contains("Duplicate entity", duplicate.Message, StringComparison.Ordinal);

        var invalidField = Entity("product-catalogue.bad-field", "bad-field", new RuntimeField
        {
            Id = "sku",
            Label = "SKU",
            Component = "product-picker",
            CreateMode = "editable",
            EditMode = "editable",
            ViewMode = "readonly"
        });
        var fieldError = Assert.Throws<MetadataRegistrationException>(() => RuntimeMetadataCatalogue.Validate([Contribution([invalidField])]));
        Assert.Contains("unsupported component", fieldError.Message, StringComparison.Ordinal);

        var invalidRelationship = Entity("product-catalogue.bad-link", "bad-link", new RuntimeField
        {
            Id = "lot",
            Label = "Lot",
            Component = "lookup",
            LookupEntityId = "inventory.location",
            CreateMode = "editable",
            EditMode = "editable",
            ViewMode = "readonly"
        });
        var relationshipError = Assert.Throws<MetadataRegistrationException>(() => RuntimeMetadataCatalogue.Validate(
        [
            Contribution([invalidRelationship]),
            RuntimeMetadataCatalogue.Contributions.Single(item => item.PluginId == "inventory")
        ]));
        Assert.Contains("cannot reference", relationshipError.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Active_plugins_permissions_and_entitlements_filter_menus()
    {
        var readOnly = RuntimeMetadataResolver.Resolve("commerce", ["product-catalogue", "inventory"], Set("product.read", "inventory.read"), Set());
        Assert.Contains(readOnly.Entities, entity => entity.Id == "product-catalogue.product");
        Assert.DoesNotContain(readOnly.Entities, entity => entity.PluginId == "purchase");
        Assert.DoesNotContain(readOnly.Menus, menu => menu.Id == "inventory-advanced");
        Assert.False(readOnly.Entities.Single(entity => entity.Id == "product-catalogue.product").List.AllowCreate);

        var entitled = RuntimeMetadataResolver.Resolve("commerce", ["inventory"], Set("inventory.read", "inventory.create"), Set("inventory.advanced-valuation"));
        Assert.Contains(entitled.Menus, menu => menu.Id == "inventory-advanced");
        var ordered = entitled.Menus.Select(menu => menu.Id).ToArray();
        Assert.True(Array.IndexOf(ordered, "inventory") < Array.IndexOf(ordered, "inventory-stock"));

        var academic = RuntimeMetadataResolver.Resolve("academy", ["academic-structure", "accounts"], Set("class.read", "accounts.read"), Set());
        Assert.Contains(academic.Entities, entity => entity.Id == "academic-structure.class");
        Assert.DoesNotContain(academic.Entities, entity => entity.PluginId == "product-catalogue");
        Assert.Contains(academic.Menus, menu => menu.Id == "accounts-ledgers");
    }

    [Fact]
    public void List_query_rejects_unknown_sort_and_pages_rows()
    {
        var entity = RuntimeMetadataCatalogue.Contributions.SelectMany(item => item.Entities).Single(item => item.Id == "product-catalogue.brand");
        var rows = new[]
        {
            new RuntimeRecord { Id = "1", Values = new Dictionary<string, string?> { ["name"] = "Zeta" } },
            new RuntimeRecord { Id = "2", Values = new Dictionary<string, string?> { ["name"] = "Alpha" } }
        };
        var page = RuntimeListEngine.Apply(entity, rows, new RuntimeListRequest { Search = "alp", Page = 1, PageSize = 25 });
        Assert.Equal("2", page.Items.Single().Id);
        Assert.Throws<RuntimeValidationException>(() => RuntimeListEngine.Apply(entity, rows, new RuntimeListRequest { Sort = "secret" }));
    }

    [Fact]
    public void Product_save_and_inventory_post_keep_the_catalogue_boundary()
    {
        var directory = Path.Combine(Path.GetTempPath(), "eaos-runtime-" + Guid.NewGuid().ToString("N"));
        var options = new TenantDatabaseOptions { NamePrefix = IntegrationTestDatabases.NewPrefix() };
        var service = new OnboardingService(directory, options);
        try
        {
            var instance = Provision(service);
            var metadata = service.RuntimeMetadata(instance, "commerce");
            Assert.Contains(metadata.Menus, menu => menu.RouteKey == "products");
            Assert.DoesNotContain(metadata.Entities, entity => entity.PluginId == "academic-structure");
            var advanced = metadata.Menus.Single(menu => menu.Id == "inventory-advanced");
            Assert.Equal("UpgradeRequired", advanced.AccessOutcome);
            Assert.DoesNotContain(advanced.AccessMessage ?? "", character => char.IsDigit(character));

            var category = service.RuntimeSave(instance, "commerce", "categories", null, Body(("name", "Apparel")));
            var brand = service.RuntimeSave(instance, "commerce", "brands", null, Body(("name", "DruChi Loom")));
            var unit = service.RuntimeSave(instance, "commerce", "units", null, Body(("code", "pcs"), ("name", "Pieces"), ("quantityPrecision", "0")));
            var attribute = service.RuntimeSave(instance, "commerce", "attributes", null, Body(("name", "Colour")));
            var created = service.RuntimeSave(instance, "commerce", "products", null, new RuntimeSaveRequest
            {
                Values = new Dictionary<string, string?>
                {
                    ["sku"] = "SAREE-9",
                    ["name"] = "Red saree",
                    ["productType"] = "variant",
                    ["categoryId"] = category.Id,
                    ["brandId"] = brand.Id,
                    ["unitId"] = unit.Id,
                    ["mrp"] = "1000.00",
                    ["sellingPrice"] = "900.00",
                    ["purchasePrice"] = "600.00",
                    ["costPrice"] = "600.00",
                    ["reorderLevel"] = "1"
                },
                Details = new Dictionary<string, List<RuntimeDetailInput>>
                {
                    ["barcodes"] = [new RuntimeDetailInput { Values = new Dictionary<string, string?> { ["code"] = "8901009", ["isPrimary"] = "true" } }],
                    ["variants"] = [new RuntimeDetailInput
                    {
                        Values = new Dictionary<string, string?> { ["sku"] = "SAREE-9-RED", ["name"] = "Red" },
                        Details = new Dictionary<string, List<RuntimeDetailInput>>
                        {
                            ["attributeValues"] = [new RuntimeDetailInput { Values = new Dictionary<string, string?> { ["attributeId"] = attribute.Id, ["value"] = "Red" } }]
                        }
                    }]
                }
            });
            var reloaded = service.RuntimeRecord(instance, "commerce", "products", created.Id);
            Assert.Equal("SAREE-9", reloaded.Values["sku"]);
            Assert.Equal("8901009", reloaded.Details["barcodes"].Single().Values["code"]);
            Assert.Equal("SAREE-9-RED", reloaded.Details["variants"].Single().Values["sku"]);
            var duplicate = Assert.Throws<RuntimeValidationException>(() => service.RuntimeSave(instance, "commerce", "products", null, Body(
                ("sku", "SAREE-9"), ("name", "Copy"), ("productType", "simple"), ("categoryId", category.Id), ("brandId", brand.Id), ("unitId", unit.Id),
                ("mrp", "1.00"), ("sellingPrice", "1.00"), ("purchasePrice", "1.00"), ("costPrice", "1.00"))));
            Assert.Equal("sku", duplicate.Fields.Single().FieldId);
            var stale = Assert.Throws<RuntimeValidationException>(() => service.RuntimeSave(instance, "commerce", "products", created.Id, new RuntimeSaveRequest
            {
                Version = 99,
                Values = new Dictionary<string, string?>(reloaded.Values) { ["name"] = "Changed" }
            }));
            Assert.Equal("version-conflict", stale.Code);

            service.RuntimeSave(instance, "commerce", "stock-post", null, Body(
                ("kind", "opening"), ("productId", created.Id), ("variantId", reloaded.Details["variants"].Single().Id),
                ("locationId", "loc-main"), ("quantity", "4"), ("mrp", "1000.00"), ("unitCost", "600.00"), ("idempotencyKey", "run-open-0001")));
            service.RuntimeSave(instance, "commerce", "stock-post", null, Body(
                ("kind", "receipt"), ("productId", created.Id), ("variantId", reloaded.Details["variants"].Single().Id),
                ("locationId", "loc-main"), ("quantity", "2"), ("mrp", "1200.00"), ("unitCost", "800.00"), ("idempotencyKey", "run-recv-0001")));
            var lots = service.RuntimeRecords(instance, "commerce", "inventory", new RuntimeListRequest());
            Assert.Contains(lots.Items, item => item.Values["mrp"] == "1000.00" && item.Values["quantity"] == "4.0000");
            Assert.Contains(lots.Items, item => item.Values["mrp"] == "1200.00" && item.Values["purchaseCost"] == "800.00");
            Assert.Throws<RuntimeValidationException>(() => service.RuntimeSave(instance, "commerce", "inventory", lots.Items[0].Id, Body(("productName", "Tampered"))));
            Assert.Equal("SAREE-9", service.RuntimeRecord(instance, "commerce", "products", created.Id).Values["sku"]);

            var before = service.RuntimeRecords(instance, "commerce", "movements", new RuntimeListRequest { PageSize = 100 }).Total;
            var order = service.RuntimeSave(instance, "commerce", "purchase-orders", null, Body(("title", "PO 1"), ("referenceId", created.Id)));
            Assert.Equal("PO 1", service.RuntimeRecord(instance, "commerce", "purchase-orders", order.Id).Values["title"]);
            Assert.Equal(before, service.RuntimeRecords(instance, "commerce", "movements", new RuntimeListRequest { PageSize = 100 }).Total);
            var blocked = Assert.Throws<RuntimeValidationException>(() => service.RuntimeSave(instance, "commerce", "stock-post", null, Body(
                ("kind", "issue"), ("productId", created.Id), ("variantId", reloaded.Details["variants"].Single().Id),
                ("locationId", "loc-main"), ("quantity", "100"), ("mrp", "1000.00"), ("unitCost", "600.00"), ("idempotencyKey", "run-neg-00001"))));
            Assert.Equal("negative-stock", blocked.Code);
        }
        finally
        {
            new TenantSqlDatabase(options).DropIntegrationDatabases(options.NamePrefix);
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    private static RuntimeSaveRequest Body(params (string Key, string Value)[] pairs) => new()
    {
        Values = pairs.ToDictionary(pair => pair.Key, pair => (string?)pair.Value)
    };

    private static RuntimeEntity Entity(string id, string route, RuntimeField field) => new()
    {
        Id = id,
        PluginId = "product-catalogue",
        Name = "Bad",
        RouteKeys = [route],
        Permission = "product-catalogue.read",
        Fields = [field],
        List = new RuntimeList { Columns = [field.Id], AllowCreate = false, AllowEdit = false },
        Sections = [new RuntimeSection { Id = "main", Label = "Main", FieldIds = [field.Id] }]
    };

    private static RuntimeContribution Contribution(IReadOnlyList<RuntimeEntity> entities) => new()
    {
        PluginId = "product-catalogue",
        Applications = ["commerce"],
        Entities = entities
    };

    private static HashSet<string> Set(params string[] values) => new(values, StringComparer.Ordinal);

    private static string Provision(OnboardingService service)
    {
        var tenant = service.RegisterTenant("Runtime " + Guid.NewGuid().ToString("N")[..6], Guid.NewGuid().ToString("N")[..8] + "@example.com", "+919800000001");
        var quote = service.Quote(new QuoteRequest { TenantId = tenant.Id, ApplicationCode = "commerce", PlanId = "commerce-silver", SelectedPluginIds = [] });
        var payment = service.Pay(quote.CheckoutId, new PayRequest { TenantId = tenant.Id, MethodId = "cash", PaymentDate = "2026-12-01", Amount = quote.AmountDue });
        return service.VerifyPayment(payment.PaymentId, "eaos-admin", "Receipt matches the server invoice.").InstanceId
            ?? throw new InvalidOperationException("Provisioning did not return an instance.");
    }
}
