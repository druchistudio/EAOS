using System.Data;
using System.Text.Json;
using EAOS.Contracts.UserSettings;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

internal sealed partial class TenantSqlDatabase
{
    internal const string UserSettingMigrationId = "20261218120000_UserSetting";
    private const string UserSettingPluginId = "platform-user-settings";
    private const string UserSettingSchema = "platform";

    /// <summary>
    /// Creates <c>[platform].[UserSetting]</c> in an application-instance or SMP database.
    /// Additive and idempotent. Records migration history when the platform history table exists.
    /// </summary>
    internal void EnsureUserSetting(string databaseName)
    {
        TenantDatabaseNames.ValidateDatabase(databaseName);
        EnsurePlatform(databaseName);
        if (ObjectExists(databaseName, UserSettingSchema, "UserSetting")
            && IdentityMigrationSucceeded(databaseName, UserSettingMigrationId))
            return;

        using var connection = OpenDatabase(databaseName);
        using var transaction = connection.BeginTransaction();
        try
        {
            Execute(connection, transaction, "SET XACT_ABORT ON; " + UserSettingTableSql());
            if (ReadHistory(connection, transaction, UserSettingMigrationId) is null)
            {
                WriteHistory(
                    connection,
                    transaction,
                    new TenantMigration(UserSettingMigrationId, UserSettingPluginId, "1.0.0", UserSettingSchema, "1.0.0", ""),
                    false,
                    Succeeded,
                    DateTimeOffset.UtcNow,
                    DateTimeOffset.UtcNow,
                    null,
                    NextExecutionOrder(connection, transaction));
            }

            transaction.Commit();
        }
        catch (Exception exception) when (exception is not OnboardingException)
        {
            try { transaction.Rollback(); } catch (InvalidOperationException) { }
            throw new OnboardingException(500, "migration-failed", "The UserSetting schema migration failed and was not marked successful.");
        }
    }

    private static string UserSettingTableSql() => """
        IF OBJECT_ID(N'[platform].[UserSetting]', N'U') IS NULL
        CREATE TABLE [platform].[UserSetting] (
            Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_platform_UserSetting PRIMARY KEY,
            UserId nvarchar(450) NOT NULL,
            Category nvarchar(100) NOT NULL,
            SettingKey nvarchar(200) NOT NULL,
            SettingValue nvarchar(max) NOT NULL,
            SchemaVersion int NOT NULL CONSTRAINT DF_platform_UserSetting_SchemaVersion DEFAULT (1),
            CreatedAt datetime2 NOT NULL CONSTRAINT DF_platform_UserSetting_CreatedAt DEFAULT (SYSUTCDATETIME()),
            UpdatedAt datetime2 NOT NULL CONSTRAINT DF_platform_UserSetting_UpdatedAt DEFAULT (SYSUTCDATETIME()),
            RowVersion rowversion NOT NULL,
            CONSTRAINT UQ_platform_UserSetting_UserCategoryKey UNIQUE (UserId, Category, SettingKey)
        );
        IF NOT EXISTS (
            SELECT 1 FROM sys.indexes
            WHERE name = N'IX_platform_UserSetting_UserCategory'
              AND object_id = OBJECT_ID(N'[platform].[UserSetting]'))
            CREATE INDEX IX_platform_UserSetting_UserCategory
                ON [platform].[UserSetting] (UserId, Category);
        """;

    internal IReadOnlyList<UserSettingRecord> ListUserSettings(string databaseName, string userId, string? category = null)
    {
        EnsureUserSetting(databaseName);
        RequireUserId(userId);
        using var connection = OpenDatabase(databaseName);
        using var command = Command(connection, null, category is null
            ? """
                SELECT Id, UserId, Category, SettingKey, SettingValue, SchemaVersion, CreatedAt, UpdatedAt, RowVersion
                FROM [platform].[UserSetting]
                WHERE UserId = @userId
                ORDER BY Category, SettingKey
                """
            : """
                SELECT Id, UserId, Category, SettingKey, SettingValue, SchemaVersion, CreatedAt, UpdatedAt, RowVersion
                FROM [platform].[UserSetting]
                WHERE UserId = @userId AND Category = @category
                ORDER BY SettingKey
                """);
        command.Parameters.Add(new SqlParameter("@userId", userId));
        if (category is not null)
            command.Parameters.Add(new SqlParameter("@category", category));
        return ReadUserSettings(command);
    }

