namespace EAOS.Host.PlatformFoundation;

public sealed partial class OnboardingService
{
    /// <summary>
    /// Resolves a ready instance to its registered tenant database only after
    /// applying the existing actor authorization policy. No client-supplied
    /// database name or connection string is accepted.
    /// </summary>
    internal string StudioTenantConnectionString(string? instanceId, string? applicationCode, AccessActor? actor, bool write)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, write ? "write" : "read");
        return _sql.TenantConnectionString(DatabaseName(instance));
    }
}
