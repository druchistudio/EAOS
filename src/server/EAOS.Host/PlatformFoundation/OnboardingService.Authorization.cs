using System.Text.Json;

namespace EAOS.Host.PlatformFoundation;

public sealed partial class OnboardingService
{
    private static readonly JsonSerializerOptions AccessJson = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };

    public void AssignAccess(string userId, string instanceId, IReadOnlyList<string> rolePermissions, IReadOnlyList<string>? grants = null, IReadOnlyList<string>? denials = null)
    {
        if (!_authorization.DevelopmentIdentity)
            throw new OnboardingException(403, "DevelopmentIdentityRejected", "Development access assignment is not available.");
        if (!RequestIdentity.IsDevelopmentSubject(userId))
            throw new OnboardingException(400, "untrusted-authority", "The development user id is not valid.");
        lock (_gate)
        {
            using var plane = _store.AcquireLock();
            var access = LoadAccess();
            var instance = _store.Load().Instances.SingleOrDefault(item => item.Id == instanceId)
                ?? throw new OnboardingException(404, "instance-not-found", "The application instance does not exist.");
            var roleId = "role-" + userId + "-" + instanceId;
            var now = DateTimeOffset.UtcNow.ToString("O");
            access.Roles.RemoveAll(role => role.Id == roleId);
            access.Roles.Add(new AccessRole
            {
                Id = roleId,
                Name = userId,
                Permissions = rolePermissions.ToList(),
                TenantId = instance.TenantId,
                ApplicationCode = instance.ApplicationCode,
                InstanceId = instanceId,
                Revision = 1
            });
            access.Users.RemoveAll(user => user.Id == userId);
            access.Users.Add(new AccessUser
            {
                Id = userId,
                DisplayName = userId,
                Issuer = AuthorizationContract.DevelopmentIssuer,
                Subject = userId
            });
            access.Memberships.RemoveAll(item => item.UserId == userId && item.InstanceId == instanceId);
            access.Memberships.Add(new AccessMembership
            {
                Id = "membership-" + userId + "-" + instanceId,
                Issuer = AuthorizationContract.DevelopmentIssuer,
                Subject = userId,
                UserId = userId,
                TenantId = instance.TenantId,
                ApplicationProductId = instance.ApplicationCode,
                InstanceId = instanceId,
                ApplicationCode = instance.ApplicationCode,
                Status = "Active",
                RoleIds = [roleId],
                Grants = grants?.ToList() ?? [],
                Denials = denials?.ToList() ?? [],
                Revision = 1,
                CreatedAt = now,
                UpdatedAt = now,
                ActivatedAt = now
            });
            access.Revision++;
            access.PermissionRevision++;
            SaveAccess(access);
            Audit(userId, instanceId, "assignment-changed", "membership");
        }
    }

    public void SetFeatureEnabled(string instanceId, string featureId, bool enabled)
    {
        lock (_gate)
        {
            var access = LoadAccess();
            access.FeatureToggles.RemoveAll(item => item.InstanceId == instanceId && item.FeatureId == featureId);
            access.FeatureToggles.Add(new FeatureToggle { InstanceId = instanceId, FeatureId = featureId, Enabled = enabled });
            access.Revision++;
            SaveAccess(access);
            Audit("server", instanceId, "feature-changed", featureId);
        }
    }

    public void Authorize(string? instanceId, string? applicationCode, AccessActor? actor, string operation, string permission, string? featureId = null, string? pluginId = null)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, operation, permission, featureId, true, pluginId);
    }

    public bool Allows(string? instanceId, string? applicationCode, AccessActor? actor, string permission)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        return EffectiveFor(instance, user).Contains(permission);
    }

    public void ApplyCataloguePlan(string instanceId, string planId)
    {
        lock (_gate)
        {
            using var plane = _store.AcquireLock();
            var state = _store.Load();
            var instance = state.Instances.SingleOrDefault(item => item.Id == instanceId)
                ?? throw new OnboardingException(404, "instance-not-found", "The application instance does not exist.");
            var plan = PlatformCatalogue.FindPlan(planId)
                ?? throw new OnboardingException(404, "plan-not-found", "The subscription plan does not exist.");
            if (plan.ApplicationCode != instance.ApplicationCode)
                throw new OnboardingException(409, "ApplicationInstanceMismatch", "That plan belongs to a different application.");
            instance.PlanId = plan.Id;
            instance.NumericLevel = plan.NumericLevel;
            _store.Save(state);
            var access = LoadAccess();
            access.Revision++;
            SaveAccess(access);
            Audit("server", instanceId, "subscription-changed", plan.Id);
        }
    }

    public EntitlementSnapshot IssueEntitlement(string? instanceId, string? applicationCode, string? userId = null) =>
        IssueFor(instanceId, applicationCode, string.IsNullOrWhiteSpace(userId) ? null : new AccessActor(userId, true));

    internal EntitlementSnapshot IssueFor(string? instanceId, string? applicationCode, AccessActor? actor)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "read");
        return _signer.Sign(BuildSnapshot(instance, user));
    }

    public string EntitlementKeyId() => _signer.KeyIdentifier;

    public IReadOnlyList<VerificationKey> VerificationKeys() => _signer.VerificationKeys();

    public AuthenticatedIdentity? ValidateBearer(string token) => _tokens.Validate(token);

    public bool IsTokenRevoked(string? tokenId)
    {
        if (string.IsNullOrWhiteSpace(tokenId))
            return false;
        var access = LoadAccess();
        return access.RevokedTokens.Any(item => item.TokenId == tokenId && DateTimeOffset.Parse(item.ExpiresAt) >= DateTimeOffset.UtcNow);
    }

    public AccessActor BindIdentity(AuthenticatedIdentity identity)
    {
        var access = LoadAccess();
        var user = access.Users.FirstOrDefault(item => string.Equals(item.Issuer, identity.Issuer, StringComparison.Ordinal) && string.Equals(item.Subject, identity.Subject, StringComparison.Ordinal));
        return new AccessActor(user?.Id ?? "", true)
        {
            ProviderId = identity.ProviderId,
            Issuer = identity.Issuer,
            Subject = identity.Subject,
            TokenValidated = true,
            ExpiresAt = identity.ExpiresAt,
            TokenId = identity.TokenId
        };
    }

    public bool VerifyEntitlement(EntitlementSnapshot snapshot) => _signer.Verify(snapshot);

    public string EntitlementPublicKey() => _signer.PublicKey();

    public IReadOnlyList<FeatureEntitlementContract> FeatureContracts(string? applicationCode)
    {
        var code = RequireApplication(applicationCode);
        return PlatformCatalogue.Features.Where(feature => feature.ApplicationCode == code).Select(feature =>
        {
            var plan = feature.MinimumLevel is int level
                ? PlatformCatalogue.Plans.Where(item => item.ApplicationCode == code && item.NumericLevel >= level).OrderBy(item => item.NumericLevel).First()
                : PlatformCatalogue.Plans.Where(item => item.ApplicationCode == code).OrderBy(item => item.NumericLevel).First();
            return new FeatureEntitlementContract
            {
                Id = feature.Id,
                Name = feature.Name,
                ApplicationCode = feature.ApplicationCode,
                PluginId = feature.PluginId,
                Scope = feature.Scope,
                Description = feature.Name,
                MinimumSubscriptionLevel = feature.MinimumLevel,
                EnabledByDefault = true,
                PlanId = plan.Id,
                UpgradeDescription = feature.MinimumLevel is null ? "Included with the active plugin." : AuthorizationEvaluator.CustomerUpgrade(plan.DisplayName)
            };
        }).ToArray();
    }

    private AccessActor Normalize(AccessActor? actor)
    {
        if (!_authorization.DevelopmentIdentity)
        {
            if (actor is not { Authenticated: true, TokenValidated: true } || string.IsNullOrWhiteSpace(actor.Subject))
                throw new OnboardingException(401, "Unauthenticated", "Sign in is required.");
            return actor;
        }

        if (actor is { Authenticated: false })
            throw new OnboardingException(401, "Unauthenticated", "Sign in is required.");
        if (actor is null || string.IsNullOrWhiteSpace(actor.UserId))
            return new AccessActor(AuthorizationContract.DevelopmentUserId, true)
            {
                ProviderId = "development",
                Issuer = AuthorizationContract.DevelopmentIssuer,
                Subject = AuthorizationContract.DevelopmentUserId
            };
        if (!string.IsNullOrWhiteSpace(actor.Issuer))
            return actor;
        return actor with
        {
            ProviderId = "development",
            Issuer = AuthorizationContract.DevelopmentIssuer,
            Subject = string.IsNullOrWhiteSpace(actor.Subject) ? actor.UserId : actor.Subject
        };
    }

    private void DemandInstance(StoredInstance instance, AccessActor actor, string operation, string? permission = null, string? featureId = null, bool pluginRequired = false, string? pluginId = null)
    {
        var access = LoadAccess();
        if (_authorization.DevelopmentIdentity && actor.UserId == AuthorizationContract.DevelopmentUserId)
            EnsureDevelopmentOperator(access, instance);
        if (!actor.Authenticated)
        {
            Audit(actor.UserId, instance.Id, "Unauthenticated", permission ?? featureId ?? operation);
            throw new OnboardingException(401, "Unauthenticated", "Sign in is required.");
        }
        var known = access.Users.Any(user => user.Id == actor.UserId);
        if (!known || string.IsNullOrWhiteSpace(actor.UserId))
        {
            Audit(actor.Subject, instance.Id, "MembershipDenied", permission ?? featureId ?? operation);
            throw new OnboardingException(404, "MembershipDenied", "This user has no membership for the application.");
        }
        var membership = access.Memberships.SingleOrDefault(item => item.UserId == actor.UserId && item.InstanceId == instance.Id);
        if (membership is null || membership.TenantId != instance.TenantId || membership.ApplicationCode != instance.ApplicationCode)
        {
            Audit(actor.UserId, instance.Id, "ApplicationInstanceMismatch", permission ?? featureId ?? operation);
            throw new OnboardingException(404, "ApplicationInstanceMismatch", "This entitlement belongs to a different application.");
        }
        var status = CurrentStatus(membership);
        if (!string.Equals(status, "Active", StringComparison.Ordinal))
        {
            var denied = AuthorizationEvaluator.Decide(new AuthorizationInput { Authenticated = true, MembershipStatus = status });
            Audit(actor.UserId, instance.Id, denied.Outcome, permission ?? featureId ?? operation);
            throw new OnboardingException(403, denied.Outcome, denied.Message);
        }
        var rolePermissions = access.Roles.Where(role => membership.RoleIds.Contains(role.Id) && !role.Revoked).SelectMany(role => role.Permissions);
        var effective = AuthorizationEvaluator.EffectivePermissions(rolePermissions, membership.Grants, membership.Denials);
        var feature = featureId is null ? null : PlatformCatalogue.Features.FirstOrDefault(item => item.Id == featureId && item.ApplicationCode == instance.ApplicationCode);
        var enabled = feature is null || access.FeatureToggles.All(item => item.InstanceId != instance.Id || item.FeatureId != feature.Id || item.Enabled);
        var decision = AuthorizationEvaluator.Decide(new AuthorizationInput
        {
            Authenticated = true,
            PluginRequired = pluginRequired || feature is not null,
            PluginActive = pluginId is null || instance.PluginIds.Contains(pluginId),
            FeatureRequired = feature is not null,
            FeatureEnabled = enabled,
            MinimumLevel = feature?.MinimumLevel,
            PlanLevel = instance.NumericLevel,
            Permission = permission,
            Permissions = effective.ToArray(),
            Operation = operation,
            ExplicitDenial = permission is not null && membership.Denials.Contains(permission, StringComparer.Ordinal)
        });
        if (decision.Outcome == "Available")
            return;
        var message = decision.Outcome == "UpgradeRequired" && feature?.MinimumLevel is int level
            ? AuthorizationEvaluator.CustomerUpgrade(PlatformCatalogue.UpgradePlanName(instance.ApplicationCode, level))
            : decision.Message;
        Audit(actor.UserId, instance.Id, decision.Outcome, permission ?? featureId ?? pluginId ?? operation);
        throw new OnboardingException(decision.Outcome == "Unauthenticated" ? 401 : 403, decision.Outcome, message);
    }

    private HashSet<string> EffectiveFor(StoredInstance instance, AccessActor actor)
    {
        var access = LoadAccess();
        if (_authorization.DevelopmentIdentity && actor.UserId == AuthorizationContract.DevelopmentUserId)
            EnsureDevelopmentOperator(access, instance);
        var membership = access.Memberships.SingleOrDefault(item => item.UserId == actor.UserId && item.InstanceId == instance.Id);
        if (membership is null || !string.Equals(CurrentStatus(membership), "Active", StringComparison.Ordinal))
            return [];
        var roles = access.Roles.Where(role => membership.RoleIds.Contains(role.Id) && !role.Revoked).SelectMany(role => role.Permissions);
        return AuthorizationEvaluator.EffectivePermissions(roles, membership.Grants, membership.Denials).ToHashSet(StringComparer.Ordinal);
    }

    private EntitlementSnapshot BuildSnapshot(StoredInstance instance, AccessActor actor)
    {
        var access = LoadAccess();
        if (_authorization.DevelopmentIdentity && actor.UserId == AuthorizationContract.DevelopmentUserId)
            EnsureDevelopmentOperator(access, instance);
        var membership = access.Memberships.Single(item => item.UserId == actor.UserId && item.InstanceId == instance.Id);
        var rolePermissions = access.Roles.Where(role => membership.RoleIds.Contains(role.Id) && !role.Revoked).SelectMany(role => role.Permissions);
        var effective = AuthorizationEvaluator.EffectivePermissions(rolePermissions, membership.Grants, membership.Denials);
        var policy = access.OfflinePolicies.SingleOrDefault(item => item.ApplicationCode == instance.ApplicationCode) ?? DefaultPolicy(instance.ApplicationCode);
        var now = DateTimeOffset.UtcNow;
        var features = PlatformCatalogue.Features.Where(feature => feature.ApplicationCode == instance.ApplicationCode).Select(feature => new EntitlementFeatureState
        {
            Id = feature.Id,
            PluginId = feature.PluginId,
            Enabled = access.FeatureToggles.All(item => item.InstanceId != instance.Id || item.FeatureId != feature.Id || item.Enabled),
            MinimumLevel = feature.MinimumLevel
        }).ToArray();
        return new EntitlementSnapshot
        {
            SchemaVersion = AuthorizationContract.UserSnapshotSchemaVersion,
            Issuer = membership.Issuer,
            Subject = membership.Subject,
            EaosUserId = membership.UserId,
            MembershipId = membership.Id,
            MembershipRevision = membership.Revision,
            MembershipStatus = CurrentStatus(membership),
            TenantId = instance.TenantId,
            ApplicationCode = instance.ApplicationCode,
            ApplicationProductId = string.IsNullOrWhiteSpace(membership.ApplicationProductId) ? instance.ApplicationCode : membership.ApplicationProductId,
            InstanceId = instance.Id,
            SubscriptionId = instance.CheckoutId,
            PlanId = instance.PlanId,
            PlanName = PlatformCatalogue.FindPlan(instance.PlanId)?.DisplayName ?? instance.PlanId,
            NumericLevel = instance.NumericLevel,
            Plugins = instance.PluginIds.OrderBy(item => item, StringComparer.Ordinal).ToArray(),
            Features = features,
            Revision = access.Revision,
            PermissionRevision = access.PermissionRevision,
            Permissions = effective.OrderBy(item => item, StringComparer.Ordinal).ToArray(),
            Denials = membership.Denials.OrderBy(item => item, StringComparer.Ordinal).ToArray(),
            RoleIds = membership.RoleIds.OrderBy(item => item, StringComparer.Ordinal).ToArray(),
            IssuedAt = now.ToString("O"),
            ValidFrom = now.ToString("O"),
            ExpiresAt = now.AddHours(policy.WindowHours).ToString("O"),
            OfflineWindowHours = policy.WindowHours,
            OfflineGraceHours = policy.GraceHours,
            OfflineAfterExpiry = policy.AfterExpiry
        };
    }

    private void EnsureDevelopmentOperator(AccessFile access, StoredInstance instance)
    {
        const string roleId = "development-operator";
        var permissions = PermissionCatalogue.Ids.OrderBy(item => item, StringComparer.Ordinal).ToList();
        var changed = false;
        var role = access.Roles.SingleOrDefault(item => item.Id == roleId);
        if (role is null)
        {
            access.Roles.Add(new AccessRole { Id = roleId, Name = "Development operator", Permissions = permissions });
            changed = true;
        }
        else if (role.Permissions.Count != permissions.Count || permissions.Any(item => !role.Permissions.Contains(item, StringComparer.Ordinal)))
        {
            role.Permissions = permissions;
            changed = true;
        }
        var user = access.Users.SingleOrDefault(item => item.Id == AuthorizationContract.DevelopmentUserId);
        if (user is null)
            access.Users.Add(new AccessUser { Id = AuthorizationContract.DevelopmentUserId, DisplayName = "Development operator", Issuer = AuthorizationContract.DevelopmentIssuer, Subject = AuthorizationContract.DevelopmentUserId });
        else
        {
            user.Issuer = AuthorizationContract.DevelopmentIssuer;
            user.Subject = AuthorizationContract.DevelopmentUserId;
        }
        if (access.OfflinePolicies.Count == 0)
        {
            access.OfflinePolicies.Add(DefaultPolicy("commerce"));
            access.OfflinePolicies.Add(DefaultPolicy("academy"));
        }
        var membership = access.Memberships.SingleOrDefault(item => item.UserId == AuthorizationContract.DevelopmentUserId && item.InstanceId == instance.Id);
        if (membership is null)
        {
            var now = DateTimeOffset.UtcNow.ToString("O");
            access.Memberships.Add(new AccessMembership
            {
                Id = "membership-dev-operator-" + instance.Id,
                Issuer = AuthorizationContract.DevelopmentIssuer,
                Subject = AuthorizationContract.DevelopmentUserId,
                UserId = AuthorizationContract.DevelopmentUserId,
                TenantId = instance.TenantId,
                ApplicationProductId = instance.ApplicationCode,
                InstanceId = instance.Id,
                ApplicationCode = instance.ApplicationCode,
                Status = "Active",
                RoleIds = [roleId],
                Revision = 1,
                CreatedAt = now,
                UpdatedAt = now,
                ActivatedAt = now
            });
            SaveAccess(access);
            Audit(AuthorizationContract.DevelopmentUserId, instance.Id, "development-bootstrap", "membership");
            return;
        }

        if (string.IsNullOrWhiteSpace(membership.Id))
        {
            membership.Id = "membership-dev-operator-" + instance.Id;
            changed = true;
        }
        membership.Issuer = AuthorizationContract.DevelopmentIssuer;
        membership.Subject = AuthorizationContract.DevelopmentUserId;
        if (string.IsNullOrWhiteSpace(membership.Status))
        {
            membership.Status = "Active";
            changed = true;
        }
        membership.ApplicationProductId = instance.ApplicationCode;
        if (!membership.RoleIds.Contains(roleId))
        {
            membership.RoleIds.Add(roleId);
            changed = true;
        }
        if (changed)
            SaveAccess(access);
    }

    private RuntimeDocument AddLockedMenus(RuntimeDocument document, StoredInstance instance, IReadOnlySet<string> permissions, AccessFile access)
    {
        var menus = document.Menus.ToList();
        foreach (var contribution in RuntimeMetadataCatalogue.Contributions)
        {
            if (!contribution.Applications.Contains(instance.ApplicationCode) || !instance.PluginIds.Contains(contribution.PluginId))
                continue;
            foreach (var menu in contribution.Menus)
            {
                if (menu.Entitlement is null || menus.Any(item => item.Id == menu.Id))
                    continue;
                if (menu.Permission is not null && !permissions.Contains(menu.Permission))
                    continue;
                var feature = PlatformCatalogue.Features.FirstOrDefault(item => item.Id == menu.Entitlement && item.ApplicationCode == instance.ApplicationCode);
                if (feature is null)
                    continue;
                var enabled = access.FeatureToggles.All(item => item.InstanceId != instance.Id || item.FeatureId != feature.Id || item.Enabled);
                var decision = AuthorizationEvaluator.Decide(new AuthorizationInput
                {
                    Authenticated = true,
                    PluginRequired = true,
                    PluginActive = true,
                    FeatureRequired = true,
                    FeatureEnabled = enabled,
                    MinimumLevel = feature.MinimumLevel,
                    PlanLevel = instance.NumericLevel,
                    Permission = menu.Permission,
                    Permissions = permissions
                });
                if (decision.Outcome is not ("UpgradeRequired" or "FeatureDisabled"))
                    continue;
                var message = decision.Outcome == "UpgradeRequired" && feature.MinimumLevel is int level
                    ? AuthorizationEvaluator.CustomerUpgrade(PlatformCatalogue.UpgradePlanName(instance.ApplicationCode, level))
                    : decision.Message;
                menus.Add(new RuntimeMenu
                {
                    Id = menu.Id,
                    PluginId = menu.PluginId,
                    Label = menu.Label,
                    ParentId = menu.ParentId,
                    Order = menu.Order,
                    Icon = menu.Icon,
                    RouteKey = menu.RouteKey,
                    EntityId = menu.EntityId,
                    Open = menu.Open,
                    Permission = menu.Permission,
                    Entitlement = menu.Entitlement,
                    AccessOutcome = decision.Outcome,
                    AccessMessage = message
                });
            }
        }

        return new RuntimeDocument
        {
            ApplicationCode = document.ApplicationCode,
            ActivePlugins = document.ActivePlugins,
            Permissions = document.Permissions,
            Entitlements = document.Entitlements,
            Menus = menus.OrderBy(item => item.Order).ThenBy(item => item.Label, StringComparer.Ordinal).ToArray(),
            Entities = document.Entities
        };
    }

    private static OfflinePolicy DefaultPolicy(string applicationCode) => applicationCode == "academy"
        ? new OfflinePolicy { ApplicationCode = "academy", WindowHours = 48, GraceHours = 12, AfterExpiry = "deny" }
        : new OfflinePolicy { ApplicationCode = "commerce", WindowHours = 72, GraceHours = 24, AfterExpiry = "read-only" };

    private static string CurrentStatus(AccessMembership membership)
    {
        if (!string.IsNullOrWhiteSpace(membership.ExpiresAt) && DateTimeOffset.TryParse(membership.ExpiresAt, out var expires) && expires <= DateTimeOffset.UtcNow)
            return "Expired";
        return string.IsNullOrWhiteSpace(membership.Status) ? "Active" : membership.Status;
    }

    private AccessFile LoadAccess()
    {
        if (!File.Exists(_accessPath))
            return new AccessFile();
        var access = JsonSerializer.Deserialize<AccessFile>(File.ReadAllText(_accessPath), AccessJson) ?? new AccessFile();
        access.Challenges ??= [];
        access.Rates ??= [];
        var migrated = access.SchemaVersion < 2;
        access.SchemaVersion = 2;
        foreach (var user in access.Users)
        {
            if (!string.IsNullOrWhiteSpace(user.Issuer))
                continue;
            user.Issuer = AuthorizationContract.DevelopmentIssuer;
            user.Subject = user.Id;
            migrated = true;
        }

        foreach (var membership in access.Memberships)
        {
            if (string.IsNullOrWhiteSpace(membership.Id))
            {
                membership.Id = "membership-" + membership.UserId + "-" + membership.InstanceId;
                migrated = true;
            }
            if (string.IsNullOrWhiteSpace(membership.Status))
            {
                membership.Status = "Active";
                migrated = true;
            }
            if (string.IsNullOrWhiteSpace(membership.Issuer))
            {
                membership.Issuer = AuthorizationContract.DevelopmentIssuer;
                membership.Subject = membership.UserId;
                migrated = true;
            }
            if (string.IsNullOrWhiteSpace(membership.ApplicationProductId))
            {
                membership.ApplicationProductId = membership.ApplicationCode;
                migrated = true;
            }
        }

        if (migrated)
            SaveAccess(access);
        return access;
    }

    private void SaveAccess(AccessFile access)
    {
        var temp = _accessPath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(access, AccessJson));
        File.Move(temp, _accessPath, true);
    }

    private void Audit(string userId, string instanceId, string outcome, string resource)
    {
        if (!_auditEnabled)
            return;
        var line = JsonSerializer.Serialize(new { at = DateTimeOffset.UtcNow, userId, instanceId, outcome, resource });
        File.AppendAllText(_auditPath, line + Environment.NewLine);
    }

    private sealed class AccessFile
    {
        public int SchemaVersion { get; set; } = 2;
        public int Revision { get; set; } = 1;
        public int PermissionRevision { get; set; } = 1;
        public List<AccessUser> Users { get; set; } = [];
        public List<AccessRole> Roles { get; set; } = [];
        public List<AccessMembership> Memberships { get; set; } = [];
        public List<FeatureToggle> FeatureToggles { get; set; } = [];
        public List<OfflinePolicy> OfflinePolicies { get; set; } = [];
        public List<StoredSession> Sessions { get; set; } = [];
        public List<RevokedToken> RevokedTokens { get; set; } = [];
        public List<StoredCommand> Commands { get; set; } = [];
        public List<StoredCommand> RejectedCommands { get; set; } = [];
        public List<string> ExecutedOperations { get; set; } = [];
        public List<AcceptedRevision> AcceptedRevisions { get; set; } = [];
        public List<DiscoveryChallenge> Challenges { get; set; } = [];
        public List<DiscoveryRate> Rates { get; set; } = [];
    }

    private sealed class AccessUser
    {
        public string Id { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public string Issuer { get; set; } = "";
        public string Subject { get; set; } = "";
        public string? EmailNormalized { get; set; }
        public string? MobileNormalized { get; set; }
    }

    private sealed class AccessRole
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string TenantId { get; set; } = "";
        public string ApplicationCode { get; set; } = "";
        public string InstanceId { get; set; } = "";
        public int Revision { get; set; } = 1;
        public bool Revoked { get; set; }
        public List<string> Permissions { get; set; } = [];
    }

    private sealed class AccessMembership
    {
        public string Id { get; set; } = "";
        public string Issuer { get; set; } = "";
        public string Subject { get; set; } = "";
        public string UserId { get; set; } = "";
        public string TenantId { get; set; } = "";
        public string ApplicationProductId { get; set; } = "";
        public string InstanceId { get; set; } = "";
        public string ApplicationCode { get; set; } = "";
        public string Status { get; set; } = "Active";
        public int Revision { get; set; } = 1;
        public string CreatedAt { get; set; } = "";
        public string UpdatedAt { get; set; } = "";
        public string? ActivatedAt { get; set; }
        public string? ExpiresAt { get; set; }
        public List<string> RoleIds { get; set; } = [];
        public List<string> Grants { get; set; } = [];
        public List<string> Denials { get; set; } = [];
    }

    private sealed class StoredSession
    {
        public string Id { get; set; } = "";
        public string UserId { get; set; } = "";
        public string Issuer { get; set; } = "";
        public string Subject { get; set; } = "";
        public string? TokenId { get; set; }
        public string ExpiresAt { get; set; } = "";
        public bool Ended { get; set; }
    }

    private sealed class RevokedToken
    {
        public string TokenId { get; set; } = "";
        public string ExpiresAt { get; set; } = "";
    }

    private sealed class StoredCommand
    {
        public string OperationId { get; set; } = "";
        public string TenantId { get; set; } = "";
        public string ApplicationCode { get; set; } = "";
        public string InstanceId { get; set; } = "";
        public string EaosUserId { get; set; } = "";
        public string MembershipId { get; set; } = "";
        public int PermissionRevision { get; set; }
        public string CreatedAt { get; set; } = "";
        public string Permission { get; set; } = "";
        public string Operation { get; set; } = "write";
        public string RouteKey { get; set; } = "";
        public string CommandId { get; set; } = "";
        public string Payload { get; set; } = "";
        public string? RejectionCode { get; set; }
    }

    private sealed class AcceptedRevision
    {
        public string MembershipId { get; set; } = "";
        public int EntitlementRevision { get; set; }
        public int PermissionRevision { get; set; }
    }

    private sealed class FeatureToggle
    {
        public string InstanceId { get; set; } = "";
        public string FeatureId { get; set; } = "";
        public bool Enabled { get; set; } = true;
    }

    private sealed class OfflinePolicy
    {
        public string ApplicationCode { get; set; } = "";
        public int WindowHours { get; set; }
        public int GraceHours { get; set; }
        public string AfterExpiry { get; set; } = "read-only";
    }
}

public sealed record AccessActor(string UserId, bool Authenticated) : IAuthenticatedUserContext
{
    public string? ProviderId { get; init; }
    public string Issuer { get; init; } = "";
    public string Subject { get; init; } = "";
    public bool TokenValidated { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    public string? TokenId { get; init; }
    string? IAuthenticatedUserContext.Issuer => string.IsNullOrEmpty(Issuer) ? null : Issuer;
    string? IAuthenticatedUserContext.Subject => string.IsNullOrEmpty(Subject) ? null : Subject;
    string? IAuthenticatedUserContext.UserId => string.IsNullOrEmpty(UserId) ? null : UserId;
}

public sealed record QueuedCommand(
    string OperationId,
    string TenantId,
    string ApplicationCode,
    string InstanceId,
    string EaosUserId,
    string MembershipId,
    int PermissionRevision,
    string CreatedAt,
    string Permission,
    string Operation,
    string Payload,
    string RouteKey = "",
    string CommandId = "");
