namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Initial catalogue inserted when control.Plugin is empty.
/// Requests do not read this type. After the insert, SaaSManagementDB is the catalogue.
/// </summary>
internal static class CatalogueSeed
{
    public static readonly ApplicationSeed[] Applications =
    [
        new(PlatformCatalogue.Commerce, "DruChi Commerce", "Retail and distribution, composed from its own plugins and plans.", null, true, "active"),
        new(PlatformCatalogue.Academy, "DruChi Academy", "School operations, composed from its own plugins and plans.", null, true, "active"),
        new(PlatformCatalogue.Studio, "DruChi Studio", "Platform application. Customer onboarding is not enabled for Studio.", null, false, "active")
    ];

    public static readonly PlanSeed[] Plans =
    [
        new("commerce-silver", PlatformCatalogue.Commerce, "Silver", "Mandatory commerce plugins for a new store.", 1, 49.00m,
            ["Product catalogue, inventory, purchase, and sales", "Basic stock and selling"]),
        new("commerce-gold", PlatformCatalogue.Commerce, "Gold", "Silver, plus credit and collections.", 2, 99.00m,
            ["Everything in Silver", "Credit and collections"]),
        new("commerce-diamond", PlatformCatalogue.Commerce, "Diamond", "Gold, plus jobwork.", 3, 149.00m,
            ["Everything in Gold", "Jobwork and work in progress"]),
        new("commerce-platinum", PlatformCatalogue.Commerce, "Platinum", "Diamond composition. No additional plugins are approved for this tier.", 4, null,
            ["Everything in Diamond"]),
        new("academy-basic", PlatformCatalogue.Academy, "Basic", "Structure, admission, and attendance for a school.", 1, 39.00m,
            ["Academic structure, student admission, and attendance"]),
        new("academy-intermediate", PlatformCatalogue.Academy, "Intermediate", "Basic, plus examination and fees.", 2, 89.00m,
            ["Everything in Basic", "Examination and fees"]),
        new("academy-advanced", PlatformCatalogue.Academy, "Advanced", "Intermediate, plus timetable.", 3, 129.00m,
            ["Everything in Intermediate", "Timetable"]),
        new("academy-premium", PlatformCatalogue.Academy, "Premium", "Advanced composition. No additional plugins are approved for this tier.", 4, null,
            ["Everything in Advanced"])
    ];

    public static readonly PluginSeed[] Plugins =
    [
        Plugin("product-catalogue", "Product Catalogue", "Items, variants, and prices.", ["Item register"], PlatformCatalogue.Commerce, true, null, null, [], "catalogue-options", "catalogue-use"),
        Plugin("inventory", "Inventory", "Stock on hand and receipts.", ["Stock receipt"], PlatformCatalogue.Commerce, true, null, null, ["product-catalogue"], null, "inventory-use"),
        Plugin("purchase", "Purchase", "Supplier purchase orders.", ["Purchase order"], PlatformCatalogue.Commerce, true, null, null, ["inventory"], null, "purchase-use"),
        Plugin("sales", "Sales", "Counter sales against the catalogue.", ["Sale"], PlatformCatalogue.Commerce, true, null, null, ["product-catalogue", "inventory"], null, "sales-use"),
        Plugin("credit-collections", "Credit & Collections", "Customer credit and collections.", ["Collection"], PlatformCatalogue.Commerce, false, 25.00m, 2, ["sales"], null, "credit-use"),
        Plugin("jobwork", "Jobwork", "Work-in-progress job orders.", ["Job order"], PlatformCatalogue.Commerce, false, 15.00m, 3, ["inventory"], null, "jobwork-use"),
        Plugin("online-ordering", "Online Ordering", "Customer web orders. Requires credit and collections.", ["Web order"], PlatformCatalogue.Commerce, false, 20.00m, null, ["sales", "credit-collections"], null, "ordering-use"),
        Plugin("accounts", "Accounts", "Ledger shared by Commerce and Academic. Each application instance keeps its own ledger.", ["Ledger entry"], "both", false, 30.00m, null, [], null, "accounts-use"),
        Plugin("academic-structure", "Academic Structure", "Classes and sections.", ["Class"], PlatformCatalogue.Academy, true, null, null, [], "academic-calendar", "structure-use"),
        Plugin("student-admission", "Student Admission", "Admit a student into a class.", ["Admission"], PlatformCatalogue.Academy, true, null, null, ["academic-structure"], null, "admission-use"),
        Plugin("attendance", "Attendance", "Mark attendance for an admitted student.", ["Attendance mark"], PlatformCatalogue.Academy, true, null, null, ["student-admission"], null, "attendance-use"),
        Plugin("examination", "Examination", "Record an examination result.", ["Result"], PlatformCatalogue.Academy, false, 18.00m, 2, ["student-admission"], null, "examination-use"),
        Plugin("fees", "Fees", "Raise a fee demand. Posts the charge to Accounts in the same application instance.", ["Fee demand"], PlatformCatalogue.Academy, false, 22.00m, 2, ["student-admission", "accounts"], null, "fees-use"),
        Plugin("timetable", "Timetable", "Class periods.", ["Period"], PlatformCatalogue.Academy, false, 12.00m, 3, ["academic-structure"], null, "timetable-use"),
        Plugin("warehouse-management", "Warehouse Management", "Warehouses and locations for any application that activates the plugin.", ["Warehouse register", "Warehouse locations"], "both", false, null, null, [], null, "warehouse-use"),
        Plugin("gst", "GST", "GST registrations and configuration for Commerce and Academy. Each application instance keeps its own GST records.", ["GST registration"], "both", false, null, null, [], null, "gst-use")
    ];

