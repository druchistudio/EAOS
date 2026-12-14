using System.Text.RegularExpressions;

namespace EAOS.Host.PlatformFoundation;

internal static class TenantMigrationScripts
{
    private static readonly Regex ForeignSchema = new("\\[(p_[a-z0-9_]+)\\]", RegexOptions.CultureInvariant);

    public static string Ownership(string schemaName)
    {
        var schema = TenantDatabaseNames.Bracket(schemaName);
        return $"""
            IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'{schemaName}')
                EXEC(N'CREATE SCHEMA {schema}');
            IF OBJECT_ID(N'{schema}.[Record]', N'U') IS NULL
            CREATE TABLE {schema}.[Record] (
                Id nvarchar(64) NOT NULL CONSTRAINT {TenantDatabaseNames.Bracket("PK_" + schemaName + "_Record")} PRIMARY KEY,
                Kind nvarchar(40) NOT NULL,
                Title nvarchar(200) NOT NULL,
                ReferenceId nvarchar(64) NULL,
                Amount decimal(18, 2) NULL,
                LinkedRecordId nvarchar(64) NULL,
                Payload nvarchar(max) NULL,
                CreatedAtUtc datetimeoffset NOT NULL
            );
            """;
    }

    public static string RecordPayload(string schemaName)
    {
        var schema = TenantDatabaseNames.Bracket(schemaName);
        return $"""
            IF COL_LENGTH(N'{schemaName}.Record', N'Payload') IS NULL
                ALTER TABLE {schema}.[Record] ADD Payload nvarchar(max) NULL;
            """;
    }

    public const string CatalogueMasterId = "20261207200000_ProductCatalogueMaster";
    public const string InventoryLedgerId = "20261207200100_InventoryLedger";

