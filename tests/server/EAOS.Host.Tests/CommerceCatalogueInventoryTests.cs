using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EAOS.Host.PlatformFoundation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EAOS.Host.Tests;

public sealed class CommerceCatalogueInventoryTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-commerce-" + Guid.NewGuid().ToString("N"));
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();
    private TenantDatabaseOptions Options => new() { NamePrefix = _prefix };
    private OnboardingService Create() => new(_directory, Options);

    [Fact]
    public void Migrations_stay_inside_the_owning_plugin_schema()
    {
        var catalogue = TenantMigrationScripts.CatalogueMaster("p_productcatalogue");
        var inventory = TenantMigrationScripts.InventoryLedger("p_inventory");
        Assert.False(TenantMigrationScripts.ReferencesForeignSchema(catalogue, "p_productcatalogue"));
        Assert.False(TenantMigrationScripts.ReferencesForeignSchema(inventory, "p_inventory"));
        Assert.DoesNotContain("p_inventory", catalogue, StringComparison.Ordinal);
        Assert.DoesNotContain("p_productcatalogue", inventory, StringComparison.Ordinal);
    }

    [Fact]
    public void Catalogue_and_fifo_stock_keep_separate_mrp_lots()
    {
        var service = Create();
        var instance = Provision(service, "commerce-silver");
        var apparel = service.SaveCategory(instance, "commerce", new NamedInput { Name = "Apparel" });
        var sarees = service.SaveCategory(instance, "commerce", new NamedInput { Name = "Sarees", ParentId = apparel.Id });
        var brand = service.SaveBrand(instance, "commerce", new NamedInput { Name = "DruChi Loom" });
        var unit = service.SaveUnit(instance, "commerce", new NamedInput { Code = "pcs", Name = "Pieces", QuantityPrecision = 0 });
        service.SaveAttribute(instance, "commerce", new NamedInput { Name = "Colour" });
        service.SaveAttribute(instance, "commerce", new NamedInput { Name = "Material" });
        Assert.Equal("invalid-product", Assert.Throws<OnboardingException>(() => service.SaveProduct(instance, "commerce", Product(sarees.Id, brand.Id, "unt-missing1", "BAD-1", "simple"))).Code);

        var created = service.SaveProduct(instance, "commerce", Product(sarees.Id, brand.Id, unit.Id, "SAREE-1", "variant", 1000m, 600m, 2m));
        Assert.Equal("sku-taken", Assert.Throws<OnboardingException>(() => service.SaveProduct(instance, "commerce", Product(sarees.Id, brand.Id, unit.Id, "SAREE-1", "variant"))).Code);
        Assert.Equal("attribute-unknown", Assert.Throws<OnboardingException>(() => service.SaveVariant(instance, "commerce", created.Id, new VariantInput
        {
            Sku = "SAREE-1-X",
            Name = "Unknown",
            Attributes = [new AttributeValueInput { Name = "Weave", Value = "Brocade" }]
        })).Code);
        var detailed = service.SaveVariant(instance, "commerce", created.Id, new VariantInput
        {
            Sku = "SAREE-1-RED",
            Name = "Red silk",
            Attributes = [new AttributeValueInput { Name = "Colour", Value = "Red" }, new AttributeValueInput { Name = "Material", Value = "Silk" }]
        });
        var variant = detailed.Variants.Single();
        Assert.Equal(new[] { "Colour", "Material" }, variant.Attributes.Select(item => item.Name).ToArray());
        detailed = service.AddBarcode(instance, "commerce", created.Id, new BarcodeInput { Code = "8901001", IsPrimary = true });
        detailed = service.AddBarcode(instance, "commerce", created.Id, new BarcodeInput { Code = "8901002", IsPrimary = false });
        Assert.Equal(2, detailed.Barcodes.Count);

        var other = service.SaveProduct(instance, "commerce", Product(apparel.Id, brand.Id, unit.Id, "OTHER-1", "simple"));
        Assert.Equal("barcode-taken", Assert.Throws<OnboardingException>(() => service.AddBarcode(instance, "commerce", other.Id, new BarcodeInput { Code = "8901001", IsPrimary = true })).Code);
        var archived = service.ArchiveProduct(instance, "commerce", other.Id);
        Assert.Equal("archived", archived.Status);
        Assert.Equal("product-archived", Assert.Throws<OnboardingException>(() => service.PostStock(instance, "commerce", Stock("opening", other.Id, null, "loc-main", 1, 10, 5, "arch-0001"))).Code);
        Assert.Equal("invalid-quantity", Assert.Throws<OnboardingException>(() => service.PostStock(instance, "commerce", Stock("opening", created.Id, variant.Id, "loc-main", 1.5m, 1000, 600, "bad-qty01"))).Code);

        var warehouse = service.SaveLocation(instance, "commerce", new NamedInput { Code = "WH", Name = "Warehouse" });
        var opening = service.PostStock(instance, "commerce", Stock("opening", created.Id, variant.Id, "loc-main", 4, 1000, 600, "open-saree1", "B1"));
        var replay = service.PostStock(instance, "commerce", Stock("opening", created.Id, variant.Id, "loc-main", 4, 1000, 600, "open-saree1", "B1"));
        Assert.True(replay.AlreadyPosted);
        Assert.Equal(opening.Movements.Single().Id, replay.Movements.Single().Id);
        service.PostStock(instance, "commerce", Stock("receipt", created.Id, variant.Id, "loc-main", 2, 1200, 800, "recv-saree1", "B2"));
        var beforeTransfer = service.Stock(instance, "commerce").Where(item => item.ProductId == created.Id).ToArray();
        Assert.Equal(4m, beforeTransfer.Single(item => item.LotId == opening.Movements.Single().LotId).Quantity);
        Assert.Equal(1000m, beforeTransfer.Single(item => item.LotId == opening.Movements.Single().LotId).Mrp);
        Assert.Contains(beforeTransfer, item => item.Mrp == 1200m && item.PurchaseCost == 800m && item.Quantity == 2m);

        service.PostStock(instance, "commerce", Stock("transfer", created.Id, variant.Id, "loc-main", 1, 1000, 600, "xfer-saree1", counter: warehouse.Id));
        service.PostStock(instance, "commerce", Stock("adjustment", created.Id, variant.Id, "loc-main", -1, 1000, 600, "adj-saree01"));
        service.PostStock(instance, "commerce", Stock("reconciliation", created.Id, variant.Id, "loc-main", 3, 1000, 600, "rec-saree01"));
        service.SaveProduct(instance, "commerce", Product(sarees.Id, brand.Id, unit.Id, "SAREE-1", "variant", 1000m, 1m, 4m, created.Id, detailed.Version));

        var stock = service.Stock(instance, "commerce").Where(item => item.ProductId == created.Id).ToArray();
        var openingLot = stock.Single(item => item.LotId == opening.Movements.Single().LotId);
        Assert.Equal(1m, openingLot.Quantity);
        Assert.Equal(1000m, openingLot.Mrp);
        Assert.Equal(600m, openingLot.PurchaseCost);
        Assert.Equal(2m, stock.Single(item => item.Mrp == 1200m).Quantity);
        Assert.Equal(1m, stock.Where(item => item.LocationId == warehouse.Id).Sum(item => item.Quantity));
        var movements = service.StockMovements(instance, "commerce");
        foreach (var lot in stock)
            Assert.Equal(lot.Quantity, movements.Where(item => item.LotId == lot.LotId).Sum(item => item.Quantity));

        var report = service.StockReport(instance, "commerce");
        Assert.Equal("FIFO", report.ValuationMethod);
        Assert.Equal(2800m, report.Valuation.Where(item => item.ProductId == created.Id).Sum(item => item.Value));
        Assert.Equal(2200m, report.LocationWise.Single(item => item.Key == "loc-main").Value);
        Assert.Equal(600m, report.LocationWise.Single(item => item.Key == warehouse.Id).Value);
        Assert.Contains(report.MrpWise, item => item.Key == "1000.00" && item.Quantity == 2m);
        Assert.Contains(report.MrpWise, item => item.Key == "1200.00" && item.Quantity == 2m);
        Assert.Contains(report.LowStock, item => item.ProductId == created.Id);
        Assert.Contains(report.Movements, item => item.Kind == "opening");
        Assert.Equal("valuation-locked", Assert.Throws<OnboardingException>(() => service.SetValuation(instance, "commerce", new ValuationInput { Method = "WeightedAverage" })).Code);

        var phone = service.SaveProduct(instance, "commerce", Product(apparel.Id, brand.Id, unit.Id, "PHONE-1", "serialized"));
        Assert.Equal("invalid-serial", Assert.Throws<OnboardingException>(() => service.PostStock(instance, "commerce", Stock("receipt", phone.Id, null, "loc-main", 2, 50, 40, "serial-bad1", serial: "IMEI123456789012"))).Code);
        service.PostStock(instance, "commerce", Stock("receipt", phone.Id, null, "loc-main", 1, 50, 40, "serial-ok01", serial: "IMEI123456789012"));
        Assert.Equal("serial-taken", Assert.Throws<OnboardingException>(() => service.PostStock(instance, "commerce", Stock("receipt", phone.Id, null, "loc-main", 1, 50, 40, "serial-dup1", serial: "IMEI123456789012"))).Code);

        var history = service.MigrationHistory(instance);
        Assert.Contains(history, item => item.MigrationId == TenantMigrationScripts.CatalogueMasterId && item.PluginId == "product-catalogue" && item.Status == "Succeeded");
        Assert.Contains(history, item => item.MigrationId == TenantMigrationScripts.InventoryLedgerId && item.PluginId == "inventory" && item.Status == "Succeeded");
        var database = service.RegisteredDatabaseName(instance);
        var sql = new TenantSqlDatabase(Options);
        Assert.True(sql.TableExists(database, "p_productcatalogue", "Product"));
        Assert.True(sql.TableExists(database, "p_inventory", "StockMovement"));
    }

    [Fact]
    public void Weighted_average_uses_lot_cost_instead_of_the_current_master_price()
    {
        var service = Create();
        var instance = Provision(service, "commerce-silver");
        service.SetValuation(instance, "commerce", new ValuationInput { Method = "WeightedAverage" });
        var masters = Masters(service, instance);
        var product = service.SaveProduct(instance, "commerce", Product(masters.Category, masters.Brand, masters.Unit, "RICE-1", "simple", 15m, 999m));
        service.PostStock(instance, "commerce", Stock("opening", product.Id, null, "loc-main", 10, 15, 10, "avg-open01"));
        service.PostStock(instance, "commerce", Stock("receipt", product.Id, null, "loc-main", 10, 40, 30, "avg-recv01"));
        service.PostStock(instance, "commerce", Stock("issue", product.Id, null, "loc-main", 5, 15, 10, "avg-issue1"));
        var report = service.StockReport(instance, "commerce");
        Assert.Equal("WeightedAverage", report.ValuationMethod);
        Assert.Equal(300m, report.Valuation.Single().Value);
        Assert.Equal(20m, report.Valuation.Single().UnitCost);
        var lots = service.Stock(instance, "commerce");
        Assert.Contains(lots, item => item.Mrp == 15m && item.PurchaseCost == 10m && item.Quantity == 5m);
        Assert.Contains(lots, item => item.Mrp == 40m && item.PurchaseCost == 30m && item.Quantity == 10m);
        Assert.NotEqual(999m * 15m, report.Valuation.Single().Value);
    }

    [Fact]
    public void Negative_stock_is_blocked_until_the_application_allows_it()
    {
        var service = Create();
        var instance = Provision(service, "commerce-silver");
        var masters = Masters(service, instance);
        var product = service.SaveProduct(instance, "commerce", Product(masters.Category, masters.Brand, masters.Unit, "BOX-1", "simple"));
        service.PostStock(instance, "commerce", Stock("opening", product.Id, null, "loc-main", 1, 8, 4, "neg-open01"));
        var replay = service.PostStock(instance, "commerce", Stock("opening", product.Id, null, "loc-main", 9, 8, 4, "neg-open01"));
        Assert.True(replay.AlreadyPosted);
        Assert.Equal(1m, service.Stock(instance, "commerce").Sum(item => item.Quantity));
        Assert.Equal("negative-stock", Assert.Throws<OnboardingException>(() => service.PostStock(instance, "commerce", Stock("issue", product.Id, null, "loc-main", 2, 8, 4, "neg-issue1"))).Code);
        Assert.Equal(1m, service.Stock(instance, "commerce").Sum(item => item.Quantity));
        service.SetValuation(instance, "commerce", new ValuationInput { Method = "FIFO", AllowNegativeStock = true });
        service.PostStock(instance, "commerce", Stock("issue", product.Id, null, "loc-main", 2, 8, 4, "neg-issue2"));
        Assert.Equal(-1m, service.Stock(instance, "commerce").Sum(item => item.Quantity));
    }

    [Fact]
    public async Task Concurrent_issues_cannot_oversell_one_lot()
    {
        var service = Create();
        var instance = Provision(service, "commerce-silver");
        var masters = Masters(service, instance);
        var product = service.SaveProduct(instance, "commerce", Product(masters.Category, masters.Brand, masters.Unit, "CAP-1", "simple"));
        service.PostStock(instance, "commerce", Stock("opening", product.Id, null, "loc-main", 1, 12, 6, "con-open01"));
        var results = await Task.WhenAll(
            Task.Run(() => Attempt(service, instance, product.Id, "con-issue1")),
            Task.Run(() => Attempt(service, instance, product.Id, "con-issue2")));
        Assert.Contains("ok", results);
        Assert.Contains("negative-stock", results);
        Assert.Equal(0m, service.Stock(instance, "commerce").Sum(item => item.Quantity));
        Assert.Equal(2, service.StockMovements(instance, "commerce").Select(item => item.IdempotencyKey).Distinct().Count());
    }

    [Fact]
    public void Catalogue_data_stays_inside_the_commerce_instance_database()
    {
        var service = Create();
        var north = Provision(service, "commerce-silver");
        var south = Provision(service, "commerce-silver");
        var academic = Provision(service, "academy-basic");
        var masters = Masters(service, north);
        var product = service.SaveProduct(north, "commerce", Product(masters.Category, masters.Brand, masters.Unit, "NORTH-1", "simple"));
        Assert.Empty(service.ListProducts(south, "commerce"));
        Assert.Equal("application-mismatch", Assert.Throws<OnboardingException>(() => service.ListProducts(academic, "academy")).Code);
        Assert.Equal("application-mismatch", Assert.Throws<OnboardingException>(() => service.ListProducts(academic, "commerce")).Code);
        Assert.Equal("application-required", Assert.Throws<OnboardingException>(() => service.ListProducts(north, null)).Code);
        var sql = new TenantSqlDatabase(Options);
        Assert.False(sql.TableExists(service.RegisteredDatabaseName(academic), "p_productcatalogue", "Product"));
        Assert.DoesNotContain(service.MigrationHistory(academic), item => item.PluginId == "product-catalogue");
        Assert.True(sql.TableExists(service.RegisteredDatabaseName(north), "p_productcatalogue", "Product"));

        var store = new OnboardingStore(_directory);
        var state = store.Load();
        state.Instances.Single(item => item.Id == south).PluginIds.Remove("product-catalogue");
        state.Instances.Single(item => item.Id == north).PluginIds.Remove("inventory");
        store.Save(state);
        Assert.Equal("plugin-not-active", Assert.Throws<OnboardingException>(() => service.ListProducts(south, "commerce")).Code);
        Assert.Equal("plugin-not-active", Assert.Throws<OnboardingException>(() => service.PostStock(north, "commerce", Stock("opening", product.Id, null, "loc-main", 1, 5, 2, "inactive01"))).Code);
        Assert.Equal("NORTH-1", service.GetProduct(north, "commerce", product.Id).Sku);
    }

    [Fact]
    public async Task Http_catalogue_uses_the_instance_database_instead_of_a_client_name()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("PlatformFoundation:Directory", _directory);
            builder.UseSetting("TenantDatabases:NamePrefix", _prefix);
        });
        using var client = factory.CreateClient();
        var tenant = await (await client.PostAsJsonAsync("/api/v1/platform/onboarding/tenants", new { organizationName = "Http Trading", adminEmail = "http@example.com", mobileNumber = "+919800000001" })).Content.ReadFromJsonAsync<JsonElement>();
        var tenantId = tenant.GetProperty("id").GetString();
        var quoteResponse = await client.PostAsJsonAsync("/api/v1/platform/onboarding/quotes", new { tenantId, applicationCode = "commerce", planId = "commerce-silver", selectedPluginIds = Array.Empty<string>() });
        var quote = await quoteResponse.Content.ReadFromJsonAsync<JsonElement>();
        var paid = await client.PostAsJsonAsync($"/api/v1/platform/onboarding/checkouts/{quote.GetProperty("checkoutId").GetString()}/pay", new
        {
            tenantId,
            methodId = "cash",
            paymentDate = "2026-12-01",
            amount = quote.GetProperty("amountDue").GetDecimal(),
            databaseName = "master"
        });
        Assert.Equal(HttpStatusCode.OK, paid.StatusCode);
        var paymentId = (await paid.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("paymentId").GetString();
        var verified = Create().VerifyPayment(paymentId, "eaos-admin", "Receipt matches the server invoice.");
        var instance = verified.InstanceId!;
        var root = $"/api/v1/platform/commerce/instances/{instance}";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"{root}/products")).StatusCode);
        client.DefaultRequestHeaders.Add("X-EAOS-Development-User", "dev-operator");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync($"{root}/products")).StatusCode);
        var category = await Post(client, $"{root}/categories?applicationCode=commerce", new { name = "Grocery", databaseName = "master", tenantId = "tenant-attacker" });
        var brand = await Post(client, $"{root}/brands?applicationCode=commerce", new { name = "Daily", databaseName = "master" });
        var unit = await Post(client, $"{root}/units?applicationCode=commerce", new { code = "kg", name = "Kilogram", quantityPrecision = 3, databaseName = "master" });
        var product = await Post(client, $"{root}/products?applicationCode=commerce", new
        {
            sku = "RICE-HTTP",
            name = "Rice",
            productType = "simple",
            categoryId = category.GetProperty("id").GetString(),
            brandId = brand.GetProperty("id").GetString(),
            unitId = unit.GetProperty("id").GetString(),
            mrp = 80,
            sellingPrice = 70,
            purchasePrice = 50,
            costPrice = 50,
            databaseName = "master"
        });
        Assert.Equal("RICE-HTTP", product.GetProperty("sku").GetString());
        var listed = await client.GetStringAsync($"{root}/products?applicationCode=commerce");
        Assert.Contains("RICE-HTTP", listed, StringComparison.Ordinal);
        var database = Create().RegisteredDatabaseName(instance);
        Assert.StartsWith(_prefix + "_", database, StringComparison.Ordinal);
        Assert.NotEqual("master", database);
        Assert.True(new TenantSqlDatabase(Options).TableExists(database, "p_productcatalogue", "Product"));
        var preflight = new HttpRequestMessage(HttpMethod.Options, $"{root}/products");
        preflight.Headers.Add("Origin", "http://localhost:5174");
        preflight.Headers.Add("Access-Control-Request-Method", "PUT");
        preflight.Headers.Add("Access-Control-Request-Headers", "content-type");
        var allowed = await client.SendAsync(preflight);
        Assert.Equal(HttpStatusCode.NoContent, allowed.StatusCode);
        Assert.Contains("PUT", allowed.Headers.GetValues("Access-Control-Allow-Methods").Single(), StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        new TenantSqlDatabase(Options).DropIntegrationDatabases(_prefix);
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    private static string Attempt(OnboardingService service, string instance, string productId, string key)
    {
        try
        {
            service.PostStock(instance, "commerce", Stock("issue", productId, null, "loc-main", 1, 12, 6, key));
            return "ok";
        }
        catch (OnboardingException exception)
        {
            return exception.Code;
        }
    }

    private static (string Category, string Brand, string Unit) Masters(OnboardingService service, string instance)
    {
        var category = service.SaveCategory(instance, "commerce", new NamedInput { Name = "General" });
        var brand = service.SaveBrand(instance, "commerce", new NamedInput { Name = "House" });
        var unit = service.SaveUnit(instance, "commerce", new NamedInput { Code = "pcs", Name = "Pieces", QuantityPrecision = 0 });
        return (category.Id, brand.Id, unit.Id);
    }

    private static ProductInput Product(string category, string brand, string unit, string sku, string type, decimal mrp = 10m, decimal cost = 5m, decimal reorder = 0m, string? id = null, int? version = null) => new()
    {
        Id = id,
        Sku = sku,
        Name = sku,
        Description = "Catalogue item",
        ProductType = type,
        CategoryId = category,
        BrandId = brand,
        UnitId = unit,
        Hsn = "1001",
        TaxClass = "GST 5",
        Mrp = mrp,
        SellingPrice = mrp,
        PurchasePrice = cost,
        CostPrice = cost,
        ReorderLevel = reorder,
        ImageRef = "images/" + sku,
        Version = version
    };

    private static StockPostInput Stock(string kind, string productId, string? variantId, string locationId, decimal quantity, decimal mrp, decimal cost, string key, string? batch = null, string? counter = null, string? serial = null) => new()
    {
        Kind = kind,
        ProductId = productId,
        VariantId = variantId,
        LocationId = locationId,
        CounterLocationId = counter,
        Quantity = quantity,
        Mrp = mrp,
        UnitCost = cost,
        BatchReference = batch,
        SerialNumber = serial,
        IdempotencyKey = key,
        Note = kind
    };

    private static string Provision(OnboardingService service, string planId)
    {
        var application = planId.StartsWith("academy", StringComparison.Ordinal) ? "academy" : "commerce";
        var tenant = service.RegisterTenant(planId + " " + Guid.NewGuid().ToString("N")[..6], Guid.NewGuid().ToString("N")[..8] + "@example.com", "+919800000001");
        var quote = service.Quote(new QuoteRequest { TenantId = tenant.Id, ApplicationCode = application, PlanId = planId, SelectedPluginIds = [] });
        Assert.True(quote.Payable);
        var payment = service.Pay(quote.CheckoutId, new PayRequest { TenantId = tenant.Id, MethodId = "cash", PaymentDate = "2026-12-01", Amount = quote.AmountDue });
        var verified = service.VerifyPayment(payment.PaymentId, "eaos-admin", "Receipt matches the server invoice.");
        return verified.InstanceId ?? throw new InvalidOperationException("Provisioning did not return an instance.");
    }

    private static async Task<JsonElement> Post(HttpClient client, string path, object body)
    {
        var response = await client.PostAsJsonAsync(path, body);
        var json = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, json);
        return JsonDocument.Parse(json).RootElement;
    }
}
