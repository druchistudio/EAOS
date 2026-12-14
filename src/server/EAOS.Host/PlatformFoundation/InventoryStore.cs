namespace EAOS.Host.PlatformFoundation;

internal sealed record StockLotRow(
    string LotId,
    string ProductId,
    string? VariantId,
    string LocationId,
    decimal Quantity,
    decimal Mrp,
    decimal PurchaseCost,
    string? BatchReference,
    string? SerialNumber,
    DateTimeOffset ReceivedAtUtc);

internal sealed record ValuationRow(string ProductId, string VariantKey, string LocationId, decimal Quantity, decimal AverageCost);

internal sealed class InventoryStore
{
    private readonly CatalogueStore _catalogue;
    public InventoryStore(CatalogueStore catalogue) => _catalogue = catalogue;

    private const string Location = "[p_inventory].[Location]";
    private const string Lot = "[p_inventory].[StockLot]";
    private const string PostTable = "[p_inventory].[StockPost]";
    private const string Movement = "[p_inventory].[StockMovement]";
    private const string Position = "[p_inventory].[ValuationPosition]";

    public IReadOnlyList<LocationView> Locations(CommerceSession session) =>
        session.Query($"SELECT Id, Code, Name, Status, CreatedAtUtc, UpdatedAtUtc, Version FROM {Location} ORDER BY Code", MapLocation);

    public LocationView SaveLocation(CommerceSession session, NamedInput input)
    {
        var code = CommerceText.Required(input.Code, 1, 40, "invalid-location", "Location code is required.").ToUpperInvariant();
        var name = CommerceText.Required(input.Name, 1, 120, "invalid-location", "Location name is required.");
        var status = CommerceText.Status(input.Status);
        var now = DateTimeOffset.UtcNow;
        return CommerceText.GuardUnique(() =>
        {
            if (string.IsNullOrWhiteSpace(input.Id))
            {
                var id = CommerceText.NewId("loc");
                session.Exec(
                    $"INSERT INTO {Location} (Id, Code, Name, Status, CreatedAtUtc, UpdatedAtUtc, Version) VALUES (@id, @code, @name, @status, @now, @now, 1)",
                    CommerceText.P("@id", id), CommerceText.P("@code", code), CommerceText.P("@name", name), CommerceText.P("@status", status), CommerceText.P("@now", now));
                return Locations(session).Single(item => item.Id == id);
            }

            var existing = CommerceText.RequiredId(input.Id, "invalid-location", "Location id is not valid.");
            var updated = session.Exec(
                $"UPDATE {Location} SET Code = @code, Name = @name, Status = @status, UpdatedAtUtc = @now, Version = Version + 1 WHERE Id = @id AND (@version IS NULL OR Version = @version)",
                CommerceText.P("@code", code), CommerceText.P("@name", name), CommerceText.P("@status", status), CommerceText.P("@now", now), CommerceText.P("@id", existing), CommerceText.P("@version", input.Version));
            if (updated == 0)
            {
                var exists = session.Scalar($"SELECT 1 FROM {Location} WHERE Id = @id", CommerceText.P("@id", existing)) is not null;
                if (!exists)
                    throw new OnboardingException(404, "location-not-found", "The location does not exist.");
                throw new OnboardingException(409, "version-conflict", "The location was updated by someone else. Reload it and try again.");
            }

            return Locations(session).Single(item => item.Id == existing);
        });
    }

    public IReadOnlyList<StockLotRow> Lots(CommerceSession session) =>
        session.Query($"""
            SELECT Id, ProductId, VariantId, LocationId, Quantity, Mrp, PurchaseCost, BatchReference, SerialNumber, ReceivedAtUtc
            FROM {Lot}
            ORDER BY ReceivedAtUtc, Id
            """, MapLot);

    public IReadOnlyList<MovementView> Movements(CommerceSession session) =>
        session.Query($"""
            SELECT Id, IdempotencyKey, Kind, ProductId, VariantId, LocationId, CounterLocationId, LotId, Quantity, UnitCost, Mrp, Note, CreatedAtUtc
            FROM {Movement}
            ORDER BY CreatedAtUtc, Id
            """, MapMovement);