    public static string CatalogueMaster(string schemaName)
    {
        var schema = TenantDatabaseNames.Bracket(schemaName);
        return $"""
            IF OBJECT_ID(N'{schema}.[Category]', N'U') IS NULL
            CREATE TABLE {schema}.[Category] (
                Id nvarchar(64) NOT NULL CONSTRAINT {TenantDatabaseNames.Bracket("PK_" + schemaName + "_Category")} PRIMARY KEY,
                Name nvarchar(120) NOT NULL,
                ParentId nvarchar(64) NULL,
                Status nvarchar(20) NOT NULL,
                CreatedAtUtc datetimeoffset NOT NULL,
                UpdatedAtUtc datetimeoffset NOT NULL,
                Version int NOT NULL
            );
            IF OBJECT_ID(N'{schema}.[Brand]', N'U') IS NULL
            CREATE TABLE {schema}.[Brand] (
                Id nvarchar(64) NOT NULL CONSTRAINT {TenantDatabaseNames.Bracket("PK_" + schemaName + "_Brand")} PRIMARY KEY,
                Name nvarchar(120) NOT NULL,
                Status nvarchar(20) NOT NULL,
                CreatedAtUtc datetimeoffset NOT NULL,
                UpdatedAtUtc datetimeoffset NOT NULL,
                Version int NOT NULL
            );
            IF OBJECT_ID(N'{schema}.[Unit]', N'U') IS NULL
            CREATE TABLE {schema}.[Unit] (
                Id nvarchar(64) NOT NULL CONSTRAINT {TenantDatabaseNames.Bracket("PK_" + schemaName + "_Unit")} PRIMARY KEY,
                Code nvarchar(20) NOT NULL,
                Name nvarchar(80) NOT NULL,
                QuantityPrecision int NOT NULL,
                Status nvarchar(20) NOT NULL,
                CreatedAtUtc datetimeoffset NOT NULL,
                UpdatedAtUtc datetimeoffset NOT NULL,
                Version int NOT NULL
            );
            IF OBJECT_ID(N'{schema}.[Attribute]', N'U') IS NULL
            CREATE TABLE {schema}.[Attribute] (
                Id nvarchar(64) NOT NULL CONSTRAINT {TenantDatabaseNames.Bracket("PK_" + schemaName + "_Attribute")} PRIMARY KEY,
                Name nvarchar(80) NOT NULL,
                Status nvarchar(20) NOT NULL,
                CreatedAtUtc datetimeoffset NOT NULL,
                UpdatedAtUtc datetimeoffset NOT NULL,
                Version int NOT NULL
            );
            IF OBJECT_ID(N'{schema}.[Product]', N'U') IS NULL
            CREATE TABLE {schema}.[Product] (
                Id nvarchar(64) NOT NULL CONSTRAINT {TenantDatabaseNames.Bracket("PK_" + schemaName + "_Product")} PRIMARY KEY,
                Sku nvarchar(40) NOT NULL,
                Name nvarchar(160) NOT NULL,
                Description nvarchar(2000) NOT NULL,
                ProductType nvarchar(20) NOT NULL,
                CategoryId nvarchar(64) NOT NULL,
                BrandId nvarchar(64) NOT NULL,
                UnitId nvarchar(64) NOT NULL,
                Hsn nvarchar(20) NOT NULL,
                TaxClass nvarchar(40) NOT NULL,
                Mrp decimal(18, 2) NOT NULL,
                SellingPrice decimal(18, 2) NOT NULL,
                PurchasePrice decimal(18, 2) NOT NULL,
                CostPrice decimal(18, 2) NOT NULL,
                ReorderLevel decimal(18, 4) NOT NULL,
                Status nvarchar(20) NOT NULL,
                ImageRef nvarchar(300) NOT NULL,
                CreatedAtUtc datetimeoffset NOT NULL,
                UpdatedAtUtc datetimeoffset NOT NULL,
                Version int NOT NULL
            );
            IF OBJECT_ID(N'{schema}.[Barcode]', N'U') IS NULL
            CREATE TABLE {schema}.[Barcode] (
                Id nvarchar(64) NOT NULL CONSTRAINT {TenantDatabaseNames.Bracket("PK_" + schemaName + "_Barcode")} PRIMARY KEY,
                ProductId nvarchar(64) NOT NULL,
                Code nvarchar(80) NOT NULL,
                IsPrimary bit NOT NULL,
                CreatedAtUtc datetimeoffset NOT NULL
            );
            IF OBJECT_ID(N'{schema}.[Variant]', N'U') IS NULL
            CREATE TABLE {schema}.[Variant] (
                Id nvarchar(64) NOT NULL CONSTRAINT {TenantDatabaseNames.Bracket("PK_" + schemaName + "_Variant")} PRIMARY KEY,
                ProductId nvarchar(64) NOT NULL,
                Sku nvarchar(40) NOT NULL,
                Name nvarchar(160) NOT NULL,
                AttributesJson nvarchar(max) NOT NULL,
                Status nvarchar(20) NOT NULL,
                CreatedAtUtc datetimeoffset NOT NULL,
                UpdatedAtUtc datetimeoffset NOT NULL,
                Version int NOT NULL
            );
            EXEC(N'
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N''UQ_{schemaName}_Product_Sku'')
                    CREATE UNIQUE INDEX {TenantDatabaseNames.Bracket("UQ_" + schemaName + "_Product_Sku")} ON {schema}.[Product] ([Sku]);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N''UQ_{schemaName}_Variant_Sku'')
                    CREATE UNIQUE INDEX {TenantDatabaseNames.Bracket("UQ_" + schemaName + "_Variant_Sku")} ON {schema}.[Variant] ([Sku]);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N''UQ_{schemaName}_Barcode_Code'')
                    CREATE UNIQUE INDEX {TenantDatabaseNames.Bracket("UQ_" + schemaName + "_Barcode_Code")} ON {schema}.[Barcode] ([Code]);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N''UQ_{schemaName}_Unit_Code'')
                    CREATE UNIQUE INDEX {TenantDatabaseNames.Bracket("UQ_" + schemaName + "_Unit_Code")} ON {schema}.[Unit] ([Code]);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N''UQ_{schemaName}_Brand_Name'')
                    CREATE UNIQUE INDEX {TenantDatabaseNames.Bracket("UQ_" + schemaName + "_Brand_Name")} ON {schema}.[Brand] ([Name]);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N''UQ_{schemaName}_Attribute_Name'')
                    CREATE UNIQUE INDEX {TenantDatabaseNames.Bracket("UQ_" + schemaName + "_Attribute_Name")} ON {schema}.[Attribute] ([Name]);
            ');
            """;
    }

