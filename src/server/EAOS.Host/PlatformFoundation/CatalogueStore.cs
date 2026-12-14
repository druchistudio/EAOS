using System.Text.Json;

namespace EAOS.Host.PlatformFoundation;

internal sealed record CatalogueProduct(
    string Id,
    string Sku,
    string Name,
    string Status,
    string ProductType,
    int QuantityPrecision,
    decimal ReorderLevel);

internal sealed record CatalogueVariant(string Id, string ProductId, string Name, string Status);

internal sealed class CatalogueStore
{
    private const string Category = "[p_productcatalogue].[Category]";
    private const string Brand = "[p_productcatalogue].[Brand]";
    private const string Unit = "[p_productcatalogue].[Unit]";
    private const string Attribute = "[p_productcatalogue].[Attribute]";
    private const string Product = "[p_productcatalogue].[Product]";
    private const string Barcode = "[p_productcatalogue].[Barcode]";
    private const string Variant = "[p_productcatalogue].[Variant]";

    public IReadOnlyList<CategoryView> Categories(CommerceSession session) =>
        session.Query($"SELECT Id, Name, ParentId, Status, CreatedAtUtc, UpdatedAtUtc, Version FROM {Category} ORDER BY Name", MapCategory);

    public CategoryView SaveCategory(CommerceSession session, NamedInput input)
    {
        var name = CommerceText.Required(input.Name, 1, 120, "invalid-category", "Category name is required.");
        var parentId = CommerceText.Reference(input.ParentId, "invalid-category", "Category parent is not valid.");
        var status = CommerceText.Status(input.Status);
        var now = DateTimeOffset.UtcNow;
        if (parentId is not null)
        {
            var parent = Categories(session).SingleOrDefault(item => item.Id == parentId)
                ?? throw new OnboardingException(400, "invalid-category", "The parent category does not exist.");
            if (parent.ParentId is not null)
                throw new OnboardingException(400, "invalid-category", "A subcategory cannot contain another category.");
            if (parent.Status != "active")
                throw new OnboardingException(400, "invalid-category", "The parent category is archived.");
        }

        if (string.IsNullOrWhiteSpace(input.Id))
        {
            var id = CommerceText.NewId("cat");
            if (parentId is not null && Categories(session).Any(item => item.Id == id))
                throw new OnboardingException(500, "invalid-category", "Category id could not be allocated.");
            EnsureCategoryName(session, name, parentId, null);
            session.Exec(
                $"INSERT INTO {Category} (Id, Name, ParentId, Status, CreatedAtUtc, UpdatedAtUtc, Version) VALUES (@id, @name, @parent, @status, @now, @now, 1)",
                CommerceText.P("@id", id), CommerceText.P("@name", name), CommerceText.P("@parent", parentId), CommerceText.P("@status", status), CommerceText.P("@now", now));
            return Categories(session).Single(item => item.Id == id);
        }

        var existingId = CommerceText.RequiredId(input.Id, "invalid-category", "Category id is not valid.");
        if (existingId == parentId)
            throw new OnboardingException(400, "invalid-category", "A category cannot be its own parent.");
        if (parentId is not null && Categories(session).Any(item => item.ParentId == existingId))
            throw new OnboardingException(400, "invalid-category", "A category with subcategories cannot itself be a subcategory.");
        EnsureCategoryName(session, name, parentId, existingId);
        var updated = session.Exec(
            $"UPDATE {Category} SET Name = @name, ParentId = @parent, Status = @status, UpdatedAtUtc = @now, Version = Version + 1 WHERE Id = @id AND (@version IS NULL OR Version = @version)",
            CommerceText.P("@name", name), CommerceText.P("@parent", parentId), CommerceText.P("@status", status), CommerceText.P("@now", now), CommerceText.P("@id", existingId), CommerceText.P("@version", input.Version));
        if (updated == 0)
            ThrowMissingOrStale(session.Scalar($"SELECT 1 FROM {Category} WHERE Id = @id", CommerceText.P("@id", existingId)) is not null, "category");
        return Categories(session).Single(item => item.Id == existingId);
    }