    internal UserSettingRecord? ReadUserSetting(string databaseName, string userId, string category, string settingKey)
    {
        EnsureUserSetting(databaseName);
        RequireUserId(userId);
        using var connection = OpenDatabase(databaseName);
        using var command = Command(connection, null, """
            SELECT Id, UserId, Category, SettingKey, SettingValue, SchemaVersion, CreatedAt, UpdatedAt, RowVersion
            FROM [platform].[UserSetting]
            WHERE UserId = @userId AND Category = @category AND SettingKey = @settingKey
            """);
        command.Parameters.Add(new SqlParameter("@userId", userId));
        command.Parameters.Add(new SqlParameter("@category", category));
        command.Parameters.Add(new SqlParameter("@settingKey", settingKey));
        return ReadUserSettings(command).FirstOrDefault();
    }

    internal UserSettingRecord UpsertUserSetting(
        string databaseName,
        string userId,
        string category,
        string settingKey,
        string settingValueJson,
        int schemaVersion,
        byte[]? expectedRowVersion)
    {
        EnsureUserSetting(databaseName);
        RequireUserId(userId);
        using var connection = OpenDatabase(databaseName);
        using var transaction = connection.BeginTransaction();
        try
        {
            UserSettingRecord? existing;
            using (var select = Command(connection, transaction, """
                SELECT Id, UserId, Category, SettingKey, SettingValue, SchemaVersion, CreatedAt, UpdatedAt, RowVersion
                FROM [platform].[UserSetting] WITH (UPDLOCK, HOLDLOCK)
                WHERE UserId = @userId AND Category = @category AND SettingKey = @settingKey
                """))
            {
                select.Parameters.Add(new SqlParameter("@userId", userId));
                select.Parameters.Add(new SqlParameter("@category", category));
                select.Parameters.Add(new SqlParameter("@settingKey", settingKey));
                existing = ReadUserSettings(select).FirstOrDefault();
            }

            if (existing is null)
            {
                if (expectedRowVersion is { Length: > 0 })
                    throw new OnboardingException(409, "concurrency-conflict", "The user setting was changed by another request.");
                using var insert = Command(connection, transaction, """
                    INSERT INTO [platform].[UserSetting]
                        (UserId, Category, SettingKey, SettingValue, SchemaVersion, CreatedAt, UpdatedAt)
                    OUTPUT INSERTED.Id, INSERTED.UserId, INSERTED.Category, INSERTED.SettingKey, INSERTED.SettingValue,
                           INSERTED.SchemaVersion, INSERTED.CreatedAt, INSERTED.UpdatedAt, INSERTED.RowVersion
                    VALUES
                        (@userId, @category, @settingKey, @settingValue, @schemaVersion, SYSUTCDATETIME(), SYSUTCDATETIME());
                    """);
                insert.Parameters.Add(new SqlParameter("@userId", userId));
                insert.Parameters.Add(new SqlParameter("@category", category));
                insert.Parameters.Add(new SqlParameter("@settingKey", settingKey));
                insert.Parameters.Add(new SqlParameter("@settingValue", settingValueJson));
                insert.Parameters.Add(new SqlParameter("@schemaVersion", schemaVersion));
                var created = ReadUserSettings(insert).Single();
                transaction.Commit();
                return created;
            }

            if (expectedRowVersion is { Length: > 0 } && !existing.RowVersion.SequenceEqual(expectedRowVersion))
                throw new OnboardingException(409, "concurrency-conflict", "The user setting was changed by another request.");

            using var update = Command(connection, transaction, """
                UPDATE [platform].[UserSetting]
                SET SettingValue = @settingValue,
                    SchemaVersion = @schemaVersion,
                    UpdatedAt = SYSUTCDATETIME()
                OUTPUT INSERTED.Id, INSERTED.UserId, INSERTED.Category, INSERTED.SettingKey, INSERTED.SettingValue,
                       INSERTED.SchemaVersion, INSERTED.CreatedAt, INSERTED.UpdatedAt, INSERTED.RowVersion
                WHERE Id = @id AND RowVersion = @rowVersion;
                """);
            update.Parameters.Add(new SqlParameter("@settingValue", settingValueJson));
            update.Parameters.Add(new SqlParameter("@schemaVersion", schemaVersion));
            update.Parameters.Add(new SqlParameter("@id", existing.Id));
            update.Parameters.Add(new SqlParameter("@rowVersion", SqlDbType.Timestamp) { Value = existing.RowVersion });
            var updated = ReadUserSettings(update).FirstOrDefault()
                ?? throw new OnboardingException(409, "concurrency-conflict", "The user setting was changed by another request.");
            transaction.Commit();
            return updated;
        }
        catch
        {
            try { transaction.Rollback(); } catch (InvalidOperationException) { }
            throw;
        }
    }

