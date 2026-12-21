using Microsoft.Data.SqlClient;

namespace EAOS.PluginInstallation;

/// <summary>
/// Durable SQL Server persistence for immutable plugin version records, operation state,
/// append-only operation events, and migration checkpoints.
/// Operation creation is serialized per installation with a transaction-owned application lock.
/// </summary>
public sealed class SqlPluginVersionManagementStore(string connectionString) : IPluginVersionManagementStore, IPluginActiveSchemaWatermarkReader
{
    private SqlConnection Open()
    {
        var connection = new SqlConnection(connectionString);
        connection.Open();
        return connection;
    }

    public PluginActiveSchemaWatermark? Get(Guid installationId, string pluginId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT InstallationId,PluginId,CurrentVersionRecordId,SchemaVersion,MigrationWatermark,UpdatedAt
            FROM installation.PluginActiveSchemaWatermark
            WHERE InstallationId=@installation AND PluginId=@plugin
            """;
        command.Parameters.AddWithValue("@installation", installationId);
        command.Parameters.AddWithValue("@plugin", pluginId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? new PluginActiveSchemaWatermark(
            reader.GetGuid(0), reader.GetString(1), reader.GetGuid(2), reader.GetString(3),
            reader.GetInt64(4), new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(5), DateTimeKind.Utc))) : null;
    }

    public PluginInstallationVersion? GetVersion(Guid versionRecordId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = VersionSelect + " WHERE VersionRecordId=@id";
        command.Parameters.AddWithValue("@id", versionRecordId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadVersion(reader) : null;
    }

    public IReadOnlyList<PluginInstallationVersion> ListVersions(Guid installationId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = VersionSelect + " WHERE InstallationId=@id ORDER BY RecordedAt DESC,VersionRecordId";
        command.Parameters.AddWithValue("@id", installationId);
        using var reader = command.ExecuteReader();
        var result = new List<PluginInstallationVersion>();
        while (reader.Read()) result.Add(ReadVersion(reader));
        return result;
    }

    public PluginInstallationVersion CreateVersion(PluginInstallationVersion version)
    {
        ValidateVersion(version);
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT installation.PluginInstallationVersion
            (VersionRecordId,InstallationId,PluginId,PluginVersion,RegistryReleaseId,PackageSha256,
             TrustedProviderId,State,MigrationWatermark,RecordedAt,Actor)
            VALUES(@id,@installation,@plugin,@version,@release,@digest,@provider,@state,@watermark,@recorded,@actor)
            """;
        BindVersion(command, version);
        command.ExecuteNonQuery();
        transaction.Commit();
        return version;
    }