    public IReadOnlyList<BrandView> Brands(CommerceSession session) =>
        session.Query($"SELECT Id, Name, Status, CreatedAtUtc, UpdatedAtUtc, Version FROM {Brand} ORDER BY Name", MapBrand);

    public BrandView SaveBrand(CommerceSession session, NamedInput input)
    {
        var name = CommerceText.Required(input.Name, 1, 120, "invalid-brand", "Brand name is required.");
        var status = CommerceText.Status(input.Status);
        var now = DateTimeOffset.UtcNow;
        return CommerceText.GuardUnique(() =>
        {
            if (string.IsNullOrWhiteSpace(input.Id))
            {
                var id = CommerceText.NewId("brd");
                session.Exec(
                    $"INSERT INTO {Brand} (Id, Name, Status, CreatedAtUtc, UpdatedAtUtc, Version) VALUES (@id, @name, @status, @now, @now, 1)",
                    CommerceText.P("@id", id), CommerceText.P("@name", name), CommerceText.P("@status", status), CommerceText.P("@now", now));
                return Brands(session).Single(item => item.Id == id);
            }

            var existing = CommerceText.RequiredId(input.Id, "invalid-brand", "Brand id is not valid.");
            var updated = session.Exec(
                $"UPDATE {Brand} SET Name = @name, Status = @status, UpdatedAtUtc = @now, Version = Version + 1 WHERE Id = @id AND (@version IS NULL OR Version = @version)",
                CommerceText.P("@name", name), CommerceText.P("@status", status), CommerceText.P("@now", now), CommerceText.P("@id", existing), CommerceText.P("@version", input.Version));
            if (updated == 0)
                ThrowMissingOrStale(session.Scalar($"SELECT 1 FROM {Brand} WHERE Id = @id", CommerceText.P("@id", existing)) is not null, "brand");
            return Brands(session).Single(item => item.Id == existing);
        });
    }

    public IReadOnlyList<UnitView> Units(CommerceSession session) =>
        session.Query($"SELECT Id, Code, Name, QuantityPrecision, Status, CreatedAtUtc, UpdatedAtUtc, Version FROM {Unit} ORDER BY Code", MapUnit);

    public UnitView SaveUnit(CommerceSession session, NamedInput input)
    {
        var code = CommerceText.Required(input.Code, 1, 20, "invalid-unit", "Unit code is required.").ToUpperInvariant();
        var name = CommerceText.Required(input.Name, 1, 80, "invalid-unit", "Unit name is required.");
        var precision = input.QuantityPrecision ?? 0;
        if (precision is < 0 or > 4)
            throw new OnboardingException(400, "invalid-unit", "Unit precision must be from 0 to 4.");
        var status = CommerceText.Status(input.Status);
        var now = DateTimeOffset.UtcNow;
        return CommerceText.GuardUnique(() =>
        {
            if (string.IsNullOrWhiteSpace(input.Id))
            {
                var id = CommerceText.NewId("unt");
                session.Exec(
                    $"INSERT INTO {Unit} (Id, Code, Name, QuantityPrecision, Status, CreatedAtUtc, UpdatedAtUtc, Version) VALUES (@id, @code, @name, @precision, @status, @now, @now, 1)",
                    CommerceText.P("@id", id), CommerceText.P("@code", code), CommerceText.P("@name", name), CommerceText.P("@precision", precision), CommerceText.P("@status", status), CommerceText.P("@now", now));
                return Units(session).Single(item => item.Id == id);
            }

            var existing = CommerceText.RequiredId(input.Id, "invalid-unit", "Unit id is not valid.");
            var updated = session.Exec(
                $"UPDATE {Unit} SET Code = @code, Name = @name, QuantityPrecision = @precision, Status = @status, UpdatedAtUtc = @now, Version = Version + 1 WHERE Id = @id AND (@version IS NULL OR Version = @version)",
                CommerceText.P("@code", code), CommerceText.P("@name", name), CommerceText.P("@precision", precision), CommerceText.P("@status", status), CommerceText.P("@now", now), CommerceText.P("@id", existing), CommerceText.P("@version", input.Version));
            if (updated == 0)
                ThrowMissingOrStale(session.Scalar($"SELECT 1 FROM {Unit} WHERE Id = @id", CommerceText.P("@id", existing)) is not null, "unit");
            return Units(session).Single(item => item.Id == existing);
        });
    }

