namespace EAOS.Host.PlatformFoundation;

public sealed partial class OnboardingService : IApplicationMembershipResolver, IUserSessionService
{
    public UserProfileView Profile(AccessActor? actor)
    {
        var user = Normalize(actor);
        var access = LoadAccess();
        var record = access.Users.FirstOrDefault(item => item.Id == user.UserId);
        if (record is null)
        {
            if (_authorization.DevelopmentIdentity && user.UserId == AuthorizationContract.DevelopmentUserId)
                return new UserProfileView(user.UserId, user.Issuer ?? AuthorizationContract.DevelopmentIssuer, user.Subject ?? user.UserId, "Development operator", []);
            throw new OnboardingException(404, "MembershipDenied", "This user has no membership for the application.");
        }

        var memberships = access.Memberships.Where(item => item.UserId == record.Id).Select(ToMembership).ToArray();
        return new UserProfileView(record.Id, record.Issuer, record.Subject, record.DisplayName, memberships);
    }

    public MembershipView? Resolve(string issuer, string subject, string instanceId)
    {
        var access = LoadAccess();
        var user = access.Users.FirstOrDefault(item => item.Issuer == issuer && item.Subject == subject);
        var membership = user is null ? null : access.Memberships.FirstOrDefault(item => item.UserId == user.Id && item.InstanceId == instanceId);
        return membership is null ? null : ToMembership(membership);
    }

    public IReadOnlyList<MembershipView> Memberships(AccessActor? actor, string? instanceId, string? applicationCode)
    {
        var user = Normalize(actor);
        var access = LoadAccess();
        if (!string.IsNullOrWhiteSpace(instanceId))
        {
            var instance = Ready(instanceId, applicationCode);
            var privileged = EffectiveFor(instance, user).Contains("access.membership.manage");
            var rows = privileged
                ? access.Memberships.Where(item => item.InstanceId == instance.Id)
                : access.Memberships.Where(item => item.InstanceId == instance.Id && item.UserId == user.UserId);
            return rows.Select(ToMembership).ToArray();
        }

        return access.Memberships.Where(item => item.UserId == user.UserId).Select(ToMembership).ToArray();
    }

