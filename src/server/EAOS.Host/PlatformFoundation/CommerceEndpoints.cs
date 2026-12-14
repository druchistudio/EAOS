using System.Diagnostics;
using EAOS.Contracts.AppConfiguration;

namespace EAOS.Host.PlatformFoundation;

public static class CommerceEndpoints
{
    public static void MapPlatformCommerce(this WebApplication app, string? corsPolicy)
    {
        var group = app.MapGroup("/api/v1/platform/commerce/instances/{instanceId}");
        if (!string.IsNullOrEmpty(corsPolicy))
            group.RequireCors(corsPolicy);

        group.MapGet("/categories", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "read", "product.read", null, "product-catalogue"); return Results.Ok(new { items = service.ListCategories(instanceId, applicationCode) }); }));
        group.MapPost("/categories", (HttpContext http, string instanceId, string? applicationCode, NamedInput input, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "write", "category.manage", null, "product-catalogue"); return Results.Ok(service.SaveCategory(instanceId, applicationCode, input)); }));
        group.MapPut("/categories/{categoryId}", (HttpContext http, string instanceId, string categoryId, string? applicationCode, NamedInput input, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "write", "category.manage", null, "product-catalogue"); return Results.Ok(service.SaveCategory(instanceId, applicationCode, WithId(input, categoryId))); }));
        group.MapGet("/brands", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "read", "product.read", null, "product-catalogue"); return Results.Ok(new { items = service.ListBrands(instanceId, applicationCode) }); }));
        group.MapPost("/brands", (HttpContext http, string instanceId, string? applicationCode, NamedInput input, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "write", "brand.manage", null, "product-catalogue"); return Results.Ok(service.SaveBrand(instanceId, applicationCode, input)); }));
        group.MapPut("/brands/{brandId}", (HttpContext http, string instanceId, string brandId, string? applicationCode, NamedInput input, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "write", "brand.manage", null, "product-catalogue"); return Results.Ok(service.SaveBrand(instanceId, applicationCode, WithId(input, brandId))); }));
        group.MapGet("/units", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "read", "product.read", null, "product-catalogue"); return Results.Ok(new { items = service.ListUnits(instanceId, applicationCode) }); }));
        group.MapPost("/units", (HttpContext http, string instanceId, string? applicationCode, NamedInput input, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "write", "unit.manage", null, "product-catalogue"); return Results.Ok(service.SaveUnit(instanceId, applicationCode, input)); }));
        group.MapPut("/units/{unitId}", (HttpContext http, string instanceId, string unitId, string? applicationCode, NamedInput input, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "write", "unit.manage", null, "product-catalogue"); return Results.Ok(service.SaveUnit(instanceId, applicationCode, WithId(input, unitId))); }));
        group.MapGet("/attributes", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "read", "product.read", null, "product-catalogue"); return Results.Ok(new { items = service.ListAttributes(instanceId, applicationCode) }); }));
        group.MapPost("/attributes", (HttpContext http, string instanceId, string? applicationCode, NamedInput input, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "write", "product.variant.manage", null, "product-catalogue"); return Results.Ok(service.SaveAttribute(instanceId, applicationCode, input)); }));
        group.MapGet("/products", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => { var actor = Actor(http, service); service.Authorize(instanceId, applicationCode, actor, "read", "product.read", null, "product-catalogue"); return Results.Ok(new { items = service.ListProducts(instanceId, applicationCode).Select(item => RedactProduct(service, instanceId, applicationCode, actor, item)) }); }));
        group.MapGet("/products/{productId}", (HttpContext http, string instanceId, string productId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => { var actor = Actor(http, service); service.Authorize(instanceId, applicationCode, actor, "read", "product.read", null, "product-catalogue"); return Results.Ok(RedactProduct(service, instanceId, applicationCode, actor, service.GetProduct(instanceId, applicationCode, productId))); }));
        group.MapPost("/products", (HttpContext http, string instanceId, string? applicationCode, ProductInput input, OnboardingService service) =>
            Execute(http, () => { var actor = Actor(http, service); service.Authorize(instanceId, applicationCode, actor, "write", "product.create", null, "product-catalogue"); GuardCost(service, instanceId, applicationCode, actor, input); return Results.Ok(service.SaveProduct(instanceId, applicationCode, input)); }));
        group.MapPut("/products/{productId}", (HttpContext http, string instanceId, string productId, string? applicationCode, ProductInput input, OnboardingService service) =>
            Execute(http, () => { var actor = Actor(http, service); service.Authorize(instanceId, applicationCode, actor, "write", "product.update", null, "product-catalogue"); var product = WithProduct(input, productId); GuardCost(service, instanceId, applicationCode, actor, product); return Results.Ok(service.SaveProduct(instanceId, applicationCode, product)); }));
        group.MapPost("/products/{productId}/archive", (HttpContext http, string instanceId, string productId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "write", "product.archive", null, "product-catalogue"); return Results.Ok(service.ArchiveProduct(instanceId, applicationCode, productId)); }));
        group.MapPost("/products/{productId}/barcodes", (HttpContext http, string instanceId, string productId, string? applicationCode, BarcodeInput input, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "write", "product.barcode.manage", null, "product-catalogue"); return Results.Ok(service.AddBarcode(instanceId, applicationCode, productId, input)); }));
        group.MapPost("/products/{productId}/variants", (HttpContext http, string instanceId, string productId, string? applicationCode, VariantInput input, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "write", "product.variant.manage", null, "product-catalogue"); return Results.Ok(service.SaveVariant(instanceId, applicationCode, productId, input)); }));
        group.MapPut("/variants/{variantId}", (HttpContext http, string instanceId, string variantId, string? applicationCode, VariantInput input, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "write", "product.variant.manage", null, "product-catalogue"); return Results.Ok(service.SaveVariant(instanceId, applicationCode, null, WithVariant(input, variantId))); }));
        group.MapGet("/locations", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "read", "inventory.read", null, "inventory"); return Results.Ok(new { items = service.ListLocations(instanceId, applicationCode) }); }));
        group.MapPost("/locations", (HttpContext http, string instanceId, string? applicationCode, NamedInput input, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "write", "inventory.location.manage", null, "inventory"); return Results.Ok(service.SaveLocation(instanceId, applicationCode, input)); }));
        group.MapGet("/valuation", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "read", "inventory.valuation.read", null, "inventory"); return Results.Ok(service.Valuation(instanceId, applicationCode)); }));
        group.MapPut("/valuation", (HttpContext http, string instanceId, string? applicationCode, ValuationInput input, OnboardingService service) =>
            Execute(http, () => { service.Authorize(instanceId, applicationCode, Actor(http, service), "write", "inventory.valuation.configure", null, "inventory"); return Results.Ok(service.SetValuation(instanceId, applicationCode, input)); }));
        group.MapGet("/stock", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => { var actor = Actor(http, service); service.Authorize(instanceId, applicationCode, actor, "read", "inventory.read", null, "inventory"); return Results.Ok(new { items = service.Stock(instanceId, applicationCode).Select(item => RedactLot(service, instanceId, applicationCode, actor, item)) }); }));
        group.MapPost("/stock", (HttpContext http, string instanceId, string? applicationCode, StockPostInput input, OnboardingService service) =>
            Execute(http, () => { var permission = PermissionCatalogue.StockPostPermission(input.Kind) ?? throw new OnboardingException(400, "invalid-field", "The stock movement kind is not valid."); service.Authorize(instanceId, applicationCode, Actor(http, service), "write", permission, null, "inventory"); return Results.Ok(service.PostStock(instanceId, applicationCode, input)); }));
        group.MapGet("/movements", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => { var actor = Actor(http, service); service.Authorize(instanceId, applicationCode, actor, "read", "inventory.read", null, "inventory"); return Results.Ok(new { items = service.StockMovements(instanceId, applicationCode).Select(item => RedactMovement(service, instanceId, applicationCode, actor, item)) }); }));
        group.MapGet("/reports", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => { var actor = Actor(http, service); service.Authorize(instanceId, applicationCode, actor, "read", "inventory.read", null, "inventory"); return Results.Ok(RedactReport(service, instanceId, applicationCode, actor, service.StockReport(instanceId, applicationCode))); }));
    }

    private static NamedInput WithId(NamedInput input, string id)
    {
        input.Id = id;
        return input;
    }

    private static ProductInput WithProduct(ProductInput input, string id)
    {
        input.Id = id;
        return input;
    }

    private static VariantInput WithVariant(VariantInput input, string id)
    {
        input.Id = id;
        return input;
    }

    private static AccessActor Actor(HttpContext http, OnboardingService service) => RequestIdentity.Resolve(http, service);

    private static object RedactProduct(OnboardingService service, string instanceId, string? applicationCode, AccessActor actor, ProductView product)
    {
        if (service.Allows(instanceId, applicationCode, actor, "product.cost.read"))
            return product;
        return new
        {
            product.Id, product.Sku, product.Name, product.Description, product.ProductType, product.CategoryId, product.BrandId, product.UnitId,
            product.Hsn, product.TaxClass, product.Mrp, product.SellingPrice, product.PurchasePrice, product.ReorderLevel, product.Status, product.ImageRef,
            product.CreatedAtUtc, product.UpdatedAtUtc, product.Version, product.Barcodes, product.Variants
        };
    }

    private static void GuardCost(OnboardingService service, string instanceId, string? applicationCode, AccessActor actor, ProductInput input)
    {
        if (service.Allows(instanceId, applicationCode, actor, "product.cost.read"))
            return;
        var preserved = string.IsNullOrWhiteSpace(input.Id) ? 0 : service.GetProduct(instanceId, applicationCode, input.Id).CostPrice;
        if (input.CostPrice != preserved)
            throw new OnboardingException(403, "PermissionDenied", "You do not have permission for this action.");
        input.CostPrice = preserved;
    }

    private static object RedactLot(OnboardingService service, string instanceId, string? applicationCode, AccessActor actor, StockLotView lot)
    {
        if (service.Allows(instanceId, applicationCode, actor, "inventory.valuation.read"))
            return lot;
        return new
        {
            lot.LotId, lot.ProductId, lot.ProductSku, lot.ProductName, lot.VariantId, lot.VariantName, lot.LocationId, lot.LocationName,
            lot.Quantity, lot.Mrp, lot.BatchReference, lot.SerialNumber, lot.ReceivedAtUtc
        };
    }

    private static object RedactMovement(OnboardingService service, string instanceId, string? applicationCode, AccessActor actor, MovementView movement)
    {
        if (service.Allows(instanceId, applicationCode, actor, "inventory.valuation.read"))
            return movement;
        return new
        {
            movement.Id, movement.IdempotencyKey, movement.Kind, movement.ProductId, movement.VariantId, movement.LocationId,
            movement.CounterLocationId, movement.LotId, movement.Quantity, movement.Mrp, movement.Note, movement.CreatedAtUtc
        };
    }

    private static object RedactReport(OnboardingService service, string instanceId, string? applicationCode, AccessActor actor, CommerceReportView report)
    {
        if (service.Allows(instanceId, applicationCode, actor, "inventory.valuation.read"))
            return report;
        return new
        {
            report.ValuationMethod,
            report.AllowNegativeStock,
            CurrentStock = report.CurrentStock.Select(lot => RedactLot(service, instanceId, applicationCode, actor, lot)),
            ProductWise = report.ProductWise.Select(line => new { line.Key, line.Label, line.Quantity }),
            LocationWise = report.LocationWise.Select(line => new { line.Key, line.Label, line.Quantity }),
            MrpWise = report.MrpWise.Select(line => new { line.Key, line.Label, line.Quantity }),
            Movements = report.Movements.Select(movement => RedactMovement(service, instanceId, applicationCode, actor, movement)),
            report.LowStock,
            Valuation = report.Valuation.Select(line => new { line.ProductId, line.Sku, line.Name, line.VariantId, line.VariantName, line.LocationId, line.LocationName, line.Quantity })
        };
    }

    private static IResult Execute(HttpContext http, Func<IResult> action)
    {
        try
        {
            RequestIdentity.RejectUntrusted(http);
            return action();
        }
        catch (OnboardingException exception)
        {
            var body = ProblemDetailsDocument.Create(
                exception.Status,
                exception.Code,
                "Commerce rejected",
                exception.Message,
                http.Request.Path.Value ?? "",
                Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
                http.Items["eaos.correlationId"] as string);
            return Results.Json(body, statusCode: exception.Status, contentType: "application/problem+json");
        }
    }
}