    public IReadOnlyList<ValuationRow> Positions(CommerceSession session) =>
        session.Query($"SELECT ProductId, VariantKey, LocationId, Quantity, AverageCost FROM {Position}", reader => new ValuationRow(
            CommerceText.Text(reader, 0), CommerceText.Text(reader, 1), CommerceText.Text(reader, 2), CommerceText.Decimal(reader, 3), CommerceText.Decimal(reader, 4)));

    public int PostCount(CommerceSession session) => Convert.ToInt32(session.Scalar($"SELECT COUNT(*) FROM {PostTable}"), System.Globalization.CultureInfo.InvariantCulture);

    public string? Config(CommerceSession session, string key) =>
        session.Scalar("SELECT ConfigurationValue FROM [platform].[AppConfiguration] WHERE ConfigurationKey = @key", CommerceText.P("@key", key)) as string;

    public void UpsertConfig(CommerceSession session, string key, string value)
    {
        var updated = session.Exec(
            "UPDATE [platform].[AppConfiguration] SET ConfigurationValue = @value WHERE ConfigurationKey = @key",
            CommerceText.P("@value", value), CommerceText.P("@key", key));
        if (updated == 0)
        {
            session.Exec("""
                INSERT INTO [platform].[AppConfiguration]
                    (Id, OwnerType, OwnerId, ScopeType, ScopeId, ConfigurationKey, ValueType, ConfigurationValue, Status, SchemaVersion, CreatedAtUtc, CreatedBy)
                VALUES
                    (NEWID(), N'Tenant', N'platform', N'Application', NULL, @key, N'String', @value, N'Active', 1, SYSDATETIMEOFFSET(), N'platform')
                """,
                CommerceText.P("@key", key), CommerceText.P("@value", value));
        }
    }

