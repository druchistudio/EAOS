namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Plugin-owned runtime metadata. Field labels live here, not in the UI engines.
/// Purchase, sales, and accounts document headers remain foundations.
/// Goods receipts, purchase returns, sales invoices, and sales returns post inventory when stock fields are supplied.
/// Warehouse Management is metadata executed by the shared engines. It has no application screen of its own.
/// Party ownership: purchase owns supplier records until a shared party plugin exists.
/// </summary>
internal static class RuntimePluginMetadata
{
    private const string FoundationNotice = "This record is a foundation. The document workflow is not complete, and it does not post stock or ledger balances.";

    public static IReadOnlyList<RuntimeContribution> Create() =>
    [
        Catalogue(),
        Inventory(),
        Purchase(),
        Sales(),
        Accounts(),
        Academic(),
        Warehouse(),
        Gst()
    ];

    private static RuntimeContribution Catalogue() => new()
    {
        PluginId = "product-catalogue",
        Applications = ["commerce"],
        OwnershipNote = "Owns products, categories, brands, units, attributes, variants, barcodes, and catalogue price and tax fields. Does not own stock lots.",
        Menus =
        [
            Menu("catalogue", "product-catalogue", "Product Catalogue", null, 10),
            Menu("catalogue-products", "product-catalogue", "Products", "catalogue", 11, "products", "product-catalogue.product"),
            Menu("catalogue-categories", "product-catalogue", "Categories", "catalogue", 12, "categories", "product-catalogue.category"),
            Menu("catalogue-brands", "product-catalogue", "Brands", "catalogue", 13, "brands", "product-catalogue.brand"),
            Menu("catalogue-units", "product-catalogue", "Units", "catalogue", 14, "units", "product-catalogue.unit"),
            Menu("catalogue-attributes", "product-catalogue", "Attributes", "catalogue", 15, "attributes", "product-catalogue.attribute")
        ],
        Entities =
        [
            Named("product-catalogue.category", "product-catalogue", "Category", "categories", "A catalogue category. A parent makes this a subcategory.", true, "product-catalogue.category"),
            Named("product-catalogue.brand", "product-catalogue", "Brand", "brands", "A product brand.", false, null),
            Unit(),
            Named("product-catalogue.attribute", "product-catalogue", "Attribute", "attributes", "A variant attribute such as colour or size.", false, null),
            Product(),
            Barcode(),
            Variant(),
            AttributeValue()
        ]
    };

    private static RuntimeContribution Inventory() => new()
    {
        PluginId = "inventory",
        Applications = ["commerce"],
        OwnershipNote = "Owns locations, stock lots, movements, balances, and valuation. Product fields are read through the catalogue contract.",
        Menus =
        [
            Menu("inventory", "inventory", "Inventory", null, 20),
            Menu("inventory-stock", "inventory", "Stock", "inventory", 21, "inventory", "inventory.stock-lot"),
            Menu("inventory-locations", "inventory", "Locations", "inventory", 22, "locations", "inventory.location"),
            Menu("inventory-movements", "inventory", "Movements", "inventory", 23, "movements", "inventory.movement"),
            Menu("inventory-post", "inventory", "Receipts and issues", "inventory", 24, "stock-post", "inventory.stock-post", "create", permission: "inventory.receive"),
            Menu("inventory-adjustments", "inventory", "Stock adjustments", "inventory", 25, "adjustments", "inventory.stock-post", "create", permission: "inventory.adjust"),
            Menu("inventory-transfers", "inventory", "Stock transfers", "inventory", 26, "transfers", "inventory.stock-post", "create", permission: "inventory.transfer"),
            Menu("inventory-valuation", "inventory", "Valuation", "inventory", 27, "valuation", "inventory.valuation", permission: "inventory.valuation.read"),
            Menu("inventory-reports", "inventory", "Stock reports", "inventory", 28, "reports", "inventory.report"),
            Menu("inventory-low", "inventory", "Low stock", "inventory", 29, "low-stock", "inventory.low-stock"),
            Menu("inventory-advanced", "inventory", "Advanced valuation", "inventory", 30, "valuation-analysis", "inventory.valuation-analysis", "list", "inventory.advanced-valuation")
        ],
        Entities = [Location(), StockLot(), Movement(), StockPost(), Valuation(), Report(), LowStock(), ValuationAnalysis()]
    };

    private static RuntimeContribution Purchase() => new()
    {
        PluginId = "purchase",
        Applications = ["commerce"],
        OwnershipNote = RuntimeMetadataCatalogue.PartyOwnership + " Goods receipts and purchase returns post stock through the inventory service when a product, location, and quantity are supplied.",
        Menus = Group("purchase", "Purchase", 40,
        [
            ("suppliers", "Suppliers", "purchase.supplier"),
            ("purchase-orders", "Purchase orders", "purchase.order"),
            ("goods-receipts", "Goods receipts", "purchase.goods-receipt"),
            ("purchase-invoices", "Purchase invoices", "purchase.invoice"),
            ("purchase-returns", "Purchase returns", "purchase.return")
        ]),
        Entities =
        [
            Foundation("purchase.supplier", "purchase", "Supplier", "suppliers", "supplier", "Supplier used by purchase documents."),
            Foundation("purchase.order", "purchase", "Purchase order", "purchase-orders", "purchase-order", "Purchase order foundation. It does not receive stock."),
            StockDocument("purchase.goods-receipt", "purchase", "Goods receipt", "goods-receipts", "goods-receipt", "Goods receipt. Stock is posted when a product, location, and quantity are supplied.", false),
            Foundation("purchase.invoice", "purchase", "Purchase invoice", "purchase-invoices", "purchase-invoice", "Purchase invoice foundation."),
            StockDocument("purchase.return", "purchase", "Purchase return", "purchase-returns", "purchase-return", "Purchase return. Stock is issued when a product, location, and quantity are supplied.", false)
        ]
    };