    public MembershipView Invite(AccessActor? actor, string? instanceId, string? applicationCode, string? issuer, string? subject, string? displayName, IReadOnlyList<string>? roleIds)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "write", "access.membership.manage");
        var identityIssuer = (issuer ?? "").Trim();
        var identitySubject = (subject ?? "").Trim();
        if (identityIssuer.Length < 3 || identitySubject.Length < 3 || identitySubject.Contains('@') || identitySubject.Contains(' '))
            throw new OnboardingException(400, "invalid-identity", "Membership identity requires an issuer and a stable subject.");
        var roles = roleIds ?? [];
        lock (_gate)
        {
            var access = LoadAccess();
            foreach (var roleId in roles)
                RequireAssignableRole(access, instance, user, roleId);
            var existing = access.Users.FirstOrDefault(item => item.Issuer == identityIssuer && item.Subject == identitySubject);
            var now = DateTimeOffset.UtcNow.ToString("O");
            if (existing is null)
            {
                existing = new AccessUser
                {
                    Id = "user-" + Guid.NewGuid().ToString("N")[..12],
                    DisplayName = string.IsNullOrWhiteSpace(displayName) ? identitySubject : displayName.Trim(),
                    Issuer = identityIssuer,
                    Subject = identitySubject
                };
                access.Users.Add(existing);
            }

            if (access.Memberships.Any(item => item.UserId == existing.Id && item.InstanceId == instance.Id))
                throw new OnboardingException(409, "membership-exists", "This user already has a membership for the application instance.");
            var membership = new AccessMembership
            {
                Id = "membership-" + Guid.NewGuid().ToString("N")[..12],
                Issuer = identityIssuer,
                Subject = identitySubject,
                UserId = existing.Id,
                TenantId = instance.TenantId,
                ApplicationProductId = instance.ApplicationCode,
                ApplicationCode = instance.ApplicationCode,
                InstanceId = instance.Id,
                Status = "Invited",
                RoleIds = roles.Distinct(StringComparer.Ordinal).ToList(),
                Revision = 1,
                CreatedAt = now,
                UpdatedAt = now
            };
            access.Memberships.Add(membership);
            access.PermissionRevision++;
            SaveAccess(access);
            Audit(user.UserId, instance.Id, "membership-invited", membership.Id);
            return ToMembership(membership);
        }
    }

    public MembershipView SetMembershipStatus(AccessActor? actor, string? instanceId, string? applicationCode, string? membershipId, string status)
    {
        if (status is not ("Active" or "Suspended" or "Revoked"))
            throw new OnboardingException(400, "invalid-membership", "The membership status is not valid.");
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "write", "access.membership.manage");
        lock (_gate)
        {
            var access = LoadAccess();
            var membership = RequireMembership(access, instance.Id, membershipId);
            var now = DateTimeOffset.UtcNow.ToString("O");
            membership.Status = status;
            membership.UpdatedAt = now;
            membership.Revision++;
            if (status == "Active")
                membership.ActivatedAt = now;
            access.PermissionRevision++;
            SaveAccess(access);
            Audit(user.UserId, instance.Id, "membership-" + status.ToLowerInvariant(), membership.Id);
            return ToMembership(membership);
        }
    }

    public IReadOnlyList<RoleView> Roles(AccessActor? actor, string? instanceId, string? applicationCode)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "read", "access.role.manage");
        var access = LoadAccess();
        return access.Roles.Where(role => role.InstanceId == instance.Id).Select(ToRole).ToArray();
    }

    public RoleView SaveRole(AccessActor? actor, string? instanceId, string? applicationCode, string? roleId, string? name, IReadOnlyList<string> permissions)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "write", "access.role.manage");
        var distinct = permissions.Distinct(StringComparer.Ordinal).OrderBy(item => item, StringComparer.Ordinal).ToList();
        RequireHeld(instance, user, distinct);
        lock (_gate)
        {
            var access = LoadAccess();
            var role = string.IsNullOrWhiteSpace(roleId) ? null : access.Roles.SingleOrDefault(item => item.Id == roleId && item.InstanceId == instance.Id);
            if (role is null)
            {
                role = new AccessRole
                {
                    Id = "role-" + Guid.NewGuid().ToString("N")[..12],
                    Name = CleanName(name),
                    TenantId = instance.TenantId,
                    ApplicationCode = instance.ApplicationCode,
                    InstanceId = instance.Id,
                    Revision = 1,
                    Permissions = distinct
                };
                access.Roles.Add(role);
            }
            else
            {
                role.Name = CleanName(name);
                role.Permissions = distinct;
                role.Revision++;
            }

            access.PermissionRevision++;
            SaveAccess(access);
            Audit(user.UserId, instance.Id, "role-saved", role.Id);
            return ToRole(role);
        }
    }

    public void AssignRole(AccessActor? actor, string? instanceId, string? applicationCode, string? membershipId, string? roleId, bool assign)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "write", "access.role.assign");
        lock (_gate)
        {
            var access = LoadAccess();
            var membership = RequireMembership(access, instance.Id, membershipId);
            if (assign)
                RequireAssignableRole(access, instance, user, roleId ?? "");
            else if (string.IsNullOrWhiteSpace(roleId) || !membership.RoleIds.Remove(roleId))
                throw new OnboardingException(404, "role-not-found", "The role is not assigned to this membership.");
            if (assign && !membership.RoleIds.Contains(roleId!))
                membership.RoleIds.Add(roleId!);
            membership.Revision++;
            membership.UpdatedAt = DateTimeOffset.UtcNow.ToString("O");
            access.PermissionRevision++;
            SaveAccess(access);
            Audit(user.UserId, instance.Id, assign ? "role-assigned" : "role-revoked", roleId ?? "");
        }
    }

    public void RevokeRole(AccessActor? actor, string? instanceId, string? applicationCode, string? roleId)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "write", "access.role.manage");
        lock (_gate)
        {
            var access = LoadAccess();
            var role = access.Roles.SingleOrDefault(item => item.Id == roleId && item.InstanceId == instance.Id)
                ?? throw new OnboardingException(404, "role-not-found", "The role does not exist for this application instance.");
            role.Revoked = true;
            role.Revision++;
            access.PermissionRevision++;
            SaveAccess(access);
            Audit(user.UserId, instance.Id, "role-revoked", role.Id);
        }
    }

    public void SetUserPermissions(AccessActor? actor, string? instanceId, string? applicationCode, string? membershipId, IReadOnlyList<string> grants, IReadOnlyList<string> denials)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "write", "access.permission.grant");
        var distinctGrants = grants.Distinct(StringComparer.Ordinal).ToList();
        var distinctDenials = denials.Distinct(StringComparer.Ordinal).ToList();
        RequireHeld(instance, user, distinctGrants.Concat(distinctDenials).ToArray());
        lock (_gate)
        {
            var access = LoadAccess();
            var membership = RequireMembership(access, instance.Id, membershipId);
            membership.Grants = distinctGrants;
            membership.Denials = distinctDenials;
            membership.Revision++;
            membership.UpdatedAt = DateTimeOffset.UtcNow.ToString("O");
            access.PermissionRevision++;
            SaveAccess(access);
            Audit(user.UserId, instance.Id, "permissions-changed", membership.Id);
        }
    }

    public EffectiveAccessView EffectiveAccess(AccessActor? actor, string? instanceId, string? applicationCode, string? membershipId)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        var access = LoadAccess();
        var membership = string.IsNullOrWhiteSpace(membershipId)
            ? access.Memberships.SingleOrDefault(item => item.UserId == user.UserId && item.InstanceId == instance.Id)
            : access.Memberships.SingleOrDefault(item => item.Id == membershipId && item.InstanceId == instance.Id);
        if (membership is null)
            throw new OnboardingException(404, "MembershipDenied", "This user has no membership for the application.");
        if (membership.UserId != user.UserId)
            DemandInstance(instance, user, "read", "access.audit.read");
        else
            DemandInstance(instance, user, "read");
        var permissions = EffectiveFor(instance, new AccessActor(membership.UserId, true) { Issuer = membership.Issuer, Subject = membership.Subject });
        return new EffectiveAccessView(membership.UserId, membership.Id, CurrentStatus(membership), access.PermissionRevision, permissions.OrderBy(item => item, StringComparer.Ordinal).ToArray(), membership.Denials);
    }

    public IReadOnlyList<AuditEntryView> AuditHistory(AccessActor? actor, string? instanceId, string? applicationCode)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "read", "access.audit.read");
        if (!File.Exists(_auditPath))
            return [];
        return File.ReadLines(_auditPath).Reverse().Take(200).Select(ParseAudit).Where(item => item is not null && item.InstanceId == instance.Id).Cast<AuditEntryView>().ToArray();
    }

    public UserSessionView Start(IAuthenticatedUserContext user, string? tokenId, DateTimeOffset expiresAt)
    {
        if (!user.Authenticated || string.IsNullOrWhiteSpace(user.UserId))
            throw new OnboardingException(401, "Unauthenticated", "Sign in is required.");
        lock (_gate)
        {
            var access = LoadAccess();
            var session = new StoredSession
            {
                Id = "session-" + Guid.NewGuid().ToString("N")[..12],
                UserId = user.UserId,
                Issuer = user.Issuer ?? "",
                Subject = user.Subject ?? "",
                TokenId = tokenId,
                ExpiresAt = expiresAt.ToString("O")
            };
            access.Sessions.Add(session);
            SaveAccess(access);
            Audit(user.UserId, "session", "session-started", session.Id);
            return ToSession(session);
        }
    }

    public void End(string sessionId)
    {
        lock (_gate)
        {
            var access = LoadAccess();
            var session = access.Sessions.SingleOrDefault(item => item.Id == sessionId)
                ?? throw new OnboardingException(404, "session-not-found", "The session does not exist.");
            session.Ended = true;
            if (!string.IsNullOrWhiteSpace(session.TokenId))
                access.RevokedTokens.Add(new RevokedToken { TokenId = session.TokenId, ExpiresAt = session.ExpiresAt });
            SaveAccess(access);
            Audit(session.UserId, "session", "session-ended", session.Id);
        }
    }

    public bool IsEnded(string? tokenId) => IsTokenRevoked(tokenId);

    public CommandReplayView ReplayCommand(AccessActor? actor, string? instanceId, string? applicationCode, QueuedCommand command)
    {
        var user = Normalize(actor);
        if (command.EaosUserId != user.UserId || command.InstanceId != instanceId || command.ApplicationCode != applicationCode)
            return Preserve(command, "CommandOwnerMismatch", "command-owner");
        lock (_gate)
        {
            var access = LoadAccess();
            if (access.ExecutedOperations.Contains(command.OperationId))
                return Preserve(command, "DuplicateCommand", "duplicate-command");
        }

        try
        {
            Authorize(instanceId, applicationCode, user, command.Operation == "read" ? "read" : "write", command.Permission);
            if (!string.IsNullOrWhiteSpace(command.RouteKey) && !string.IsNullOrWhiteSpace(command.CommandId))
            {
                RuntimeCommand(instanceId, applicationCode, command.RouteKey, command.CommandId, new RuntimeSaveRequest
                {
                    Values = new Dictionary<string, string?> { ["payload"] = command.Payload }
                }, user);
            }

            lock (_gate)
            {
                var access = LoadAccess();
                access.ExecutedOperations.Add(command.OperationId);
                access.Commands.RemoveAll(item => item.OperationId == command.OperationId);
                SaveAccess(access);
            }

            Audit(user.UserId, instanceId ?? "", "command-accepted", command.OperationId);
            return new CommandReplayView(command.OperationId, "Available", "allowed", true, false);
        }
        catch (OnboardingException exception)
        {
            return Preserve(command, exception.Code, exception.Code);
        }
    }

    public IReadOnlyList<QueuedCommand> RejectedCommands(AccessActor? actor, string? instanceId, string? applicationCode)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "read");
        var access = LoadAccess();
        return access.RejectedCommands.Where(item => item.InstanceId == instance.Id && item.EaosUserId == user.UserId).Select(ToQueued).ToArray();
    }

    public AuthorizationSyncView Synchronize(AccessActor? actor, string? instanceId, string? applicationCode, EntitlementSnapshot? presented)
    {
        var user = Normalize(actor);
        if (presented is not null)
        {
            if (!_signer.Verify(presented))
            {
                Audit(user.UserId, instanceId ?? "", "InvalidEntitlement", "snapshot");
                return new AuthorizationSyncView("InvalidEntitlement", "signature", null);
            }

            var instance = Ready(instanceId, applicationCode);
            if (presented.EaosUserId != user.UserId || presented.InstanceId != instance.Id || presented.TenantId != instance.TenantId || presented.ApplicationCode != instance.ApplicationCode)
                return new AuthorizationSyncView("UserBindingMismatch", "user-binding", null);
            var access = LoadAccess();
            var accepted = access.AcceptedRevisions.FirstOrDefault(item => item.MembershipId == presented.MembershipId);
            if (accepted is not null && (presented.PermissionRevision < accepted.PermissionRevision || presented.Revision < accepted.EntitlementRevision))
            {
                var current = IssueAndAccept(user, instanceId, applicationCode);
                return new AuthorizationSyncView("StaleAuthorization", "permission-revision", current);
            }
        }

        var snapshot = IssueAndAccept(user, instanceId, applicationCode);
        return new AuthorizationSyncView("Synchronized", "allowed", snapshot);
    }

    public void BootstrapDevelopmentFixtures(string? instanceId, string? applicationCode)
    {
        if (!_authorization.DevelopmentIdentity)
            throw new OnboardingException(403, "DevelopmentIdentityRejected", "Development identity fixtures are not available.");
        var instance = Ready(instanceId, applicationCode);
        if (instance.ApplicationCode == "commerce")
        {
            AssignAccess("reader", instance.Id, ["access.audit.read"]);
            AssignAccess("editor", instance.Id, ["access.audit.read", "access.role.manage"]);
            AssignAccess("denied", instance.Id, ["access.audit.read"], denials: ["access.audit.read"]);
            AssignAccess("access-admin", instance.Id, ["access.role.manage", "access.role.assign", "access.permission.grant", "access.membership.manage", "access.audit.read"]);
            return;
        }

        AssignAccess("academic", instance.Id, ["class.read"]);
    }

    private EntitlementSnapshot IssueAndAccept(AccessActor user, string? instanceId, string? applicationCode)
    {
        var snapshot = IssueFor(instanceId, applicationCode, user);
        lock (_gate)
        {
            var access = LoadAccess();
            access.AcceptedRevisions.RemoveAll(item => item.MembershipId == snapshot.MembershipId);
            access.AcceptedRevisions.Add(new AcceptedRevision
            {
                MembershipId = snapshot.MembershipId,
                EntitlementRevision = snapshot.Revision,
                PermissionRevision = snapshot.PermissionRevision
            });
            SaveAccess(access);
            Audit(user.UserId, snapshot.InstanceId, "snapshot-issued", snapshot.MembershipId);
        }

        return snapshot;
    }

    private CommandReplayView Preserve(QueuedCommand command, string outcome, string reason)
    {
        lock (_gate)
        {
            var access = LoadAccess();
            access.RejectedCommands.Add(new StoredCommand
            {
                OperationId = command.OperationId,
                TenantId = command.TenantId,
                ApplicationCode = command.ApplicationCode,
                InstanceId = command.InstanceId,
                EaosUserId = command.EaosUserId,
                MembershipId = command.MembershipId,
                PermissionRevision = command.PermissionRevision,
                CreatedAt = command.CreatedAt,
                Permission = command.Permission,
                Operation = command.Operation,
                RouteKey = command.RouteKey,
                CommandId = command.CommandId,
                Payload = command.Payload,
                RejectionCode = outcome
            });
            SaveAccess(access);
        }

        Audit(command.EaosUserId, command.InstanceId, outcome, command.OperationId);
        return new CommandReplayView(command.OperationId, outcome, reason, false, true);
    }

    private void RequireHeld(StoredInstance instance, AccessActor actor, IReadOnlyCollection<string> permissions)
    {
        var held = EffectiveFor(instance, actor);
        foreach (var permission in permissions)
        {
            if (!PermissionCatalogue.Ids.Contains(permission))
                throw new OnboardingException(400, "unknown-permission", "The permission is not in the catalogue.");
            if (!held.Contains(permission))
                throw new OnboardingException(403, "AuthorityExceeded", "An administrator cannot assign a permission they do not hold.");
        }
    }

    private void RequireAssignableRole(AccessFile access, StoredInstance instance, AccessActor actor, string roleId)
    {
        if (roleId == "development-operator")
            throw new OnboardingException(403, "AuthorityExceeded", "The development operator role cannot be assigned.");
        var role = access.Roles.SingleOrDefault(item => item.Id == roleId && item.InstanceId == instance.Id && !item.Revoked)
            ?? throw new OnboardingException(404, "role-not-found", "The role does not exist for this application instance.");
        RequireHeld(instance, actor, role.Permissions);
    }

    private static AccessMembership RequireMembership(AccessFile access, string instanceId, string? membershipId)
    {
        return access.Memberships.SingleOrDefault(item => item.Id == membershipId && item.InstanceId == instanceId)
            ?? throw new OnboardingException(404, "membership-not-found", "The membership does not exist for this application instance.");
    }

    private static string CleanName(string? name)
    {
        var cleaned = (name ?? "").Trim();
        if (cleaned.Length is < 2 or > 80)
            throw new OnboardingException(400, "invalid-role", "The role name must be 2 to 80 characters.");
        return cleaned;
    }

    private static MembershipView ToMembership(AccessMembership membership) => new(
        membership.Id,
        membership.Issuer,
        membership.Subject,
        membership.UserId,
        membership.TenantId,
        string.IsNullOrWhiteSpace(membership.ApplicationProductId) ? membership.ApplicationCode : membership.ApplicationProductId,
        membership.ApplicationCode,
        membership.InstanceId,
        CurrentStatus(membership),
        membership.RoleIds,
        membership.Grants,
        membership.Denials,
        membership.Revision,
        membership.CreatedAt,
        membership.UpdatedAt,
        membership.ActivatedAt,
        membership.ExpiresAt);

    private static RoleView ToRole(AccessRole role) => new(role.Id, role.Name, role.InstanceId, role.Revision, role.Revoked, role.Permissions);

    private static UserSessionView ToSession(StoredSession session) => new(session.Id, session.UserId, session.Issuer, session.Subject, session.ExpiresAt, session.Ended);

    private static QueuedCommand ToQueued(StoredCommand command) => new(
        command.OperationId,
        command.TenantId,
        command.ApplicationCode,
        command.InstanceId,
        command.EaosUserId,
        command.MembershipId,
        command.PermissionRevision,
        command.CreatedAt,
        command.Permission,
        command.Operation,
        command.Payload,
        command.RouteKey,
        command.CommandId);

    private static AuditEntryView? ParseAudit(string line)
    {
        try
        {
            var document = System.Text.Json.JsonSerializer.Deserialize<AuditLine>(line);
            if (document is null || document.At is null || document.UserId is null || document.InstanceId is null || document.Outcome is null || document.Resource is null)
                return null;
            return new AuditEntryView(document.At, document.UserId, document.InstanceId, document.Outcome, document.Resource);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }

    private sealed class AuditLine
    {
        public string? At { get; set; }
        public string? UserId { get; set; }
        public string? InstanceId { get; set; }
        public string? Outcome { get; set; }
        public string? Resource { get; set; }
    }
}
