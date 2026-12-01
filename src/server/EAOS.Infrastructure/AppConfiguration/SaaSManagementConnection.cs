using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace EAOS.Infrastructure.AppConfiguration;

public static class SaaSManagementConnection
{
    public const string EnvironmentVariable = "ConnectionStrings__SaaSManagementDB";
    public const string DevelopmentSettingsRelativePath = "src/server/EAOS.SaaSManagement.Host/appsettings.Development.json";

    public static string Resolve(string? databaseName = null)
    {
        var configured = Environment.GetEnvironmentVariable(EnvironmentVariable);
        if (string.IsNullOrWhiteSpace(configured))
            configured = ReadDevelopmentConnectionString();
        if (string.IsNullOrWhiteSpace(configured))
        {
            throw new InvalidOperationException(
                "SaaSManagementDB connection string is not configured. Set ConnectionStrings__SaaSManagementDB or provide the local development settings file.");
        }

        var builder = new SqlConnectionStringBuilder(configured);
        if (!string.IsNullOrWhiteSpace(databaseName))
        {
            if (databaseName.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
                throw new ArgumentException("Database name is not valid.");
            builder.InitialCatalog = databaseName;
        }

        if (string.IsNullOrWhiteSpace(builder.InitialCatalog))
            throw new InvalidOperationException("SaaSManagementDB connection string must name a database.");
        return builder.ConnectionString;
    }

    private static string? ReadDevelopmentConnectionString()
    {
        foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            var directory = new DirectoryInfo(start);
            while (directory is not null)
            {
                var candidate = Path.Combine(directory.FullName, DevelopmentSettingsRelativePath.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(candidate))
                {
                    using var document = JsonDocument.Parse(File.ReadAllText(candidate));
                    if (document.RootElement.TryGetProperty("ConnectionStrings", out var connections)
                        && connections.TryGetProperty("SaaSManagementDB", out var value)
                        && value.ValueKind == JsonValueKind.String)
                    {
                        var text = value.GetString();
                        if (!string.IsNullOrWhiteSpace(text))
                            return text;
                    }
                }
                directory = directory.Parent;
            }
        }
        return null;
    }
}
