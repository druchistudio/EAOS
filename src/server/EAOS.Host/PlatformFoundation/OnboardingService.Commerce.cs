namespace EAOS.Host.PlatformFoundation;

public sealed partial class OnboardingService
{
    public IReadOnlyList<CategoryView> ListCategories(string? instanceId, string? applicationCode) =>
        ReadCatalogue(instanceId, applicationCode, _catalogue.Categories);

    public CategoryView SaveCategory(string? instanceId, string? applicationCode, NamedInput input) =>
        WriteCatalogue(instanceId, applicationCode, input, _catalogue.SaveCategory);

    public IReadOnlyList<BrandView> ListBrands(string? instanceId, string? applicationCode) =>
        ReadCatalogue(instanceId, applicationCode, _catalogue.Brands);

    public BrandView SaveBrand(string? instanceId, string? applicationCode, NamedInput input) =>
        WriteCatalogue(instanceId, applicationCode, input, _catalogue.SaveBrand);

    public IReadOnlyList<UnitView> ListUnits(string? instanceId, string? applicationCode) =>
        ReadCatalogue(instanceId, applicationCode, _catalogue.Units);

    public UnitView SaveUnit(string? instanceId, string? applicationCode, NamedInput input) =>
        WriteCatalogue(instanceId, applicationCode, input, _catalogue.SaveUnit);

    public IReadOnlyList<AttributeView> ListAttributes(string? instanceId, string? applicationCode) =>
        ReadCatalogue(instanceId, applicationCode, _catalogue.Attributes);

    public AttributeView SaveAttribute(string? instanceId, string? applicationCode, NamedInput input) =>
        WriteCatalogue(instanceId, applicationCode, input, _catalogue.SaveAttribute);

    public IReadOnlyList<ProductView> ListProducts(string? instanceId, string? applicationCode) =>
        ReadCatalogue(instanceId, applicationCode, _catalogue.Products);

    public ProductView GetProduct(string? instanceId, string? applicationCode, string productId) =>
        ReadCatalogue(instanceId, applicationCode, session => _catalogue.RequireView(session, productId));

    public ProductView SaveProduct(string? instanceId, string? applicationCode, ProductInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return WriteCatalogue(instanceId, applicationCode, input, _catalogue.SaveProduct);
    }

    public ProductView SaveProductGraph(string? instanceId, string? applicationCode, ProductInput input, IReadOnlyList<BarcodeInput> barcodes, IReadOnlyList<VariantInput> variants)
    {
        ArgumentNullException.ThrowIfNull(input);
        return ChangeCatalogue(instanceId, applicationCode, session =>
        {
            var saved = _catalogue.SaveProduct(session, input);
            foreach (var barcode in barcodes)
            {
                if (string.IsNullOrWhiteSpace(barcode.Code))
                    continue;
                _catalogue.AddBarcode(session, saved.Id, barcode);
            }

            foreach (var variant in variants)
            {
                if (string.IsNullOrWhiteSpace(variant.Sku))
                    continue;
                _catalogue.SaveVariant(session, saved.Id, variant);
            }

            return _catalogue.RequireView(session, saved.Id);
        });
    }

    public ProductView ArchiveProduct(string? instanceId, string? applicationCode, string productId) =>
        ChangeCatalogue(instanceId, applicationCode, session => _catalogue.Archive(session, productId));

    public ProductView AddBarcode(string? instanceId, string? applicationCode, string productId, BarcodeInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return ChangeCatalogue(instanceId, applicationCode, session => _catalogue.AddBarcode(session, productId, input));
    }

    public ProductView SaveVariant(string? instanceId, string? applicationCode, string? productId, VariantInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return ChangeCatalogue(instanceId, applicationCode, session => _catalogue.SaveVariant(session, productId, input));
    }

    public IReadOnlyList<LocationView> ListLocations(string? instanceId, string? applicationCode) =>
        ReadInventory(instanceId, applicationCode, _inventory.Locations);

    public LocationView SaveLocation(string? instanceId, string? applicationCode, NamedInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var database = Authorize("inventory", instanceId, applicationCode);
        return CommerceSession.Transaction(_sql, database, session => _inventory.SaveLocation(session, input));
    }

    public ValuationSettings Valuation(string? instanceId, string? applicationCode) =>
        ReadInventory(instanceId, applicationCode, session => new ValuationSettings(MethodOf(session), AllowsNegative(session)));