    public PluginInstallationVersion TransitionVersionState(Guid versionRecordId,
        PluginInstallationVersionState expected, PluginInstallationVersionState next)
    {
        if (!AllowedVersionTransition(expected, next))
            throw new PluginInstallationException("invalid-version-transition", $"Version state transition {expected} -> {next} is not permitted.");
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE installation.PluginInstallationVersion WITH (UPDLOCK)
            SET State=@next
            WHERE VersionRecordId=@id AND State=@expected
            """;
        command.Parameters.AddWithValue("@next", next.ToString());
        command.Parameters.AddWithValue("@id", versionRecordId);
        command.Parameters.AddWithValue("@expected", expected.ToString());
        if (command.ExecuteNonQuery() != 1)
            throw new PluginInstallationException("version-state-conflict", "Plugin version was not found or its state changed concurrently.");
        transaction.Commit();
        return GetVersion(versionRecordId)!;
    }

    public (PluginInstallationVersion Source, PluginInstallationVersion Target) PromoteCurrentVersion(
        Guid installationId, Guid sourceVersionRecordId, Guid targetVersionRecordId,
        string schemaVersion, long migrationWatermark)
    {
        if (string.IsNullOrWhiteSpace(schemaVersion) || migrationWatermark < 0)
            throw new PluginInstallationException("invalid-active-schema-watermark", "A valid resulting schema version and nonnegative watermark are required.");
        try { _ = EAOS.Contracts.Identity.SemanticVersion.Parse(schemaVersion); }
        catch (ArgumentException)
        {
            throw new PluginInstallationException("invalid-active-schema-watermark", "Resulting tenant schema version must be valid semantic version data.");
        }

        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        var records = new Dictionary<Guid, PluginInstallationVersion>();
        using (var read = connection.CreateCommand())
        {
            read.Transaction = transaction;
            read.CommandText = VersionSelect + " WITH (UPDLOCK,HOLDLOCK) WHERE InstallationId=@installation AND VersionRecordId IN (@source,@target)";
            read.Parameters.AddWithValue("@installation", installationId);
            read.Parameters.AddWithValue("@source", sourceVersionRecordId);
            read.Parameters.AddWithValue("@target", targetVersionRecordId);
            using var reader = read.ExecuteReader();
            while (reader.Read()) { var item = ReadVersion(reader); records[item.VersionRecordId] = item; }
        }
        if (!records.TryGetValue(sourceVersionRecordId, out var source)
            || !records.TryGetValue(targetVersionRecordId, out var target)
            || source.PluginId != target.PluginId)
            throw new PluginInstallationException("version-record-mismatch", "Source and target version records must belong to the same plugin installation.");
        if (source.State == PluginInstallationVersionState.Previous && target.State == PluginInstallationVersionState.Current)
        {
            using var verify = connection.CreateCommand();
            verify.Transaction = transaction;
            verify.CommandText = "SELECT COUNT(1) FROM installation.PluginActiveSchemaWatermark WHERE InstallationId=@installation AND PluginId=@plugin AND CurrentVersionRecordId=@target AND SchemaVersion=@schema AND MigrationWatermark=@watermark";
            verify.Parameters.AddWithValue("@installation", installationId);
            verify.Parameters.AddWithValue("@plugin", target.PluginId);
            verify.Parameters.AddWithValue("@target", targetVersionRecordId);
            verify.Parameters.AddWithValue("@schema", schemaVersion);
            verify.Parameters.AddWithValue("@watermark", migrationWatermark);
            if (Convert.ToInt32(verify.ExecuteScalar()) != 1)
                throw new PluginInstallationException("active-schema-watermark-conflict", "Promoted version is not associated with the expected authoritative schema watermark.");
            transaction.Commit();
            return (source, target);
        }
        if (source.State != PluginInstallationVersionState.Current
            || target.State is not (PluginInstallationVersionState.Previous or PluginInstallationVersionState.Retained))
            throw new PluginInstallationException("version-state-conflict", "Version promotion requires a Current source and a Previous or Retained target.");

        using (var updateSource = connection.CreateCommand())
        {
            updateSource.Transaction = transaction;
            updateSource.CommandText = "UPDATE installation.PluginInstallationVersion SET State=N'Previous' WHERE VersionRecordId=@id AND State=N'Current'";
            updateSource.Parameters.AddWithValue("@id", sourceVersionRecordId);
            if (updateSource.ExecuteNonQuery() != 1) throw new PluginInstallationException("version-state-conflict", "Current source version changed concurrently.");
        }
        using (var updateTarget = connection.CreateCommand())
        {
            updateTarget.Transaction = transaction;
            updateTarget.CommandText = "UPDATE installation.PluginInstallationVersion SET State=N'Current' WHERE VersionRecordId=@id AND State=@expected";
            updateTarget.Parameters.AddWithValue("@id", targetVersionRecordId);
            updateTarget.Parameters.AddWithValue("@expected", target.State.ToString());
            if (updateTarget.ExecuteNonQuery() != 1) throw new PluginInstallationException("version-state-conflict", "Target version changed concurrently.");
        }
        using (var watermark = connection.CreateCommand())
        {
            watermark.Transaction = transaction;
            watermark.CommandText = """
                UPDATE installation.PluginActiveSchemaWatermark WITH (UPDLOCK,HOLDLOCK)
                SET CurrentVersionRecordId=@target,SchemaVersion=@schema,MigrationWatermark=@watermark,UpdatedAt=SYSUTCDATETIME()
                WHERE InstallationId=@installation AND PluginId=@plugin;
                IF @@ROWCOUNT=0
                    INSERT installation.PluginActiveSchemaWatermark
                    (InstallationId,PluginId,CurrentVersionRecordId,SchemaVersion,MigrationWatermark,UpdatedAt)
                    VALUES(@installation,@plugin,@target,@schema,@watermark,SYSUTCDATETIME());
                """;
            watermark.Parameters.AddWithValue("@installation", installationId);
            watermark.Parameters.AddWithValue("@plugin", target.PluginId);
            watermark.Parameters.AddWithValue("@target", targetVersionRecordId);
            watermark.Parameters.AddWithValue("@schema", schemaVersion);
            watermark.Parameters.AddWithValue("@watermark", migrationWatermark);
            watermark.ExecuteNonQuery();
        }
        transaction.Commit();
        return (GetVersion(sourceVersionRecordId)!, GetVersion(targetVersionRecordId)!);
    }

    public (PluginInstallationVersion Source, PluginInstallationVersion Target) PromoteCurrentVersion(
        Guid installationId, Guid sourceVersionRecordId, Guid targetVersionRecordId)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        var records = new Dictionary<Guid, PluginInstallationVersion>();
        using (var read = connection.CreateCommand())
        {
            read.Transaction = transaction;
            read.CommandText = VersionSelect + " WITH (UPDLOCK,HOLDLOCK) WHERE InstallationId=@installation AND VersionRecordId IN (@source,@target)";
            read.Parameters.AddWithValue("@installation", installationId);
            read.Parameters.AddWithValue("@source", sourceVersionRecordId);
            read.Parameters.AddWithValue("@target", targetVersionRecordId);
            using var reader = read.ExecuteReader();
            while (reader.Read())
            {
                var item = ReadVersion(reader);
                records[item.VersionRecordId] = item;
            }
        }

        if (!records.TryGetValue(sourceVersionRecordId, out var source)
            || !records.TryGetValue(targetVersionRecordId, out var target))
            throw new PluginInstallationException("version-record-mismatch", "Source and target version records must belong to the same installation.");
        if (source.PluginId != target.PluginId || source.InstallationId != installationId || target.InstallationId != installationId)
            throw new PluginInstallationException("version-record-mismatch", "Source and target version records do not belong to the same plugin installation.");

        if (source.State == PluginInstallationVersionState.Previous && target.State == PluginInstallationVersionState.Current)
        {
            transaction.Commit();
            return (source, target);
        }
        if (source.State != PluginInstallationVersionState.Current
            || target.State is not (PluginInstallationVersionState.Previous or PluginInstallationVersionState.Retained))
            throw new PluginInstallationException("version-state-conflict", "Version promotion requires a Current source and a Previous or Retained target.");

        using (var updateSource = connection.CreateCommand())
        {
            updateSource.Transaction = transaction;
            updateSource.CommandText = "UPDATE installation.PluginInstallationVersion SET State=N'Previous' WHERE VersionRecordId=@id AND State=N'Current'";
            updateSource.Parameters.AddWithValue("@id", sourceVersionRecordId);
            if (updateSource.ExecuteNonQuery() != 1)
                throw new PluginInstallationException("version-state-conflict", "Current source version changed concurrently.");
        }
        using (var updateTarget = connection.CreateCommand())
        {
            updateTarget.Transaction = transaction;
            updateTarget.CommandText = "UPDATE installation.PluginInstallationVersion SET State=N'Current' WHERE VersionRecordId=@id AND State=@expected";
            updateTarget.Parameters.AddWithValue("@id", targetVersionRecordId);
            updateTarget.Parameters.AddWithValue("@expected", target.State.ToString());
            if (updateTarget.ExecuteNonQuery() != 1)
                throw new PluginInstallationException("version-state-conflict", "Target version changed concurrently.");
        }
        transaction.Commit();
        return (GetVersion(sourceVersionRecordId)!, GetVersion(targetVersionRecordId)!);
    }

    public PluginVersionOperation? GetOperation(Guid operationId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = OperationSelect + " WHERE OperationId=@id";
        command.Parameters.AddWithValue("@id", operationId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadOperation(reader) : null;
    }

    public PluginVersionOperation? FindOperation(Guid installationId, string idempotencyKey)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = OperationSelect + " WHERE InstallationId=@installation AND IdempotencyKey=@key";
        command.Parameters.AddWithValue("@installation", installationId);
        command.Parameters.AddWithValue("@key", Require(idempotencyKey, "IdempotencyKey", 128));
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadOperation(reader) : null;
    }

    /// <summary>
    /// Returns the existing operation for a replay with the same key and identical intent.
    /// A different active operation for this installation is rejected.
    /// </summary>
    public PluginVersionOperation StartOperation(PluginVersionOperation operation)
    {
        ValidateOperation(operation);
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        AcquireInstallationLock(connection, transaction, operation.InstallationId);

        var existing = ReadOperationByKey(connection, transaction, operation.InstallationId, operation.IdempotencyKey);
        if (existing is not null)
        {
            if (existing.Kind != operation.Kind
                || existing.SourceVersionRecordId != operation.SourceVersionRecordId
                || existing.TargetVersionRecordId != operation.TargetVersionRecordId)
                throw new PluginInstallationException("idempotency-key-conflict", "The idempotency key was already used for a different plugin version operation.");
            transaction.Commit();
            return existing;
        }

        using (var active = connection.CreateCommand())
        {
            active.Transaction = transaction;
            active.CommandText = """
                SELECT TOP (1) OperationId FROM installation.PluginVersionOperation WITH (UPDLOCK,HOLDLOCK)
                WHERE InstallationId=@installation AND Status NOT IN
                (N'Completed',N'RolledBack',N'Failed',N'NeedsIntervention')
                """;
            active.Parameters.AddWithValue("@installation", operation.InstallationId);
            if (active.ExecuteScalar() is not null)
                throw new PluginInstallationException("operation-in-progress", "A non-terminal version operation already exists for this plugin installation.");
        }

        using (var insert = connection.CreateCommand())
        {
            insert.Transaction = transaction;
            insert.CommandText = """
                INSERT installation.PluginVersionOperation
                (OperationId,InstallationId,Kind,Status,SourceVersionRecordId,TargetVersionRecordId,
                 IdempotencyKey,ConcurrencyToken,CreatedAt,UpdatedAt,Actor,FailureCode,FailureDetail)
                VALUES(@id,@installation,@kind,@status,@source,@target,@key,@token,@created,@updated,@actor,@failureCode,@failureDetail)
                """;
            BindOperation(insert, operation);
            insert.ExecuteNonQuery();
        }

        InsertEvent(connection, transaction, operation.OperationId, operation.Status, operation.Status,
            0, operation.Actor, "Version operation requested.", operation.CreatedAt);
        transaction.Commit();
        return operation;
    }

    public PluginVersionOperation TransitionOperation(Guid operationId, long expectedConcurrencyToken,
        PluginVersionOperationStatus next, string actor, string reason,
        string? failureCode = null, string? failureDetail = null)
    {
        actor = Require(actor, "Actor", 128);
        reason = Require(reason, "Reason", 1000);
        if (failureCode?.Length > 80 || failureDetail?.Length > 2000)
            throw new PluginInstallationException("invalid-request", "Failure information exceeds the supported length.");

        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        PluginVersionOperation current;
        using (var read = connection.CreateCommand())
        {
            read.Transaction = transaction;
            read.CommandText = OperationSelect + " WITH (UPDLOCK,HOLDLOCK) WHERE OperationId=@id";
            read.Parameters.AddWithValue("@id", operationId);
            using var reader = read.ExecuteReader();
            if (!reader.Read()) throw new PluginInstallationException("operation-not-found", "Plugin version operation was not found.");
            current = ReadOperation(reader);
        }

        if (current.ConcurrencyToken != expectedConcurrencyToken)
            throw new PluginInstallationException("operation-concurrency-conflict", "Plugin version operation was changed by another request.");
        if (!PluginVersionOperationPolicy.CanTransition(current.Status, next))
            throw new PluginInstallationException("invalid-operation-transition", $"Operation transition {current.Status} -> {next} is not permitted.");

        var now = DateTimeOffset.UtcNow;
        using (var update = connection.CreateCommand())
        {
            update.Transaction = transaction;
            update.CommandText = """
                UPDATE installation.PluginVersionOperation
                SET Status=@next,ConcurrencyToken=ConcurrencyToken+1,UpdatedAt=@updated,Actor=@actor,
                    FailureCode=@failureCode,FailureDetail=@failureDetail
                WHERE OperationId=@id AND ConcurrencyToken=@token
                """;
            update.Parameters.AddWithValue("@next", next.ToString());
            update.Parameters.AddWithValue("@updated", now.UtcDateTime);
            update.Parameters.AddWithValue("@actor", actor);
            update.Parameters.AddWithValue("@failureCode", (object?)failureCode ?? DBNull.Value);
            update.Parameters.AddWithValue("@failureDetail", (object?)failureDetail ?? DBNull.Value);
            update.Parameters.AddWithValue("@id", operationId);
            update.Parameters.AddWithValue("@token", expectedConcurrencyToken);
            if (update.ExecuteNonQuery() != 1)
                throw new PluginInstallationException("operation-concurrency-conflict", "Plugin version operation changed concurrently.");
        }

        var sequence = ReadNextSequence(connection, transaction, operationId);
        InsertEvent(connection, transaction, operationId, current.Status, next, sequence, actor, reason, now);
        transaction.Commit();
        return GetOperation(operationId)!;
    }

    public IReadOnlyList<PluginVersionOperationEvent> GetEvents(Guid operationId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT EventId,OperationId,FromStatus,ToStatus,Sequence,Actor,Reason,OccurredAt
            FROM installation.PluginVersionOperationEvent WHERE OperationId=@id ORDER BY Sequence
            """;
        command.Parameters.AddWithValue("@id", operationId);
        using var reader = command.ExecuteReader();
        var result = new List<PluginVersionOperationEvent>();
        while (reader.Read())
            result.Add(new PluginVersionOperationEvent(reader.GetGuid(0), reader.GetGuid(1),
                Enum.Parse<PluginVersionOperationStatus>(reader.GetString(2)),
                Enum.Parse<PluginVersionOperationStatus>(reader.GetString(3)), reader.GetInt64(4),
                reader.GetString(5), reader.GetString(6), Utc(reader.GetDateTime(7))));
        return result;
    }