    public StockPostView Post(CommerceSession session, StockPostInput input)
    {
        var key = CommerceText.IdempotencyKey(input.IdempotencyKey);
        var existingKind = session.Scalar($"SELECT Kind FROM {PostTable} WITH (UPDLOCK, HOLDLOCK) WHERE IdempotencyKey = @key", CommerceText.P("@key", key)) as string;
        if (existingKind is not null)
            return new StockPostView(key, existingKind, true, Movements(session).Where(item => item.IdempotencyKey == key).ToArray());

        var kind = (input.Kind ?? "").Trim().ToLowerInvariant();
        if (kind is not ("opening" or "receipt" or "issue" or "adjustment" or "transfer" or "return" or "reconciliation"))
            throw new OnboardingException(400, "invalid-stock", "Stock movement kind is not supported.");
        var product = _catalogue.RequireProduct(session, input.ProductId);
        var variant = ResolveVariant(session, product, input.VariantId);
        var locationId = RequireLocation(session, input.LocationId);
        var counterId = CommerceText.Reference(input.CounterLocationId, "invalid-location", "The other location is not valid.");
        if (kind == "transfer")
        {
            counterId = RequireLocation(session, counterId);
            if (counterId == locationId)
                throw new OnboardingException(400, "invalid-stock", "A transfer needs two different locations.");
        }

        var note = CommerceText.Optional(input.Note, 400, "invalid-stock", "The stock note is too long.");
        var batch = CommerceText.Optional(input.BatchReference, 80, "invalid-stock", "The batch reference is too long.");
        var serial = NormalizeSerial(input.SerialNumber);
        var method = ValuationMethod(session);
        var allowNegative = string.Equals(Config(session, "inventory.allowNegative"), "true", StringComparison.OrdinalIgnoreCase);
        var clock = DateTimeOffset.UtcNow;
        var movements = new List<MovementView>();

        if (kind == "reconciliation")
        {
            if (product.ProductType == "serialized")
                throw new OnboardingException(400, "invalid-serial", "Serialized stock is posted by serial number, not a counted quantity.");
            if (product.Status != "active" && input.Quantity > OnHand(session, product.Id, variant?.Id, locationId))
                throw new OnboardingException(409, "product-archived", "An archived product cannot receive stock.");
            var counted = CommerceText.Quantity(input.Quantity, product.QuantityPrecision, allowZero: true);
            var onHand = OnHand(session, product.Id, variant?.Id, locationId);
            var diff = counted - onHand;
            if (diff > 0)
                Increase(session, product, variant, locationId, null, diff, RequireMoney(input.Mrp, "MRP"), RequireMoney(input.UnitCost, "Purchase cost"), batch, null, kind, key, note, ref clock, movements);
            else if (diff < 0)
                Consume(session, product, variant, locationId, null, -diff, null, false, allowNegative, kind, key, note, ref clock, movements);
            else
                NoteReconciliation(session, product, variant, locationId, kind, key, note, ref clock, movements);
        }
        else if (kind is "opening" or "receipt" or "return" || (kind == "adjustment" && input.Quantity > 0))
        {
            if (product.Status != "active")
                throw new OnboardingException(409, "product-archived", "An archived product cannot receive stock.");
            var quantity = CommerceText.Quantity(Abs(input.Quantity), product.QuantityPrecision, allowZero: false);
            EnsureSerial(product, serial, quantity, inbound: true);
            Increase(session, product, variant, locationId, kind == "transfer" ? counterId : null, quantity, RequireMoney(input.Mrp, "MRP"), RequireMoney(input.UnitCost, "Purchase cost"), batch, serial, kind, key, note, ref clock, movements);
        }
        else if (kind is "issue" or "transfer" || (kind == "adjustment" && input.Quantity < 0))
        {
            var quantity = CommerceText.Quantity(Abs(input.Quantity), product.QuantityPrecision, allowZero: false);
            EnsureSerial(product, serial, quantity, inbound: false);
            if (kind == "transfer")
            {
                LockPosition(session, product.Id, VariantKey(variant), locationId);
                LockPosition(session, product.Id, VariantKey(variant), counterId!);
                var average = LoadAverage(session, product.Id, VariantKey(variant), locationId);
                var slices = Consume(session, product, variant, locationId, counterId, quantity, serial, moveSerial: true, allowNegative: false, kind, key, note, ref clock, movements);
                foreach (var slice in slices)
                {
                    var cost = method == "WeightedAverage" ? average : slice.Cost;
                    Increase(session, product, variant, counterId!, locationId, slice.Quantity, slice.Mrp, cost, slice.Batch, slice.Serial, kind, key, note, ref clock, movements, valuePosition: true);
                }
            }
            else
            {
                Consume(session, product, variant, locationId, null, quantity, serial, moveSerial: false, allowNegative, kind, key, note, ref clock, movements);
            }
        }
        else
        {
            throw new OnboardingException(400, "invalid-stock", "An adjustment quantity cannot be zero.");
        }

        session.Exec($"INSERT INTO {PostTable} (IdempotencyKey, Kind, CreatedAtUtc) VALUES (@key, @kind, SYSDATETIMEOFFSET())", CommerceText.P("@key", key), CommerceText.P("@kind", kind));
        EnsureConsistent(session, product.Id);
        return new StockPostView(key, kind, false, movements);
    }

    private void Increase(
        CommerceSession session,
        CatalogueProduct product,
        CatalogueVariant? variant,
        string locationId,
        string? counterLocationId,
        decimal quantity,
        decimal mrp,
        decimal cost,
        string? batch,
        string? serial,
        string kind,
        string key,
        string note,
        ref DateTimeOffset clock,
        List<MovementView> movements,
        bool valuePosition = true)
    {
        if (serial is not null)
            LockSerial(session, product.Id, serial);
        var lotId = CommerceText.NewId("lot");
        var received = Next(ref clock);
        session.Exec($"""
            INSERT INTO {Lot}
                (Id, ProductId, VariantId, LocationId, Mrp, PurchaseCost, Quantity, BatchReference, SerialNumber, ReceivedAtUtc, Version)
            VALUES
                (@id, @product, @variant, @location, @mrp, @cost, @qty, @batch, @serial, @received, 1)
            """,
            CommerceText.P("@id", lotId), CommerceText.P("@product", product.Id), CommerceText.P("@variant", variant?.Id), CommerceText.P("@location", locationId),
            CommerceText.MoneyParam("@mrp", mrp), CommerceText.MoneyParam("@cost", cost), CommerceText.QtyParam("@qty", quantity),
            CommerceText.P("@batch", string.IsNullOrEmpty(batch) ? null : batch), CommerceText.P("@serial", serial), CommerceText.P("@received", received));
        movements.Add(WriteMovement(session, key, kind, product.Id, variant?.Id, locationId, counterLocationId, lotId, quantity, cost, mrp, note, ref clock));
        if (valuePosition)
            Receive(session, product.Id, VariantKey(variant), locationId, quantity, cost);
    }