    private static RuntimeContribution Sales() => new()
    {
        PluginId = "sales",
        Applications = ["commerce"],
        OwnershipNote = "Sales does not own a customer master. Sales invoices and returns post stock through the inventory service when a product, location, and quantity are supplied.",
        Menus =
        [
            ..Group("sales", "Sales", 50,
            [
                ("quotations", "Quotations", "sales.quotation"),
                ("sales-orders", "Sales orders", "sales.order"),
                ("sales-invoices", "Sales invoices", "sales.invoice"),
                ("sales-returns", "Sales returns", "sales.return"),
                ("credit-notes", "Credit notes", "sales.credit-note")
            ]),
            Menu("sales-profit", "sales", "Profit analysis", "sales", 56, "profit-analysis", "sales.profit-analysis", entitlement: "sales.profit-analysis")
        ],
        Entities =
        [
            Foundation("sales.quotation", "sales", "Quotation", "quotations", "quotation", "Quotation foundation."),
            Foundation("sales.order", "sales", "Sales order", "sales-orders", "sales-order", "Sales order foundation. It does not issue stock."),
            StockDocument("sales.invoice", "sales", "Sales invoice", "sales-invoices", "sales-invoice", "Sales invoice. Stock is issued when a product, location, and quantity are supplied.", true),
            StockDocument("sales.return", "sales", "Sales return", "sales-returns", "sales-return", "Sales return. Stock is received when a product, location, and quantity are supplied.", true),
            Foundation("sales.credit-note", "sales", "Credit note", "credit-notes", "credit-note", "Credit note foundation."),
            ProfitAnalysis()
        ]
    };

    private static RuntimeContribution Accounts() => new()
    {
        PluginId = "accounts",
        Applications = ["commerce", "academy"],
        OwnershipNote = "One accounts plugin. Each application instance keeps its own ledger. Accounts does not own customer or supplier masters.",
        Menus = Group("accounts", "Accounts", 60,
        [
            ("ledgers", "Ledgers", "accounts.ledger"),
            ("account-groups", "Account groups", "accounts.group"),
            ("vouchers", "Vouchers", "accounts.voucher"),
            ("receipts", "Receipts", "accounts.receipt"),
            ("payments", "Payments", "accounts.payment"),
            ("periods", "Accounting periods", "accounts.period")
        ]),
        Entities =
        [
            Foundation("accounts.ledger", "accounts", "Ledger", "ledgers", "ledger", "Ledger foundation. Balances are not posted from this screen."),
            Foundation("accounts.group", "accounts", "Account group", "account-groups", "account-group", "Account group foundation."),
            Foundation("accounts.voucher", "accounts", "Voucher", "vouchers", "voucher", "Voucher foundation."),
            Foundation("accounts.receipt", "accounts", "Receipt", "receipts", "receipt", "Receipt foundation."),
            Foundation("accounts.payment", "accounts", "Payment", "payments", "payment", "Payment foundation."),
            Foundation("accounts.period", "accounts", "Accounting period", "periods", "period", "Accounting period foundation.")
        ]
    };

    private static RuntimeContribution Academic() => new()
    {
        PluginId = "academic-structure",
        Applications = ["academy"],
        OwnershipNote = "Academic structure uses the same menu, list, and form engines.",
        Menus =
        [
            Menu("academic", "academic-structure", "Academic", null, 10),
            Menu("academic-classes", "academic-structure", "Classes", "academic", 11, "classes", "academic-structure.class")
        ],
        Entities = [Foundation("academic-structure.class", "academic-structure", "Class", "classes", "class", "Class foundation for the academic application.")]
    };

    private static RuntimeContribution Warehouse() => new()
    {
        PluginId = "warehouse-management",
        Applications = ["commerce", "academy"],
        OwnershipNote = "Owns warehouse and warehouse-location records. Does not own stock lots or catalogue products.",
        Menus = Group("warehouse-management", "Warehouses", 70,
        [
            ("warehouses", "Warehouses", "warehouse-management.warehouse"),
            ("warehouse-locations", "Locations", "warehouse-management.location")
        ]),
        Entities =
        [
            MetadataDocument("warehouse-management.warehouse", "Warehouse", "warehouses", "warehouse", "A warehouse used by the application instance.", "warehouseCode", "warehouseName",
            [
                Text("warehouseCode", "Warehouse code", true, 40),
                Text("warehouseName", "Warehouse name", true, 160),
                Multiline("address", "Address"),
                Text("contactNumber", "Contact number", false, 30),
                ActiveFlag()
            ]),
            MetadataDocument("warehouse-management.location", "Warehouse location", "warehouse-locations", "warehouse-location", "A location inside a warehouse.", "locationCode", "locationName",
            [
                Text("locationCode", "Location code", true, 40),
                Text("locationName", "Location name", true, 160),
                Lookup("warehouseId", "Warehouse", "warehouse-management.warehouse", true),
                ActiveFlag()
            ])
        ]
    };