    public PluginVersionMigrationCheckpoint AddCheckpoint(PluginVersionMigrationCheckpoint checkpoint)
    {
        ValidateCheckpoint(checkpoint);
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT installation.PluginVersionMigrationCheckpoint
            (CheckpointId,OperationId,MigrationId,PluginId,PluginVersion,Status,Watermark,FailureCode,FailureDetail,OccurredAt)
            VALUES(@id,@operation,@migration,@plugin,@version,@status,@watermark,@failureCode,@failureDetail,@occurred)
            """;
        command.Parameters.AddWithValue("@id", checkpoint.CheckpointId);
        command.Parameters.AddWithValue("@operation", checkpoint.OperationId);
        command.Parameters.AddWithValue("@migration", checkpoint.MigrationId);
        command.Parameters.AddWithValue("@plugin", checkpoint.PluginId);
        command.Parameters.AddWithValue("@version", checkpoint.PluginVersion);
        command.Parameters.AddWithValue("@status", checkpoint.Status);
        command.Parameters.AddWithValue("@watermark", checkpoint.Watermark);
        command.Parameters.AddWithValue("@failureCode", (object?)checkpoint.FailureCode ?? DBNull.Value);
        command.Parameters.AddWithValue("@failureDetail", (object?)checkpoint.FailureDetail ?? DBNull.Value);
        command.Parameters.AddWithValue("@occurred", checkpoint.OccurredAt.UtcDateTime);
        command.ExecuteNonQuery();
        transaction.Commit();
        return checkpoint;
    }

    public IReadOnlyList<PluginVersionMigrationCheckpoint> GetCheckpoints(Guid operationId)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT CheckpointId,OperationId,MigrationId,PluginId,PluginVersion,Status,Watermark,
                   FailureCode,FailureDetail,OccurredAt
            FROM installation.PluginVersionMigrationCheckpoint WHERE OperationId=@id
            ORDER BY Watermark,OccurredAt,CheckpointId
            """;
        command.Parameters.AddWithValue("@id", operationId);
        using var reader = command.ExecuteReader();
        var result = new List<PluginVersionMigrationCheckpoint>();
        while (reader.Read())
            result.Add(new PluginVersionMigrationCheckpoint(reader.GetGuid(0), reader.GetGuid(1),
                reader.GetString(2), reader.GetString(3), reader.GetString(4), reader.GetString(5),
                reader.GetInt64(6), reader.IsDBNull(7) ? null : reader.GetString(7),
                reader.IsDBNull(8) ? null : reader.GetString(8), Utc(reader.GetDateTime(9))));
        return result;
    }