    private List<Slice> Consume(
        CommerceSession session,
        CatalogueProduct product,
        CatalogueVariant? variant,
        string locationId,
        string? counterLocationId,
        decimal quantity,
        string? serial,
        bool moveSerial,
        bool allowNegative,
        string kind,
        string key,
        string note,
        ref DateTimeOffset clock,
        List<MovementView> movements)
    {
        LockPosition(session, product.Id, VariantKey(variant), locationId);
        var lots = LockLots(session, product.Id, variant?.Id, locationId, serial);
        if (serial is not null && lots.Count == 0)
            throw new OnboardingException(404, "serial-not-found", "That serial number is not in stock at this location.");
        var available = lots.Sum(item => item.Quantity);
        if (available < quantity && !allowNegative)
            throw new OnboardingException(409, "negative-stock", "This application does not allow stock to go negative.");

        var left = quantity;
        var slices = new List<Slice>();
        foreach (var lot in lots)
        {
            if (left == 0)
                break;
            var take = lot.Quantity < left ? lot.Quantity : left;
            var clearSerial = moveSerial && lot.SerialNumber is not null && take == lot.Quantity;
            session.Exec(
                $"UPDATE {Lot} SET Quantity = @qty, SerialNumber = CASE WHEN @clear = 1 THEN NULL ELSE SerialNumber END, Version = Version + 1 WHERE Id = @id",
                CommerceText.QtyParam("@qty", lot.Quantity - take), CommerceText.P("@clear", clearSerial ? 1 : 0), CommerceText.P("@id", lot.LotId));
            var unitCost = lot.PurchaseCost;
            movements.Add(WriteMovement(session, key, kind, product.Id, variant?.Id, locationId, counterLocationId, lot.LotId, -take, unitCost, lot.Mrp, note, ref clock));
            slices.Add(new Slice(take, lot.Mrp, unitCost, lot.BatchReference, clearSerial ? lot.SerialNumber : null));
            left -= take;
        }

        if (left > 0)
        {
            var lotId = CommerceText.NewId("lot");
            var received = Next(ref clock);
            session.Exec($"""
                INSERT INTO {Lot}
                    (Id, ProductId, VariantId, LocationId, Mrp, PurchaseCost, Quantity, BatchReference, SerialNumber, ReceivedAtUtc, Version)
                VALUES
                    (@id, @product, @variant, @location, 0, 0, @qty, NULL, NULL, @received, 1)
                """,
                CommerceText.P("@id", lotId), CommerceText.P("@product", product.Id), CommerceText.P("@variant", variant?.Id), CommerceText.P("@location", locationId),
                CommerceText.QtyParam("@qty", -left), CommerceText.P("@received", received));
            movements.Add(WriteMovement(session, key, kind, product.Id, variant?.Id, locationId, counterLocationId, lotId, -left, 0, 0, note, ref clock));
        }

        Issue(session, product.Id, VariantKey(variant), locationId, quantity, allowNegative);
        return slices;
    }

    private void NoteReconciliation(CommerceSession session, CatalogueProduct product, CatalogueVariant? variant, string locationId, string kind, string key, string note, ref DateTimeOffset clock, List<MovementView> movements)
    {
        var lot = LockLots(session, product.Id, variant?.Id, locationId, null).FirstOrDefault();
        if (lot is null)
            return;
        movements.Add(WriteMovement(session, key, kind, product.Id, variant?.Id, locationId, null, lot.LotId, 0, lot.PurchaseCost, lot.Mrp, note, ref clock));
    }

