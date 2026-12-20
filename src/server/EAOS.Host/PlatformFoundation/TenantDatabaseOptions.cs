using EAOS.Infrastructure.AppConfiguration;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Server-side tenant database settings. Secrets stay out of source control.
/// Keys:
/// TenantDatabases:NamePrefix — registry prefix. Production default is EAOS. Integration tests use a prefix that starts with EAOSIT.
/// TenantDatabases:CommandTimeoutSeconds — SQL command timeout.
/// TenantDatabases:RetryLimit — retries for transient SQL errors. Failed plugin migrations are not retried by this limit.
/// TenantDatabases:LeaseSeconds — how long a provisioning lease blocks a second worker.
/// TenantDatabases:ConnectionString — optional provisioning connection. When empty, the server uses ConnectionStrings__SaaSManagementDB or the SaaS Management development settings. The database name in that connection is replaced per tenant application.
/// TenantDatabases:SmpIdentityDatabase — optional SMP identity catalogue. Empty means SaaSManagementDB, except an isolated integration-test control catalogue uses that same catalogue.
/// </summary>
public sealed class TenantDatabaseOptions
{
    public string NamePrefix { get; init; } = "EAOS";

    public int CommandTimeoutSeconds { get; init; } = 30;

    public int RetryLimit { get; init; } = 3;

    public int LeaseSeconds { get; init; } = 120;

    public string? ConnectionString { get; init; }

    /// <summary>Server-configured SMP identity database. Empty means SaaSManagementDB. This is not a client input.</summary>
    public string? SmpIdentityDatabase { get; init; }

    public string DefaultProvisioningMode { get; init; } = "AutomaticDatabase";

    public static TenantDatabaseOptions From(IConfiguration configuration)
    {
        var connection = configuration["TenantDatabases:ConnectionString"];
        var smpIdentity = configuration["TenantDatabases:SmpIdentityDatabase"];
        if (string.IsNullOrWhiteSpace(smpIdentity))
        {
            var catalog = new SqlConnectionStringBuilder(SaaSManagementConnection.Resolve()).InitialCatalog;
            if (IntegrationTestOwnership.IsControlCatalog(catalog))
                smpIdentity = catalog;
        }

        return new TenantDatabaseOptions
        {
            NamePrefix = configuration["TenantDatabases:NamePrefix"] ?? "EAOS",
            CommandTimeoutSeconds = configuration.GetValue("TenantDatabases:CommandTimeoutSeconds", 30),
            RetryLimit = configuration.GetValue("TenantDatabases:RetryLimit", 3),
            LeaseSeconds = configuration.GetValue("TenantDatabases:LeaseSeconds", 120),
            ConnectionString = string.IsNullOrWhiteSpace(connection) ? null : connection,
            SmpIdentityDatabase = string.IsNullOrWhiteSpace(smpIdentity) ? null : smpIdentity,
            DefaultProvisioningMode = configuration["DatabaseProvisioning:DefaultMode"] ?? "AutomaticDatabase"
        };
    }
}