    private static void AcquireInstallationLock(SqlConnection connection, SqlTransaction transaction, Guid installationId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock
                @Resource=@resource,@LockMode=N'Exclusive',@LockOwner=N'Transaction',@LockTimeout=30000;
            IF @result < 0 THROW 51400, 'Could not acquire plugin version operation lock.', 1;
            """;
        command.Parameters.AddWithValue("@resource", "EAOS:PluginVersionOperation:" + installationId.ToString("N"));
        command.CommandTimeout = 35;
        command.ExecuteNonQuery();
    }

    private static PluginVersionOperation? ReadOperationByKey(SqlConnection connection, SqlTransaction transaction,
        Guid installationId, string key)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = OperationSelect + " WITH (UPDLOCK,HOLDLOCK) WHERE InstallationId=@installation AND IdempotencyKey=@key";
        command.Parameters.AddWithValue("@installation", installationId);
        command.Parameters.AddWithValue("@key", key);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadOperation(reader) : null;
    }

    private static long ReadNextSequence(SqlConnection connection, SqlTransaction transaction, Guid operationId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT ISNULL(MAX(Sequence),-1)+1 FROM installation.PluginVersionOperationEvent WHERE OperationId=@id";
        command.Parameters.AddWithValue("@id", operationId);
        return Convert.ToInt64(command.ExecuteScalar());
    }

    private static void InsertEvent(SqlConnection connection, SqlTransaction transaction, Guid operationId,
        PluginVersionOperationStatus from, PluginVersionOperationStatus to, long sequence,
        string actor, string reason, DateTimeOffset occurredAt)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT installation.PluginVersionOperationEvent
            (EventId,OperationId,FromStatus,ToStatus,Sequence,Actor,Reason,OccurredAt)
            VALUES(@id,@operation,@from,@to,@sequence,@actor,@reason,@occurred)
            """;
        command.Parameters.AddWithValue("@id", Guid.NewGuid());
        command.Parameters.AddWithValue("@operation", operationId);
        command.Parameters.AddWithValue("@from", from.ToString());
        command.Parameters.AddWithValue("@to", to.ToString());
        command.Parameters.AddWithValue("@sequence", sequence);
        command.Parameters.AddWithValue("@actor", actor);
        command.Parameters.AddWithValue("@reason", reason);
        command.Parameters.AddWithValue("@occurred", occurredAt.UtcDateTime);
        command.ExecuteNonQuery();
    }

