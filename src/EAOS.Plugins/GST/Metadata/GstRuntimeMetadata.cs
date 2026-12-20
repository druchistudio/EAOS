using EAOS.PluginPlatform.Contributions;

namespace EAOS.Plugins.GST;

public static class GstRuntimeMetadata
{
    public static PluginRuntimeContribution Create() => new()
    {
        PluginId = GstPlugin.Id,
        Applications = ["commerce"],
        OwnershipNote = "Owns GST registration records for the Commerce application instance, including e-invoice and e-way bill capability flags. Does not own invoices, ledgers, or provider credentials.",
        Menus =
        [
            Menu("gst", "GST", null, 80, null, null),
            Menu("gst-registrations", "Registrations", "gst", 81, "gst-registrations", "gst.registration")
        ],
        Entities = [Registration()]
    };

    private static PluginRuntimeEntity Registration()
    {
        PluginRuntimeField[] fields =
        [
            Text("registrationCode", "Registration code", true, 40),
            Text("registrationName", "Registration name", true, 160),
            Text("gstin", "GSTIN", false, 15),
            Text("stateCode", "State code", false, 2),
            Bool("enableEinvoice", "Enable E-Invoice"),
            Bool("enableEwayBill", "Enable E-Way Bill"),
            ActiveFlag(),
            Version()
        ];
        return new PluginRuntimeEntity
        {
            Id = "gst.registration",
            MetadataEntityId = "gst-registration",
            PluginId = GstPlugin.Id,
            Name = "GST registration",
            Description = "GST registration and capability flags for this application instance.",
            RouteKeys = ["gst-registrations"],
            Completeness = "operational",
            Persistence = "service",
            RecordKind = "gst-registration",
            Permission = "gst.read",
            CreatePermission = "gst.create",
            UpdatePermission = "gst.update",
            Fields = fields,
            List = new PluginRuntimeList
            {
                Columns = fields.Select(field => field.Id).Where(field => field != "version").ToArray(),
                PrimaryField = "registrationName",
                MobileSecondary = ["registrationCode"],
                MobileStatus = ["isActive"],
                DefaultSort = "registrationName",
                Search = true,
                Filter = true,
                AllowClone = true,
                CloneOmit = ["registrationCode"]
            },
            Sections =
            [
                new PluginRuntimeSection
                {
                    Id = "main",
                    Label = "GST registration",
                    FieldIds = fields.Select(field => field.Id).Where(field => field != "version").ToArray()
                }
            ]
        };
    }

    private static PluginRuntimeMenu Menu(string id, string label, string? parent, int order, string? route, string? entity) => new()
    {
        Id = id,
        PluginId = GstPlugin.Id,
        Label = label,
        ParentId = parent,
        Order = order,
        RouteKey = route,
        EntityId = entity,
        Open = "list",
        Permission = "gst.read",
        Icon = GstPlugin.Id
    };

    private static PluginRuntimeField Text(string id, string label, bool required, int max) => new()
    {
        Id = id,
        Label = label,
        Component = "text",
        Required = required,
        MaxLength = max,
        Searchable = true,
        Sortable = true,
        Filterable = true
    };

    private static PluginRuntimeField Bool(string id, string label) => new()
    {
        Id = id,
        Label = label,
        Component = "boolean",
        DefaultValue = "false",
        Searchable = false,
        Sortable = true,
        Filterable = true
    };

    private static PluginRuntimeField ActiveFlag() => new()
    {
        Id = "isActive",
        Label = "Active",
        Component = "boolean",
        DefaultValue = "true",
        Searchable = false,
        Sortable = true,
        Filterable = true
    };

    private static PluginRuntimeField Version() => new()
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
}
