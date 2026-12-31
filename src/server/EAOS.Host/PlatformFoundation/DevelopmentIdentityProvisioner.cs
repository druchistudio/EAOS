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
/// Tenant administrators use username <c>Admin</c> with the registered email in the Email field.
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
                    ApplicationAdministratorIdentity.UserName,
                    detail.Summary.Email,
                    detail.Summary.MobileNumber));
            }
        }

        return targets;
    }

    /// <summary>
    /// Creates the conventional Admin account during local Development startup when an
    /// explicit SMP password has been supplied. Never creates a passwordless/default-secret account.
    /// </summary>
    public static bool EnsureSmpAdministratorAtStartup(bool isDevelopment, TenantSqlDatabase sql, string? smpDatabase)
    {
        if (!isDevelopment)
            return false;

        var password = Environment.GetEnvironmentVariable(SmpPasswordVariable);
        if (string.IsNullOrWhiteSpace(password))
            return false;

        IdentityPasswordPolicy.Require(password);
        var database = string.IsNullOrWhiteSpace(smpDatabase) ? "SaaSManagementDB" : smpDatabase.Trim();
        if (!sql.Exists(database))
            sql.CreateIfMissing(database);
        sql.EnsureSmpIdentity(database);
        var userName = Environment.GetEnvironmentVariable(SmpUserVariable);
        if (string.IsNullOrWhiteSpace(userName))
            userName = ApplicationAdministratorIdentity.UserName;
        return sql.EnsureDevelopmentAdministrator(
            IdentityBoundaryScope.Smp(database),
            userName.Trim(),
            password,
            EmailOrNull(userName),
            null);
    }
    public static IReadOnlyList<string> Run(bool isDevelopment, TenantSqlDatabase sql, string? smpDatabase, IReadOnlyList<DevelopmentAdministratorTarget> tenants, OnboardingService? memberships = null)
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
            var email = tenant.Email ?? throw new InvalidOperationException("The registered administrator email is required for tenant identity provisioning.");
            var ensured = sql.EnsureInitialTenantAdministrator(scope, email, tenant.PhoneNumber, tenantPassword);
            if (ensured.Account is null)
                throw new InvalidOperationException("The tenant administrator could not be created.");
            lines.Add(Describe(tenant.ApplicationCode, ensured.Account.UserName, ensured.Created));
            if (memberships is not null)
            {
                var membership = memberships.EnsureInitialApplicationAdministrator(tenant.InstanceId, tenantPassword);
                lines.Add(membership.MembershipCreated
                    ? $"{tenant.ApplicationCode} membership {membership.MembershipId} created for {membership.UserName}."
                    : $"{tenant.ApplicationCode} membership {membership.MembershipId} already present for {membership.UserName}.");
            }
        }

        return lines;
    }

    private static string? EmailOrNull(string userName) => userName.Contains('@') ? userName.Trim() : null;

    private static string Describe(string boundary, string userName, bool created) =>
        created
            ? $"{boundary} administrator {userName.Trim()} created. Password change is required at first login."
            : $"{boundary} administrator {userName.Trim()} already present. The existing password was left unchanged.";
}
