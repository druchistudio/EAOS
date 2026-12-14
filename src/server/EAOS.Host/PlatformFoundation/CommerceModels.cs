namespace EAOS.Host.PlatformFoundation;

public sealed class NamedInput
{
    public string? Id { get; set; }
    public string? Name { get; set; }
    public string? ParentId { get; set; }
    public string? Code { get; set; }
    public int? QuantityPrecision { get; set; }
    public string? Status { get; set; }
    public int? Version { get; set; }
}

public sealed class ProductInput
{
    public string? Id { get; set; }
    public string? Sku { get; set; }
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? ProductType { get; set; }
    public string? CategoryId { get; set; }
    public string? BrandId { get; set; }
    public string? UnitId { get; set; }
    public string? Hsn { get; set; }
    public string? TaxClass { get; set; }
    public decimal Mrp { get; set; }
    public decimal SellingPrice { get; set; }
    public decimal PurchasePrice { get; set; }
    public decimal CostPrice { get; set; }
    public decimal ReorderLevel { get; set; }
    public string? ImageRef { get; set; }
    public int? Version { get; set; }
}

public sealed class BarcodeInput
{
    public string? Code { get; set; }
    public bool IsPrimary { get; set; }
}

public sealed class VariantInput
{
    public string? Id { get; set; }
    public string? Sku { get; set; }
    public string? Name { get; set; }
    public List<AttributeValueInput>? Attributes { get; set; }
    public int? Version { get; set; }
}

public sealed class AttributeValueInput
{
    public string? Name { get; set; }
    public string? Value { get; set; }
}

public sealed class StockPostInput
{
    public string? Kind { get; set; }
    public string? ProductId { get; set; }
    public string? VariantId { get; set; }
    public string? LocationId { get; set; }
    public string? CounterLocationId { get; set; }
    public decimal Quantity { get; set; }
    public decimal? Mrp { get; set; }
    public decimal? UnitCost { get; set; }
    public string? BatchReference { get; set; }
    public string? SerialNumber { get; set; }
    public string? Note { get; set; }
    public string? IdempotencyKey { get; set; }
}

public sealed class ValuationInput
{
    public string? Method { get; set; }
    public bool? AllowNegativeStock { get; set; }
}

public sealed record CategoryView(string Id, string Name, string? ParentId, string Status, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, int Version);
public sealed record BrandView(string Id, string Name, string Status, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, int Version);
public sealed record UnitView(string Id, string Code, string Name, int QuantityPrecision, string Status, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, int Version);
public sealed record AttributeView(string Id, string Name, string Status, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, int Version);
public sealed record BarcodeView(string Id, string Code, bool IsPrimary, DateTimeOffset CreatedAtUtc);
public sealed record VariantView(string Id, string ProductId, string Sku, string Name, IReadOnlyList<AttributeValueInput> Attributes, string Status, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, int Version);

public sealed record ProductView(
    string Id,
    string Sku,
    string Name,
    string Description,
    string ProductType,
    string CategoryId,
    string BrandId,
    string UnitId,
    string Hsn,
    string TaxClass,
    decimal Mrp,
    decimal SellingPrice,
    decimal PurchasePrice,
    decimal CostPrice,
    decimal ReorderLevel,
    string Status,
    string ImageRef,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    int Version,
    IReadOnlyList<BarcodeView> Barcodes,
    IReadOnlyList<VariantView> Variants);

public sealed record LocationView(string Id, string Code, string Name, string Status, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc, int Version);

public sealed record MovementView(
    string Id,
    string IdempotencyKey,
    string Kind,
    string ProductId,
    string? VariantId,
    string LocationId,
    string? CounterLocationId,
    string LotId,
    decimal Quantity,
    decimal UnitCost,
    decimal Mrp,
    string? Note,
    DateTimeOffset CreatedAtUtc);

public sealed record StockPostView(string IdempotencyKey, string Kind, bool AlreadyPosted, IReadOnlyList<MovementView> Movements);

public sealed record StockLotView(
    string LotId,
    string ProductId,
    string ProductSku,
    string ProductName,
    string? VariantId,
    string? VariantName,
    string LocationId,
    string LocationName,
    decimal Quantity,
    decimal Mrp,
    decimal PurchaseCost,
    string? BatchReference,
    string? SerialNumber,
    DateTimeOffset ReceivedAtUtc);

public sealed record GroupedStockView(string Key, string Label, decimal Quantity, decimal Value);
public sealed record LowStockView(string ProductId, string Sku, string Name, decimal OnHand, decimal ReorderLevel);
public sealed record ValuationLineView(string ProductId, string Sku, string Name, string? VariantId, string? VariantName, string LocationId, string LocationName, decimal Quantity, decimal UnitCost, decimal Value);

public sealed record CommerceReportView(
    string ValuationMethod,
    bool AllowNegativeStock,
    IReadOnlyList<StockLotView> CurrentStock,
    IReadOnlyList<GroupedStockView> ProductWise,
    IReadOnlyList<GroupedStockView> LocationWise,
    IReadOnlyList<GroupedStockView> MrpWise,
    IReadOnlyList<MovementView> Movements,
    IReadOnlyList<LowStockView> LowStock,
    IReadOnlyList<ValuationLineView> Valuation);

public sealed record ValuationSettings(string Method, bool AllowNegativeStock);