    private const string VersionSelect = """
        SELECT VersionRecordId,InstallationId,PluginId,PluginVersion,RegistryReleaseId,PackageSha256,
               TrustedProviderId,State,MigrationWatermark,RecordedAt,Actor
        FROM installation.PluginInstallationVersion
        """;

    private const string OperationSelect = """
        SELECT OperationId,InstallationId,Kind,Status,SourceVersionRecordId,TargetVersionRecordId,
               IdempotencyKey,ConcurrencyToken,CreatedAt,UpdatedAt,Actor,FailureCode,FailureDetail
        FROM installation.PluginVersionOperation
        """;

    private static PluginInstallationVersion ReadVersion(SqlDataReader r) => new(
        r.GetGuid(0), r.GetGuid(1), r.GetString(2), r.GetString(3), r.GetGuid(4), r.GetString(5),
        r.GetString(6), Enum.Parse<PluginInstallationVersionState>(r.GetString(7)),
        r.GetInt64(8), Utc(r.GetDateTime(9)), r.GetString(10));

    private static PluginVersionOperation ReadOperation(SqlDataReader r) => new(
        r.GetGuid(0), r.GetGuid(1), Enum.Parse<PluginVersionOperationKind>(r.GetString(2)),
        Enum.Parse<PluginVersionOperationStatus>(r.GetString(3)), r.GetGuid(4), r.GetGuid(5),
        r.GetString(6), r.GetInt64(7), Utc(r.GetDateTime(8)), Utc(r.GetDateTime(9)),
        r.GetString(10), r.IsDBNull(11) ? null : r.GetString(11), r.IsDBNull(12) ? null : r.GetString(12));