    public ValuationSettings SetValuation(string? instanceId, string? applicationCode, ValuationInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var method = input.Method ?? "";
        if (method is not ("FIFO" or "WeightedAverage"))
            throw new OnboardingException(400, "invalid-valuation", "Valuation method must be FIFO or WeightedAverage.");
        var database = Authorize("inventory", instanceId, applicationCode);
        return CommerceSession.Transaction(_sql, database, session =>
        {
            var current = _inventory.Config(session, "inventory.valuation") ?? "FIFO";
            if (_inventory.PostCount(session) > 0 && !string.Equals(current, method, StringComparison.Ordinal))
                throw new OnboardingException(409, "valuation-locked", "The valuation method cannot change after stock has been posted.");
            _inventory.UpsertConfig(session, "inventory.valuation", method);
            if (input.AllowNegativeStock is bool allow)
                _inventory.UpsertConfig(session, "inventory.allowNegative", allow ? "true" : "false");
            return new ValuationSettings(method, AllowsNegative(session));
        });
    }

    public StockPostView PostStock(string? instanceId, string? applicationCode, StockPostInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var database = Authorize("inventory", instanceId, applicationCode, "product-catalogue");
        return CommerceSession.Transaction(_sql, database, session => _inventory.Post(session, input));
    }

    public IReadOnlyList<StockLotView> Stock(string? instanceId, string? applicationCode) =>
        ReadInventory(instanceId, applicationCode, session => ProjectLots(session).Where(item => item.Quantity != 0).ToArray(), "product-catalogue");

    public IReadOnlyList<MovementView> StockMovements(string? instanceId, string? applicationCode) =>
        ReadInventory(instanceId, applicationCode, _inventory.Movements);

    public CommerceReportView StockReport(string? instanceId, string? applicationCode) =>
        ReadInventory(instanceId, applicationCode, Report, "product-catalogue");

    private CommerceReportView Report(CommerceSession session)
    {
        var method = MethodOf(session);
        var products = _catalogue.Products(session).ToDictionary(item => item.Id);
        var locations = _inventory.Locations(session).ToDictionary(item => item.Id);
        var lots = ProjectLots(session);
        var onHand = lots.Where(item => item.Quantity != 0).ToArray();
        var valuation = method == "WeightedAverage" ? WeightedLines(session, products, locations) : FifoLines(onHand);
        var movements = _inventory.Movements(session);
        return new CommerceReportView(
            method,
            AllowsNegative(session),
            onHand,
            Group(valuation, line => line.ProductId, line => line.Sku + " " + line.Name),
            Group(valuation, line => line.LocationId, line => line.LocationName),
            onHand.GroupBy(item => item.Mrp).OrderBy(group => group.Key).Select(group => new GroupedStockView(
                group.Key.ToString("0.00"),
                "MRP " + group.Key.ToString("0.00"),
                group.Sum(item => item.Quantity),
                decimal.Round(group.Sum(item => item.Quantity * item.PurchaseCost), 2, MidpointRounding.AwayFromZero))).ToArray(),
            movements,
            LowStock(products, lots),
            valuation);
    }

    private IReadOnlyList<StockLotView> ProjectLots(CommerceSession session)
    {
        var products = _catalogue.Products(session).ToDictionary(item => item.Id);
        var variants = products.Values.SelectMany(item => item.Variants).ToDictionary(item => item.Id);
        var locations = _inventory.Locations(session).ToDictionary(item => item.Id);
        return _inventory.Lots(session).Select(lot =>
        {
            products.TryGetValue(lot.ProductId, out var product);
            variants.TryGetValue(lot.VariantId ?? "", out var variant);
            locations.TryGetValue(lot.LocationId, out var location);
            return new StockLotView(
                lot.LotId, lot.ProductId, product?.Sku ?? lot.ProductId, product?.Name ?? lot.ProductId,
                lot.VariantId, variant?.Name, lot.LocationId, location?.Name ?? lot.LocationId,
                lot.Quantity, lot.Mrp, lot.PurchaseCost, lot.BatchReference, lot.SerialNumber, lot.ReceivedAtUtc);
        }).ToArray();
    }

    private static IReadOnlyList<ValuationLineView> FifoLines(IReadOnlyList<StockLotView> lots) =>
        lots.GroupBy(item => (item.ProductId, item.VariantId, item.LocationId)).Select(group =>
        {
            var first = group.First();
            var quantity = group.Sum(item => item.Quantity);
            var value = decimal.Round(group.Sum(item => item.Quantity * item.PurchaseCost), 2, MidpointRounding.AwayFromZero);
            var unit = quantity == 0 ? 0 : decimal.Round(value / quantity, 2, MidpointRounding.AwayFromZero);
            return new ValuationLineView(first.ProductId, first.ProductSku, first.ProductName, first.VariantId, first.VariantName, first.LocationId, first.LocationName, quantity, unit, value);
        }).ToArray();