    public IReadOnlyList<AttributeView> Attributes(CommerceSession session) =>
        session.Query($"SELECT Id, Name, Status, CreatedAtUtc, UpdatedAtUtc, Version FROM {Attribute} ORDER BY Name", MapAttribute);

    public AttributeView SaveAttribute(CommerceSession session, NamedInput input)
    {
        var name = CommerceText.Required(input.Name, 1, 80, "invalid-attribute", "Attribute name is required.");
        var status = CommerceText.Status(input.Status);
        var now = DateTimeOffset.UtcNow;
        return CommerceText.GuardUnique(() =>
        {
            if (string.IsNullOrWhiteSpace(input.Id))
            {
                var id = CommerceText.NewId("atr");
                session.Exec(
                    $"INSERT INTO {Attribute} (Id, Name, Status, CreatedAtUtc, UpdatedAtUtc, Version) VALUES (@id, @name, @status, @now, @now, 1)",
                    CommerceText.P("@id", id), CommerceText.P("@name", name), CommerceText.P("@status", status), CommerceText.P("@now", now));
                return Attributes(session).Single(item => item.Id == id);
            }

            var existing = CommerceText.RequiredId(input.Id, "invalid-attribute", "Attribute id is not valid.");
            var updated = session.Exec(
                $"UPDATE {Attribute} SET Name = @name, Status = @status, UpdatedAtUtc = @now, Version = Version + 1 WHERE Id = @id AND (@version IS NULL OR Version = @version)",
                CommerceText.P("@name", name), CommerceText.P("@status", status), CommerceText.P("@now", now), CommerceText.P("@id", existing), CommerceText.P("@version", input.Version));
            if (updated == 0)
                ThrowMissingOrStale(session.Scalar($"SELECT 1 FROM {Attribute} WHERE Id = @id", CommerceText.P("@id", existing)) is not null, "attribute");
            return Attributes(session).Single(item => item.Id == existing);
        });
    }

    public IReadOnlyList<ProductView> Products(CommerceSession session)
    {
        var products = session.Query(
            $"SELECT Id, Sku, Name, Description, ProductType, CategoryId, BrandId, UnitId, Hsn, TaxClass, Mrp, SellingPrice, PurchasePrice, CostPrice, ReorderLevel, Status, ImageRef, CreatedAtUtc, UpdatedAtUtc, Version FROM {Product} ORDER BY Name",
            MapProductRow);
        var barcodes = session.Query($"SELECT Id, ProductId, Code, IsPrimary, CreatedAtUtc FROM {Barcode} ORDER BY Code", MapBarcodeRow);
        var variants = session.Query($"SELECT Id, ProductId, Sku, Name, AttributesJson, Status, CreatedAtUtc, UpdatedAtUtc, Version FROM {Variant} ORDER BY Name", MapVariant);
        return products.Select(product => product with
        {
            Barcodes = barcodes.Where(item => item.ProductId == product.Id).Select(item => item.View).ToArray(),
            Variants = variants.Where(item => item.ProductId == product.Id).ToArray()
        }).ToArray();
    }

    public ProductView RequireView(CommerceSession session, string productId) =>
        Products(session).SingleOrDefault(item => item.Id == productId)
        ?? throw new OnboardingException(404, "product-not-found", "The product does not exist in this application.");

