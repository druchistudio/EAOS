using System.Text.RegularExpressions;

namespace EAOS.PluginPlatform.Contributions;

/// <summary>
/// Generic plugin-schema helpers. These scripts create a plugin-owned schema and a Record table.
/// They do not name a plugin and they do not contain business tables.
/// </summary>
public static class PluginTenantSchema
{
    public static string Ownership(string schemaName)
    {
        RequireSchema(schemaName);
        var schema = "[" + schemaName + "]";
        return $"""
            IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'{schemaName}')
                EXEC(N'CREATE SCHEMA {schema}');
            IF OBJECT_ID(N'{schemaName}.[Record]', N'U') IS NULL
            CREATE TABLE {schema}.[Record] (
                Id nvarchar(64) NOT NULL CONSTRAINT [PK_{schemaName}_Record] PRIMARY KEY,
                Kind nvarchar(40) NOT NULL,
                Title nvarchar(200) NOT NULL,
                ReferenceId nvarchar(64) NULL,
                Amount decimal(18, 2) NULL,
                LinkedRecordId nvarchar(64) NULL,
                Payload nvarchar(max) NULL,
                CreatedAtUtc datetimeoffset NOT NULL
            );
            """;
    }

    public static string RecordPayload(string schemaName)
    {
        RequireSchema(schemaName);
        var schema = "[" + schemaName + "]";
        return $"""
            IF COL_LENGTH(N'{schemaName}.Record', N'Payload') IS NULL
                ALTER TABLE {schema}.[Record] ADD Payload nvarchar(max) NULL;
            """;
    }

    public static string OwnershipAndPayload(string schemaName) =>
        Ownership(schemaName) + RecordPayload(schemaName);

    private static void RequireSchema(string schemaName)
    {
        if (!Regex.IsMatch(schemaName ?? "", "^p_[a-z][a-z0-9_]*$"))
            throw new ArgumentException("Plugin schema name must use the platform plugin schema pattern.", nameof(schemaName));
    }
}