    private MovementView WriteMovement(CommerceSession session, string key, string kind, string productId, string? variantId, string locationId, string? counterLocationId, string lotId, decimal quantity, decimal cost, decimal mrp, string note, ref DateTimeOffset clock)
    {
        var id = CommerceText.NewId("mov");
        var created = Next(ref clock);
        session.Exec($"""
            INSERT INTO {Movement}
                (Id, IdempotencyKey, Kind, ProductId, VariantId, LocationId, CounterLocationId, LotId, Quantity, UnitCost, Mrp, Note, CreatedAtUtc)
            VALUES
                (@id, @key, @kind, @product, @variant, @location, @counter, @lot, @qty, @cost, @mrp, @note, @created)
            """,
            CommerceText.P("@id", id), CommerceText.P("@key", key), CommerceText.P("@kind", kind), CommerceText.P("@product", productId), CommerceText.P("@variant", variantId),
            CommerceText.P("@location", locationId), CommerceText.P("@counter", counterLocationId), CommerceText.P("@lot", lotId),
            CommerceText.QtyParam("@qty", quantity), CommerceText.MoneyParam("@cost", cost), CommerceText.MoneyParam("@mrp", mrp),
            CommerceText.P("@note", string.IsNullOrEmpty(note) ? null : note), CommerceText.P("@created", created));
        return new MovementView(id, key, kind, productId, variantId, locationId, counterLocationId, lotId, quantity, cost, mrp, string.IsNullOrEmpty(note) ? null : note, created);
    }

    private void Receive(CommerceSession session, string productId, string variantKey, string locationId, decimal quantity, decimal cost)
    {
        var row = LockPosition(session, productId, variantKey, locationId);
        var currentQty = row?.Quantity ?? 0;
        var nextQty = currentQty + quantity;
        var average = currentQty == 0 || nextQty == 0
            ? cost
            : decimal.Round((currentQty * row!.AverageCost + quantity * cost) / nextQty, 2, MidpointRounding.AwayFromZero);
        SavePosition(session, productId, variantKey, locationId, nextQty, average, row is not null);
    }

    private void Issue(CommerceSession session, string productId, string variantKey, string locationId, decimal quantity, bool allowNegative)
    {
        var row = LockPosition(session, productId, variantKey, locationId);
        var currentQty = row?.Quantity ?? 0;
        var nextQty = currentQty - quantity;
        if (nextQty < 0 && !allowNegative)
            throw new OnboardingException(409, "negative-stock", "This application does not allow stock to go negative.");
        SavePosition(session, productId, variantKey, locationId, nextQty, row?.AverageCost ?? 0, row is not null);
    }

    private ValuationRow? LockPosition(CommerceSession session, string productId, string variantKey, string locationId)
    {
        return session.Query($"""
            SELECT Quantity, AverageCost FROM {Position} WITH (UPDLOCK, HOLDLOCK)
            WHERE ProductId = @product AND VariantKey = @variant AND LocationId = @location
            """, reader => new ValuationRow(productId, variantKey, locationId, CommerceText.Decimal(reader, 0), CommerceText.Decimal(reader, 1)),
            CommerceText.P("@product", productId), CommerceText.P("@variant", variantKey), CommerceText.P("@location", locationId)).SingleOrDefault();
    }

    private void SavePosition(CommerceSession session, string productId, string variantKey, string locationId, decimal quantity, decimal average, bool exists)
    {
        if (exists)
        {
            session.Exec(
                $"UPDATE {Position} SET Quantity = @qty, AverageCost = @cost, UpdatedAtUtc = SYSDATETIMEOFFSET() WHERE ProductId = @product AND VariantKey = @variant AND LocationId = @location",
                CommerceText.QtyParam("@qty", quantity), CommerceText.MoneyParam("@cost", average),
                CommerceText.P("@product", productId), CommerceText.P("@variant", variantKey), CommerceText.P("@location", locationId));
            return;
        }

        session.Exec($"""
            INSERT INTO {Position} (ProductId, VariantKey, LocationId, Quantity, AverageCost, UpdatedAtUtc)
            VALUES (@product, @variant, @location, @qty, @cost, SYSDATETIMEOFFSET())
            """,
            CommerceText.P("@product", productId), CommerceText.P("@variant", variantKey), CommerceText.P("@location", locationId),
            CommerceText.QtyParam("@qty", quantity), CommerceText.MoneyParam("@cost", average));
    }