    public static string InventoryLedger(string schemaName)
    {
        var schema = TenantDatabaseNames.Bracket(schemaName);
        return $"""
            IF OBJECT_ID(N'{schema}.[Location]', N'U') IS NULL
            CREATE TABLE {schema}.[Location] (
                Id nvarchar(64) NOT NULL CONSTRAINT {TenantDatabaseNames.Bracket("PK_" + schemaName + "_Location")} PRIMARY KEY,
                Code nvarchar(40) NOT NULL,
                Name nvarchar(120) NOT NULL,
                Status nvarchar(20) NOT NULL,
                CreatedAtUtc datetimeoffset NOT NULL,
                UpdatedAtUtc datetimeoffset NOT NULL,
                Version int NOT NULL
            );
            IF OBJECT_ID(N'{schema}.[StockLot]', N'U') IS NULL
            CREATE TABLE {schema}.[StockLot] (
                Id nvarchar(64) NOT NULL CONSTRAINT {TenantDatabaseNames.Bracket("PK_" + schemaName + "_StockLot")} PRIMARY KEY,
                ProductId nvarchar(64) NOT NULL,
                VariantId nvarchar(64) NULL,
                LocationId nvarchar(64) NOT NULL,
                Mrp decimal(18, 2) NOT NULL,
                PurchaseCost decimal(18, 2) NOT NULL,
                Quantity decimal(18, 4) NOT NULL,
                BatchReference nvarchar(80) NULL,
                SerialNumber nvarchar(80) NULL,
                ReceivedAtUtc datetimeoffset NOT NULL,
                Version int NOT NULL
            );
            IF OBJECT_ID(N'{schema}.[StockPost]', N'U') IS NULL
            CREATE TABLE {schema}.[StockPost] (
                IdempotencyKey nvarchar(80) NOT NULL CONSTRAINT {TenantDatabaseNames.Bracket("PK_" + schemaName + "_StockPost")} PRIMARY KEY,
                Kind nvarchar(40) NOT NULL,
                CreatedAtUtc datetimeoffset NOT NULL
            );
            IF OBJECT_ID(N'{schema}.[StockMovement]', N'U') IS NULL
            CREATE TABLE {schema}.[StockMovement] (
                Id nvarchar(64) NOT NULL CONSTRAINT {TenantDatabaseNames.Bracket("PK_" + schemaName + "_StockMovement")} PRIMARY KEY,
                IdempotencyKey nvarchar(80) NOT NULL,
                Kind nvarchar(40) NOT NULL,
                ProductId nvarchar(64) NOT NULL,
                VariantId nvarchar(64) NULL,
                LocationId nvarchar(64) NOT NULL,
                CounterLocationId nvarchar(64) NULL,
                LotId nvarchar(64) NOT NULL,
                Quantity decimal(18, 4) NOT NULL,
                UnitCost decimal(18, 2) NOT NULL,
                Mrp decimal(18, 2) NOT NULL,
                Note nvarchar(400) NULL,
                CreatedAtUtc datetimeoffset NOT NULL
            );
            IF OBJECT_ID(N'{schema}.[ValuationPosition]', N'U') IS NULL
            CREATE TABLE {schema}.[ValuationPosition] (
                ProductId nvarchar(64) NOT NULL,
                VariantKey nvarchar(64) NOT NULL,
                LocationId nvarchar(64) NOT NULL,
                Quantity decimal(18, 4) NOT NULL,
                AverageCost decimal(18, 2) NOT NULL,
                UpdatedAtUtc datetimeoffset NOT NULL,
                CONSTRAINT {TenantDatabaseNames.Bracket("PK_" + schemaName + "_ValuationPosition")} PRIMARY KEY (ProductId, VariantKey, LocationId)
            );
            EXEC(N'
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N''UQ_{schemaName}_Location_Code'')
                    CREATE UNIQUE INDEX {TenantDatabaseNames.Bracket("UQ_" + schemaName + "_Location_Code")} ON {schema}.[Location] ([Code]);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N''IX_{schemaName}_StockLot_Lookup'')
                    CREATE INDEX {TenantDatabaseNames.Bracket("IX_" + schemaName + "_StockLot_Lookup")} ON {schema}.[StockLot] (ProductId, LocationId, ReceivedAtUtc, Id);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N''UQ_{schemaName}_StockLot_Serial'')
                    CREATE UNIQUE INDEX {TenantDatabaseNames.Bracket("UQ_" + schemaName + "_StockLot_Serial")} ON {schema}.[StockLot] (ProductId, SerialNumber) WHERE SerialNumber IS NOT NULL;
                IF NOT EXISTS (SELECT 1 FROM {schema}.[Location] WHERE Id = N''loc-main'')
                    INSERT INTO {schema}.[Location] (Id, Code, Name, Status, CreatedAtUtc, UpdatedAtUtc, Version)
                    VALUES (N''loc-main'', N''MAIN'', N''Main store'', N''active'', SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), 1);
            ');
            """;
    }

    public static bool ReferencesForeignSchema(string sql, string schemaName)
    {
        foreach (Match match in ForeignSchema.Matches(sql))
        {
            if (!string.Equals(match.Groups[1].Value, schemaName, StringComparison.Ordinal))
                return true;
        }

        return false;
    }
}

internal sealed record TenantMigration(string Id, string PluginId, string PluginVersion, string SchemaName, string Sql);

internal sealed record TenantMigrationStatus(
    string MigrationId,
    string PluginId,
    string PluginVersion,
    string SchemaName,
    string Status,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? FinishedAtUtc,
    string? ErrorMessage,
    int ExecutionOrder);