    private static DateTimeOffset Utc(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));

    private static void BindVersion(SqlCommand c, PluginInstallationVersion x)
    {
        c.Parameters.AddWithValue("@id", x.VersionRecordId);
        c.Parameters.AddWithValue("@installation", x.InstallationId);
        c.Parameters.AddWithValue("@plugin", x.PluginId);
        c.Parameters.AddWithValue("@version", x.Version);
        c.Parameters.AddWithValue("@release", x.RegistryReleaseId);
        c.Parameters.AddWithValue("@digest", x.PackageSha256);
        c.Parameters.AddWithValue("@provider", x.TrustedProviderId);
        c.Parameters.AddWithValue("@state", x.State.ToString());
        c.Parameters.AddWithValue("@watermark", x.MigrationWatermark);
        c.Parameters.AddWithValue("@recorded", x.RecordedAt.UtcDateTime);
        c.Parameters.AddWithValue("@actor", x.Actor);
    }

    private static void BindOperation(SqlCommand c, PluginVersionOperation x)
    {
        c.Parameters.AddWithValue("@id", x.OperationId);
        c.Parameters.AddWithValue("@installation", x.InstallationId);
        c.Parameters.AddWithValue("@kind", x.Kind.ToString());
        c.Parameters.AddWithValue("@status", x.Status.ToString());
        c.Parameters.AddWithValue("@source", x.SourceVersionRecordId);
        c.Parameters.AddWithValue("@target", x.TargetVersionRecordId);
        c.Parameters.AddWithValue("@key", x.IdempotencyKey);
        c.Parameters.AddWithValue("@token", x.ConcurrencyToken);
        c.Parameters.AddWithValue("@created", x.CreatedAt.UtcDateTime);
        c.Parameters.AddWithValue("@updated", x.UpdatedAt.UtcDateTime);
        c.Parameters.AddWithValue("@actor", x.Actor);
        c.Parameters.AddWithValue("@failureCode", (object?)x.FailureCode ?? DBNull.Value);
        c.Parameters.AddWithValue("@failureDetail", (object?)x.FailureDetail ?? DBNull.Value);
    }

    private static bool AllowedVersionTransition(PluginInstallationVersionState from, PluginInstallationVersionState to) =>
        (from, to) is
            (PluginInstallationVersionState.Current, PluginInstallationVersionState.Previous) or
            (PluginInstallationVersionState.Current, PluginInstallationVersionState.Retained) or
            (PluginInstallationVersionState.Previous, PluginInstallationVersionState.Current) or
            (PluginInstallationVersionState.Previous, PluginInstallationVersionState.Retained) or
            (PluginInstallationVersionState.Previous, PluginInstallationVersionState.Retired) or
            (PluginInstallationVersionState.Retained, PluginInstallationVersionState.Current) or
            (PluginInstallationVersionState.Retained, PluginInstallationVersionState.Previous) or
            (PluginInstallationVersionState.Retained, PluginInstallationVersionState.Retired);

    private static void ValidateVersion(PluginInstallationVersion x)
    {
        Require(x.PluginId, "PluginId", 64);
        Require(x.Version, "Version", 32);
        Require(x.TrustedProviderId, "TrustedProviderId", 128);
        Require(x.Actor, "Actor", 128);
        if (x.VersionRecordId == Guid.Empty || x.InstallationId == Guid.Empty || x.RegistryReleaseId == Guid.Empty)
            throw new PluginInstallationException("invalid-request", "Version, installation, and registry release IDs are required.");
        if (x.PackageSha256.Length != 64 || x.PackageSha256.Any(ch => !Uri.IsHexDigit(ch)) || x.PackageSha256 != x.PackageSha256.ToLowerInvariant())
            throw new PluginInstallationException("invalid-request", "PackageSha256 must be a lowercase SHA-256 digest.");
        if (x.MigrationWatermark < 0) throw new PluginInstallationException("invalid-request", "MigrationWatermark cannot be negative.");
    }

    private static void ValidateOperation(PluginVersionOperation x)
    {
        Require(x.IdempotencyKey, "IdempotencyKey", 128);
        Require(x.Actor, "Actor", 128);
        if (x.OperationId == Guid.Empty || x.InstallationId == Guid.Empty
            || x.SourceVersionRecordId == Guid.Empty || x.TargetVersionRecordId == Guid.Empty
            || x.SourceVersionRecordId == x.TargetVersionRecordId)
            throw new PluginInstallationException("invalid-request", "Operation and distinct source/target version IDs are required.");
        if (x.Status != PluginVersionOperationStatus.Requested || x.ConcurrencyToken != 0)
            throw new PluginInstallationException("invalid-request", "A new operation must start in Requested state with concurrency token zero.");
        if (x.FailureCode?.Length > 80 || x.FailureDetail?.Length > 2000)
            throw new PluginInstallationException("invalid-request", "Failure information exceeds the supported length.");
    }

    private static void ValidateCheckpoint(PluginVersionMigrationCheckpoint x)
    {
        Require(x.MigrationId, "MigrationId", 256);
        Require(x.PluginId, "PluginId", 64);
        Require(x.PluginVersion, "PluginVersion", 32);
        if (x.CheckpointId == Guid.Empty || x.OperationId == Guid.Empty || x.Watermark < 0
            || x.Status is not ("Started" or "Succeeded" or "Failed"))
            throw new PluginInstallationException("invalid-request", "Migration checkpoint identity, status, or watermark is invalid.");
        if (x.FailureCode?.Length > 80 || x.FailureDetail?.Length > 2000)
            throw new PluginInstallationException("invalid-request", "Checkpoint failure information exceeds the supported length.");
    }

    private static string Require(string value, string name, int max)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > max)
            throw new PluginInstallationException("invalid-request", $"{name} is required and must not exceed {max} characters.");
        return value.Trim();
    }
}

