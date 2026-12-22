namespace EAOS.Host.PlatformFoundation;

internal sealed record StudioTenantDatabaseScope(
    string ConnectionString,
    string TenantId,
    string ApplicationInstanceId,
    string ApplicationCode);

public sealed partial class OnboardingService
{
    /// <summary>
    /// Resolves a ready instance to its registered tenant database only after
    /// applying the existing actor authorization policy. No client-supplied
    /// database name or connection string is accepted.
    /// </summary>
    internal StudioTenantDatabaseScope ResolveStudioTenantDatabase(
        string? instanceId, string? applicationCode, AccessActor? actor, bool write)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, write ? "write" : "read");
        return new StudioTenantDatabaseScope(
            _sql.TenantConnectionString(DatabaseName(instance)),
            instance.TenantId,
            instance.Id,
            instance.ApplicationCode);
    }
}
