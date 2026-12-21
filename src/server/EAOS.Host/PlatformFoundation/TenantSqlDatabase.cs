using System.Data;
using System.Text.Json;
using EAOS.Infrastructure.AppConfiguration;
using EAOS.PluginInstallation;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Creates and migrates one SQL Server database per application instance.
/// Database creation is committed on its own. It cannot join a later schema transaction.
/// </summary>
internal sealed partial class TenantSqlDatabase
{
    private const string Succeeded = "Succeeded";
    private const string Failed = "Failed";
    private readonly TenantDatabaseOptions _options;
    private string? _masterConnection;

    public TenantSqlDatabase(TenantDatabaseOptions options)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(options.NamePrefix, "^[A-Za-z][A-Za-z0-9]{1,20}$"))
            throw new OnboardingException(500, "invalid-database", "Tenant database name prefix is not valid.");
        if (options.CommandTimeoutSeconds is < 1 or > 600)
            throw new OnboardingException(500, "invalid-database", "Tenant database command timeout is not valid.");
        if (options.RetryLimit is < 0 or > 10)
            throw new OnboardingException(500, "invalid-database", "Tenant database retry limit is not valid.");
        _options = options;
    }

    public bool Exists(string databaseName)
    {
        TenantDatabaseNames.ValidateDatabase(databaseName);
        using var connection = OpenMaster();
        using var command = Command(connection, null, "SELECT CASE WHEN DB_ID(@name) IS NULL THEN 0 ELSE 1 END");
        command.Parameters.Add(new SqlParameter("@name", databaseName));
        return (int)command.ExecuteScalar()! == 1;
    }

    public void CreateIfMissing(string databaseName)
    {
        TenantDatabaseNames.ValidateDatabase(databaseName);
        using var connection = OpenMaster();
        using var command = Command(connection, null, """
            IF DB_ID(@name) IS NULL
            BEGIN
                DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@name);
                EXEC(@sql);
            END
            DECLARE @close nvarchar(max) = N'ALTER DATABASE ' + QUOTENAME(@name) + N' SET AUTO_CLOSE OFF';
            EXEC(@close);
            """);
        command.Parameters.Add(new SqlParameter("@name", databaseName));
        command.ExecuteNonQuery();
        NoteIntegrationTest(databaseName);
    }

    private void NoteIntegrationTest(string databaseName)
    {
        if (IntegrationTestOwnership.CurrentRunId() is null || !IntegrationTestOwnership.IsCurrentRunName(databaseName))
            return;
        IntegrationTestOwnership.Note(ConnectionString(databaseName), databaseName);
    }

    public void EnsurePlatform(string databaseName)
    {
        lock (SchemaInitializationGate.For(databaseName))
        {
        using var connection = OpenDatabase(databaseName);
        Execute(connection, null, """
            IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'platform')
                EXEC(N'CREATE SCHEMA [platform]');
            IF OBJECT_ID(N'[platform].[MigrationHistory]', N'U') IS NULL
            CREATE TABLE [platform].[MigrationHistory] (
                MigrationId nvarchar(80) NOT NULL CONSTRAINT PK_platform_MigrationHistory PRIMARY KEY,
                PluginId nvarchar(64) NOT NULL,
                PluginVersion nvarchar(32) NOT NULL,
                SchemaName nvarchar(128) NOT NULL,
                Status nvarchar(32) NOT NULL,
                StartedAtUtc datetimeoffset NOT NULL,
                FinishedAtUtc datetimeoffset NULL,
                ErrorMessage nvarchar(2000) NULL,
                ExecutionOrder int NOT NULL
            );
            IF OBJECT_ID(N'[platform].[PluginSchemaVersion]', N'U') IS NULL
            CREATE TABLE [platform].[PluginSchemaVersion] (
                PluginId nvarchar(64) NOT NULL CONSTRAINT PK_platform_PluginSchemaVersion PRIMARY KEY,
                SchemaVersion nvarchar(64) NOT NULL,
                MigrationWatermark bigint NOT NULL,
                UpdatedAtUtc datetimeoffset NOT NULL
            );
            IF OBJECT_ID(N'[platform].[SchemaOwner]', N'U') IS NULL
            CREATE TABLE [platform].[SchemaOwner] (
                SchemaName nvarchar(128) NOT NULL CONSTRAINT PK_platform_SchemaOwner PRIMARY KEY,
                PluginId nvarchar(64) NOT NULL
            );
            IF OBJECT_ID(N'[platform].[AppConfiguration]', N'U') IS NULL
            CREATE TABLE [platform].[AppConfiguration] (
                Id uniqueidentifier NOT NULL CONSTRAINT PK_platform_AppConfiguration PRIMARY KEY,
                OwnerType nvarchar(32) NOT NULL,
                OwnerId nvarchar(64) NOT NULL,
                ScopeType nvarchar(32) NOT NULL,
                ScopeId nvarchar(64) NULL,
                ConfigurationKey nvarchar(200) NOT NULL,
                ValueType nvarchar(32) NOT NULL,
                ConfigurationValue nvarchar(max) NULL,
                Status nvarchar(32) NOT NULL,
                SchemaVersion int NOT NULL,
                CreatedAtUtc datetimeoffset NOT NULL,
                CreatedBy nvarchar(64) NOT NULL,
                CONSTRAINT UQ_platform_AppConfiguration_Key UNIQUE (ConfigurationKey)
            );
            """);
        }
    }

    public void Apply(string databaseName, IReadOnlyList<TenantMigration> migrations)
    {
        EnsurePlatform(databaseName);
        foreach (var migration in migrations)
        {
            TenantDatabaseNames.ValidateMigration(migration.Id, migration.PluginId, migration.PluginVersion, migration.SchemaName);
            if (string.IsNullOrWhiteSpace(migration.Sql))
                throw new OnboardingException(500, "invalid-migration", $"Migration '{migration.Id}' has no script.");
            if (TenantMigrationScripts.ReferencesForeignSchema(migration.Sql, migration.SchemaName))
                throw new OnboardingException(409, "schema-ownership", $"Plugin '{migration.PluginId}' cannot migrate another plugin's schema.");
            try
            {
                _ = EAOS.Contracts.Identity.SemanticVersion.Parse(migration.SchemaVersion);
            }
            catch (ArgumentException)
            {
                throw new OnboardingException(500, "invalid-migration-schema-version", $"Migration '{migration.Id}' declares an invalid tenant schema version.");
            }
            ApplyOne(databaseName, migration);
        }

        // Advance each plugin's schema watermark only after every script in this batch
        // has succeeded. A process interruption between scripts must never publish a
        // partially migrated schema as the target schema version.
        foreach (var group in migrations.GroupBy(item => item.PluginId, StringComparer.Ordinal))
        {
            var schemaVersions = group.Select(item => item.SchemaVersion).Distinct(StringComparer.Ordinal).ToArray();
            if (schemaVersions.Length != 1)
                throw new OnboardingException(409, "inconsistent-plugin-schema-version", $"Plugin '{group.Key}' migration scripts declare conflicting tenant schema versions.");
            RecordPluginSchemaVersion(databaseName, group.Key, schemaVersions[0]);
        }
    }

    public void InitializeConfiguration(string databaseName, string tenantId, string applicationCode, string instanceId, string planName)
    {
        var value = JsonSerializer.Serialize(new
        {
            applicationCode,
            instanceId,
            planName
        });
        using var connection = OpenDatabase(databaseName);
        Execute(connection, null, """
            IF NOT EXISTS (SELECT 1 FROM [platform].[AppConfiguration] WHERE ConfigurationKey = N'application.profile')
            INSERT INTO [platform].[AppConfiguration]
                (Id, OwnerType, OwnerId, ScopeType, ScopeId, ConfigurationKey, ValueType, ConfigurationValue, Status, SchemaVersion, CreatedAtUtc, CreatedBy)
            VALUES
                (NEWID(), N'Tenant', @ownerId, N'Application', NULL, N'application.profile', N'Json', @value, N'Active', 1, SYSUTCDATETIME(), N'platform');
            """,
            new SqlParameter("@ownerId", tenantId),
            new SqlParameter("@value", value));
    }

    public void SetConfiguration(string databaseName, string key, string value)
    {
        using var connection = OpenDatabase(databaseName);
        Execute(connection, null, """
            IF EXISTS (SELECT 1 FROM [platform].[AppConfiguration] WHERE ConfigurationKey = @key)
                UPDATE [platform].[AppConfiguration] SET ConfigurationValue = @value WHERE ConfigurationKey = @key;
            ELSE
                INSERT INTO [platform].[AppConfiguration]
                    (Id, OwnerType, OwnerId, ScopeType, ScopeId, ConfigurationKey, ValueType, ConfigurationValue, Status, SchemaVersion, CreatedAtUtc, CreatedBy)
                VALUES
                    (NEWID(), N'Tenant', N'platform', N'Application', NULL, @key, N'String', @value, N'Active', 1, SYSDATETIMEOFFSET(), N'platform');
            """,
            new SqlParameter("@key", key),
            new SqlParameter("@value", value));
    }

    public string? ConfigurationValue(string databaseName, string key)
    {
        using var connection = OpenDatabase(databaseName);
        using var command = Command(connection, null, "SELECT ConfigurationValue FROM [platform].[AppConfiguration] WHERE ConfigurationKey = @key");
        command.Parameters.Add(new SqlParameter("@key", key));
        var value = command.ExecuteScalar();
        return value is null or DBNull ? null : (string)value;
    }

    /// <summary>
    /// Reads the plugin-owned schema watermark from the tenant database. Missing rows remain
    /// unknown; legacy MigrationHistory.PluginVersion values are never used to infer schema.
    /// </summary>
    internal TenantPluginSchemaState? ReadPluginSchemaState(string databaseName, string pluginId)
    {
        if (string.IsNullOrWhiteSpace(pluginId))
            return null;
        if (!ObjectExists(databaseName, "platform", "PluginSchemaVersion"))
            return null;

        using var connection = OpenDatabase(databaseName);
        using var command = Command(connection, null, """
            SELECT s.PluginId, s.SchemaVersion, s.MigrationWatermark,
                   CASE WHEN EXISTS (
                       SELECT 1 FROM [platform].[MigrationHistory] h
                       WHERE h.PluginId = s.PluginId AND h.Status = N'Failed'
                   ) THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END
            FROM [platform].[PluginSchemaVersion] s
            WHERE s.PluginId = @pluginId
            """);
        command.Parameters.Add(new SqlParameter("@pluginId", pluginId));
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;
        return new TenantPluginSchemaState(reader.GetString(0), reader.GetString(1),
            reader.GetInt64(2), true, reader.GetBoolean(3));
    }

    /// <summary>
    /// Advances a plugin schema watermark only after its trusted migration script is known
    /// to have succeeded. The ledger update is atomic with respect to concurrent writers.
    /// </summary>
    private void RecordPluginSchemaVersion(string databaseName, string pluginId, string schemaVersion)
    {
        using var connection = OpenDatabase(databaseName);
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        using (var read = Command(connection, transaction, """
            SELECT
                CASE WHEN EXISTS (
                    SELECT 1 FROM [platform].[MigrationHistory]
                    WHERE PluginId = @pluginId AND Status = N'Failed'
                ) THEN 1 ELSE 0 END,
                ISNULL(MAX(CASE WHEN Status = N'Succeeded' THEN CONVERT(bigint, ExecutionOrder) END), 0)
            FROM [platform].[MigrationHistory]
            WHERE PluginId = @pluginId
            """))
        {
            read.Parameters.Add(new SqlParameter("@pluginId", pluginId));
            using var reader = read.ExecuteReader();
            reader.Read();
            if (reader.GetInt32(0) != 0)
                throw new OnboardingException(409, "tenant-migration-failed", $"Plugin '{pluginId}' has a failed tenant migration and its schema watermark cannot advance.");
            var watermark = reader.GetInt64(1);
            reader.Close();
            Execute(connection, transaction, """
                UPDATE [platform].[PluginSchemaVersion] WITH (UPDLOCK, HOLDLOCK)
                SET SchemaVersion = @schemaVersion, MigrationWatermark = @watermark, UpdatedAtUtc = SYSUTCDATETIME()
                WHERE PluginId = @pluginId;
                IF @@ROWCOUNT = 0
                    INSERT INTO [platform].[PluginSchemaVersion] (PluginId, SchemaVersion, MigrationWatermark, UpdatedAtUtc)
                    VALUES (@pluginId, @schemaVersion, @watermark, SYSUTCDATETIME());
                """,
                new SqlParameter("@pluginId", pluginId),
                new SqlParameter("@schemaVersion", schemaVersion),
                new SqlParameter("@watermark", watermark));
        }
        transaction.Commit();
    }

    public IReadOnlyList<TenantMigrationStatus> History(string databaseName)
    {
        using var connection = OpenDatabase(databaseName);
        using var command = Command(connection, null, """
            SELECT MigrationId, PluginId, PluginVersion, SchemaName, Status, StartedAtUtc, FinishedAtUtc, ErrorMessage, ExecutionOrder
            FROM [platform].[MigrationHistory]
            ORDER BY ExecutionOrder, MigrationId
            """);
        using var reader = command.ExecuteReader();
        var rows = new List<TenantMigrationStatus>();
        while (reader.Read())
        {
            rows.Add(new TenantMigrationStatus(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetFieldValue<DateTimeOffset>(5),
                reader.IsDBNull(6) ? null : reader.GetFieldValue<DateTimeOffset>(6),
                reader.IsDBNull(7) ? null : reader.GetString(7),
                reader.GetInt32(8)));
        }

        return rows;
    }

    public IReadOnlyList<StoredRecord> List(string databaseName, string pluginId)
    {
        var schema = TenantDatabaseNames.Bracket(TenantDatabaseNames.SchemaForPlugin(pluginId));
        using var connection = OpenDatabase(databaseName);
        using var command = Command(connection, null, $"""
            SELECT Id, Kind, Title, ReferenceId, Amount, LinkedRecordId, Payload
            FROM {schema}.[Record]
            ORDER BY CreatedAtUtc, Id
            """);
        using var reader = command.ExecuteReader();
        var records = new List<StoredRecord>();
        while (reader.Read())
        {
            records.Add(new StoredRecord
            {
                Id = reader.GetString(0),
                Kind = reader.GetString(1),
                Title = reader.GetString(2),
                ReferenceId = reader.IsDBNull(3) ? null : reader.GetString(3),
                Amount = reader.IsDBNull(4) ? null : reader.GetDecimal(4),
                LinkedRecordId = reader.IsDBNull(5) ? null : reader.GetString(5),
                Payload = reader.IsDBNull(6) ? null : reader.GetString(6)
            });
        }

        return records;
    }

    public bool ExistsRecord(string databaseName, string pluginId, string kind, string? recordId)
    {
        if (string.IsNullOrWhiteSpace(recordId))
            return false;
        var schema = TenantDatabaseNames.Bracket(TenantDatabaseNames.SchemaForPlugin(pluginId));
        using var connection = OpenDatabase(databaseName);
        using var command = Command(connection, null, $"SELECT CASE WHEN EXISTS (SELECT 1 FROM {schema}.[Record] WHERE Id = @id AND Kind = @kind) THEN 1 ELSE 0 END");
        command.Parameters.Add(new SqlParameter("@id", recordId));
        command.Parameters.Add(new SqlParameter("@kind", kind));
        return (int)command.ExecuteScalar()! == 1;
    }

    public void Insert(string databaseName, string pluginId, StoredRecord record)
    {
        var schema = TenantDatabaseNames.Bracket(TenantDatabaseNames.SchemaForPlugin(pluginId));
        using var connection = OpenDatabase(databaseName);
        Execute(connection, null, $"""
            INSERT INTO {schema}.[Record] (Id, Kind, Title, ReferenceId, Amount, LinkedRecordId, Payload, CreatedAtUtc)
            VALUES (@id, @kind, @title, @referenceId, @amount, @linkedRecordId, @payload, SYSUTCDATETIME())
            """,
            new SqlParameter("@id", record.Id),
            new SqlParameter("@kind", record.Kind),
            new SqlParameter("@title", record.Title),
            new SqlParameter("@referenceId", (object?)record.ReferenceId ?? DBNull.Value),
            AmountParameter(record.Amount),
            new SqlParameter("@linkedRecordId", (object?)record.LinkedRecordId ?? DBNull.Value),
            new SqlParameter("@payload", (object?)record.Payload ?? DBNull.Value));
    }

    public void Update(string databaseName, string pluginId, StoredRecord record)
    {
        var schema = TenantDatabaseNames.Bracket(TenantDatabaseNames.SchemaForPlugin(pluginId));
        using var connection = OpenDatabase(databaseName);
        Execute(connection, null, $"""
            UPDATE {schema}.[Record]
            SET Title = @title, ReferenceId = @referenceId, Amount = @amount, LinkedRecordId = @linkedRecordId, Payload = @payload
            WHERE Id = @id AND Kind = @kind
            """,
            new SqlParameter("@id", record.Id),
            new SqlParameter("@kind", record.Kind),
            new SqlParameter("@title", record.Title),
            new SqlParameter("@referenceId", (object?)record.ReferenceId ?? DBNull.Value),
            AmountParameter(record.Amount),
            new SqlParameter("@linkedRecordId", (object?)record.LinkedRecordId ?? DBNull.Value),
            new SqlParameter("@payload", (object?)record.Payload ?? DBNull.Value));
    }

    public void Delete(string databaseName, string pluginId, string recordId)
    {
        var schema = TenantDatabaseNames.Bracket(TenantDatabaseNames.SchemaForPlugin(pluginId));
        using var connection = OpenDatabase(databaseName);
        Execute(connection, null, $"DELETE FROM {schema}.[Record] WHERE Id = @id", new SqlParameter("@id", recordId));
    }

    public void InsertIfMissing(string databaseName, string pluginId, StoredRecord record)
    {
        if (!ExistsRecord(databaseName, pluginId, record.Kind, record.Id))
            Insert(databaseName, pluginId, record);
    }

    public void ImportIfEmpty(string databaseName, string pluginId, IReadOnlyList<StoredRecord> records)
    {
        if (records.Count == 0 || List(databaseName, pluginId).Count > 0)
            return;
        var schema = TenantDatabaseNames.Bracket(TenantDatabaseNames.SchemaForPlugin(pluginId));
        using var connection = OpenDatabase(databaseName);
        using var transaction = connection.BeginTransaction();
        foreach (var record in records)
        {
            Execute(connection, transaction, $"""
                INSERT INTO {schema}.[Record] (Id, Kind, Title, ReferenceId, Amount, LinkedRecordId, Payload, CreatedAtUtc)
                VALUES (@id, @kind, @title, @referenceId, @amount, @linkedRecordId, @payload, SYSUTCDATETIME())
                """,
                new SqlParameter("@id", record.Id),
                new SqlParameter("@kind", record.Kind),
                new SqlParameter("@title", record.Title),
                new SqlParameter("@referenceId", (object?)record.ReferenceId ?? DBNull.Value),
                AmountParameter(record.Amount),
                new SqlParameter("@linkedRecordId", (object?)record.LinkedRecordId ?? DBNull.Value),
                new SqlParameter("@payload", (object?)record.Payload ?? DBNull.Value));
        }

        transaction.Commit();
    }

    internal bool ObjectExists(string databaseName, string schemaName, string tableName)
    {
        TenantDatabaseNames.Bracket(schemaName);
        TenantDatabaseNames.Bracket(tableName);
        using var connection = OpenDatabase(databaseName);
        using var command = Command(connection, null, "SELECT CASE WHEN OBJECT_ID(@id, N'U') IS NULL THEN 0 ELSE 1 END");
        command.Parameters.Add(new SqlParameter("@id", schemaName + "." + tableName));
        return (int)command.ExecuteScalar()! == 1;
    }

    internal void NoteSchemaOwner(string databaseName, string schemaName, string pluginId)
    {
        TenantDatabaseNames.Bracket(schemaName);
        EnsurePlatform(databaseName);
        using var connection = OpenDatabase(databaseName);
        Execute(connection, null, """
            IF EXISTS (SELECT 1 FROM [platform].[SchemaOwner] WHERE SchemaName = @schemaName)
                UPDATE [platform].[SchemaOwner] SET PluginId = @pluginId WHERE SchemaName = @schemaName;
            ELSE
                INSERT INTO [platform].[SchemaOwner] (SchemaName, PluginId) VALUES (@schemaName, @pluginId);
            """,
            new SqlParameter("@schemaName", schemaName),
            new SqlParameter("@pluginId", pluginId));
    }

    public void DropIntegrationDatabases(string namePrefix)
    {
        if (!IntegrationTestOwnership.IsCurrentRunPrefix(namePrefix))
            throw new InvalidOperationException("Refusing to drop databases outside the current integration-test run.");
        SqlConnection.ClearAllPools();
        var names = new List<string>();
        using (var connection = OpenMaster())
        using (var command = Command(connection, null, """
            SELECT name
            FROM sys.databases
            WHERE name = @prefix
               OR name = @control
               OR name = @catalogue
               OR name = @models
               OR name LIKE @tenant ESCAPE N'\'
            """))
        {
            command.Parameters.Add(new SqlParameter("@prefix", namePrefix));
            command.Parameters.Add(new SqlParameter("@control", namePrefix + "Control"));
            command.Parameters.Add(new SqlParameter("@catalogue", namePrefix + "Catalogue"));
            command.Parameters.Add(new SqlParameter("@models", namePrefix + "Models"));
            command.Parameters.Add(new SqlParameter("@tenant", namePrefix + "\\_%"));
            using var reader = command.ExecuteReader();
            while (reader.Read())
                names.Add(reader.GetString(0));
        }

        foreach (var name in names)
            DropOwnedIntegrationDatabase(name);
    }

    internal void DropRegisteredIntegrationDatabases()
    {
        foreach (var name in IntegrationTestOwnership.RegisteredNames())
            DropOwnedIntegrationDatabase(name);
    }

    internal void DropOwnedIntegrationDatabase(string databaseName)
    {
        TenantDatabaseNames.ValidateDatabase(databaseName);
        if (IntegrationTestOwnership.IsProtected(databaseName) || !IntegrationTestOwnership.IsCurrentRunName(databaseName))
            throw new InvalidOperationException("Refusing to drop a database outside the current integration-test run.");
        if (!Exists(databaseName))
        {
            IntegrationTestOwnership.Forget(databaseName);
            IntegrationTestOwnership.WriteLine($"EAOS test database already absent: {databaseName}");
            return;
        }

        if (ForeignSessions(databaseName) > 0)
        {
            IntegrationTestOwnership.WriteLine($"EAOS test database preserved: {databaseName} reason=active-connection");
            return;
        }

        if (!OwnedByThisProcess(databaseName))
        {
            IntegrationTestOwnership.WriteLine($"EAOS test database preserved: {databaseName} reason=ownership");
            return;
        }

        SqlConnection.ClearAllPools();
        using var connection = OpenMaster();
        var quoted = TenantDatabaseNames.Bracket(databaseName);
        Execute(connection, null, $"IF DB_ID(N'{databaseName.Replace("'", "''", StringComparison.Ordinal)}') IS NOT NULL BEGIN ALTER DATABASE {quoted} SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE {quoted}; END");
        IntegrationTestOwnership.Forget(databaseName);
        IntegrationTestOwnership.WriteLine($"EAOS test database dropped: {databaseName}");
    }

    private int ForeignSessions(string databaseName)
    {
        using var connection = OpenMaster();
        using var command = Command(connection, null, """
            SELECT COUNT(*)
            FROM sys.dm_exec_sessions
            WHERE database_id = DB_ID(@name)
              AND session_id <> @@SPID
              AND host_process_id <> @pid
            """);
        command.Parameters.Add(new SqlParameter("@name", databaseName));
        command.Parameters.Add(new SqlParameter("@pid", Environment.ProcessId));
        return (int)command.ExecuteScalar()!;
    }

    private bool OwnedByThisProcess(string databaseName)
    {
        var runId = IntegrationTestOwnership.CurrentRunId();
        if (runId is null || !IntegrationTestOwnership.TryRead(ConnectionString(databaseName), out var recordedRun, out var pid, out _))
            return false;
        return recordedRun == runId && pid == Environment.ProcessId;
    }

    private void ApplyOne(string databaseName, TenantMigration migration)
    {
        using var connection = OpenDatabase(databaseName);
        var existing = ReadHistory(connection, null, migration.Id);
        if (existing is not null)
        {
            if (!string.Equals(existing.PluginId, migration.PluginId, StringComparison.Ordinal))
                throw new OnboardingException(409, "schema-ownership", $"Migration '{migration.Id}' is already owned by '{existing.PluginId}'.");
            if (existing.Status == Succeeded)
                return;
        }

        var schemaOwner = ReadSchemaOwner(connection, null, migration.SchemaName);
        if (schemaOwner is not null && !string.Equals(schemaOwner, migration.PluginId, StringComparison.Ordinal))
            throw new OnboardingException(409, "schema-ownership", $"Schema '{migration.SchemaName}' is already owned by '{schemaOwner}'.");

        var started = DateTimeOffset.UtcNow;
        using var transaction = connection.BeginTransaction();
        try
        {
            Execute(connection, transaction, "SET XACT_ABORT ON; " + migration.Sql);
            WriteSchemaOwner(connection, transaction, migration);
            var order = NextExecutionOrder(connection, transaction);
            WriteHistory(connection, transaction, migration, existing is not null, Succeeded, started, DateTimeOffset.UtcNow, null, order);
            transaction.Commit();
        }
        catch (Exception exception) when (exception is not OnboardingException)
        {
            try { transaction.Rollback(); } catch (InvalidOperationException) { }
            RecordFailure(databaseName, migration, started, exception);
            throw new OnboardingException(500, "migration-failed", $"Migration '{migration.Id}' for '{migration.PluginId}' failed and was not marked successful.");
        }
    }

    private void RecordFailure(string databaseName, TenantMigration migration, DateTimeOffset started, Exception exception)
    {
        using var connection = OpenDatabase(databaseName);
        var existing = ReadHistory(connection, null, migration.Id);
        var order = existing?.ExecutionOrder ?? NextExecutionOrder(connection, null);
        WriteHistory(connection, null, migration, existing is not null, Failed, started, DateTimeOffset.UtcNow, Sanitize(exception.Message), order);
    }

    private void WriteHistory(SqlConnection connection, SqlTransaction? transaction, TenantMigration migration, bool exists, string status, DateTimeOffset started, DateTimeOffset finished, string? error, int executionOrder)
    {
        if (exists)
        {
            Execute(connection, transaction, """
                UPDATE [platform].[MigrationHistory]
                SET PluginVersion = @version, Status = @status, StartedAtUtc = @started, FinishedAtUtc = @finished, ErrorMessage = @error
                WHERE MigrationId = @id AND PluginId = @pluginId AND Status <> N'Succeeded'
                """,
                new SqlParameter("@version", migration.PluginVersion),
                new SqlParameter("@status", status),
                new SqlParameter("@started", started),
                new SqlParameter("@finished", finished),
                new SqlParameter("@error", (object?)error ?? DBNull.Value),
                new SqlParameter("@id", migration.Id),
                new SqlParameter("@pluginId", migration.PluginId));
            return;
        }

        Execute(connection, transaction, """
            INSERT INTO [platform].[MigrationHistory]
                (MigrationId, PluginId, PluginVersion, SchemaName, Status, StartedAtUtc, FinishedAtUtc, ErrorMessage, ExecutionOrder)
            VALUES
                (@id, @pluginId, @version, @schemaName, @status, @started, @finished, @error, @executionOrder)
            """,
            new SqlParameter("@id", migration.Id),
            new SqlParameter("@pluginId", migration.PluginId),
            new SqlParameter("@version", migration.PluginVersion),
            new SqlParameter("@schemaName", migration.SchemaName),
            new SqlParameter("@status", status),
            new SqlParameter("@started", started),
            new SqlParameter("@finished", finished),
            new SqlParameter("@error", (object?)error ?? DBNull.Value),
            new SqlParameter("@executionOrder", executionOrder));
    }

    private void WriteSchemaOwner(SqlConnection connection, SqlTransaction transaction, TenantMigration migration)
    {
        Execute(connection, transaction, """
            IF NOT EXISTS (SELECT 1 FROM [platform].[SchemaOwner] WHERE SchemaName = @schemaName)
                INSERT INTO [platform].[SchemaOwner] (SchemaName, PluginId) VALUES (@schemaName, @pluginId)
            """,
            new SqlParameter("@schemaName", migration.SchemaName),
            new SqlParameter("@pluginId", migration.PluginId));
    }

    private TenantMigrationStatus? ReadHistory(SqlConnection connection, SqlTransaction? transaction, string migrationId)
    {
        using var command = Command(connection, transaction, """
            SELECT MigrationId, PluginId, PluginVersion, SchemaName, Status, StartedAtUtc, FinishedAtUtc, ErrorMessage, ExecutionOrder
            FROM [platform].[MigrationHistory]
            WHERE MigrationId = @id
            """);
        command.Parameters.Add(new SqlParameter("@id", migrationId));
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;
        return new TenantMigrationStatus(
            reader.GetString(0),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4),
            reader.GetFieldValue<DateTimeOffset>(5),
            reader.IsDBNull(6) ? null : reader.GetFieldValue<DateTimeOffset>(6),
            reader.IsDBNull(7) ? null : reader.GetString(7),
            reader.GetInt32(8));
    }

    private string? ReadSchemaOwner(SqlConnection connection, SqlTransaction? transaction, string schemaName)
    {
        using var command = Command(connection, transaction, "SELECT PluginId FROM [platform].[SchemaOwner] WHERE SchemaName = @schemaName");
        command.Parameters.Add(new SqlParameter("@schemaName", schemaName));
        var value = command.ExecuteScalar();
        return value is null or DBNull ? null : (string)value;
    }

    private int NextExecutionOrder(SqlConnection connection, SqlTransaction? transaction)
    {
        using var command = Command(connection, transaction, "SELECT ISNULL(MAX(ExecutionOrder), 0) + 1 FROM [platform].[MigrationHistory]");
        return (int)command.ExecuteScalar()!;
    }

    internal SqlConnection OpenTenant(string databaseName) => OpenDatabase(databaseName);

    internal string TenantConnectionString(string databaseName) => ConnectionString(databaseName);

    internal SqlCommand TenantCommand(SqlConnection connection, SqlTransaction? transaction, string sql) => Command(connection, transaction, sql);

    internal bool TableExists(string databaseName, string schemaName, string tableName)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(schemaName, "^p_[a-z0-9_]+$")
            || !System.Text.RegularExpressions.Regex.IsMatch(tableName, "^[A-Za-z][A-Za-z0-9_]*$"))
            throw new OnboardingException(500, "invalid-database", "Table name is not valid.");
        using var connection = OpenDatabase(databaseName);
        using var command = Command(connection, null, "SELECT OBJECT_ID(@name, N'U')");
        command.Parameters.Add(new SqlParameter("@name", schemaName + "." + tableName));
        var value = command.ExecuteScalar();
        return value is not null and not DBNull;
    }

    private SqlConnection OpenDatabase(string databaseName)
    {
        TenantDatabaseNames.ValidateDatabase(databaseName);
        return Open(ConnectionString(databaseName));
    }

    private SqlConnection OpenMaster() => Open(MasterConnection());

    private SqlConnection Open(string connectionString)
    {
        var attempt = 0;
        while (true)
        {
            try
            {
                var connection = new SqlConnection(connectionString);
                connection.Open();
                return connection;
            }
            catch (SqlException exception) when (IsTransient(exception) && attempt < _options.RetryLimit)
            {
                attempt++;
                Thread.Sleep(TimeSpan.FromMilliseconds(200 * attempt));
            }
        }
    }

    private string MasterConnection()
    {
        if (_masterConnection is not null)
            return _masterConnection;
        var configured = _options.ConnectionString;
        _masterConnection = string.IsNullOrWhiteSpace(configured)
            ? SaaSManagementConnection.Resolve("master")
            : new SqlConnectionStringBuilder(configured) { InitialCatalog = "master" }.ConnectionString;
        return _masterConnection;
    }

    private string ConnectionString(string databaseName)
    {
        var builder = new SqlConnectionStringBuilder(MasterConnection()) { InitialCatalog = databaseName };
        return builder.ConnectionString;
    }

    private SqlCommand Command(SqlConnection connection, SqlTransaction? transaction, string sql)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandTimeout = _options.CommandTimeoutSeconds;
        command.CommandText = sql;
        return command;
    }

    private void Execute(SqlConnection connection, SqlTransaction? transaction, string sql, params SqlParameter[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandTimeout = _options.CommandTimeoutSeconds;
        command.CommandText = sql;
        foreach (var parameter in parameters)
            command.Parameters.Add(parameter);
        command.ExecuteNonQuery();
    }

    private static SqlParameter AmountParameter(decimal? amount)
    {
        var parameter = new SqlParameter("@amount", SqlDbType.Decimal) { Precision = 18, Scale = 2 };
        parameter.Value = (object?)amount ?? DBNull.Value;
        return parameter;
    }

    private static bool IsTransient(SqlException exception)
    {
        foreach (SqlError error in exception.Errors)
        {
            if (error.Number is -2 or 1205 or 233 or 10053 or 10054 or 10060 or 40197 or 40501 or 40613 or 49918 or 49919 or 49920)
                return true;
        }

        return false;
    }

    private static string Sanitize(string message)
    {
        if (message.Contains("Password=", StringComparison.OrdinalIgnoreCase) || message.Contains("Pwd=", StringComparison.OrdinalIgnoreCase))
            return "The database operation failed.";
        return message.Length > 500 ? message[..500] : message;
    }
}