    private static RuntimeContribution Gst() => new()
    {
        PluginId = "gst",
        Applications = ["commerce", "academy"],
        OwnershipNote = "Owns GST registration records for the application instance, including e-invoice and e-way bill capability flags. Does not own invoices, ledgers, or provider credentials.",
        Menus =
        [
            Menu("gst", "gst", "GST", null, 80),
            Menu("gst-registrations", "gst", "Registrations", "gst", 81, "gst-registrations", "gst.registration")
        ],
        Entities =
        [
            GstDocument("gst.registration", "GST registration", "gst-registrations", "gst-registration", "GST registration and capability flags for this application instance.", "registrationCode", "registrationName",
            [
                Text("registrationCode", "Registration code", true, 40),
                Text("registrationName", "Registration name", true, 160),
                Text("gstin", "GSTIN", false, 15),
                Text("stateCode", "State code", false, 2),
                Bool("enableEinvoice", "Enable E-Invoice"),
                Bool("enableEwayBill", "Enable E-Way Bill"),
                ActiveFlag()
            ])
        ]
    };

    private static RuntimeEntity Product() => new()
    {
        Id = "product-catalogue.product",
        PluginId = "product-catalogue",
        Name = "Product",
        Description = "Catalogue product, price, tax class, barcodes, and variants.",
        RouteKeys = ["products"],
        Permission = "product.read",
        CreatePermission = "product.create",
        UpdatePermission = "product.update",
        Fields =
        [
            Text("sku", "SKU", true, 40),
            Text("name", "Name", true, 160),
            Select("productType", "Type", true, Opt("simple", "Simple"), Opt("variant", "Variant"), Opt("serialized", "Serialized")),
            Multiline("description", "Description"),
            Lookup("categoryId", "Category", "product-catalogue.category", true),
            Lookup("brandId", "Brand", "product-catalogue.brand", true),
            Lookup("unitId", "Unit", "product-catalogue.unit", true),
            Text("hsn", "HSN/SAC", false, 20),
            Text("taxClass", "Tax class", false, 40),
            Decimal("mrp", "MRP", true, filter: true),
            Decimal("sellingPrice", "Selling price", true),
            Decimal("purchasePrice", "Purchase price", true),
            Decimal("costPrice", "Cost price", true, permission: "product.cost.read"),
            Decimal("reorderLevel", "Reorder level", false, 4),
            Text("imageRef", "Image reference", false, 200),
            Text("status", "Status", false, 20, create: "hidden", edit: "readonly", view: "readonly", search: false, filter: true),
            Version()
        ],
        List = new RuntimeList
        {
            Columns = ["name", "sku", "categoryId", "brandId", "mrp", "status"],
            AvailableColumns = ["name", "sku", "categoryId", "brandId", "mrp", "status", "description", "productType"],
            PrimaryField = "name",
            MobileSecondary = ["sku", "categoryId"],
            MobileStatus = ["status"],
            MobileValue = "mrp",
            Groupable = ["categoryId", "brandId", "status", "productType"],
            DefaultSort = "name",
            Search = true,
            Filter = true,
            RowActions = ["view", "edit"],
            BulkActions = ["archive"],
            AllowCreate = true,
            AllowView = true,
            AllowEdit = true,
            AllowClone = true,
            AllowDelete = true,
            CloneOmit = ["sku"],
            DeletePermission = "product.archive"
        },
        Sections =
        [
            Section("identity", "Identity", null, "sku", "name", "productType", "description"),
            Section("classification", "Classification", null, "categoryId", "brandId", "unitId"),
            Section("tax", "Tax", "Pricing", "hsn", "taxClass"),
            Section("pricing", "Prices", "Pricing", "mrp", "sellingPrice", "purchasePrice", "costPrice", "reorderLevel"),
            Section("media", "Media", null, "imageRef", "status")
        ],
        Details =
        [
            new RuntimeDetail { Id = "barcodes", Label = "Barcodes", ChildEntityId = "product-catalogue.barcode", Presentation = "inline", Columns = ["code", "isPrimary"], AllowAdd = true, AllowEdit = true, AllowDelete = false },
            new RuntimeDetail { Id = "variants", Label = "Variants", ChildEntityId = "product-catalogue.variant", Presentation = "popup", Columns = ["sku", "name"], AllowAdd = true, AllowEdit = true, AllowDelete = false }
        ],
        Actions =
        [
            Action("archive", "Archive", "product-catalogue.archive", "form", ["edit"], true, "product.archive")
        ]
    };

    private static RuntimeEntity Barcode() => new()
    {
        Id = "product-catalogue.barcode",
        PluginId = "product-catalogue",
        Name = "Barcode",
        Description = "Product barcode. Saved with the product.",
        RouteKeys = ["barcodes"],
        Persistence = "parent",
        Permission = "product.read",
        CreatePermission = "product.barcode.manage",
        Fields = [Text("code", "Barcode", true, 80, component: "barcode"), Bool("isPrimary", "Primary"), Version()],
        List = ReadOnlyList("code"),
        Sections = [Section("barcode", "Barcode", null, "code", "isPrimary")]
    };