    public static readonly FeatureSeed[] Features =
    [
        new("sales.item-discount", "Item discount", PlatformCatalogue.Commerce, "sales", null, "field"),
        new("sales.bulk-discount", "Bulk item discount", PlatformCatalogue.Commerce, "sales", 2, "action"),
        new("sales.advanced-discount", "Advanced discount rules", PlatformCatalogue.Commerce, "sales", 3, "workflow"),
        new("sales.profit-analysis", "Profit analysis", PlatformCatalogue.Commerce, "sales", 3, "report"),
        new("inventory.advanced-valuation", "Advanced inventory valuation", PlatformCatalogue.Commerce, "inventory", 3, "page"),
        new("attendance.standard", "Standard attendance", PlatformCatalogue.Academy, "attendance", null, "page"),
        new("examination.analytics", "Examination analytics", PlatformCatalogue.Academy, "examination", 2, "report"),
        new("examination.grade-moderation", "Grade moderation", PlatformCatalogue.Academy, "examination", 3, "workflow"),
        new("fees.installments", "Fee installments", PlatformCatalogue.Academy, "fees", 2, "workflow"),
        new("accounts.reconciliation", "Account reconciliation", PlatformCatalogue.Commerce, PlatformCatalogue.AccountsPluginId, null, "report"),
        new("accounts.reconciliation", "Account reconciliation", PlatformCatalogue.Academy, PlatformCatalogue.AccountsPluginId, null, "report")
    ];

    public static IEnumerable<string> ApplicationCodes(PluginSeed plugin)
    {
        if (plugin.Applications == "both")
        {
            yield return PlatformCatalogue.Commerce;
            yield return PlatformCatalogue.Academy;
            yield break;
        }

        yield return plugin.Applications;
    }

    private static PluginSeed Plugin(
        string id,
        string name,
        string description,
        string[] features,
        string applications,
        bool mandatory,
        decimal? price,
        int? includedFromLevel,
        string[] dependencies,
        string? requiredConfigurationId,
        string entitlementId) =>
        new(id, name, description, features, applications, mandatory, price, includedFromLevel, dependencies, requiredConfigurationId, entitlementId, MigrationId(id), "1.0.0", "druchi");

    private static string MigrationId(string id) => id switch
    {
        "product-catalogue" => "20261207120000_ProductCatalogueOwnership",
        "inventory" => "20261207120100_InventoryOwnership",
        "purchase" => "20261207120200_PurchaseOwnership",
        "sales" => "20261207120300_SalesOwnership",
        "credit-collections" => "20261207120400_CreditCollectionsOwnership",
        "jobwork" => "20261207120500_JobworkOwnership",
        "online-ordering" => "20261207120600_OnlineOrderingOwnership",
        "accounts" => "20261207120700_AccountsOwnership",
        "academic-structure" => "20261207120800_AcademicStructureOwnership",
        "student-admission" => "20261207120900_StudentAdmissionOwnership",
        "attendance" => "20261207121000_AttendanceOwnership",
        "examination" => "20261207121100_ExaminationOwnership",
        "fees" => "20261207121200_FeesOwnership",
        "timetable" => "20261207121300_TimetableOwnership",
        "warehouse-management" => "20261209120000_WarehouseManagementOwnership",
        "gst" => EAOS.Plugins.GST.GstSchemaMigration.Id,
        _ => throw new InvalidOperationException($"Migration is not defined for '{id}'.")
    };
}
