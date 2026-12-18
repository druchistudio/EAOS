using System.Text;
using System.Text.RegularExpressions;

namespace EAOS.Plugins.GST;

public sealed record GstCapabilityRecord(
    string Id,
    string Kind,
    string? RegistrationCode,
    string? LinkedRegistrationId,
    bool? EnableEinvoice,
    bool? EnableEwayBill);

public sealed record GstCapabilityMigrationReport(
    IReadOnlyList<GstCapabilityRecord> Registrations,
    IReadOnlyList<GstCapabilityRecord> PreservedConfigurations);

/// <summary>
/// Adds registration capability columns and copies configuration flags only when one configuration
/// identifies exactly one registration. Unmatched configuration rows stay in place.
/// </summary>
public static class GstRegistrationCapabilityMigration
{
    public const string Id = "20261214220800_GstRegistrationCapabilities";

    public const string ValuesId = "20261214222000_GstRegistrationCapabilityValues";

    public static string Script(string schemaName = GstSchemaMigration.SchemaName)
    {
        var schema = QualifiedSchema(schemaName);
        return ColumnScript(schemaName, schema) + ValuesScript(schemaName, schema);
    }

    public static string ValuesOnlyScript(string schemaName = GstSchemaMigration.SchemaName)
    {
        var schema = QualifiedSchema(schemaName);
        return ValuesScript(schemaName, schema);
    }

    private static string QualifiedSchema(string schemaName)
    {
        if (!Regex.IsMatch(schemaName, "^p_[a-z][a-z0-9_]*$"))
            throw new ArgumentException("GST schema name must use the platform plugin schema pattern.", nameof(schemaName));
        return "[" + schemaName + "]";
    }

    private static string ColumnScript(string schemaName, string schema)
    {
        var builder = new StringBuilder();
        builder.Append("IF OBJECT_ID(N'").Append(schemaName).Append(".GstRegistration', N'U') IS NOT NULL").AppendLine();
        builder.AppendLine("BEGIN");
        builder.Append("    IF COL_LENGTH(N'").Append(schemaName).Append(".GstRegistration', N'EnableEinvoice') IS NULL").AppendLine();
        builder.Append("        ALTER TABLE ").Append(schema).Append(".[GstRegistration] ADD EnableEinvoice bit NOT NULL CONSTRAINT [DF_").Append(schemaName).Append("_GstRegistration_EnableEinvoice] DEFAULT 0;").AppendLine();
        builder.Append("    IF COL_LENGTH(N'").Append(schemaName).Append(".GstRegistration', N'EnableEwayBill') IS NULL").AppendLine();
        builder.Append("        ALTER TABLE ").Append(schema).Append(".[GstRegistration] ADD EnableEwayBill bit NOT NULL CONSTRAINT [DF_").Append(schemaName).Append("_GstRegistration_EnableEwayBill] DEFAULT 0;").AppendLine();
        builder.AppendLine("END;");
        return builder.ToString();
    }