    private decimal LoadAverage(CommerceSession session, string productId, string variantKey, string locationId) =>
        LockPosition(session, productId, variantKey, locationId)?.AverageCost ?? 0;

    private List<StockLotRow> LockLots(CommerceSession session, string productId, string? variantId, string locationId, string? serial) =>
        session.Query($"""
            SELECT Id, ProductId, VariantId, LocationId, Quantity, Mrp, PurchaseCost, BatchReference, SerialNumber, ReceivedAtUtc
            FROM {Lot} WITH (UPDLOCK, HOLDLOCK)
            WHERE ProductId = @product AND LocationId = @location AND Quantity > 0
              AND ((@variant IS NULL AND VariantId IS NULL) OR VariantId = @variant)
              AND (@serial IS NULL OR SerialNumber = @serial)
            ORDER BY ReceivedAtUtc, Id
            """, MapLot,
            CommerceText.P("@product", productId), CommerceText.P("@location", locationId), CommerceText.P("@variant", variantId), CommerceText.P("@serial", serial));

    private void LockSerial(CommerceSession session, string productId, string serial)
    {
        session.Exec($"""
            SELECT Id FROM {Lot} WITH (UPDLOCK, HOLDLOCK)
            WHERE ProductId = @product AND SerialNumber = @serial
            """,
            CommerceText.P("@product", productId), CommerceText.P("@serial", serial));
    }

    private decimal OnHand(CommerceSession session, string productId, string? variantId, string locationId)
    {
        var value = session.Scalar($"""
            SELECT ISNULL(SUM(Quantity), 0) FROM {Lot}
            WHERE ProductId = @product AND LocationId = @location
              AND ((@variant IS NULL AND VariantId IS NULL) OR VariantId = @variant)
            """,
            CommerceText.P("@product", productId), CommerceText.P("@location", locationId), CommerceText.P("@variant", variantId));
        return value is decimal quantity ? quantity : Convert.ToDecimal(value, System.Globalization.CultureInfo.InvariantCulture);
    }

    private void EnsureConsistent(CommerceSession session, string productId)
    {
        var lotMismatch = Convert.ToInt32(session.Scalar($"""
            SELECT COUNT(*) FROM {Lot} l
            WHERE l.ProductId = @product
              AND l.Quantity <> (SELECT ISNULL(SUM(m.Quantity), 0) FROM {Movement} m WHERE m.LotId = l.Id)
            """, CommerceText.P("@product", productId)), System.Globalization.CultureInfo.InvariantCulture);
        if (lotMismatch != 0)
            throw new OnboardingException(500, "stock-inconsistent", "Stock lot quantities do not match posted movements.");

        var positionMismatch = Convert.ToInt32(session.Scalar($"""
            SELECT COUNT(*) FROM {Position} p
            WHERE p.ProductId = @product
              AND p.Quantity <> (
                SELECT ISNULL(SUM(l.Quantity), 0) FROM {Lot} l
                WHERE l.ProductId = p.ProductId AND l.LocationId = p.LocationId
                  AND ((p.VariantKey = N'' AND l.VariantId IS NULL) OR l.VariantId = p.VariantKey))
            """, CommerceText.P("@product", productId)), System.Globalization.CultureInfo.InvariantCulture);
        if (positionMismatch != 0)
            throw new OnboardingException(500, "stock-inconsistent", "Valuation quantities do not match stock lots.");
    }

    private CatalogueVariant? ResolveVariant(CommerceSession session, CatalogueProduct product, string? variantId)
    {
        if (product.ProductType == "variant")
        {
            var variant = _catalogue.RequireVariant(session, variantId);
            if (variant.ProductId != product.Id)
                throw new OnboardingException(400, "invalid-variant", "The variant does not belong to this product.");
            if (variant.Status != "active")
                throw new OnboardingException(409, "product-archived", "An archived variant cannot move stock.");
            return variant;
        }

        if (!string.IsNullOrWhiteSpace(variantId))
            throw new OnboardingException(400, "invalid-variant", "This product does not use variants.");
        return null;
    }

