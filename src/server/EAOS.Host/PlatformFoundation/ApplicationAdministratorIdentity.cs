namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Shared constants for the initial application-instance administrator.
/// Username is always <c>Admin</c>. The registered email stays in the Email field.
/// </summary>
internal static class ApplicationAdministratorIdentity
{
    public const string UserName = "Admin";
    public const string Issuer = "eaos-identity";
    public const string RoleName = "Application administrator";
    public const string InitialPasswordVariable = "EAOS_INITIAL_ADMIN_PASSWORD";

    public static string RoleId(string instanceId) => "role-application-admin-" + instanceId;

    public static string MembershipId(string instanceId) => "membership-application-admin-" + instanceId;

    public static string? ResolvePassword()
    {
        var configured = Environment.GetEnvironmentVariable(InitialPasswordVariable);
        if (string.IsNullOrWhiteSpace(configured))
            configured = Environment.GetEnvironmentVariable(DevelopmentIdentityProvisioner.TenantPasswordVariable);
        if (string.IsNullOrWhiteSpace(configured))
            return null;
        return IdentityPasswordPolicy.Accepts(configured) ? configured : null;
    }
}

internal sealed record IdentityAdministratorEnsureResult(IdentityUserAccount? Account, bool Created, bool ReusedExisting);