    public ProductView SaveProduct(CommerceSession session, ProductInput input)
    {
        var sku = CommerceText.Sku(input.Sku);
        var name = CommerceText.Required(input.Name, 1, 160, "invalid-product", "Product name is required.");
        var description = CommerceText.Optional(input.Description, 2000, "invalid-product", "Description is too long.");
        var type = (input.ProductType ?? "").Trim();
        if (type is not ("simple" or "variant" or "serialized"))
            throw new OnboardingException(400, "invalid-product", "Product type must be simple, variant, or serialized.");
        var categoryId = CommerceText.RequiredId(input.CategoryId, "invalid-product", "A category is required.");
        var brandId = CommerceText.RequiredId(input.BrandId, "invalid-product", "A brand is required.");
        var unitId = CommerceText.RequiredId(input.UnitId, "invalid-product", "A unit is required.");
        RequireActive(session, Category, categoryId, "invalid-product", "The category is not active.");
        RequireActive(session, Brand, brandId, "invalid-product", "The brand is not active.");
        RequireActive(session, Unit, unitId, "invalid-product", "The unit is not active.");
        var hsn = CommerceText.Optional(input.Hsn, 20, "invalid-product", "HSN/SAC is too long.");
        var tax = CommerceText.Optional(input.TaxClass, 40, "invalid-product", "Tax classification is too long.");
        var image = CommerceText.Optional(input.ImageRef, 300, "invalid-product", "Image reference is too long.");
        var mrp = CommerceText.Money(input.Mrp, "MRP");
        var selling = CommerceText.Money(input.SellingPrice, "Selling price");
        var purchase = CommerceText.Money(input.PurchasePrice, "Purchase price");
        var cost = CommerceText.Money(input.CostPrice, "Cost price");
        var reorder = CommerceText.Quantity(input.ReorderLevel, 4, allowZero: true);
        var now = DateTimeOffset.UtcNow;
        return CommerceText.GuardUnique(() =>
        {
            if (string.IsNullOrWhiteSpace(input.Id))
            {
                var id = CommerceText.NewId("prd");
                session.Exec($"""
                    INSERT INTO {Product}
                        (Id, Sku, Name, Description, ProductType, CategoryId, BrandId, UnitId, Hsn, TaxClass, Mrp, SellingPrice, PurchasePrice, CostPrice, ReorderLevel, Status, ImageRef, CreatedAtUtc, UpdatedAtUtc, Version)
                    VALUES
                        (@id, @sku, @name, @description, @type, @category, @brand, @unit, @hsn, @tax, @mrp, @selling, @purchase, @cost, @reorder, N'active', @image, @now, @now, 1)
                    """,
                    CommerceText.P("@id", id), CommerceText.P("@sku", sku), CommerceText.P("@name", name), CommerceText.P("@description", description), CommerceText.P("@type", type),
                    CommerceText.P("@category", categoryId), CommerceText.P("@brand", brandId), CommerceText.P("@unit", unitId), CommerceText.P("@hsn", hsn), CommerceText.P("@tax", tax),
                    CommerceText.MoneyParam("@mrp", mrp), CommerceText.MoneyParam("@selling", selling), CommerceText.MoneyParam("@purchase", purchase), CommerceText.MoneyParam("@cost", cost),
                    CommerceText.QtyParam("@reorder", reorder), CommerceText.P("@image", image), CommerceText.P("@now", now));
                return RequireView(session, id);
            }

            var existing = CommerceText.RequiredId(input.Id, "invalid-product", "Product id is not valid.");
            var updated = session.Exec($"""
                UPDATE {Product}
                SET Sku = @sku, Name = @name, Description = @description, ProductType = @type, CategoryId = @category, BrandId = @brand, UnitId = @unit,
                    Hsn = @hsn, TaxClass = @tax, Mrp = @mrp, SellingPrice = @selling, PurchasePrice = @purchase, CostPrice = @cost, ReorderLevel = @reorder,
                    ImageRef = @image, UpdatedAtUtc = @now, Version = Version + 1
                WHERE Id = @id AND (@version IS NULL OR Version = @version)
                """,
                CommerceText.P("@sku", sku), CommerceText.P("@name", name), CommerceText.P("@description", description), CommerceText.P("@type", type),
                CommerceText.P("@category", categoryId), CommerceText.P("@brand", brandId), CommerceText.P("@unit", unitId), CommerceText.P("@hsn", hsn), CommerceText.P("@tax", tax),
                CommerceText.MoneyParam("@mrp", mrp), CommerceText.MoneyParam("@selling", selling), CommerceText.MoneyParam("@purchase", purchase), CommerceText.MoneyParam("@cost", cost),
                CommerceText.QtyParam("@reorder", reorder), CommerceText.P("@image", image), CommerceText.P("@now", now), CommerceText.P("@id", existing), CommerceText.P("@version", input.Version));
            if (updated == 0)
                ThrowMissingOrStale(session.Scalar($"SELECT 1 FROM {Product} WHERE Id = @id", CommerceText.P("@id", existing)) is not null, "product");
            return RequireView(session, existing);
        });
    }

