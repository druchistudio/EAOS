using System.Text.Json;
using EAOS.Contracts.AppConfiguration;
using EAOS.Infrastructure.AppConfiguration;
using EAOS.SaaSManagement.AppConfiguration;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EAOS.AppConfiguration.PersistenceTests;

[Collection("SqlExpress")]
public class AppConfigurationPersistenceTests(SqlExpressFixture fixture)
{
    [Fact]
    public async Task Unique_identity_rejects_duplicates_and_allows_other_owners_and_scopes()
    {
        var suffix = Guid.NewGuid().ToString("N");
        var key = "app.displayName" + suffix;
        await using var db = fixture.CreateDb();
        var store = new EfAppConfigurationStore(db);
        var first = await store.CreateAsync(Write(key), Actor("platform"), CancellationToken.None);
        Assert.IsType<StoreResult.Saved>(first);

        var duplicate = await store.CreateAsync(Write(key), Actor("platform"), CancellationToken.None);
        Assert.IsType<StoreResult.DuplicateKey>(duplicate);

        var otherScope = await store.CreateAsync(Write(key, scope: AppConfigurationScopeType.Module, scopeId: "catalog"), Actor("platform"), CancellationToken.None);
        Assert.IsType<StoreResult.Saved>(otherScope);

        var otherOwner = await store.CreateAsync(Write(key), Actor("other-owner"), CancellationToken.None);
        Assert.IsType<StoreResult.Saved>(otherOwner);

        var otherCase = await store.CreateAsync(Write("app.displayname" + suffix), Actor("platform"), CancellationToken.None);
        Assert.IsType<StoreResult.Saved>(otherCase);

        db.AppConfigurations.Add(Copy((await db.AppConfigurations.SingleAsync(x => x.OwnerId == "platform" && x.ConfigurationKey == key && x.ScopeType == AppConfigurationScopeType.Application))));
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        var sql = Assert.IsType<SqlException>(exception.InnerException);
        Assert.Contains(sql.Number, new[] { 2601, 2627 });
    }

    [Fact]
    public async Task Persists_typed_values_and_json_schema_version()
    {
        await using var db = fixture.CreateDb();
        var store = new EfAppConfigurationStore(db);
        var cases = new (string Type, string Value, string Expected, int Version)[]
        {
            ("String", "\"DruChi\"", "DruChi", 1),
            ("Boolean", "true", "true", 1),
            ("Integer", "\"42\"", "42", 1),
            ("Decimal", "\"1.50\"", "1.50", 1),
            ("DateTime", "\"2026-11-22T10:30:00+05:30\"", "2026-11-22T05:00:00.0000000Z", 1),
            ("Json", "{\"enabled\":true}", "{\"enabled\":true}", 4)
        };

        foreach (var item in cases)
        {
            var key = NewKey();
            var saved = Assert.IsType<StoreResult.Saved>(await store.CreateAsync(Write(key, item.Type, item.Value, item.Version), Actor(), CancellationToken.None));
            Assert.Equal(item.Expected, saved.Record.CanonicalValue);
            Assert.Equal(item.Version, saved.Record.SchemaVersion);
            var row = await db.AppConfigurations.AsNoTracking().SingleAsync(x => x.Id == saved.Record.Id);
            Assert.Equal(item.Expected, row.ConfigurationValue);
            Assert.Equal(item.Version, row.SchemaVersion);
            Assert.Null(row.SecretReference);
        }
    }