    internal bool DeleteUserSetting(string databaseName, string userId, string category, string settingKey)
    {
        EnsureUserSetting(databaseName);
        RequireUserId(userId);
        using var connection = OpenDatabase(databaseName);
        using var command = Command(connection, null, """
            DELETE FROM [platform].[UserSetting]
            WHERE UserId = @userId AND Category = @category AND SettingKey = @settingKey;
            SELECT @@ROWCOUNT;
            """);
        command.Parameters.Add(new SqlParameter("@userId", userId));
        command.Parameters.Add(new SqlParameter("@category", category));
        command.Parameters.Add(new SqlParameter("@settingKey", settingKey));
        return (int)command.ExecuteScalar()! > 0;
    }

    internal int DeleteUserSettingCategory(string databaseName, string userId, string category)
    {
        EnsureUserSetting(databaseName);
        RequireUserId(userId);
        using var connection = OpenDatabase(databaseName);
        using var command = Command(connection, null, """
            DELETE FROM [platform].[UserSetting]
            WHERE UserId = @userId AND Category = @category;
            SELECT @@ROWCOUNT;
            """);
        command.Parameters.Add(new SqlParameter("@userId", userId));
        command.Parameters.Add(new SqlParameter("@category", category));
        return (int)command.ExecuteScalar()!;
    }

    private static List<UserSettingRecord> ReadUserSettings(SqlCommand command)
    {
        var rows = new List<UserSettingRecord>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var version = (byte[])reader.GetValue(8);
            rows.Add(new UserSettingRecord(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetInt32(5),
                DateTime.SpecifyKind(reader.GetDateTime(6), DateTimeKind.Utc),
                DateTime.SpecifyKind(reader.GetDateTime(7), DateTimeKind.Utc),
                version));
        }

        return rows;
    }

    private static void RequireUserId(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId) || userId.Length > UserSettingLimits.UserIdMaxLength)
            throw new OnboardingException(400, "invalid-user-setting", "The authenticated user identifier is not valid.");
    }
}

internal sealed record UserSettingRecord(
    long Id,
    string UserId,
    string Category,
    string SettingKey,
    string SettingValue,
    int SchemaVersion,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    byte[] RowVersion)
{
    public string RowVersionBase64 => Convert.ToBase64String(RowVersion);

    public UserSettingDto ToDto()
    {
        using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(SettingValue) ? "null" : SettingValue);
        return new UserSettingDto
        {
            Id = Id,
            UserId = UserId,
            Category = Category,
            SettingKey = SettingKey,
            SettingValue = document.RootElement.Clone(),
            SchemaVersion = SchemaVersion,
            CreatedAt = new DateTimeOffset(CreatedAtUtc, TimeSpan.Zero),
            UpdatedAt = new DateTimeOffset(UpdatedAtUtc, TimeSpan.Zero),
            RowVersion = RowVersionBase64
        };
    }
}