    private string RequireLocation(CommerceSession session, string? locationId)
    {
        var id = CommerceText.RequiredId(locationId, "invalid-location", "A location is required.");
        var status = session.Scalar($"SELECT Status FROM {Location} WHERE Id = @id", CommerceText.P("@id", id)) as string;
        if (status is null)
            throw new OnboardingException(404, "location-not-found", "The location does not exist.");
        if (status != "active")
            throw new OnboardingException(400, "invalid-location", "The location is archived.");
        return id;
    }

    private static string ValuationMethod(CommerceSession session)
    {
        var value = session.Scalar("SELECT ConfigurationValue FROM [platform].[AppConfiguration] WHERE ConfigurationKey = N'inventory.valuation'") as string;
        return value is "FIFO" or "WeightedAverage" ? value : "FIFO";
    }

    private static decimal RequireMoney(decimal? value, string label)
    {
        if (value is null)
            throw new OnboardingException(400, "invalid-stock", $"{label} is required when stock is received.");
        return CommerceText.Money(value.Value, label);
    }

    private static string? NormalizeSerial(string? value)
    {
        var serial = CommerceText.Optional(value, 80, "invalid-serial", "Serial number is too long.");
        if (serial.Length == 0)
            return null;
        if (!System.Text.RegularExpressions.Regex.IsMatch(serial, "^[A-Za-z0-9][A-Za-z0-9-]{0,79}$"))
            throw new OnboardingException(400, "invalid-serial", "Serial number uses letters, digits, and hyphens.");
        return serial;
    }

    private static void EnsureSerial(CatalogueProduct product, string? serial, decimal quantity, bool inbound)
    {
        if (product.ProductType == "serialized")
        {
            if (serial is null || quantity != 1)
                throw new OnboardingException(400, "invalid-serial", "Serialized stock moves one serial number at a time.");
            return;
        }

        if (serial is not null && quantity != 1)
            throw new OnboardingException(400, "invalid-serial", "A serial number can only be posted with a quantity of 1.");
    }

    private static string VariantKey(CatalogueVariant? variant) => variant?.Id ?? "";

    private static decimal Abs(decimal value) => value < 0 ? -value : value;

    private static DateTimeOffset Next(ref DateTimeOffset clock)
    {
        clock = clock.AddTicks(1);
        return clock;
    }

    private static LocationView MapLocation(Microsoft.Data.SqlClient.SqlDataReader reader) => new(
        CommerceText.Text(reader, 0), CommerceText.Text(reader, 1), CommerceText.Text(reader, 2), CommerceText.Text(reader, 3),
        CommerceText.Time(reader, 4), CommerceText.Time(reader, 5), CommerceText.Int(reader, 6));

    private static StockLotRow MapLot(Microsoft.Data.SqlClient.SqlDataReader reader) => new(
        CommerceText.Text(reader, 0), CommerceText.Text(reader, 1), CommerceText.Nullable(reader, 2), CommerceText.Text(reader, 3),
        CommerceText.Decimal(reader, 4), CommerceText.Decimal(reader, 5), CommerceText.Decimal(reader, 6),
        CommerceText.Nullable(reader, 7), CommerceText.Nullable(reader, 8), CommerceText.Time(reader, 9));

    private static MovementView MapMovement(Microsoft.Data.SqlClient.SqlDataReader reader) => new(
        CommerceText.Text(reader, 0), CommerceText.Text(reader, 1), CommerceText.Text(reader, 2), CommerceText.Text(reader, 3),
        CommerceText.Nullable(reader, 4), CommerceText.Text(reader, 5), CommerceText.Nullable(reader, 6), CommerceText.Text(reader, 7),
        CommerceText.Decimal(reader, 8), CommerceText.Decimal(reader, 9), CommerceText.Decimal(reader, 10), CommerceText.Nullable(reader, 11),
        CommerceText.Time(reader, 12));

    private sealed record Slice(decimal Quantity, decimal Mrp, decimal Cost, string? Batch, string? Serial);
}