    private IReadOnlyList<ValuationLineView> WeightedLines(CommerceSession session, IReadOnlyDictionary<string, ProductView> products, IReadOnlyDictionary<string, LocationView> locations)
    {
        var variants = products.Values.SelectMany(item => item.Variants).ToDictionary(item => item.Id);
        return _inventory.Positions(session).Where(item => item.Quantity != 0).Select(position =>
        {
            products.TryGetValue(position.ProductId, out var product);
            variants.TryGetValue(position.VariantKey, out var variant);
            locations.TryGetValue(position.LocationId, out var location);
            var value = decimal.Round(position.Quantity * position.AverageCost, 2, MidpointRounding.AwayFromZero);
            return new ValuationLineView(
                position.ProductId, product?.Sku ?? position.ProductId, product?.Name ?? position.ProductId,
                string.IsNullOrEmpty(position.VariantKey) ? null : position.VariantKey, variant?.Name,
                position.LocationId, location?.Name ?? position.LocationId,
                position.Quantity, position.AverageCost, value);
        }).ToArray();
    }

    private static IReadOnlyList<GroupedStockView> Group(IReadOnlyList<ValuationLineView> lines, Func<ValuationLineView, string> key, Func<ValuationLineView, string> label) =>
        lines.GroupBy(key).Select(group => new GroupedStockView(group.Key, label(group.First()), group.Sum(item => item.Quantity), decimal.Round(group.Sum(item => item.Value), 2, MidpointRounding.AwayFromZero))).ToArray();

    private static IReadOnlyList<LowStockView> LowStock(IReadOnlyDictionary<string, ProductView> products, IReadOnlyList<StockLotView> lots) =>
        products.Values.Where(item => item.ReorderLevel > 0).Select(item =>
        {
            var onHand = lots.Where(lot => lot.ProductId == item.Id).Sum(lot => lot.Quantity);
            return new LowStockView(item.Id, item.Sku, item.Name, onHand, item.ReorderLevel);
        }).Where(item => item.OnHand <= item.ReorderLevel).ToArray();

    private string MethodOf(CommerceSession session)
    {
        var method = _inventory.Config(session, "inventory.valuation");
        return method is "FIFO" or "WeightedAverage" ? method : "FIFO";
    }

    private bool AllowsNegative(CommerceSession session) =>
        string.Equals(_inventory.Config(session, "inventory.allowNegative"), "true", StringComparison.OrdinalIgnoreCase);

    private T ChangeCatalogue<T>(string? instanceId, string? applicationCode, Func<CommerceSession, T> write)
    {
        var database = Authorize("product-catalogue", instanceId, applicationCode);
        return CommerceSession.Transaction(_sql, database, write);
    }

    private T ReadCatalogue<T>(string? instanceId, string? applicationCode, Func<CommerceSession, T> read)
    {
        var database = Authorize("product-catalogue", instanceId, applicationCode);
        return CommerceSession.Read(_sql, database, read);
    }

    private T WriteCatalogue<TInput, T>(string? instanceId, string? applicationCode, TInput input, Func<CommerceSession, TInput, T> write)
    {
        ArgumentNullException.ThrowIfNull(input);
        var database = Authorize("product-catalogue", instanceId, applicationCode);
        return CommerceSession.Transaction(_sql, database, session => write(session, input));
    }

    private T ReadInventory<T>(string? instanceId, string? applicationCode, Func<CommerceSession, T> read, string? alsoPlugin = null)
    {
        var database = Authorize("inventory", instanceId, applicationCode, alsoPlugin);
        return CommerceSession.Read(_sql, database, read);
    }

    private string Authorize(string pluginId, string? instanceId, string? applicationCode, string? alsoPlugin = null)
    {
        lock (_gate)
        {
            using var plane = _store.AcquireLock();
            var instance = OpenCommerce(instanceId, applicationCode, pluginId);
            if (alsoPlugin is not null)
                ActivePlugin(instance, alsoPlugin);
            return DatabaseName(instance);
        }
    }

    private StoredInstance OpenCommerce(string? instanceId, string? applicationCode, string pluginId)
    {
        if (string.IsNullOrWhiteSpace(applicationCode))
            throw new OnboardingException(400, "application-required", "Commerce requests must name the commerce application.");
        var state = _store.Load();
        var instance = ReadyInstance(state, instanceId, applicationCode);
        if (!string.Equals(instance.ApplicationCode, PlatformCatalogue.Commerce, StringComparison.Ordinal))
            throw new OnboardingException(409, "application-mismatch", "Product catalogue and inventory belong to DruChi Commerce.");
        ActivePlugin(instance, pluginId);
        PrepareDatabase(state, instance);
        return instance;
    }
}
