using EAOS.Host.PlatformFoundation;
using EAOS.Infrastructure.AppConfiguration;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.Tests;

public sealed class SmpIdentityInitializationTests : IDisposable
{
    private static readonly string[] IdentityTables =
    [
        "AspNetUsers", "AspNetRoles", "AspNetUserRoles", "AspNetUserClaims", "AspNetUserLogins",
        "AspNetUserTokens", "AspNetRoleClaims", "AuthenticationSession", "RecoveryToken", "SecurityAudit"
    ];

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-smp-init-" + Guid.NewGuid().ToString("N"));
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();
    private readonly string _database;
    private readonly TenantDatabaseOptions _options;
    private readonly TenantSqlDatabase _sql;

    public SmpIdentityInitializationTests()
    {
        _database = _prefix + "Control";
        _options = new TenantDatabaseOptions { NamePrefix = _prefix, SmpIdentityDatabase = _database };
        _sql = new TenantSqlDatabase(_options);
        _sql.CreateIfMissing(_database);
    }

    [Fact]
    public void Repeated_initialization_preserves_the_administrator_and_restores_a_missing_table()
    {
        _sql.EnsureSmpIdentity(_database);
        foreach (var table in IdentityTables)
            Assert.True(_sql.ObjectExists(_database, TenantSqlDatabase.SmpIdentitySchema, table), table);
        Assert.Equal(["Admin", "User"], _sql.IdentityRoleNames(_database, TenantSqlDatabase.SmpIdentitySchema).OrderBy(name => name).ToArray());
        var migrationIds = _sql.History(_database).Select(item => item.MigrationId).ToHashSet(StringComparer.Ordinal);
        Assert.Contains(TenantSqlDatabase.TenantIdentityMigrationId, migrationIds);
        Assert.Contains(TenantSqlDatabase.AccountStateMigrationId, migrationIds);
        Assert.Contains(TenantSqlDatabase.IdentitySessionMigrationId, migrationIds);

        var scope = IdentityBoundaryScope.Smp(_database);
        Assert.True(_sql.EnsureDevelopmentAdministrator(scope, "kept.admin", "SmpInit1!", "kept.admin@example.com", null));
        var before = _sql.FindIdentityUser(scope, null, "kept.admin");
        var fingerprint = _sql.IdentityPasswordFingerprint(scope, "kept.admin");
        Assert.False(string.IsNullOrEmpty(fingerprint));
        Assert.True(before!.ChangePasswordAtFirstLogin);
        Assert.True(_sql.IdentityUserHasRole(scope, before.UserId, "ADMIN"));

        using (var connection = new SqlConnection(SaaSManagementConnection.Resolve(_database)))
        {
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "DROP TABLE [smp_identity].[AspNetUserClaims]";
            command.ExecuteNonQuery();
        }

        _sql.EnsureSmpIdentity(_database);
        Assert.True(_sql.ObjectExists(_database, TenantSqlDatabase.SmpIdentitySchema, "AspNetUserClaims"));
        var after = _sql.FindIdentityUser(scope, null, "kept.admin");
        Assert.Equal(before.UserId, after!.UserId);
        Assert.Equal(before.ChangePasswordAtFirstLogin, after.ChangePasswordAtFirstLogin);
        Assert.True(after.Active);
        Assert.Equal(fingerprint, _sql.IdentityPasswordFingerprint(scope, "kept.admin"));
        Assert.Single(_sql.ListIdentityUsers(scope));
        _sql.EnsureSmpIdentity(_database);
        Assert.Equal(fingerprint, _sql.IdentityPasswordFingerprint(scope, "kept.admin"));
    }

    [Fact]
    public void Control_plane_startup_creates_smp_identity_without_a_provisioning_command()
    {
        _ = new OnboardingService(_directory);
        var catalog = new SqlConnectionStringBuilder(SaaSManagementConnection.Resolve()).InitialCatalog;
        var sql = new TenantSqlDatabase(new TenantDatabaseOptions());
        Assert.True(sql.ObjectExists(catalog, TenantSqlDatabase.SmpIdentitySchema, "AspNetUsers"));
        Assert.True(sql.ObjectExists(catalog, TenantSqlDatabase.SmpIdentitySchema, "AuthenticationSession"));
        Assert.False(sql.ObjectExists(catalog, TenantSqlDatabase.TenantIdentitySchema, "AspNetUsers"));
    }

    public void Dispose()
    {
        _sql.DropIntegrationDatabases(_prefix);
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, true);
    }
}
