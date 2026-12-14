namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Column allow-list for SMP list preferences. These ids match the Studio list metadata.
/// The catalogue does not decide payment, tenant, provisioning, or migration behavior.
/// </summary>
public static class ManagementListCatalogue
{
    public const string Scope = "platform";

    private static readonly Dictionary<string, string[]> Lists = new(StringComparer.Ordinal)
    {
        ["smp.applications"] = ["name", "code", "version", "status", "summary"],
        ["smp.plugins"] = ["name", "id", "version", "publisher", "category", "status", "price", "dependencies", "description", "migration"],
        ["smp.payments"] = ["paymentId", "tenantName", "applicationCode", "invoiceNumber", "amount", "currencyCode", "state", "submittedAtUtc", "statusLabel", "methodName", "instanceId", "planName"],
        ["smp.plans"] = ["displayName", "applicationCode", "id", "priceAmount", "currencyCode", "billingPeriod", "status", "revision", "description", "internalLevel"],
        ["smp.entitlements"] = ["name", "applicationCode", "pluginId", "planName", "minimumLevel", "status", "revision", "customerUpgrade"],
        ["smp.tenants"] = ["name", "id", "status", "applicationCount", "instanceCount", "registeredAtUtc", "email", "subscriptionStatus", "paymentStatus", "provisioningStatus"],
        ["smp.instances"] = ["id", "tenantName", "applicationCode", "hostname", "planName", "provisioningState", "status", "tenantId", "databaseName", "pluginCount", "planRevision", "provisioningMode", "databaseAvailability"],
        ["smp.databases"] = ["databaseName", "tenantName", "applicationCode", "instanceId", "provisioningMode", "databaseAvailability", "provisioningState", "error"],
        ["smp.provisioning"] = ["tenantName", "applicationCode", "id", "databaseName", "provisioningState", "updatedAtUtc", "error", "status", "hostname"],
        ["smp.migrations"] = ["pluginId", "migrationId", "instanceId", "status", "startedAtUtc", "finishedAtUtc", "error", "applicationCode", "tenantId"]
    };

    public static string Require(string? listId)
    {
        var id = listId?.Trim() ?? "";
        if (!Lists.ContainsKey(id))
            throw new OnboardingException(404, "list-not-found", "This management list is not registered.");
        return id;
    }

    public static RuntimeEntity Entity(string listId)
    {
        var id = Require(listId);
        var columns = Lists[id];
        return new RuntimeEntity
        {
            Id = id,
            Name = id,
            Fields = columns.Select(column => new RuntimeField
            {
                Id = column,
                Label = column,
                Component = "text",
                Sortable = true,
                Filterable = true,
                Searchable = true
            }).ToArray(),
            List = new RuntimeList
            {
                SchemaVersion = 1,
                Columns = columns,
                AvailableColumns = columns,
                PageSize = 25
            }
        };
    }
}