    private static RuntimeEntity Variant() => new()
    {
        Id = "product-catalogue.variant",
        PluginId = "product-catalogue",
        Name = "Variant",
        Description = "Product variant. Saved with the product.",
        RouteKeys = ["variants"],
        Persistence = "parent",
        Permission = "product.read",
        CreatePermission = "product.variant.manage",
        Fields = [Text("sku", "Variant SKU", true, 40), Text("name", "Variant name", true, 160), Version()],
        List = ReadOnlyList("sku", "name"),
        Sections = [Section("variant", "Variant", null, "sku", "name")],
        Details =
        [
            new RuntimeDetail { Id = "attributeValues", Label = "Attribute values", ChildEntityId = "product-catalogue.attribute-value", Presentation = "inline", Columns = ["attributeId", "value"], AllowAdd = true, AllowEdit = true, AllowDelete = true }
        ]
    };

    private static RuntimeEntity AttributeValue() => new()
    {
        Id = "product-catalogue.attribute-value",
        PluginId = "product-catalogue",
        Name = "Attribute value",
        Description = "One attribute value on a variant.",
        RouteKeys = ["attribute-values"],
        Persistence = "parent",
        Permission = "product.read",
        Fields = [Lookup("attributeId", "Attribute", "product-catalogue.attribute", true), Text("value", "Value", true, 80)],
        List = ReadOnlyList("attributeId", "value"),
        Sections = [Section("value", "Value", null, "attributeId", "value")]
    };

    private static RuntimeEntity Unit() => new()
    {
        Id = "product-catalogue.unit",
        PluginId = "product-catalogue",
        Name = "Unit",
        Description = "Unit of measure and quantity decimal places.",
        RouteKeys = ["units"],
        Permission = "product.read",
        CreatePermission = "unit.manage",
        UpdatePermission = "unit.manage",
        Fields =
        [
            Text("code", "Code", true, 20),
            Text("name", "Name", true, 80),
            Number("quantityPrecision", "Decimal places", true, 0, 4),
            Version()
        ],
        List = new RuntimeList { Columns = ["code", "name", "quantityPrecision"], PrimaryField = "name", MobileSecondary = ["code"], DefaultSort = "code", Search = true, Filter = true, AllowClone = true, CloneOmit = ["code"] },
        Sections = [Section("unit", "Unit", null, "code", "name", "quantityPrecision")]
    };

    private static RuntimeEntity Location() => new()
    {
        Id = "inventory.location",
        PluginId = "inventory",
        Name = "Location",
        Description = "Warehouse or stock location.",
        RouteKeys = ["locations"],
        Permission = "inventory.read",
        CreatePermission = "inventory.location.manage",
        UpdatePermission = "inventory.location.manage",
        Fields = [Text("code", "Code", true, 20), Text("name", "Name", true, 80), Text("status", "Status", false, 20, create: "hidden", edit: "readonly", view: "readonly"), Version()],
        List = new RuntimeList { Columns = ["code", "name", "status"], PrimaryField = "name", MobileSecondary = ["code"], MobileStatus = ["status"], DefaultSort = "code", Search = true, Filter = true, AllowClone = true, CloneOmit = ["code"] },
        Sections = [Section("location", "Location", null, "code", "name", "status")]
    };

    private static RuntimeEntity StockLot() => new()
    {
        Id = "inventory.stock-lot",
        PluginId = "inventory",
        Name = "Stock",
        Description = "Current stock lots. Lots keep the MRP and cost they were received at.",
        RouteKeys = ["inventory"],
        Persistence = "service",
        Permission = "inventory.read",
        Fields =
        [
            Text("productName", "Product", false, 160, create: "readonly", edit: "readonly", view: "readonly"),
            Text("variantName", "Variant", false, 160, create: "readonly", edit: "readonly", view: "readonly"),
            Text("locationName", "Location", false, 80, create: "readonly", edit: "readonly", view: "readonly"),
            Decimal("quantity", "Quantity", false, 4, create: "readonly", edit: "readonly", view: "readonly"),
            Decimal("mrp", "MRP", false, 2, create: "readonly", edit: "readonly", view: "readonly"),
            Decimal("purchaseCost", "Cost", false, 2, create: "readonly", edit: "readonly", view: "readonly", permission: "inventory.valuation.read"),
            Text("batchReference", "Batch", false, 80, create: "readonly", edit: "readonly", view: "readonly"),
            Text("serialNumber", "Serial", false, 80, create: "readonly", edit: "readonly", view: "readonly")
        ],
        List = new RuntimeList { Columns = ["productName", "variantName", "locationName", "quantity", "mrp", "purchaseCost", "batchReference", "serialNumber"], DefaultSort = "productName", Search = true, Filter = true, AllowCreate = false, AllowEdit = false },
        Sections = [Section("lot", "Stock lot", null, "productName", "variantName", "locationName", "quantity", "mrp", "purchaseCost", "batchReference", "serialNumber")]
    };

    private static RuntimeEntity Movement() => new()
    {
        Id = "inventory.movement",
        PluginId = "inventory",
        Name = "Movement",
        Description = "Stock movement ledger.",
        RouteKeys = ["movements"],
        Permission = "inventory.read",
        Fields =
        [
            Text("kind", "Kind", false, 40, create: "readonly", edit: "readonly", view: "readonly"),
            Decimal("quantity", "Quantity", false, 4, create: "readonly", edit: "readonly", view: "readonly"),
            Decimal("mrp", "MRP", false, 2, create: "readonly", edit: "readonly", view: "readonly"),
            Decimal("unitCost", "Unit cost", false, 2, create: "readonly", edit: "readonly", view: "readonly"),
            Text("createdAtUtc", "When", false, 40, create: "readonly", edit: "readonly", view: "readonly", search: false)
        ],
        List = new RuntimeList { Columns = ["kind", "quantity", "mrp", "unitCost", "createdAtUtc"], DefaultSort = "createdAtUtc", DefaultDirection = "desc", Search = true, AllowCreate = false, AllowEdit = false },
        Sections = [Section("movement", "Movement", null, "kind", "quantity", "mrp", "unitCost", "createdAtUtc")]
    };

