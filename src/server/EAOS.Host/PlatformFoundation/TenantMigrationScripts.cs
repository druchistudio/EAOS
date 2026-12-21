using System.Text.RegularExpressions;

namespace EAOS.Host.PlatformFoundation;

internal static class TenantMigrationScripts
{
    private static readonly Regex ForeignSchema = new("\\[(p_[a-z0-9_]+)\\]", RegexOptions.CultureInvariant);

    public static string Ownership(string schemaName)
    {
        var schema = TenantDatabaseNames.Bracket(schemaName);
        return $"""
            IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'{schemaName}')
                EXEC(N'CREATE SCHEMA {schema}');
            IF OBJECT_ID(N'{schema}.[Record]', N'U') IS NULL
            CREATE TABLE {schema}.[Record] (
                Id nvarchar(64) NOT NULL CONSTRAINT {TenantDatabaseNames.Bracket("PK_" + schemaName + "_Record")} PRIMARY KEY,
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
        var schema = TenantDatabaseNames.Bracket(schemaName);
        return $"""
            IF COL_LENGTH(N'{schemaName}.Record', N'Payload') IS NULL
                ALTER TABLE {schema}.[Record] ADD Payload nvarchar(max) NULL;
            """;
    }

    public static bool ReferencesForeignSchema(string sql, string schemaName)
    {
        foreach (Match match in ForeignSchema.Matches(sql))
        {
            if (!string.Equals(match.Groups[1].Value, schemaName, StringComparison.Ordinal))
                return true;
        }

        return false;
    }
}

internal sealed record TenantMigration(string Id, string PluginId, string PluginVersion, string SchemaName, string SchemaVersion, string Sql);

internal sealed record TenantMigrationStatus(
    string MigrationId,
    string PluginId,
    string PluginVersion,
    string SchemaName,
    string Status,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? FinishedAtUtc,
    string? ErrorMessage,
    int ExecutionOrder);