    public ProductView Archive(CommerceSession session, string productId)
    {
        var id = CommerceText.RequiredId(productId, "invalid-product", "Product id is not valid.");
        var now = DateTimeOffset.UtcNow;
        session.Exec($"UPDATE {Product} SET Status = N'archived', UpdatedAtUtc = @now, Version = Version + 1 WHERE Id = @id AND Status <> N'archived'", CommerceText.P("@now", now), CommerceText.P("@id", id));
        return RequireView(session, id);
    }

    public ProductView AddBarcode(CommerceSession session, string productId, BarcodeInput input)
    {
        var id = CommerceText.RequiredId(productId, "invalid-product", "Product id is not valid.");
        _ = RequireView(session, id);
        var code = CommerceText.Required(input.Code, 1, 80, "invalid-barcode", "Barcode is required.");
        var now = DateTimeOffset.UtcNow;
        return CommerceText.GuardUnique(() =>
        {
            if (input.IsPrimary)
                session.Exec($"UPDATE {Barcode} SET IsPrimary = 0 WHERE ProductId = @product", CommerceText.P("@product", id));
            session.Exec(
                $"INSERT INTO {Barcode} (Id, ProductId, Code, IsPrimary, CreatedAtUtc) VALUES (@id, @product, @code, @primary, @now)",
                CommerceText.P("@id", CommerceText.NewId("bar")), CommerceText.P("@product", id), CommerceText.P("@code", code), CommerceText.P("@primary", input.IsPrimary), CommerceText.P("@now", now));
            return RequireView(session, id);
        });
    }

    public ProductView SaveVariant(CommerceSession session, string? productId, VariantInput input)
    {
        var sku = CommerceText.Sku(input.Sku);
        var name = CommerceText.Required(input.Name, 1, 160, "invalid-variant", "Variant name is required.");
        var attributes = CanonicalAttributes(session, input.Attributes);
        var json = CommerceText.WriteAttributes(attributes);
        var now = DateTimeOffset.UtcNow;
        return CommerceText.GuardUnique(() =>
        {
            if (string.IsNullOrWhiteSpace(input.Id))
            {
                var owner = CommerceText.RequiredId(productId, "invalid-variant", "Product id is not valid.");
                var product = RequireProduct(session, owner);
                if (product.ProductType != "variant")
                    throw new OnboardingException(400, "invalid-variant", "Only a variant product can have variants.");
                if (product.Status != "active")
                    throw new OnboardingException(409, "product-archived", "An archived product cannot gain a variant.");
                var id = CommerceText.NewId("var");
                session.Exec(
                    $"INSERT INTO {Variant} (Id, ProductId, Sku, Name, AttributesJson, Status, CreatedAtUtc, UpdatedAtUtc, Version) VALUES (@id, @product, @sku, @name, @json, N'active', @now, @now, 1)",
                    CommerceText.P("@id", id), CommerceText.P("@product", owner), CommerceText.P("@sku", sku), CommerceText.P("@name", name), CommerceText.P("@json", json), CommerceText.P("@now", now));
                return RequireView(session, owner);
            }

            var variantId = CommerceText.RequiredId(input.Id, "invalid-variant", "Variant id is not valid.");
            var existing = RequireVariant(session, variantId);
            var updated = session.Exec(
                $"UPDATE {Variant} SET Sku = @sku, Name = @name, AttributesJson = @json, UpdatedAtUtc = @now, Version = Version + 1 WHERE Id = @id AND (@version IS NULL OR Version = @version)",
                CommerceText.P("@sku", sku), CommerceText.P("@name", name), CommerceText.P("@json", json), CommerceText.P("@now", now), CommerceText.P("@id", variantId), CommerceText.P("@version", input.Version));
            if (updated == 0)
                ThrowMissingOrStale(true, "variant");
            return RequireView(session, existing.ProductId);
        });
    }

