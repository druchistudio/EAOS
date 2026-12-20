using EAOS.SaaSManagement.AdminExperience;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EAOS.SaaSManagement.ApiTests;

/// <summary>Owner decision D-10. The dedicated policy table stays, with its row version, its references, its audit trail, and its migration history.</summary>
[Collection("SaaSApi")]
public sealed class AdminExperienceStorageTests(ApiSqlFixture fixture)
{
    [Fact]
    public async Task Policy_storage_keeps_the_dedicated_table_row_version_references_and_append_only_audit()
    {
        await using var db = fixture.CreateDb();
        var policy = db.Model.FindEntityType(typeof(AdminApplicationPolicyRow))!;
        Assert.Equal("AdminExperienceApplicationPolicy", policy.GetTableName());
        Assert.Equal("saas", policy.GetSchema());
        Assert.True(policy.FindProperty(nameof(AdminApplicationPolicyRow.Token))!.IsConcurrencyToken);
        Assert.Contains(policy.GetForeignKeys(), key => key.Properties.Any(property => property.Name == nameof(AdminApplicationPolicyRow.DefaultTemplateVersionId)));
        Assert.Contains(policy.GetForeignKeys(), key => key.Properties.Any(property => property.Name == nameof(AdminApplicationPolicyRow.DefaultThemeVersionId)));

        await using var connection = new SqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        async Task<string?> Scalar(string sql)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            var result = await command.ExecuteScalarAsync();
            return result is null or DBNull ? null : Convert.ToString(result);
        }

        Assert.Equal("timestamp", await Scalar("SELECT TYPE_NAME(user_type_id) FROM sys.columns WHERE object_id = OBJECT_ID(N'saas.AdminExperienceApplicationPolicy') AND name = N'RowVersion'"));
        Assert.Equal("1", await Scalar("SELECT CONVERT(nvarchar(5), COUNT(*)) FROM sys.columns WHERE object_id = OBJECT_ID(N'saas.AdminExperienceApplicationPolicy') AND name = N'AllowTenantThemeSelection' AND is_nullable = 0"));
        Assert.Equal("2", await Scalar("SELECT CONVERT(nvarchar(5), COUNT(*)) FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'saas.AdminExperienceApplicationPolicy') AND referenced_object_id = OBJECT_ID(N'saas.AdminExperienceVersion')"));
        Assert.Equal("1", await Scalar("SELECT CONVERT(nvarchar(5), COUNT(*)) FROM sys.triggers WHERE name = N'TR_AdminExperienceAudit_AppendOnly'"));
        Assert.Equal("1", await Scalar("SELECT CONVERT(nvarchar(5), COUNT(*)) FROM sys.triggers WHERE name = N'TR_AdminExperienceVersion_Immutable'"));
        Assert.Equal("1", await Scalar("SELECT CONVERT(nvarchar(5), COUNT(*)) FROM saas.__SaaSManagementMigrations WHERE MigrationId = N'20261218192933_InitialEaosCore'"));
        Assert.Equal("1", await Scalar("SELECT CONVERT(nvarchar(5), COUNT(*)) FROM saas.__SaaSManagementMigrations WHERE MigrationId = N'20261219120000_CoreDatabaseProtections'"));

        var auditKey = "audit-" + Guid.NewGuid().ToString("N")[..12];
        await using (var insert = connection.CreateCommand())
        {
            insert.CommandText = """
                INSERT INTO [saas].[AdminExperienceAudit]
                    ([OccurredAtUtc],[OwnerId],[ActorId],[Action],[AssetType],[AssetKey],[Outcome],[Detail])
                VALUES
                    (SYSDATETIMEOFFSET(), N'platform', N'phase4', N'Test', N'Template', @key, N'Accepted', N'append-only fixture');
                """;
            insert.Parameters.AddWithValue("@key", auditKey);
            Assert.Equal(1, await insert.ExecuteNonQueryAsync());
        }

        var update = await Assert.ThrowsAsync<SqlException>(async () =>
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "UPDATE [saas].[AdminExperienceAudit] SET [Detail] = N'revised' WHERE [AssetKey] = @key";
            command.Parameters.AddWithValue("@key", auditKey);
            await command.ExecuteNonQueryAsync();
        });
        Assert.Equal(50002, update.Number);
        Assert.Contains("append-only", update.Message, StringComparison.OrdinalIgnoreCase);

        var delete = await Assert.ThrowsAsync<SqlException>(async () =>
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM [saas].[AdminExperienceAudit] WHERE [AssetKey] = @key";
            command.Parameters.AddWithValue("@key", auditKey);
            await command.ExecuteNonQueryAsync();
        });
        Assert.Equal(50002, delete.Number);
        Assert.Contains("append-only", delete.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("append-only fixture", await Scalar($"SELECT [Detail] FROM [saas].[AdminExperienceAudit] WHERE [AssetKey] = N'{auditKey}'"));
    }

    [Fact]
    public async Task Policy_migrations_are_idempotent_and_keep_existing_rows()
    {
        // Applying the migrations again must change nothing, and no migration may delete or reseed existing data.
        await using var db = fixture.CreateDb();
        var before = await db.Database.GetAppliedMigrationsAsync();
        await db.Database.MigrateAsync();
        Assert.Equal(before, await db.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }
}