    private static string ValuesScript(string schemaName, string schema)
    {
        var builder = new StringBuilder();
        builder.Append("IF OBJECT_ID(N'").Append(schemaName).Append(".Record', N'U') IS NOT NULL AND COL_LENGTH(N'").Append(schemaName).Append(".Record', N'Payload') IS NOT NULL").AppendLine();
        builder.AppendLine("BEGIN");
        builder.AppendLine("    UPDATE registration");
        builder.Append("    SET Payload = JSON_MODIFY(JSON_MODIFY(registration.Payload, '$.enableEinvoice', configuration.Einvoice), '$.enableEwayBill', configuration.Eway)").AppendLine();
        builder.Append("    FROM ").Append(schema).Append(".[Record] registration").AppendLine();
        builder.AppendLine("    INNER JOIN (");
        builder.Append("        SELECT Id, JSON_VALUE(Payload, '$.registrationCode') AS Code FROM ").Append(schema).Append(".[Record]").AppendLine();
        builder.AppendLine("        WHERE Kind = N'gst-registration' AND ISJSON(Payload) = 1");
        builder.AppendLine("    ) reg ON reg.Id = registration.Id");
        builder.AppendLine("    INNER JOIN (");
        builder.Append("        SELECT JSON_VALUE(Payload, '$.registrationCode') AS Code, JSON_VALUE(Payload, '$.enableEinvoice') AS Einvoice, JSON_VALUE(Payload, '$.enableEwayBill') AS Eway").AppendLine();
        builder.Append("        FROM ").Append(schema).Append(".[Record]").AppendLine();
        builder.AppendLine("        WHERE Kind = N'gst-configuration' AND ISJSON(Payload) = 1 AND JSON_VALUE(Payload, '$.registrationCode') IS NOT NULL");
        builder.AppendLine("    ) configuration ON configuration.Code = reg.Code");
        builder.AppendLine("    WHERE JSON_VALUE(registration.Payload, '$.enableEinvoice') IS NULL");
        builder.AppendLine("      AND JSON_VALUE(registration.Payload, '$.enableEwayBill') IS NULL");
        builder.AppendLine("      AND reg.Code IS NOT NULL");
        builder.Append("      AND (SELECT COUNT(*) FROM ").Append(schema).Append(".[Record] candidate WHERE candidate.Kind = N'gst-registration' AND ISJSON(candidate.Payload) = 1 AND JSON_VALUE(candidate.Payload, '$.registrationCode') = reg.Code) = 1").AppendLine();
        builder.Append("      AND (SELECT COUNT(*) FROM ").Append(schema).Append(".[Record] candidate WHERE candidate.Kind = N'gst-configuration' AND ISJSON(candidate.Payload) = 1 AND JSON_VALUE(candidate.Payload, '$.registrationCode') = reg.Code) = 1;").AppendLine();
        builder.Append("    UPDATE ").Append(schema).Append(".[Record]").AppendLine();
        builder.AppendLine("    SET Payload = JSON_MODIFY(JSON_MODIFY(Payload, '$.enableEinvoice', 'false'), '$.enableEwayBill', 'false')");
        builder.AppendLine("    WHERE Kind = N'gst-registration' AND ISJSON(Payload) = 1");
        builder.AppendLine("      AND JSON_VALUE(Payload, '$.enableEinvoice') IS NULL");
        builder.AppendLine("      AND JSON_VALUE(Payload, '$.enableEwayBill') IS NULL;");
        builder.AppendLine("END;");
        return builder.ToString();
    }

    public static GstCapabilityMigrationReport Relocate(IReadOnlyList<GstCapabilityRecord> records)
    {
        var registrations = records.Where(record => record.Kind == "gst-registration").ToList();
        var configurations = records.Where(record => record.Kind == "gst-configuration").ToList();
        var updated = registrations.ToDictionary(record => record.Id, record => record);
        var matches = new List<(GstCapabilityRecord Configuration, GstCapabilityRecord Registration)>();
        foreach (var configuration in configurations)
        {
            var found = MatchingRegistrations(registrations, configuration);
            if (found.Count == 1)
                matches.Add((configuration, found[0]));
        }

        foreach (var group in matches.GroupBy(match => match.Registration.Id))
        {
            if (group.Count() != 1)
                continue;
            var pair = group.Single();
            var current = updated[pair.Registration.Id];
            if (current.EnableEinvoice is not null || current.EnableEwayBill is not null)
                continue;
            updated[current.Id] = current with
            {
                EnableEinvoice = pair.Configuration.EnableEinvoice ?? false,
                EnableEwayBill = pair.Configuration.EnableEwayBill ?? false
            };
        }

        foreach (var id in updated.Keys.ToList())
        {
            var current = updated[id];
            if (current.EnableEinvoice is null || current.EnableEwayBill is null)
                updated[id] = current with
                {
                    EnableEinvoice = current.EnableEinvoice ?? false,
                    EnableEwayBill = current.EnableEwayBill ?? false
                };
        }

        return new GstCapabilityMigrationReport(updated.Values.ToList(), configurations);
    }

    private static List<GstCapabilityRecord> MatchingRegistrations(IReadOnlyList<GstCapabilityRecord> registrations, GstCapabilityRecord configuration)
    {
        var byId = string.IsNullOrWhiteSpace(configuration.LinkedRegistrationId)
            ? []
            : registrations.Where(record => record.Id == configuration.LinkedRegistrationId).ToList();
        var byCode = string.IsNullOrWhiteSpace(configuration.RegistrationCode)
            ? []
            : registrations.Where(record => string.Equals(record.RegistrationCode, configuration.RegistrationCode, StringComparison.Ordinal)).ToList();
        if (byId.Count > 0 && byCode.Count > 0)
        {
            var ids = byId.Select(record => record.Id).ToHashSet(StringComparer.Ordinal);
            return ids.SetEquals(byCode.Select(record => record.Id)) && byId.Count == 1 ? byId : [];
        }

        if (byId.Count == 1)
            return byId;
        return byCode.Count == 1 ? byCode : [];
    }
}