    public CatalogueProduct RequireProduct(CommerceSession session, string? productId)
    {
        var id = CommerceText.RequiredId(productId, "invalid-stock", "A product is required.");
        var rows = session.Query($"""
            SELECT p.Id, p.Sku, p.Name, p.Status, p.ProductType, u.QuantityPrecision, p.ReorderLevel
            FROM {Product} p
            INNER JOIN {Unit} u ON u.Id = p.UnitId
            WHERE p.Id = @id
            """, reader => new CatalogueProduct(
                CommerceText.Text(reader, 0),
                CommerceText.Text(reader, 1),
                CommerceText.Text(reader, 2),
                CommerceText.Text(reader, 3),
                CommerceText.Text(reader, 4),
                CommerceText.Int(reader, 5),
                CommerceText.Decimal(reader, 6)),
            CommerceText.P("@id", id));
        return rows.SingleOrDefault() ?? throw new OnboardingException(404, "product-not-found", "The product does not exist in this application.");
    }

    public CatalogueVariant RequireVariant(CommerceSession session, string? variantId)
    {
        var id = CommerceText.RequiredId(variantId, "invalid-variant", "Variant id is not valid.");
        var rows = session.Query(
            $"SELECT Id, ProductId, Name, Status FROM {Variant} WHERE Id = @id",
            reader => new CatalogueVariant(CommerceText.Text(reader, 0), CommerceText.Text(reader, 1), CommerceText.Text(reader, 2), CommerceText.Text(reader, 3)),
            CommerceText.P("@id", id));
        return rows.SingleOrDefault() ?? throw new OnboardingException(404, "variant-not-found", "The variant does not exist.");
    }

    private List<AttributeValueInput> CanonicalAttributes(CommerceSession session, List<AttributeValueInput>? input)
    {
        var defined = Attributes(session).Where(item => item.Status == "active").ToArray();
        if (defined.Length == 0)
            throw new OnboardingException(400, "attribute-required", "Configure a product attribute before adding a variant.");
        var pairs = input ?? [];
        if (pairs.Count == 0)
            throw new OnboardingException(400, "attribute-required", "A variant needs at least one attribute value.");
        var canonical = new List<AttributeValueInput>();
        foreach (var pair in pairs)
        {
            var name = CommerceText.Required(pair.Name, 1, 80, "invalid-variant", "Attribute name is required.");
            var value = CommerceText.Required(pair.Value, 1, 80, "invalid-variant", "Attribute value is required.");
            var match = defined.SingleOrDefault(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase))
                ?? throw new OnboardingException(400, "attribute-unknown", $"Attribute '{name}' is not configured for this application.");
            if (canonical.Any(item => string.Equals(item.Name, match.Name, StringComparison.OrdinalIgnoreCase)))
                throw new OnboardingException(400, "invalid-variant", "A variant cannot repeat an attribute.");
            canonical.Add(new AttributeValueInput { Name = match.Name, Value = value });
        }

