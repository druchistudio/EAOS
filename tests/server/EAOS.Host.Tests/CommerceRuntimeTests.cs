using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class CommerceRuntimeTests
{
    [Fact]
    public void Warehouse_metadata_is_registered_for_shared_engines_and_hidden_without_permission()
    {
        RuntimeMetadataCatalogue.Validate(RuntimeMetadataCatalogue.Contributions);
        var warehouse = RuntimeMetadataCatalogue.Contributions.Single(item => item.PluginId == "warehouse-management");
        Assert.Equal(["commerce", "academy"], warehouse.Applications);
        Assert.Contains(warehouse.Entities, entity => entity.Id == "warehouse-management.warehouse" && entity.Completeness == "operational");
        Assert.Contains(warehouse.Entities, entity => entity.Fields.Any(field => field.Id == "warehouseId" && field.LookupEntityId == "warehouse-management.warehouse"));
        Assert.All(RuntimeMetadataCatalogue.Contributions.Single(item => item.PluginId == "purchase").Entities, entity =>
        {
            Assert.Equal("foundation", entity.Completeness);
            Assert.Null(entity.SaveCommand);
            Assert.DoesNotContain(entity.Actions, action => action.CommandId == "inventory.post-stock");
        });

        var hidden = RuntimeMetadataResolver.Resolve("commerce", ["warehouse-management"], new HashSet<string>(["product.read"], StringComparer.Ordinal), new HashSet<string>(StringComparer.Ordinal));
        Assert.DoesNotContain(hidden.Entities, entity => entity.PluginId == "warehouse-management");
        var visible = RuntimeMetadataResolver.Resolve("academy", ["warehouse-management"], new HashSet<string>(["warehouse.read", "warehouse.create"], StringComparer.Ordinal), new HashSet<string>(StringComparer.Ordinal));
        Assert.Contains(visible.Menus, menu => menu.RouteKey == "warehouses" && menu.Open == "list");
        Assert.True(visible.Entities.Single(entity => entity.Id == "warehouse-management.warehouse").List.AllowCreate);
    }

    [Fact]
    public void Commerce_dashboard_purchase_sale_and_warehouse_plugin_run_on_the_shared_runtime()
    {
        var directory = Path.Combine(Path.GetTempPath(), "eaos-commerce-" + Guid.NewGuid().ToString("N"));
        var options = new TenantDatabaseOptions { NamePrefix = IntegrationTestDatabases.NewPrefix() };
        var service = new OnboardingService(directory, options);
        try
        {
            var tenant = service.RegisterTenant("Commerce " + Guid.NewGuid().ToString("N")[..6], Guid.NewGuid().ToString("N")[..8] + "@example.com", "+919800000001");
            var commerce = Provision(service, tenant.Id, "commerce", "commerce-silver");
            Assert.DoesNotContain(service.RuntimeMetadata(commerce, "commerce").Entities, entity => entity.PluginId == "warehouse-management");
            var blocked = Assert.Throws<OnboardingException>(() => service.ActivatePlugin(commerce, "commerce", "credit-collections"));
            Assert.Equal("payment-required", blocked.Code);
            var dependency = Assert.Throws<OnboardingException>(() => service.ActivatePlugin(commerce, "commerce", "online-ordering"));
            Assert.Equal("dependency-required", dependency.Code);
            var foreign = Assert.Throws<OnboardingException>(() => service.ActivatePlugin(commerce, "commerce", "academic-structure"));
            Assert.Equal("incompatible-plugin", foreign.Code);

            var category = service.RuntimeSave(commerce, "commerce", "categories", null, Body(("name", "Grocery")));
            var brand = service.RuntimeSave(commerce, "commerce", "brands", null, Body(("name", "House")));
            var unit = service.RuntimeSave(commerce, "commerce", "units", null, Body(("code", "pcs"), ("name", "Pieces"), ("quantityPrecision", "0")));
            var product = service.RuntimeSave(commerce, "commerce", "products", null, Body(
                ("sku", "RICE-1"), ("name", "Rice 1kg"), ("productType", "simple"), ("categoryId", category.Id), ("brandId", brand.Id), ("unitId", unit.Id),
                ("mrp", "80.00"), ("sellingPrice", "75.00"), ("purchasePrice", "50.00"), ("costPrice", "50.00")));
            var before = service.RuntimeRecords(commerce, "commerce", "movements", new RuntimeListRequest { PageSize = 100 }).Total;
            var receipt = service.RuntimeSave(commerce, "commerce", "goods-receipts", null, Body(
                ("title", "GRN 1"), ("productId", product.Id), ("locationId", "loc-main"), ("quantity", "4"), ("mrp", "80.00"), ("unitCost", "50.00")));
            Assert.Equal("GRN 1", receipt.Values["title"]);
            Assert.Equal(before + 1, service.RuntimeRecords(commerce, "commerce", "movements", new RuntimeListRequest { PageSize = 100 }).Total);
            service.RuntimeSave(commerce, "commerce", "sales-invoices", null, Body(
                ("title", "Invoice 1"), ("customerName", "Asha"), ("productId", product.Id), ("locationId", "loc-main"), ("quantity", "1"), ("amount", "75.00"), ("discountAmount", "5.00")));
            var stock = service.RuntimeRecords(commerce, "commerce", "inventory", new RuntimeListRequest { PageSize = 100 });
            Assert.Contains(stock.Items, item => item.Values["quantity"] == "3.0000");
            var order = service.RuntimeSave(commerce, "commerce", "purchase-orders", null, Body(("title", "PO 1")));
            Assert.Equal("PO 1", order.Values["title"]);

            var dashboard = service.RuntimeDashboard(commerce, "commerce");
            Assert.Equal(1, dashboard.ProductCount);
            Assert.Equal("Silver", dashboard.PlanName);
            Assert.Equal("FIFO", dashboard.ValuationMethod);
            Assert.True(dashboard.PurchaseCount >= 1);
            Assert.True(dashboard.SalesCount >= 1);
            Assert.Contains(dashboard.Recent, item => item.Title == "GRN 1");

            var beforeMigrations = service.MigrationHistory(commerce).Count(item => item.PluginId == "warehouse-management");
            var activated = service.ActivatePlugin(commerce, "commerce", "warehouse-management");
            Assert.Equal("active", activated.State);
            Assert.True(activated.SchemaRetained);
            Assert.True(activated.MigrationCount >= 2);
            var again = service.ActivatePlugin(commerce, "commerce", "warehouse-management");
            Assert.Equal(activated.MigrationCount, again.MigrationCount);
            var metadata = service.RuntimeMetadata(commerce, "commerce");
            Assert.Contains(metadata.Menus, menu => menu.RouteKey == "warehouses" && menu.Open == "list");
            var saved = service.RuntimeSave(commerce, "commerce", "warehouses", null, Body(
                ("warehouseCode", "WH-1"), ("warehouseName", "Main warehouse"), ("address", "Market road"), ("contactNumber", "9999900000"), ("isActive", "true")));
            var duplicate = Assert.Throws<RuntimeValidationException>(() => service.RuntimeSave(commerce, "commerce", "warehouses", null, Body(
                ("warehouseCode", "wh-1"), ("warehouseName", "Other"))));
            Assert.Equal("warehouseCode", duplicate.Fields.Single().FieldId);
            var location = service.RuntimeSave(commerce, "commerce", "warehouse-locations", null, Body(
                ("locationCode", "A1"), ("locationName", "Aisle 1"), ("warehouseId", saved.Id), ("isActive", "true")));
            Assert.Equal(saved.Id, location.Values["warehouseId"]);
            var missingWarehouse = Body(("locationCode", "B1"), ("locationName", "Missing"), ("warehouseId", "missing-warehouse"), ("isActive", "true"));
            var missing = Assert.Throws<RuntimeValidationException>(() => service.RuntimeSave(commerce, "commerce", "warehouse-locations", null, missingWarehouse));
            Assert.Contains("warehouse", missing.Message, StringComparison.OrdinalIgnoreCase);
            var edited = service.RuntimeSave(commerce, "commerce", "warehouses", saved.Id, new RuntimeSaveRequest
            {
                Version = saved.Version,
                Values = new Dictionary<string, string?>(saved.Values) { ["warehouseName"] = "Main warehouse updated" }
            });
            Assert.Equal("Main warehouse updated", edited.Values["warehouseName"]);
            service.RuntimeCommand(commerce, "commerce", "warehouses", "warehouse-management.deactivate", new RuntimeSaveRequest { Version = edited.Version, Values = new Dictionary<string, string?> { ["id"] = saved.Id } });
            Assert.Equal("false", service.RuntimeRecord(commerce, "commerce", "warehouses", saved.Id).Values["isActive"]);

            var history = service.MigrationHistory(commerce).Count(item => item.PluginId == "warehouse-management");
            var deactivated = service.DeactivatePlugin(commerce, "commerce", "warehouse-management");
            Assert.Equal("inactive", deactivated.State);
            Assert.True(deactivated.SchemaRetained);
            Assert.DoesNotContain(service.RuntimeMetadata(commerce, "commerce").Entities, entity => entity.PluginId == "warehouse-management");
            Assert.Throws<OnboardingException>(() => service.RuntimeRecords(commerce, "commerce", "warehouses", new RuntimeListRequest()));
            var baseline = Assert.Throws<OnboardingException>(() => service.DeactivatePlugin(commerce, "commerce", "product-catalogue"));
            Assert.Equal("baseline-protected", baseline.Code);

            var restarted = new OnboardingService(directory, options);
            var restored = restarted.ActivatePlugin(commerce, "commerce", "warehouse-management");
            Assert.Equal("active", restored.State);
            Assert.Equal(history, restarted.MigrationHistory(commerce).Count(item => item.PluginId == "warehouse-management"));
            Assert.Equal(0, beforeMigrations);
            Assert.Equal("Main warehouse updated", restarted.RuntimeRecord(commerce, "commerce", "warehouses", saved.Id).Values["warehouseName"]);

            var academic = Provision(service, tenant.Id, "academy", "academy-basic");
            service.ActivatePlugin(academic, "academy", "warehouse-management");
            var academicWarehouse = service.RuntimeSave(academic, "academy", "warehouses", null, Body(("warehouseCode", "SCH-1"), ("warehouseName", "School store"), ("isActive", "true")));
            var commerceRows = service.RuntimeRecords(commerce, "commerce", "warehouses", new RuntimeListRequest { PageSize = 100 });
            var academicRows = service.RuntimeRecords(academic, "academy", "warehouses", new RuntimeListRequest { PageSize = 100 });
            Assert.Contains(commerceRows.Items, item => item.Id == saved.Id);
            Assert.DoesNotContain(commerceRows.Items, item => item.Id == academicWarehouse.Id);
            Assert.Contains(academicRows.Items, item => item.Id == academicWarehouse.Id);
            Assert.DoesNotContain(academicRows.Items, item => item.Id == saved.Id);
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

    private static string Provision(OnboardingService service, string tenantId, string applicationCode, string planId)
    {
        var quote = service.Quote(new QuoteRequest { TenantId = tenantId, ApplicationCode = applicationCode, PlanId = planId, SelectedPluginIds = [] });
        var payment = service.Pay(quote.CheckoutId, new PayRequest { TenantId = tenantId, MethodId = "cash", PaymentDate = "2026-12-01", Amount = quote.AmountDue });
        return service.VerifyPayment(payment.PaymentId, "eaos-admin", "Receipt matches the server invoice.").InstanceId
            ?? throw new InvalidOperationException("Provisioning did not return an instance.");
    }
}
