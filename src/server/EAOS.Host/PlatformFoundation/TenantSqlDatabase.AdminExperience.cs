using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Tenant Admin Experience selection. It is one row of the existing [platform].[AppConfiguration] table in the instance's own database.
/// The row's last writer is kept in CreatedAtUtc and CreatedBy. The ETag is the SHA-256 of the stored value, so a stale writer cannot overwrite a newer one.
/// </summary>
internal sealed partial class TenantSqlDatabase
{
    internal const string AdminExperienceConfigurationKey = "admin.experience.selection";

    internal sealed record AdminExperienceRow(string Value, string ETag, DateTimeOffset UpdatedAtUtc, string UpdatedBy);

    internal static string AdminExperienceETag(string value)
        => "\"" + Convert.ToBase64String(SHA256.HashData(Encoding.Unicode.GetBytes(value))) + "\"";

    public AdminExperienceRow? ReadAdminExperience(string databaseName)
    {
        using var connection = OpenDatabase(databaseName);
        using var command = Command(connection, null, "SELECT ConfigurationValue, CreatedAtUtc, CreatedBy FROM [platform].[AppConfiguration] WHERE ConfigurationKey = @key");
        command.Parameters.Add(new SqlParameter("@key", AdminExperienceConfigurationKey));
        using var reader = command.ExecuteReader();
        if (!reader.Read() || reader.IsDBNull(0)) return null;
        var value = reader.GetString(0);
        return new AdminExperienceRow(value, AdminExperienceETag(value), reader.GetFieldValue<DateTimeOffset>(1), reader.GetString(2));
    }

    /// <summary>Creates the row when <paramref name="expectedETag"/> is null, otherwise replaces it only while the ETag still matches. Returns null on a conflict.</summary>
    public AdminExperienceRow? WriteAdminExperience(string databaseName, string tenantId, string applicationCode, string actorId, string value, string? expectedETag)
    {
        using var connection = OpenDatabase(databaseName);
        var actor = actorId.Length > 64 ? actorId[..64] : actorId;
        var now = DateTimeOffset.UtcNow;
        if (expectedETag is null)
        {
            try
            {
                Execute(connection, null, """
                    INSERT INTO [platform].[AppConfiguration]
                        (Id, OwnerType, OwnerId, ScopeType, ScopeId, ConfigurationKey, ValueType, ConfigurationValue, Status, SchemaVersion, CreatedAtUtc, CreatedBy)
                    VALUES
                        (NEWID(), N'Tenant', @owner, N'Application', @scope, @key, N'Json', @value, N'Active', 1, @now, @actor)
                    """,
                    new SqlParameter("@owner", tenantId.Length > 64 ? tenantId[..64] : tenantId),
                    new SqlParameter("@scope", applicationCode.Length > 64 ? applicationCode[..64] : applicationCode),
                    new SqlParameter("@key", AdminExperienceConfigurationKey),
                    new SqlParameter("@value", value),
                    new SqlParameter("@now", now),
                    new SqlParameter("@actor", actor));
            }
            catch (SqlException exception) when (exception.Number is 2601 or 2627)
            {
                return null;
            }
        }
        else
        {
            using var command = Command(connection, null, """
                UPDATE [platform].[AppConfiguration]
                SET ConfigurationValue = @value, CreatedAtUtc = @now, CreatedBy = @actor
                WHERE ConfigurationKey = @key AND HASHBYTES('SHA2_256', ConfigurationValue) = @hash
                """);
            command.Parameters.Add(new SqlParameter("@value", value));
            command.Parameters.Add(new SqlParameter("@now", now));
            command.Parameters.Add(new SqlParameter("@actor", actor));
            command.Parameters.Add(new SqlParameter("@key", AdminExperienceConfigurationKey));
            command.Parameters.Add(new SqlParameter("@hash", System.Data.SqlDbType.VarBinary, 32) { Value = HashOf(expectedETag) });
            if (command.ExecuteNonQuery() == 0) return null;
        }
        return new AdminExperienceRow(value, AdminExperienceETag(value), now, actor);
    }

    public bool DeleteAdminExperience(string databaseName, string expectedETag)
    {
        using var connection = OpenDatabase(databaseName);
        using var command = Command(connection, null, "DELETE FROM [platform].[AppConfiguration] WHERE ConfigurationKey = @key AND HASHBYTES('SHA2_256', ConfigurationValue) = @hash");
        command.Parameters.Add(new SqlParameter("@key", AdminExperienceConfigurationKey));
        command.Parameters.Add(new SqlParameter("@hash", System.Data.SqlDbType.VarBinary, 32) { Value = HashOf(expectedETag) });
        return command.ExecuteNonQuery() > 0;
    }

    private static byte[] HashOf(string eTag)
    {
        try
        {
            var bytes = Convert.FromBase64String(eTag.Trim('"'));
            return bytes.Length == 32 ? bytes : new byte[32];
        }
        catch (FormatException)
        {
            return new byte[32]; // Matches nothing. A malformed ETag is a conflict.
        }
    }
}
