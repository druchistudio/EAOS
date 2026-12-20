using System.Data;
using System.Text.Json;
using EAOS.Contracts.Metadata;
using EAOS.Metadata;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformAuthoring;

/// <summary>
/// SQL Server-backed canonical metadata repository for SaaSManagementDB.
/// The file repository is used only as a one-time, non-destructive migration source.
/// </summary>
public sealed class SqlPluginMetadataRepository : IPluginMetadataRepository
{
    private const string DocumentKind = "eaos.metadata.plugin-definitions";
    private const int DocumentSchema = 1;
    private static readonly JsonSerializerOptions Json = FilePluginMetadataRepository.CreateSerializerOptions();
    private readonly Func<SqlConnection> _connectionFactory;
    private readonly FilePluginMetadataRepository _migrationSource;

    public event Action? Changed;

    public SqlPluginMetadataRepository(Func<SqlConnection> connectionFactory, string legacyDirectory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
        _migrationSource = new FilePluginMetadataRepository(legacyDirectory);
    }

    public bool Exists(string pluginId)
    {
        if (ReadDocument(pluginId) is not null)
            return true;
        if (!_migrationSource.Exists(pluginId))
            return false;
        _ = List(pluginId);
        return true;
    }

    public IReadOnlyList<MetadataDefinitionRecord> List(string pluginId)
    {
        var document = ReadDocument(pluginId);
        if (document is not null)
            return document.Definitions;

        if (!_migrationSource.Exists(pluginId))
            return [];

        // Preserve the original JSON file as a recovery copy. SQL becomes authoritative after this write.
        var legacyDefinitions = _migrationSource.List(pluginId);
        Save(pluginId, legacyDefinitions);
        return legacyDefinitions;
    }

    public void Save(string pluginId, IReadOnlyList<MetadataDefinitionRecord> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        FilePluginMetadataRepository.ValidateDocument(pluginId, definitions);
        var document = new PluginMetadataDefinitionDocument
        {
            PluginId = pluginId,
            Definitions = definitions.ToList()
        };
        var json = JsonSerializer.Serialize(document, Json);

        using var connection = _connectionFactory();
        connection.Open();
        EnsureTable(connection);
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                IF EXISTS
                (
                    SELECT 1
                    FROM [control].[PluginMetadataDefinition] WITH (UPDLOCK, HOLDLOCK)
                    WHERE [PluginId] = @PluginId
                )
                BEGIN
                    UPDATE [control].[PluginMetadataDefinition]
                    SET [DocumentKind] = @DocumentKind,
                        [DocumentSchema] = @DocumentSchema,
                        [Document] = @Document,
                        [UpdatedAtUtc] = SYSUTCDATETIME()
                    WHERE [PluginId] = @PluginId;
                END
                ELSE
                BEGIN
                    INSERT INTO [control].[PluginMetadataDefinition]
                        ([PluginId], [DocumentKind], [DocumentSchema], [Document], [UpdatedAtUtc])
                    VALUES
                        (@PluginId, @DocumentKind, @DocumentSchema, @Document, SYSUTCDATETIME());
                END
                """;
            command.Parameters.Add(new SqlParameter("@PluginId", SqlDbType.NVarChar, 64) { Value = pluginId });
            command.Parameters.Add(new SqlParameter("@DocumentKind", SqlDbType.NVarChar, 80) { Value = DocumentKind });
            command.Parameters.Add(new SqlParameter("@DocumentSchema", SqlDbType.Int) { Value = DocumentSchema });
            command.Parameters.Add(new SqlParameter("@Document", SqlDbType.NVarChar, -1) { Value = json });
            command.ExecuteNonQuery();
        }
        transaction.Commit();
        Changed?.Invoke();
    }

    private PluginMetadataDefinitionDocument? ReadDocument(string pluginId)
    {
        using var connection = _connectionFactory();
        connection.Open();
        EnsureTable(connection);
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT [Document]
            FROM [control].[PluginMetadataDefinition]
            WHERE [PluginId] = @PluginId
            """;
        command.Parameters.Add(new SqlParameter("@PluginId", SqlDbType.NVarChar, 64) { Value = pluginId });
        var value = command.ExecuteScalar();
        if (value is null or DBNull)
            return null;

        PluginMetadataDefinitionDocument? document;
        try
        {
            document = JsonSerializer.Deserialize<PluginMetadataDefinitionDocument>(Convert.ToString(value) ?? "", Json);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("SQL plugin metadata document contains invalid JSON.", exception);
        }

        if (document is null || document.DocumentKind != DocumentKind || document.DocumentSchema != DocumentSchema)
            throw new InvalidDataException("SQL plugin metadata document kind or schema is not supported.");
        if (!string.Equals(document.PluginId, pluginId, StringComparison.Ordinal))
            throw new InvalidDataException("SQL plugin metadata document identity does not match the requested plugin.");
        document.Definitions ??= [];
        FilePluginMetadataRepository.ValidateDocument(pluginId, document.Definitions);
        return document;
    }

    private static void EnsureTable(SqlConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            IF SCHEMA_ID(N'control') IS NULL
                EXEC(N'CREATE SCHEMA [control]');
            IF OBJECT_ID(N'[control].[PluginMetadataDefinition]', N'U') IS NULL
            BEGIN
                CREATE TABLE [control].[PluginMetadataDefinition]
                (
                    [PluginId] nvarchar(64) NOT NULL
                        CONSTRAINT [PK_control_PluginMetadataDefinition] PRIMARY KEY,
                    [DocumentKind] nvarchar(80) NOT NULL,
                    [DocumentSchema] int NOT NULL,
                    [Document] nvarchar(max) NOT NULL,
                    [UpdatedAtUtc] datetime2(7) NOT NULL
                        CONSTRAINT [DF_control_PluginMetadataDefinition_UpdatedAtUtc] DEFAULT SYSUTCDATETIME(),
                    CONSTRAINT [FK_control_PluginMetadataDefinition_Plugin]
                        FOREIGN KEY ([PluginId]) REFERENCES [control].[Plugin] ([Id])
                );
            END
            """;
        command.ExecuteNonQuery();
    }
}
