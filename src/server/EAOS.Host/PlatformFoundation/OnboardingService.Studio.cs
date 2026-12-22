namespace EAOS.Host.PlatformFoundation;

public sealed partial class OnboardingService
{
    /// <summary>
    /// Returns the server-resolved tenant database connection string only after the
    /// existing application-instance and actor authorization checks have succeeded.
    /// Internal to EAOS.Host; never exposed as an HTTP response.
    /// </summary>
    internal string StudioTenantConnectionString(string? instanceId, string? applicationCode, AccessActor? actor)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "read");
        return _sql.TenantConnectionString(DatabaseName(instance));
    }
}
