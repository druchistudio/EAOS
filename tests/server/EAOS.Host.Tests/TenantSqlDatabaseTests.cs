using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class TenantSqlDatabaseTests : IDisposable
{
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();
    private readonly TenantSqlDatabase _sql;

    public TenantSqlDatabaseTests()
    {
        _sql = new TenantSqlDatabase(new TenantDatabaseOptions { NamePrefix = _prefix });
    }

    [Fact]
    public void Migrations_record_history_skip_duplicates_and_upgrade_a_plugin_version()
    {
        var database = Database("commerce", "tenant-mig00001", "commerce-mig00001");
        var schema = TenantDatabaseNames.SchemaForPlugin("accounts");
        var first = new TenantMigration(
            "20261207120700_AccountsOwnership",
            "accounts",
            "1.0.0",
            schema,
            TenantMigrationScripts.Ownership(schema) + InsertOnce(schema));
        _sql.Apply(database, [first]);
        var started = _sql.History(database).Single().StartedAtUtc;
        _sql.Apply(database, [first]);
        var again = _sql.History(database).Single();
        Assert.Equal("Succeeded", again.Status);
        Assert.Equal(started, again.StartedAtUtc);
        Assert.Equal("1.0.0", again.PluginVersion);

        var upgrade = new TenantMigration(
            "20261207121400_AccountsReconciliation",
            "accounts",
            "1.1.0",
            schema,
            $"IF COL_LENGTH(N'{schema}.Record', N'Note') IS NULL ALTER TABLE {TenantDatabaseNames.Bracket(schema)}.[Record] ADD Note nvarchar(200) NULL;");
        _sql.Apply(database, [first, upgrade]);
        var history = _sql.History(database);
        Assert.Equal(2, history.Count);
        Assert.Equal(started, history[0].StartedAtUtc);
        Assert.Equal("1.1.0", history[1].PluginVersion);
        Assert.Equal("Succeeded", history[1].Status);
        Assert.True(history[0].ExecutionOrder < history[1].ExecutionOrder);
    }

    [Fact]
    public void Failed_migration_stays_failed_until_a_corrected_script_succeeds()
    {
        var database = Database("commerce", "tenant-fail0001", "commerce-fail0001");
        var schema = TenantDatabaseNames.SchemaForPlugin("accounts");
        var broken = new TenantMigration(
            "20261207123000_AccountsBoom",
            "accounts",
            "1.0.0",
            schema,
            $"IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'{schema}') EXEC(N'CREATE SCHEMA {TenantDatabaseNames.Bracket(schema)}'); IF OBJECT_ID(N'{schema}.ShouldRollback', N'U') IS NULL CREATE TABLE {TenantDatabaseNames.Bracket(schema)}.[ShouldRollback] (Id int NOT NULL); THROW 50000, N'boom', 1;");
        var failed = Assert.Throws<OnboardingException>(() => _sql.Apply(database, [broken]));
        Assert.Equal("migration-failed", failed.Code);
        var row = _sql.History(database).Single();
        Assert.Equal("Failed", row.Status);
        Assert.False(string.IsNullOrWhiteSpace(row.ErrorMessage));
        Assert.False(_sql.ObjectExists(database, schema, "ShouldRollback"));

        var retried = Assert.Throws<OnboardingException>(() => _sql.Apply(database, [broken]));
        Assert.Equal("migration-failed", retried.Code);
        Assert.Equal("Failed", _sql.History(database).Single().Status);

        var corrected = new TenantMigration("20261207123000_AccountsBoom", "accounts", "1.0.0", schema, TenantMigrationScripts.Ownership(schema));
        _sql.Apply(database, [corrected]);
        var succeeded = _sql.History(database).Single();
        Assert.Equal("Succeeded", succeeded.Status);
        Assert.Null(succeeded.ErrorMessage);
        Assert.True(_sql.ObjectExists(database, schema, "Record"));
    }

    [Fact]
    public void A_plugin_cannot_migrate_another_plugins_schema()
    {
        var database = Database("commerce", "tenant-own00001", "commerce-own00001");
        var accounts = TenantDatabaseNames.SchemaForPlugin("accounts");
        _sql.NoteSchemaOwner(database, accounts, "sales");
        var stolen = new TenantMigration("20261207120700_AccountsOwnership", "accounts", "1.0.0", accounts, TenantMigrationScripts.Ownership(accounts));
        var conflict = Assert.Throws<OnboardingException>(() => _sql.Apply(database, [stolen]));
        Assert.Equal("schema-ownership", conflict.Code);
        Assert.Empty(_sql.History(database));

        var foreign = new TenantMigration(
            "20261207120300_SalesOwnership",
            "sales",
            "1.0.0",
            TenantDatabaseNames.SchemaForPlugin("sales"),
            $"CREATE TABLE {TenantDatabaseNames.Bracket(accounts)}.[Stolen] (Id int NOT NULL);");
        var rejected = Assert.Throws<OnboardingException>(() => _sql.Apply(database, [foreign]));
        Assert.Equal("schema-ownership", rejected.Code);
        Assert.Empty(_sql.History(database));
        Assert.False(_sql.ObjectExists(database, accounts, "Stolen"));

        var wrongSchema = Assert.Throws<OnboardingException>(() => _sql.Apply(database, [
            new TenantMigration("20261207120300_SalesOwnership", "sales", "1.0.0", accounts, "SELECT 1;")
        ]));
        Assert.Equal("schema-ownership", wrongSchema.Code);
    }

    [Fact]
    public void Commerce_and_academic_databases_keep_ledgers_apart()
    {
        var commerce = Database("commerce", "tenant-iso00001", "commerce-iso00001");
        var academic = Database("academy", "tenant-iso00002", "academy-iso00002");
        Assert.NotEqual(commerce, academic);
        var schema = TenantDatabaseNames.SchemaForPlugin("accounts");
        var migration = new TenantMigration("20261207120700_AccountsOwnership", "accounts", "1.0.0", schema, TenantMigrationScripts.Ownership(schema));
        _sql.Apply(commerce, [migration]);
        _sql.Apply(academic, [migration]);
        _sql.InitializeConfiguration(commerce, "tenant-iso00001", "commerce", "commerce-iso00001", "Starter");
        _sql.InitializeConfiguration(academic, "tenant-iso00002", "academy", "academy-iso00002", "Institution");
        _sql.Insert(commerce, "accounts", new StoredRecord { Id = "commerce-ledger", Kind = "ledger-entry", Title = "Commerce opening", Amount = 10m });
        _sql.Insert(academic, "accounts", new StoredRecord { Id = "academic-ledger", Kind = "ledger-entry", Title = "Academic opening", Amount = 20m });

        Assert.Equal("Commerce opening", _sql.List(commerce, "accounts").Single().Title);
        Assert.Equal("Academic opening", _sql.List(academic, "accounts").Single().Title);
        Assert.DoesNotContain(_sql.List(commerce, "accounts"), record => record.Id == "academic-ledger");
        Assert.DoesNotContain(_sql.List(academic, "accounts"), record => record.Id == "commerce-ledger");
        Assert.Contains("commerce", _sql.ConfigurationValue(commerce, "application.profile"), StringComparison.Ordinal);
        Assert.DoesNotContain("commerce", _sql.ConfigurationValue(academic, "application.profile"), StringComparison.Ordinal);
    }

    public void Dispose() => _sql.DropIntegrationDatabases(_prefix);

    private string Database(string application, string tenantId, string instanceId)
    {
        var name = TenantDatabaseNames.Create(_prefix, application, tenantId, instanceId);
        _sql.CreateIfMissing(name);
        _sql.EnsurePlatform(name);
        return name;
    }

    private static string InsertOnce(string schema)
    {
        var quoted = TenantDatabaseNames.Bracket(schema);
        return $"""
            IF OBJECT_ID(N'{schema}.Once', N'U') IS NULL
            CREATE TABLE {quoted}.[Once] (Id int NOT NULL PRIMARY KEY);
            INSERT INTO {quoted}.[Once] (Id) VALUES (1);
            """;
    }
}