    [Fact]
    public async Task Stores_only_an_opaque_secret_reference()
    {
        const string password = "super-secret-password";
        const string reference = "secretref:platform.key1";
        await using var db = fixture.CreateDb();
        var store = new EfAppConfigurationStore(db);
        var key = NewKey();
        var saved = Assert.IsType<StoreResult.Saved>(await store.CreateAsync(Secret(key, reference), Actor(), CancellationToken.None));
        var row = await db.AppConfigurations.AsNoTracking().SingleAsync(x => x.Id == saved.Record.Id);
        var history = await db.AppConfigurationHistory.AsNoTracking().SingleAsync(x => x.ConfigurationId == row.Id);

        Assert.Null(row.ConfigurationValue);
        Assert.Equal(reference, row.SecretReference);
        Assert.DoesNotContain(password, row.SecretReference, StringComparison.Ordinal);
        Assert.Null(history.NewValue);
        Assert.True(history.NewSecretReferenceConfigured);
        Assert.DoesNotContain(password, JsonSerializer.Serialize(history), StringComparison.Ordinal);
        Assert.DoesNotContain(reference, JsonSerializer.Serialize(history), StringComparison.Ordinal);

        var response = JsonSerializer.Serialize(AppConfigurationResponses.ToResponse(saved.Record));
        Assert.DoesNotContain(password, response, StringComparison.Ordinal);
        Assert.DoesNotContain(reference, response, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Row_version_changes_and_stale_original_value_is_rejected()
    {
        await using var db = fixture.CreateDb();
        var store = new EfAppConfigurationStore(db);
        var key = NewKey();
        var created = Assert.IsType<StoreResult.Saved>(await store.CreateAsync(Write(key), Actor(), CancellationToken.None));
        Assert.Equal(8, created.Record.RowVersion.Length);

        var updated = Assert.IsType<StoreResult.Saved>(await store.UpdateAsync(created.Record.Id, created.Record.RowVersion, Write(key, valueJson: "\"Changed\""), Actor(), CancellationToken.None));
        Assert.NotEqual(created.Record.RowVersion, updated.Record.RowVersion);
        Assert.IsType<StoreResult.Stale>(await store.UpdateAsync(created.Record.Id, created.Record.RowVersion, Write(key, valueJson: "\"Again\""), Actor(), CancellationToken.None));

        await using var left = fixture.CreateDb();
        await using var right = fixture.CreateDb();
        var leftRow = await left.AppConfigurations.SingleAsync(x => x.Id == created.Record.Id);
        var rightRow = await right.AppConfigurations.SingleAsync(x => x.Id == created.Record.Id);
        leftRow.Label = "Left label";
        rightRow.Label = "Right label";
        await left.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => right.SaveChangesAsync());
    }

    [Fact]
    public async Task History_is_appended_and_cannot_be_revised()
    {
        await using var db = fixture.CreateDb();
        var store = new EfAppConfigurationStore(db);
        var key = NewKey();
        var created = Assert.IsType<StoreResult.Saved>(await store.CreateAsync(Write(key), Actor(), CancellationToken.None));
        var updated = Assert.IsType<StoreResult.Saved>(await store.UpdateAsync(created.Record.Id, created.Record.RowVersion, Write(key, valueJson: "\"Changed\""), Actor(), CancellationToken.None));
        Assert.IsType<StoreResult.Saved>(await store.DeprecateAsync(created.Record.Id, updated.Record.RowVersion, Actor(), CancellationToken.None));

        var history = await db.AppConfigurationHistory.AsNoTracking().Where(x => x.ConfigurationId == created.Record.Id).OrderBy(x => x.OccurredAtUtc).ToListAsync();
        Assert.Equal([AppConfigurationHistoryOperation.Created, AppConfigurationHistoryOperation.Updated, AppConfigurationHistoryOperation.Deprecated], history.Select(x => x.Operation));
        Assert.Equal("DruChi", history[0].NewValue);
        Assert.Equal("DruChi", history[1].PreviousValue);
        Assert.Equal("Changed", history[1].NewValue);
        Assert.Equal("corr-1", history[0].CorrelationId);

        var tracked = await db.AppConfigurationHistory.SingleAsync(x => x.Id == history[0].Id);
        tracked.ActorId = "changed-actor";
        var revision = await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        Assert.Contains("append-only", revision.Message, StringComparison.OrdinalIgnoreCase);
        db.Entry(tracked).State = EntityState.Unchanged;

        var sql = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlRawAsync(
            "UPDATE [saas].[AppConfigurationHistory] SET [ActorId] = N'changed-actor' WHERE [Id] = {0}", history[0].Id));
        Assert.Contains("append-only", sql.Message, StringComparison.OrdinalIgnoreCase);
        var deleted = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlRawAsync(
            "DELETE FROM [saas].[AppConfigurationHistory] WHERE [Id] = {0}", history[0].Id));
        Assert.Contains("append-only", deleted.Message, StringComparison.OrdinalIgnoreCase);

