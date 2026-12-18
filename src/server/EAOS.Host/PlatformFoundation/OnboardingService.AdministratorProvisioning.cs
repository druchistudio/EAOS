namespace EAOS.Host.PlatformFoundation;

public sealed partial class OnboardingService
{
    /// <summary>
    /// Ensures the initial application administrator identity and active application membership.
    /// Idempotent: existing usernames, emails, passwords, and inactive memberships are preserved.
    /// </summary>
    public ApplicationAdministratorProvisionResult EnsureInitialApplicationAdministrator(string? instanceId, string? password = null)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = state.Instances.SingleOrDefault(item => item.Id == instanceId)
                ?? throw new OnboardingException(404, "instance-not-found", "This application instance has not been provisioned.");
            if (instance.ApplicationCode is not ("commerce" or "academy"))
                throw new OnboardingException(400, "identity-boundary", "Initial application administrators are created only for Commerce and Academy instances.");
            return EnsureInitialApplicationAdministratorLocked(state, instance, password);
        }
    }

    private ApplicationAdministratorProvisionResult EnsureInitialApplicationAdministratorLocked(
        FoundationState state,
        StoredInstance instance,
        string? password)
    {
        if (instance.ApplicationCode is not ("commerce" or "academy"))
            return ApplicationAdministratorProvisionResult.Skipped(instance.Id, "unsupported-application");
        if (string.IsNullOrWhiteSpace(instance.DatabaseName) || !_sql.Exists(instance.DatabaseName))
            return ApplicationAdministratorProvisionResult.Skipped(instance.Id, "database-missing");

        var tenant = state.Tenants.SingleOrDefault(item => item.Id == instance.TenantId)
            ?? throw new OnboardingException(404, "tenant-not-found", "The tenant for this application instance was not found.");
        var email = tenant.AdminEmail?.Trim();
        if (string.IsNullOrWhiteSpace(email))
            return ApplicationAdministratorProvisionResult.Skipped(instance.Id, "admin-email-missing");

        _sql.EnsureTenantIdentity(instance.DatabaseName, instance.TenantId, instance.Id);
        var scope = IdentityBoundaryScope.Tenant(instance.DatabaseName, instance.ApplicationCode, instance.TenantId, instance.Id);
        var resolvedPassword = string.IsNullOrWhiteSpace(password) ? ApplicationAdministratorIdentity.ResolvePassword() : password;
        var identity = _sql.EnsureInitialTenantAdministrator(scope, email, tenant.MobileNumber, resolvedPassword);
        if (identity.Account is null)
        {
            Audit("server", instance.Id, "administrator-identity-pending", "password-required");
            return ApplicationAdministratorProvisionResult.Skipped(instance.Id, "password-required");
        }

        var membership = EnsureAdministratorMembership(instance, identity.Account, email);
        Audit(identity.Account.UserId, instance.Id, membership.Created ? "administrator-membership-created" : "administrator-membership-preserved", membership.MembershipId);
        return new ApplicationAdministratorProvisionResult(
            instance.Id,
            identity.Account.UserId,
            identity.Account.UserName,
            identity.Account.Email,
            membership.MembershipId,
            membership.Status,
            identity.Created,
            membership.Created,
            "ready");
    }

    private AdministratorMembershipEnsureResult EnsureAdministratorMembership(
        StoredInstance instance,
        IdentityUserAccount account,
        string email)
    {
        var access = LoadAccess();
        var now = DateTimeOffset.UtcNow.ToString("O");
        var roleId = ApplicationAdministratorIdentity.RoleId(instance.Id);
        var permissions = PermissionCatalogue.Ids.OrderBy(item => item, StringComparer.Ordinal).ToList();
        var role = access.Roles.SingleOrDefault(item => item.Id == roleId && item.InstanceId == instance.Id);
        if (role is null)
        {
            role = new AccessRole
            {
                Id = roleId,
                Name = ApplicationAdministratorIdentity.RoleName,
                TenantId = instance.TenantId,
                ApplicationCode = instance.ApplicationCode,
                InstanceId = instance.Id,
                Revision = 1,
                Permissions = permissions
            };
            access.Roles.Add(role);
        }
        else if (!role.Revoked)
        {
            role.Permissions = permissions;
            role.Name = ApplicationAdministratorIdentity.RoleName;
            role.Revision++;
        }

        var user = access.Users.FirstOrDefault(item => item.Id == account.UserId);
        if (user is null)
        {
            user = access.Users.FirstOrDefault(item =>
                string.Equals(item.EmailNormalized, ContactAddress.Email(email), StringComparison.Ordinal)
                && string.Equals(item.Issuer, ApplicationAdministratorIdentity.Issuer, StringComparison.Ordinal));
            if (user is not null && user.Id != account.UserId)
            {
                // Opaque password login binds AccessActor.UserId to the SQL identity id.
                // Move the access-file user onto that id without inventing a second principal.
                foreach (var relocated in access.Memberships.Where(item => item.UserId == user.Id))
                {
                    relocated.UserId = account.UserId;
                    relocated.Issuer = ApplicationAdministratorIdentity.Issuer;
                    relocated.Subject = account.UserId;
                    relocated.UpdatedAt = now;
                    relocated.Revision++;
                }

                access.Users.Remove(user);
                user = null;
            }
        }

        if (user is null)
        {
            user = new AccessUser
            {
                Id = account.UserId,
                DisplayName = ApplicationAdministratorIdentity.UserName,
                Issuer = ApplicationAdministratorIdentity.Issuer,
                Subject = account.UserId,
                EmailNormalized = ContactAddress.Email(email),
                MobileNormalized = string.IsNullOrWhiteSpace(account.PhoneNumber) ? null : ContactAddress.Mobile(account.PhoneNumber)
            };
            access.Users.Add(user);
        }
        else
        {
            user.Issuer = ApplicationAdministratorIdentity.Issuer;
            user.Subject = account.UserId;
            user.EmailNormalized ??= ContactAddress.Email(email);
            if (!string.IsNullOrWhiteSpace(account.PhoneNumber))
                user.MobileNormalized ??= ContactAddress.Mobile(account.PhoneNumber);
            if (string.IsNullOrWhiteSpace(user.DisplayName))
                user.DisplayName = ApplicationAdministratorIdentity.UserName;
        }

        var membership = access.Memberships.SingleOrDefault(item => item.UserId == account.UserId && item.InstanceId == instance.Id);
        if (membership is not null)
        {
            if (!membership.RoleIds.Contains(roleId) && role is { Revoked: false })
                membership.RoleIds.Add(roleId);
            membership.Issuer = ApplicationAdministratorIdentity.Issuer;
            membership.Subject = account.UserId;
            membership.TenantId = instance.TenantId;
            membership.ApplicationCode = instance.ApplicationCode;
            membership.ApplicationProductId = instance.ApplicationCode;
            access.PermissionRevision++;
            SaveAccess(access);
            return new AdministratorMembershipEnsureResult(membership.Id, CurrentStatus(membership), Created: false);
        }

        var created = new AccessMembership
        {
            Id = ApplicationAdministratorIdentity.MembershipId(instance.Id),
            Issuer = ApplicationAdministratorIdentity.Issuer,
            Subject = account.UserId,
            UserId = account.UserId,
            TenantId = instance.TenantId,
            ApplicationProductId = instance.ApplicationCode,
            ApplicationCode = instance.ApplicationCode,
            InstanceId = instance.Id,
            Status = "Active",
            RoleIds = [roleId],
            Revision = 1,
            CreatedAt = now,
            UpdatedAt = now,
            ActivatedAt = now
        };
        access.Memberships.Add(created);
        access.PermissionRevision++;
        access.Revision++;
        SaveAccess(access);
        return new AdministratorMembershipEnsureResult(created.Id, "Active", Created: true);
    }

    private sealed record AdministratorMembershipEnsureResult(string MembershipId, string Status, bool Created);
}

public sealed record ApplicationAdministratorProvisionResult(
    string InstanceId,
    string? UserId,
    string? UserName,
    string? Email,
    string? MembershipId,
    string? MembershipStatus,
    bool IdentityCreated,
    bool MembershipCreated,
    string Outcome)
{
    public static ApplicationAdministratorProvisionResult Skipped(string instanceId, string outcome) =>
        new(instanceId, null, null, null, null, null, false, false, outcome);
}
