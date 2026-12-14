using System.Text.RegularExpressions;

namespace EAOS.Host.PlatformFoundation;

internal static class TenantDatabaseNames
{
    private static readonly Regex PrefixPattern = new("^[A-Za-z][A-Za-z0-9]{1,20}$", RegexOptions.CultureInvariant);
    private static readonly Regex TokenPattern = new("^[A-Za-z][A-Za-z0-9]*$", RegexOptions.CultureInvariant);
    private static readonly Regex DatabasePattern = new("^[A-Za-z][A-Za-z0-9_]{0,119}$", RegexOptions.CultureInvariant);
    private static readonly Regex SchemaPattern = new("^p_[a-z][a-z0-9_]*$", RegexOptions.CultureInvariant);
    private static readonly Regex MigrationPattern = new("^[0-9]{14}_[A-Z][A-Za-z0-9]*$", RegexOptions.CultureInvariant);
    private static readonly Regex VersionPattern = new("^[0-9]+\\.[0-9]+\\.[0-9]+$", RegexOptions.CultureInvariant);

    public static string Create(string prefix, string applicationCode, string tenantId, string instanceId)
    {
        if (!PrefixPattern.IsMatch(prefix))
            throw new OnboardingException(500, "invalid-database", "Tenant database name prefix is not valid.");
        var name = prefix + "_" + Token(applicationCode) + "_" + Token(tenantId) + "_" + Token(instanceId);
        if (!DatabasePattern.IsMatch(name))
            throw new OnboardingException(500, "invalid-database", "Tenant database name is not valid.");
        return name;
    }

    public static string SchemaForPlugin(string pluginId)
    {
        var schema = "p_" + pluginId.Replace("-", "", StringComparison.Ordinal);
        if (!SchemaPattern.IsMatch(schema))
            throw new OnboardingException(400, "invalid-plugin", "Plugin id cannot choose a database schema.");
        return schema;
    }

    public static void ValidateDatabase(string databaseName)
    {
        if (!DatabasePattern.IsMatch(databaseName))
            throw new OnboardingException(500, "invalid-database", "Tenant database name is not valid.");
    }

    public static void ValidateMigration(string migrationId, string pluginId, string pluginVersion, string schemaName)
    {
        if (!MigrationPattern.IsMatch(migrationId))
            throw new OnboardingException(500, "invalid-migration", "Migration id is not valid.");
        if (!VersionPattern.IsMatch(pluginVersion))
            throw new OnboardingException(500, "invalid-migration", "Plugin version is not valid.");
        var expected = SchemaForPlugin(pluginId);
        if (!string.Equals(schemaName, expected, StringComparison.Ordinal))
            throw new OnboardingException(409, "schema-ownership", $"Plugin '{pluginId}' cannot migrate schema '{schemaName}'.");
    }

    public static string Bracket(string identifier)
    {
        if (!Regex.IsMatch(identifier, "^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.CultureInvariant))
            throw new OnboardingException(500, "invalid-database", "A SQL identifier is not valid.");
        return "[" + identifier + "]";
    }

    private static string Token(string value)
    {
        var token = (value ?? "").Replace("-", "", StringComparison.Ordinal);
        if (!TokenPattern.IsMatch(token))
            throw new OnboardingException(400, "invalid-database", "Database names are allocated from server-issued identifiers.");
        return token;
    }
}