        var reread = await db.AppConfigurationHistory.AsNoTracking().SingleAsync(x => x.Id == history[0].Id);
        Assert.Equal(history[0].NewValue, reread.NewValue);
        Assert.Equal(history[0].ActorId, reread.ActorId);
    }

    [Fact]
    public async Task Schema_matches_the_migration_model()
    {
        await using var db = fixture.CreateDb();
        var pending = await db.Database.GetPendingMigrationsAsync();
        Assert.Empty(pending);
        var defined = db.Database.GetMigrations().ToArray();
        Assert.Equal(
            ["20261218192933_InitialEaosCore", "20261219120000_CoreDatabaseProtections"],
            defined);
        var applied = (await db.Database.GetAppliedMigrationsAsync()).ToArray();
        Assert.Equal(defined, applied);
        Assert.DoesNotContain(applied, name => name.EndsWith("_InitialAppConfiguration", StringComparison.Ordinal));

        var entity = db.Model.FindEntityType(typeof(AppConfigurationEntry));
        Assert.NotNull(entity);
        Assert.Equal("saas", entity.GetSchema());
        Assert.True(entity.FindProperty(nameof(AppConfigurationEntry.RowVersion))!.IsConcurrencyToken);
        Assert.True(entity.GetIndexes().Single(index => index.GetDatabaseName() == "UX_AppConfiguration_Identity").IsUnique);
        Assert.Contains(db.Model.GetEntityTypes().SelectMany(type => type.GetDeclaredTriggers()).Select(trigger => trigger.ModelName), name => name == "TR_AppConfigurationHistory_AppendOnly");
        Assert.Contains(db.Model.GetEntityTypes().SelectMany(type => type.GetDeclaredTriggers()).Select(trigger => trigger.ModelName), name => name == "TR_ThemeAudit_AppendOnly");
        Assert.Contains(db.Model.GetEntityTypes().SelectMany(type => type.GetDeclaredTriggers()).Select(trigger => trigger.ModelName), name => name == "TR_ThemeVersion_ImmutablePublished");
        Assert.Contains(db.Model.GetEntityTypes().SelectMany(type => type.GetDeclaredTriggers()).Select(trigger => trigger.ModelName), name => name == "TR_AdminExperienceAudit_AppendOnly");
        Assert.Contains(db.Model.GetEntityTypes().SelectMany(type => type.GetDeclaredTriggers()).Select(trigger => trigger.ModelName), name => name == "TR_AdminExperienceVersion_Immutable");

        await using var connection = new SqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        foreach (var table in new[]
        {
            "AppConfiguration",
            "AppConfigurationHistory",
            "ThemeDefinition",
            "ThemeVersion",
            "ThemeAssignment",
            "ThemeAudit",
            "AdminExperienceAsset",
            "AdminExperienceVersion",
            "AdminExperienceApplicationPolicy",
            "AdminExperienceAudit"
        })
        {
            Assert.Equal(1, await ScalarInt(connection, $"""
                SELECT COUNT(*)
                FROM sys.tables t
                JOIN sys.schemas s ON t.schema_id = s.schema_id
                WHERE s.name = N'saas' AND t.name = N'{table}'
                """));
        }

        Assert.Equal("timestamp", await Scalar(connection, """
            SELECT ty.name
            FROM sys.columns c
            JOIN sys.types ty ON c.user_type_id = ty.user_type_id
            JOIN sys.tables t ON c.object_id = t.object_id
            JOIN sys.schemas s ON t.schema_id = s.schema_id
            WHERE s.name = N'saas' AND t.name = N'AppConfiguration' AND c.name = N'RowVersion'
            """));
        Assert.Equal("nvarchar", await Scalar(connection, """
            SELECT ty.name
            FROM sys.columns c
            JOIN sys.types ty ON c.user_type_id = ty.user_type_id
            JOIN sys.tables t ON c.object_id = t.object_id
            JOIN sys.schemas s ON t.schema_id = s.schema_id
            WHERE s.name = N'saas' AND t.name = N'AppConfiguration' AND c.name = N'ConfigurationKey'
            """));
        Assert.Equal(1, await ScalarInt(connection, "SELECT CAST(is_unique AS int) FROM sys.indexes WHERE name = N'UX_AppConfiguration_Identity'"));
        Assert.Equal(1, await ScalarInt(connection, "SELECT COUNT(*) FROM sys.foreign_keys WHERE name = N'FK_AppConfigurationHistory_AppConfiguration'"));
        Assert.Equal(6, await ScalarInt(connection, """
            SELECT COUNT(*)
            FROM sys.indexes i
            JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
            WHERE i.name = N'UX_AppConfiguration_Identity'
            """));
        Assert.Equal(1, await ScalarInt(connection, "SELECT COUNT(*) FROM sys.check_constraints WHERE name = N'CK_AppConfiguration_PlatformOwner'"));
        Assert.Equal(1, await ScalarInt(connection, "SELECT COUNT(*) FROM sys.check_constraints WHERE name = N'CK_AppConfigurationHistory_Operation'"));
        Assert.Equal(1, await ScalarInt(connection, "SELECT COUNT(*) FROM sys.indexes WHERE name = N'IX_AdminExperienceAsset_OwnerId_AssetType_AssetKey' AND is_unique = 1"));
        Assert.Equal(1, await ScalarInt(connection, "SELECT COUNT(*) FROM sys.foreign_keys WHERE name = N'FK_AdminExperienceVersion_AdminExperienceAsset_AssetId'"));

        foreach (var trigger in new[]
        {
            "TR_AppConfigurationHistory_AppendOnly",
            "TR_ThemeAudit_AppendOnly",
            "TR_ThemeVersion_ImmutablePublished",
            "TR_AdminExperienceAudit_AppendOnly",
            "TR_AdminExperienceVersion_Immutable"
        })
        {
            Assert.Equal(1, await ScalarInt(connection, $"SELECT COUNT(*) FROM sys.triggers WHERE name = N'{trigger}'"));
        }

        Assert.Contains("append-only", await Scalar(connection, "SELECT OBJECT_DEFINITION(OBJECT_ID(N'saas.TR_AppConfigurationHistory_AppendOnly'))"), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("immutable", await Scalar(connection, "SELECT OBJECT_DEFINITION(OBJECT_ID(N'saas.TR_AdminExperienceVersion_Immutable'))"), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("append-only", await Scalar(connection, "SELECT OBJECT_DEFINITION(OBJECT_ID(N'saas.TR_AdminExperienceAudit_AppendOnly'))"), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Tenant_owner_rows_are_rejected_by_the_saas_database()
    {
        await using var db = fixture.CreateDb();
        db.AppConfigurations.Add(new AppConfigurationEntry
        {
            Id = Guid.NewGuid(),
            OwnerType = AppConfigurationOwnerType.Tenant,
            OwnerId = "tenant-a",
            ScopeType = AppConfigurationScopeType.Application,
            ScopeIdKey = "",
            EnvironmentKey = "",
            ConfigurationKey = NewKey(),
            ValueType = AppConfigurationValueType.String,
            ConfigurationValue = "tenant",
            SchemaVersion = 1,
            Status = AppConfigurationStatus.Active,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = "dev-platform-administrator",
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedBy = "dev-platform-administrator",
            Label = "Tenant"
        });
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.IsType<SqlException>(exception.InnerException);
    }

    private static AppConfigurationWrite Write(string key, string valueType = "String", string valueJson = "\"DruChi\"", int schemaVersion = 1, AppConfigurationScopeType? scope = null, string? scopeId = null)
    {
        var scopeType = scope ?? AppConfigurationScopeType.Application;
        var scopeJson = scopeId is null ? "" : $",\"scopeId\":\"{scopeId}\"";
        using var document = JsonDocument.Parse($$"""
            {"scopeType":"{{scopeType}}","key":"{{key}}"{{scopeJson}},"valueType":"{{valueType}}","value":{{valueJson}},"schemaVersion":{{schemaVersion}},"label":"Display name"}
            """);
        Assert.True(AppConfigurationValueRules.TryValidateWrite(document.RootElement, true, out var write, out var errors), string.Join("; ", errors.Select(error => error.Code)));
        return write!;
    }

    private static AppConfigurationWrite Secret(string key, string reference)
    {
        using var document = JsonDocument.Parse($$"""
            {"scopeType":"Application","key":"{{key}}","valueType":"SecretReference","secretReference":"{{reference}}","schemaVersion":1,"label":"Secret"}
            """);
        Assert.True(AppConfigurationValueRules.TryValidateWrite(document.RootElement, true, out var write, out var errors), string.Join("; ", errors.Select(error => error.Code)));
        return write!;
    }

    private static ActorMetadata Actor(string owner = "platform")
        => new("dev-platform-administrator", owner, "corr-1", "trace-1");

    private static string NewKey() => "app.item" + Guid.NewGuid().ToString("N");

    private static AppConfigurationEntry Copy(AppConfigurationEntry source) => new()
    {
        Id = Guid.NewGuid(),
        OwnerType = source.OwnerType,
        OwnerId = source.OwnerId,
        ScopeType = source.ScopeType,
        ScopeId = source.ScopeId,
        ScopeIdKey = source.ScopeIdKey,
        EnvironmentKey = source.EnvironmentKey,
        ConfigurationKey = source.ConfigurationKey,
        ValueType = source.ValueType,
        ConfigurationValue = source.ConfigurationValue,
        SecretReference = source.SecretReference,
        SchemaVersion = source.SchemaVersion,
        Status = source.Status,
        CreatedAtUtc = source.CreatedAtUtc,
        CreatedBy = source.CreatedBy,
        UpdatedAtUtc = source.UpdatedAtUtc,
        UpdatedBy = source.UpdatedBy,
        Label = source.Label,
        Description = source.Description,
        Category = source.Category
    };

    private static async Task<string> Scalar(SqlConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return Convert.ToString(await command.ExecuteScalarAsync()) ?? "";
    }

    private static async Task<int> ScalarInt(SqlConnection connection, string sql)
        => int.Parse(await Scalar(connection, sql));
}