        return canonical;
    }

    private void EnsureCategoryName(CommerceSession session, string name, string? parentId, string? exceptId)
    {
        var taken = Categories(session).Any(item =>
            item.Id != exceptId
            && string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)
            && item.ParentId == parentId);
        if (taken)
            throw new OnboardingException(409, "category-taken", "That category name is already used under the same parent.");
    }

    private static void RequireActive(CommerceSession session, string table, string id, string code, string message)
    {
        var status = session.Scalar($"SELECT Status FROM {table} WHERE Id = @id", CommerceText.P("@id", id)) as string;
        if (status is null || status != "active")
            throw new OnboardingException(400, code, message);
    }

    private static void ThrowMissingOrStale(bool exists, string name)
    {
        if (!exists)
            throw new OnboardingException(404, name + "-not-found", $"The {name} does not exist in this application.");
        throw new OnboardingException(409, "version-conflict", $"The {name} was updated by someone else. Reload it and try again.");
    }

    private static CategoryView MapCategory(Microsoft.Data.SqlClient.SqlDataReader reader) => new(
        CommerceText.Text(reader, 0), CommerceText.Text(reader, 1), CommerceText.Nullable(reader, 2), CommerceText.Text(reader, 3),
        CommerceText.Time(reader, 4), CommerceText.Time(reader, 5), CommerceText.Int(reader, 6));

    private static BrandView MapBrand(Microsoft.Data.SqlClient.SqlDataReader reader) => new(
        CommerceText.Text(reader, 0), CommerceText.Text(reader, 1), CommerceText.Text(reader, 2),
        CommerceText.Time(reader, 3), CommerceText.Time(reader, 4), CommerceText.Int(reader, 5));

    private static UnitView MapUnit(Microsoft.Data.SqlClient.SqlDataReader reader) => new(
        CommerceText.Text(reader, 0), CommerceText.Text(reader, 1), CommerceText.Text(reader, 2), CommerceText.Int(reader, 3), CommerceText.Text(reader, 4),
        CommerceText.Time(reader, 5), CommerceText.Time(reader, 6), CommerceText.Int(reader, 7));

    private static AttributeView MapAttribute(Microsoft.Data.SqlClient.SqlDataReader reader) => new(
        CommerceText.Text(reader, 0), CommerceText.Text(reader, 1), CommerceText.Text(reader, 2),
        CommerceText.Time(reader, 3), CommerceText.Time(reader, 4), CommerceText.Int(reader, 5));

    private static ProductView MapProductRow(Microsoft.Data.SqlClient.SqlDataReader reader) => new(
        CommerceText.Text(reader, 0), CommerceText.Text(reader, 1), CommerceText.Text(reader, 2), CommerceText.Text(reader, 3), CommerceText.Text(reader, 4),
        CommerceText.Text(reader, 5), CommerceText.Text(reader, 6), CommerceText.Text(reader, 7), CommerceText.Text(reader, 8), CommerceText.Text(reader, 9),
        CommerceText.Decimal(reader, 10), CommerceText.Decimal(reader, 11), CommerceText.Decimal(reader, 12), CommerceText.Decimal(reader, 13), CommerceText.Decimal(reader, 14),
        CommerceText.Text(reader, 15), CommerceText.Text(reader, 16), CommerceText.Time(reader, 17), CommerceText.Time(reader, 18), CommerceText.Int(reader, 19),
        [], []);

    private static BarcodeRow MapBarcodeRow(Microsoft.Data.SqlClient.SqlDataReader reader) => new(
        CommerceText.Text(reader, 1),
        new BarcodeView(CommerceText.Text(reader, 0), CommerceText.Text(reader, 2), CommerceText.Bool(reader, 3), CommerceText.Time(reader, 4)));

    private static VariantView MapVariant(Microsoft.Data.SqlClient.SqlDataReader reader) => new(
        CommerceText.Text(reader, 0), CommerceText.Text(reader, 1), CommerceText.Text(reader, 2), CommerceText.Text(reader, 3),
        CommerceText.Attributes(CommerceText.Text(reader, 4)), CommerceText.Text(reader, 5),
        CommerceText.Time(reader, 6), CommerceText.Time(reader, 7), CommerceText.Int(reader, 8));

    private sealed record BarcodeRow(string ProductId, BarcodeView View);
}
