namespace EAOS.Host.PlatformFoundation;

internal sealed record DevelopmentAdministratorTarget(
    string DatabaseName,
    string ApplicationCode,
    string TenantId,
    string InstanceId,
    string UserName,
    string? Email,
    string? PhoneNumber);

/// <summary>
/// Creates the first SMP administrator and one administrator in each completed tenant boundary.
/// Passwords are read from the process environment and are never written back or logged.
/// A second run does not change an existing password.
/// </summary>
internal static class DevelopmentIdentityProvisioner
{
    public const string SmpUserVariable = "EAOS_DEV_SMP_USERNAME";
    public const string SmpPasswordVariable = "EAOS_DEV_SMP_PASSWORD";
    public const string TenantPasswordVariable = "EAOS_DEV_TENANT_PASSWORD";

    public static IReadOnlyList<DevelopmentAdministratorTarget> TargetsFrom(OnboardingService service)
    {
        var page = service.ManagementTenants("eaos-admin", ManagementAuthorization.Permission, null, null, null, 1, 100);
        var targets = new List<DevelopmentAdministratorTarget>();
        foreach (var tenant in page.Items)
        {
            var detail = service.ManagementTenant("eaos-admin", ManagementAuthorization.Permission, tenant.Id);
            foreach (var instance in detail.Instances)
            {
                if (instance.ProvisioningState != "Completed" || string.IsNullOrWhiteSpace(instance.DatabaseName))
                    continue;
                if (instance.ApplicationCode is not ("commerce" or "academy"))
                    continue;
                targets.Add(new DevelopmentAdministratorTarget(
                    instance.DatabaseName,
                    instance.ApplicationCode,
                    instance.TenantId,
                    instance.Id,
                    detail.Summary.Email,
                    detail.Summary.Email,
                    detail.Summary.MobileNumber));
            }
        }

        return targets;
    }

    public static IReadOnlyList<string> Run(bool isDevelopment, TenantSqlDatabase sql, string? smpDatabase, IReadOnlyList<DevelopmentAdministratorTarget> tenants)
    {
        if (!isDevelopment)
            throw new InvalidOperationException("Development identity provisioning is rejected outside the Development environment.");
        var smpUser = Environment.GetEnvironmentVariable(SmpUserVariable);
        var smpPassword = Environment.GetEnvironmentVariable(SmpPasswordVariable);
        var tenantPassword = Environment.GetEnvironmentVariable(TenantPasswordVariable);
        if (string.IsNullOrWhiteSpace(smpUser) || string.IsNullOrWhiteSpace(smpPassword) || string.IsNullOrWhiteSpace(tenantPassword))
            throw new InvalidOperationException($"Set {SmpUserVariable}, {SmpPasswordVariable}, and {TenantPasswordVariable} in the process environment. Do not put these values in source code.");

        IdentityPasswordPolicy.Require(smpPassword);
        IdentityPasswordPolicy.Require(tenantPassword);
        var database = string.IsNullOrWhiteSpace(smpDatabase) ? "SaaSManagementDB" : smpDatabase.Trim();
        if (!sql.Exists(database))
            sql.CreateIfMissing(database);
        sql.EnsureSmpIdentity(database);
        var lines = new List<string>
        {
            Describe("SMP", smpUser.Trim(), sql.EnsureDevelopmentAdministrator(IdentityBoundaryScope.Smp(database), smpUser, smpPassword, EmailOrNull(smpUser), null))
        };
        foreach (var tenant in tenants)
        {
            if (tenant.ApplicationCode is not ("commerce" or "academy"))
                continue;
            sql.EnsureTenantIdentity(tenant.DatabaseName, tenant.TenantId, tenant.InstanceId);
            var scope = IdentityBoundaryScope.Tenant(tenant.DatabaseName, tenant.ApplicationCode, tenant.TenantId, tenant.InstanceId);
            lines.Add(Describe(tenant.ApplicationCode, tenant.UserName, sql.EnsureDevelopmentAdministrator(scope, tenant.UserName, tenantPassword, tenant.Email ?? tenant.UserName, tenant.PhoneNumber)));
        }

        return lines;
    }

    private static string? EmailOrNull(string userName) => userName.Contains('@') ? userName.Trim() : null;

    private static string Describe(string boundary, string userName, bool created) =>
        created
            ? $"{boundary} administrator {userName.Trim()} created. Password change is required at first login."
            : $"{boundary} administrator {userName.Trim()} already present. The existing password was left unchanged.";
}