    private static RuntimeEntity StockPost() => new()
    {
        Id = "inventory.stock-post",
        PluginId = "inventory",
        Name = "Stock posting",
        Description = "Posts opening stock, receipts, issues, adjustments, transfers, returns, and reconciliation through the inventory service.",
        RouteKeys = ["stock-post", "adjustments", "transfers"],
        SaveCommand = "inventory.post-stock",
        Permission = "inventory.read",
        RouteDefaults = new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            ["adjustments"] = new Dictionary<string, string> { ["kind"] = "adjustment" },
            ["transfers"] = new Dictionary<string, string> { ["kind"] = "transfer" },
            ["stock-post"] = new Dictionary<string, string> { ["kind"] = "receipt" }
        },
        Fields =
        [
            Select("kind", "Movement", true,
                Opt("opening", "Opening stock"), Opt("receipt", "Receipt"), Opt("issue", "Issue"), Opt("adjustment", "Adjustment"),
                Opt("transfer", "Transfer"), Opt("return", "Return"), Opt("reconciliation", "Reconciliation")),
            Lookup("productId", "Product", "product-catalogue.product", true),
            Lookup("variantId", "Variant", "product-catalogue.variant", false),
            Lookup("locationId", "Location", "inventory.location", true),
            Lookup("counterLocationId", "Destination", "inventory.location", false, "kind=transfer"),
            Decimal("quantity", "Quantity", true, 4),
            Decimal("mrp", "MRP", false, 2),
            Decimal("unitCost", "Purchase cost", false, 2),
            Text("batchReference", "Batch", false, 80),
            Text("serialNumber", "Serial", false, 80),
            Text("note", "Note", false, 200),
            Text("idempotencyKey", "Idempotency", false, 40, create: "hidden", edit: "hidden", view: "hidden", search: false, sort: false)
        ],
        List = new RuntimeList { Columns = ["kind", "productId", "quantity"], DefaultSort = "kind", AllowEdit = false, AllowView = false },
        Sections =
        [
            Section("post", "Posting", null, "kind", "productId", "variantId", "locationId", "counterLocationId", "quantity", "mrp", "unitCost", "batchReference", "serialNumber", "note")
        ]
    };

    private static RuntimeEntity Valuation() => new()
    {
        Id = "inventory.valuation",
        PluginId = "inventory",
        Name = "Valuation",
        Description = "FIFO or weighted average, and the negative stock policy.",
        RouteKeys = ["valuation"],
        SaveCommand = "inventory.set-valuation",
        Permission = "inventory.valuation.read",
        UpdatePermission = "inventory.valuation.configure",
        Fields =
        [
            Select("method", "Method", true, Opt("FIFO", "FIFO"), Opt("WeightedAverage", "Weighted average")),
            Bool("allowNegativeStock", "Allow negative stock")
        ],
        List = new RuntimeList { Columns = ["method", "allowNegativeStock"], AllowCreate = false, AllowView = true, AllowEdit = true },
        Sections = [Section("valuation", "Valuation", null, "method", "allowNegativeStock")]
    };

    private static RuntimeEntity Report() => Projection("inventory.report", "Stock report", "reports", "Valuation lines for the current stock.");

    private static RuntimeEntity LowStock() => new()
    {
        Id = "inventory.low-stock",
        PluginId = "inventory",
        Name = "Low stock",
        Description = "Products at or below their reorder level.",
        RouteKeys = ["low-stock"],
        Permission = "inventory.read",
        Fields =
        [
            Text("sku", "SKU", false, 40, create: "readonly", edit: "readonly", view: "readonly"),
            Text("name", "Product", false, 160, create: "readonly", edit: "readonly", view: "readonly"),
            Decimal("onHand", "On hand", false, 4, create: "readonly", edit: "readonly", view: "readonly"),
            Decimal("reorderLevel", "Reorder level", false, 4, create: "readonly", edit: "readonly", view: "readonly")
        ],
        List = new RuntimeList { Columns = ["sku", "name", "onHand", "reorderLevel"], DefaultSort = "sku", Search = true, AllowCreate = false, AllowEdit = false },
        Sections = [Section("low", "Low stock", null, "sku", "name", "onHand", "reorderLevel")]
    };

    private static RuntimeEntity ValuationAnalysis() => new()
    {
        Id = "inventory.valuation-analysis",
        PluginId = "inventory",
        Name = "Advanced valuation",
        Description = "Same valuation projection, shown only when the plan includes advanced valuation.",
        RouteKeys = ["valuation-analysis"],
        Entitlement = "inventory.advanced-valuation",
        Permission = "inventory.read",
        Fields = Report().Fields,
        List = Report().List,
        Sections = Report().Sections
    };

    private static RuntimeEntity Projection(string id, string name, string route, string description) => new()
    {
        Id = id,
        PluginId = "inventory",
        Name = name,
        Description = description,
        RouteKeys = [route],
        Permission = "inventory.read",
        Fields =
        [
            Text("sku", "SKU", false, 40, create: "readonly", edit: "readonly", view: "readonly"),
            Text("name", "Product", false, 160, create: "readonly", edit: "readonly", view: "readonly"),
            Text("locationName", "Location", false, 80, create: "readonly", edit: "readonly", view: "readonly"),
            Decimal("quantity", "Quantity", false, 4, create: "readonly", edit: "readonly", view: "readonly"),
            Decimal("unitCost", "Unit cost", false, 2, create: "readonly", edit: "readonly", view: "readonly"),
            Decimal("value", "Value", false, 2, create: "readonly", edit: "readonly", view: "readonly")
        ],
        List = new RuntimeList { Columns = ["sku", "name", "locationName", "quantity", "unitCost", "value"], DefaultSort = "sku", Search = true, Filter = true, AllowCreate = false, AllowEdit = false },
        Sections = [Section("report", name, null, "sku", "name", "locationName", "quantity", "unitCost", "value")]
    };

    private static RuntimeEntity Named(string id, string plugin, string name, string route, string description, bool parent, string? parentEntity)
    {
        var fields = new List<RuntimeField> { Text("name", "Name", true, 80) };
        if (parent && parentEntity is not null)
            fields.Add(Lookup("parentId", "Parent", parentEntity, false));
        fields.Add(Text("status", "Status", false, 20, create: "hidden", edit: "readonly", view: "readonly", search: false));
        fields.Add(Version());
        return new RuntimeEntity
        {
            Id = id,
            PluginId = plugin,
            Name = name,
            Description = description,
            RouteKeys = [route],
            Permission = plugin == "product-catalogue" ? "product.read" : PermissionCatalogue.ReadFor(plugin),
            CreatePermission = ManagePermission(id),
            UpdatePermission = ManagePermission(id),
            Fields = fields,
            List = new RuntimeList { Columns = parent ? ["name", "parentId", "status"] : ["name", "status"], PrimaryField = "name", MobileSecondary = parent ? ["parentId"] : [], MobileStatus = ["status"], DefaultSort = "name", Search = true, Filter = true, AllowClone = true },
            Sections = [Section("main", name, null, fields.Select(field => field.Id).Where(field => field != "version").ToArray())]
        };
    }

    private static RuntimeEntity StockDocument(string id, string plugin, string name, string route, string kind, string description, bool customer)
    {
        var permissions = FoundationPermission(id, plugin);
        var fields = new List<RuntimeField>
        {
            Text("title", "Title", true, 200),
            Text("referenceId", "Reference", false, 80),
            Decimal("amount", "Amount", false, 2)
        };
        if (customer)
            fields.Add(Text("customerName", "Customer", false, 160));
        fields.Add(Lookup("productId", "Product", "product-catalogue.product", false));
        fields.Add(Lookup("variantId", "Variant", "product-catalogue.variant", false));
        fields.Add(Lookup("locationId", "Location", "inventory.location", false));
        fields.Add(Decimal("quantity", "Quantity", false, 4));
        fields.Add(Decimal("mrp", "MRP", false, 2));
        fields.Add(Decimal("unitCost", "Unit cost", false, 2));
        fields.Add(Text("serialNumber", "Serial or IMEI", false, 80));
        if (id == "sales.invoice")
            fields.Add(Decimal("discountAmount", "Discount", false, 2, permission: "sales.discount.manage"));
        return new RuntimeEntity
        {
            Id = id,
            PluginId = plugin,
            Name = name,
            Description = description,
            Notice = "Stock is posted only when product, location, and quantity are supplied. This is not a complete document workflow.",
            RouteKeys = [route],
            Completeness = "foundation",
            RecordKind = kind,
            Permission = permissions.Read,
            CreatePermission = permissions.Create,
            UpdatePermission = permissions.Update,
            Actions = id == "sales.invoice"
                ?
                [
                    new RuntimeAction { Id = "bulk-discount", Label = "Change discount percentage", CommandId = "sales.bulk-discount", Placement = "form", Modes = ["edit"], Permission = "sales.discount.manage", Entitlement = "sales.bulk-discount", Confirm = true },
                    new RuntimeAction { Id = "advanced-discount", Label = "Advanced discount rules", CommandId = "sales.advanced-discount", Placement = "form", Modes = ["edit"], Permission = "sales.discount.manage", Entitlement = "sales.advanced-discount", Confirm = true }
                ]
                : [],
            Fields = fields,
            List = new RuntimeList { Columns = ["title", "referenceId", "amount"], PrimaryField = "title", MobileSecondary = ["referenceId"], MobileValue = "amount", DefaultSort = "title", Search = true, Filter = true, AllowEdit = false, AllowClone = true },
            Sections = [Section("main", name, null, fields.Select(field => field.Id).ToArray())]
        };
    }

    private static RuntimeEntity MetadataDocument(string id, string name, string route, string kind, string description, string codeField, string nameField, IReadOnlyList<RuntimeField> fields)
    {
        var withVersion = fields.Append(Version()).ToArray();
        return new RuntimeEntity
        {
            Id = id,
            PluginId = "warehouse-management",
            Name = name,
            Description = description,
            RouteKeys = [route],
            Completeness = "operational",
            Persistence = "service",
            RecordKind = kind,
            Permission = "warehouse.read",
            CreatePermission = "warehouse.create",
            UpdatePermission = "warehouse.update",
            Actions =
            [
                new RuntimeAction { Id = "deactivate", Label = "Deactivate", CommandId = "warehouse-management.deactivate", Placement = "form", Modes = ["edit"], Permission = "warehouse.update", Confirm = true }
            ],
            Fields = withVersion,
            List = new RuntimeList
            {
                Columns = withVersion.Select(field => field.Id).Where(field => field != "version").ToArray(),
                PrimaryField = nameField,
                MobileSecondary = [codeField],
                MobileStatus = ["isActive"],
                DefaultSort = nameField,
                Search = true,
                Filter = true,
                AllowClone = true,
                CloneOmit = [codeField]
            },
            Sections = [Section("main", name, null, withVersion.Select(field => field.Id).Where(field => field != "version").ToArray())]
        };
    }

    private static RuntimeEntity GstDocument(string id, string name, string route, string kind, string description, string codeField, string nameField, IReadOnlyList<RuntimeField> fields)
    {
        var withVersion = fields.Append(Version()).ToArray();
        return new RuntimeEntity
        {
            Id = id,
            PluginId = "gst",
            Name = name,
            Description = description,
            RouteKeys = [route],
            Completeness = "operational",
            Persistence = "service",
            RecordKind = kind,
            Permission = "gst.read",
            CreatePermission = "gst.create",
            UpdatePermission = "gst.update",
            Fields = withVersion,
            List = new RuntimeList
            {
                Columns = withVersion.Select(field => field.Id).Where(field => field != "version").ToArray(),
                PrimaryField = nameField,
                MobileSecondary = [codeField],
                MobileStatus = ["isActive"],
                DefaultSort = nameField,
                Search = true,
                Filter = true,
                AllowClone = true,
                CloneOmit = [codeField]
            },
            Sections = [Section("main", name, null, withVersion.Select(field => field.Id).Where(field => field != "version").ToArray())]
        };
    }

    private static RuntimeEntity Foundation(string id, string plugin, string name, string route, string kind, string description) => new()
    {
        Id = id,
        PluginId = plugin,
        Name = name,
        Description = description,
        Notice = FoundationNotice,
        RouteKeys = [route],
        Completeness = "foundation",
        RecordKind = kind,
        Permission = FoundationPermission(id, plugin).Read,
        CreatePermission = FoundationPermission(id, plugin).Create,
        UpdatePermission = FoundationPermission(id, plugin).Update,
        Actions = id == "sales.invoice"
            ?
            [
                new RuntimeAction { Id = "bulk-discount", Label = "Change discount percentage", CommandId = "sales.bulk-discount", Placement = "form", Modes = ["edit"], Permission = "sales.discount.manage", Entitlement = "sales.bulk-discount", Confirm = true },
                new RuntimeAction { Id = "advanced-discount", Label = "Advanced discount rules", CommandId = "sales.advanced-discount", Placement = "form", Modes = ["edit"], Permission = "sales.discount.manage", Entitlement = "sales.advanced-discount", Confirm = true }
            ]
            : [],
        Fields =
        [
            Text("title", "Title", true, 200),
            Text("referenceId", "Reference", false, 80),
            Decimal("amount", "Amount", false, 2)
        ],
        List = new RuntimeList { Columns = ["title", "referenceId", "amount"], PrimaryField = "title", MobileSecondary = ["referenceId"], MobileValue = "amount", DefaultSort = "title", Search = true, Filter = true, AllowEdit = false, AllowClone = true },
        Sections = [Section("main", name, null, "title", "referenceId", "amount")]
    };

    private static RuntimeMenu[] Group(string plugin, string label, int order, (string Route, string Label, string Entity)[] items)
    {
        var menus = new List<RuntimeMenu> { Menu(plugin, plugin, label, null, order) };
        var index = 1;
        foreach (var item in items)
        {
            menus.Add(Menu(plugin + "-" + item.Route, plugin, item.Label, plugin, order + index, item.Route, item.Entity));
            index++;
        }

        return menus.ToArray();
    }

    private static RuntimeMenu Menu(string id, string plugin, string label, string? parent, int order, string? route = null, string? entity = null, string open = "list", string? entitlement = null, string? permission = null) => new()
    {
        Id = id,
        PluginId = plugin,
        Label = label,
        ParentId = parent,
        Order = order,
        RouteKey = route,
        EntityId = entity,
        Open = open,
        Permission = permission ?? PermissionCatalogue.ReadFor(plugin),
        Entitlement = entitlement,
        Icon = plugin
    };

    private static string? ManagePermission(string id) => id switch
    {
        "product-catalogue.category" => "category.manage",
        "product-catalogue.brand" => "brand.manage",
        "product-catalogue.attribute" => "product.variant.manage",
        _ => null
    };

    private static (string Read, string Create, string Update) FoundationPermission(string id, string plugin) => id switch
    {
        "academic-structure.class" => ("class.read", "class.create", "class.update"),
        "accounts.ledger" or "accounts.group" => ("accounts.read", "accounts.ledger.manage", "accounts.ledger.manage"),
        "accounts.voucher" => ("accounts.read", "accounts.voucher.create", "accounts.voucher.post"),
        "accounts.receipt" => ("accounts.read", "accounts.receipt.manage", "accounts.receipt.manage"),
        "accounts.payment" => ("accounts.read", "accounts.payment.manage", "accounts.payment.manage"),
        "accounts.period" => ("accounts.read", "accounts.period.close", "accounts.period.close"),
        "purchase.supplier" or "purchase.order" => ("purchase.read", "purchase.order.create", "purchase.order.create"),
        "purchase.goods-receipt" => ("purchase.read", "purchase.receipt.post", "purchase.receipt.post"),
        "purchase.invoice" => ("purchase.read", "purchase.invoice.post", "purchase.invoice.post"),
        "purchase.return" => ("purchase.read", "purchase.return.create", "purchase.return.create"),
        "sales.quotation" or "sales.order" => ("sales.read", "sales.order.create", "sales.order.create"),
        "sales.invoice" => ("sales.read", "sales.invoice.create", "sales.invoice.post"),
        "sales.return" or "sales.credit-note" => ("sales.read", "sales.return.create", "sales.return.create"),
        _ => (PermissionCatalogue.ReadFor(plugin), plugin + ".create", plugin + ".update")
    };

    private static RuntimeEntity ProfitAnalysis() => new()
    {
        Id = "sales.profit-analysis",
        PluginId = "sales",
        Name = "Profit analysis",
        Description = "Profit analysis for the current catalogue and stock.",
        RouteKeys = ["profit-analysis"],
        Permission = "sales.read",
        Entitlement = "sales.profit-analysis",
        Fields = [Text("title", "Title", false, 200, create: "readonly", edit: "readonly", view: "readonly")],
        List = new RuntimeList { Columns = ["title"], DefaultSort = "title", AllowCreate = false, AllowEdit = false },
        Sections = [Section("report", "Profit analysis", null, "title")]
    };

    private static RuntimeField Text(string id, string label, bool required, int max, string component = "text", string create = "editable", string edit = "editable", string view = "readonly", bool search = true, bool sort = true, bool? filter = null) => new()
    {
        Id = id,
        Label = label,
        Component = component,
        Required = required,
        MaxLength = max,
        Searchable = search,
        Sortable = sort,
        Filterable = filter ?? search,
        CreateMode = create,
        EditMode = edit,
        ViewMode = view
    };

    private static RuntimeField Multiline(string id, string label) => new()
    {
        Id = id,
        Label = label,
        Component = "multiline",
        MaxLength = 1000,
        Searchable = true,
        Sortable = false,
        Filterable = false
    };

    private static RuntimeField Decimal(string id, string label, bool required, int scale = 2, string create = "editable", string edit = "editable", string view = "readonly", string? permission = null, bool filter = false) => new()
    {
        Id = id,
        Label = label,
        Component = "decimal",
        Required = required,
        Precision = 18,
        Scale = scale,
        Minimum = scale == 4 ? null : 0,
        DefaultValue = "0",
        Searchable = false,
        Sortable = true,
        Filterable = filter,
        CreateMode = create,
        EditMode = edit,
        ViewMode = view,
        Permission = permission
    };

    private static RuntimeField Number(string id, string label, bool required, decimal? minimum, decimal? maximum) => new()
    {
        Id = id,
        Label = label,
        Component = "number",
        Required = required,
        Minimum = minimum,
        Maximum = maximum,
        DefaultValue = "0",
        Searchable = false,
        Sortable = true,
        Filterable = true
    };

    private static RuntimeField ActiveFlag() => new()
    {
        Id = "isActive",
        Label = "Active",
        Component = "boolean",
        DefaultValue = "true",
        Searchable = false,
        Sortable = true,
        Filterable = true
    };

    private static RuntimeField Bool(string id, string label) => new()
    {
        Id = id,
        Label = label,
        Component = "boolean",
        DefaultValue = "false",
        Searchable = false,
        Sortable = true,
        Filterable = true
    };

    private static RuntimeField Select(string id, string label, bool required, params RuntimeOption[] options) => new()
    {
        Id = id,
        Label = label,
        Component = "select",
        Required = required,
        Options = options,
        DefaultValue = options.FirstOrDefault()?.Value,
        Searchable = true,
        Sortable = true,
        Filterable = true
    };

    private static RuntimeField Lookup(string id, string label, string entityId, bool required, string? visibleWhen = null) => new()
    {
        Id = id,
        Label = label,
        Component = "lookup",
        Required = required,
        LookupEntityId = entityId,
        VisibleWhen = visibleWhen,
        Searchable = false,
        Sortable = true,
        Filterable = true
    };

    private static RuntimeField Version() => new()
    {
        Id = "version",
        Label = "Version",
        Component = "number",
        CreateMode = "hidden",
        EditMode = "hidden",
        ViewMode = "hidden",
        Searchable = false,
        Sortable = false
    };

    private static RuntimeOption Opt(string value, string label) => new() { Value = value, Label = label };

    private static RuntimeSection Section(string id, string label, string? tab, params string[] fields) => new()
    {
        Id = id,
        Label = label,
        Tab = tab,
        FieldIds = fields
    };

    private static RuntimeAction Action(string id, string label, string command, string placement, string[] modes, bool confirm, string permission) => new()
    {
        Id = id,
        Label = label,
        CommandId = command,
        Placement = placement,
        Modes = modes,
        Confirm = confirm,
        Permission = permission
    };

    private static RuntimeList ReadOnlyList(params string[] columns) => new()
    {
        Columns = columns,
        DefaultSort = columns.FirstOrDefault(),
        Search = true,
        AllowCreate = false,
        AllowEdit = false
    };
}