/// <summary>Contract for durable version ledger and operation journal persistence.</summary>
public interface IPluginVersionManagementStore
{
    PluginInstallationVersion? GetVersion(Guid versionRecordId);
    IReadOnlyList<PluginInstallationVersion> ListVersions(Guid installationId);
    PluginInstallationVersion CreateVersion(PluginInstallationVersion version);
    PluginInstallationVersion TransitionVersionState(Guid versionRecordId, PluginInstallationVersionState expected, PluginInstallationVersionState next);
    (PluginInstallationVersion Source, PluginInstallationVersion Target) PromoteCurrentVersion(Guid installationId, Guid sourceVersionRecordId, Guid targetVersionRecordId);
    (PluginInstallationVersion Source, PluginInstallationVersion Target) PromoteCurrentVersion(Guid installationId, Guid sourceVersionRecordId, Guid targetVersionRecordId, string schemaVersion, long migrationWatermark)
        => PromoteCurrentVersion(installationId, sourceVersionRecordId, targetVersionRecordId);
    PluginVersionOperation? GetOperation(Guid operationId);
    PluginVersionOperation? FindOperation(Guid installationId, string idempotencyKey);
    PluginVersionOperation StartOperation(PluginVersionOperation operation);
    PluginVersionOperation TransitionOperation(Guid operationId, long expectedConcurrencyToken, PluginVersionOperationStatus next,
        string actor, string reason, string? failureCode = null, string? failureDetail = null);
    IReadOnlyList<PluginVersionOperationEvent> GetEvents(Guid operationId);
    PluginVersionMigrationCheckpoint AddCheckpoint(PluginVersionMigrationCheckpoint checkpoint);
    IReadOnlyList<PluginVersionMigrationCheckpoint> GetCheckpoints(Guid operationId);
}
