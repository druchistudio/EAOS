using System.Text.Json;
using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class AuthorizationTests
{
    [Fact]
    public void Shared_vectors_match_the_evaluator()
    {
        var file = JsonSerializer.Deserialize<VectorFile>(File.ReadAllText(Vectors()), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("The conformance file is empty.");
        foreach (var item in file.Decisions)
        {
            var decision = AuthorizationEvaluator.Decide(ToInput(item.Input));
            Assert.Equal(item.Outcome, decision.Outcome);
        }

        foreach (var item in file.Permissions)
        {
            var effective = AuthorizationEvaluator.EffectivePermissions(item.Roles, item.Grants, item.Denials);
            Assert.Equal(item.Expected.OrderBy(value => value, StringComparer.Ordinal), effective.OrderBy(value => value, StringComparer.Ordinal));
        }

        foreach (var item in file.Offline)
            Assert.Equal(item.State, AuthorizationEvaluator.OfflineState(DateTimeOffset.Parse(item.Now), DateTimeOffset.Parse(item.ExpiresAt), item.GraceHours));

        var canonical = file.Canonical;
        var payload = EntitlementCanonical.Payload(new EntitlementSnapshot
        {
            SchemaVersion = canonical.SchemaVersion,
            PolicyVersion = canonical.PolicyVersion,
            TenantId = canonical.TenantId,
            ApplicationCode = canonical.ApplicationCode,
            InstanceId = canonical.InstanceId,
            SubscriptionId = canonical.SubscriptionId,
            PlanId = canonical.PlanId,
            PlanName = canonical.PlanName,
            NumericLevel = canonical.NumericLevel,
            Plugins = canonical.Plugins,
            Features = canonical.Features.Select(feature => new EntitlementFeatureState { Id = feature.Id, PluginId = feature.PluginId, Enabled = feature.Enabled, MinimumLevel = feature.MinimumLevel }).ToArray(),
            Revision = canonical.Revision,
            IssuedAt = canonical.IssuedAt,
            ValidFrom = canonical.ValidFrom,
            ExpiresAt = canonical.ExpiresAt,
            OfflineWindowHours = canonical.OfflineWindowHours,
            OfflineGraceHours = canonical.OfflineGraceHours,
            OfflineAfterExpiry = canonical.OfflineAfterExpiry,
            KeyId = canonical.KeyId
        });
        Assert.Equal(canonical.Payload, payload);
        var userCanonical = file.CanonicalUser;
        var userPayload = EntitlementCanonical.Payload(new EntitlementSnapshot
        {
            SchemaVersion = userCanonical.SchemaVersion,
            PolicyVersion = userCanonical.PolicyVersion,
            Issuer = userCanonical.Issuer,
            Subject = userCanonical.Subject,
            EaosUserId = userCanonical.EaosUserId,
            MembershipId = userCanonical.MembershipId,
            MembershipRevision = userCanonical.MembershipRevision,
            MembershipStatus = userCanonical.MembershipStatus,
            TenantId = userCanonical.TenantId,
            ApplicationCode = userCanonical.ApplicationCode,
            ApplicationProductId = userCanonical.ApplicationProductId,
            InstanceId = userCanonical.InstanceId,
            SubscriptionId = userCanonical.SubscriptionId,
            PlanId = userCanonical.PlanId,
            PlanName = userCanonical.PlanName,
            NumericLevel = userCanonical.NumericLevel,
            Plugins = userCanonical.Plugins,
            Features = userCanonical.Features.Select(feature => new EntitlementFeatureState { Id = feature.Id, PluginId = feature.PluginId, Enabled = feature.Enabled, MinimumLevel = feature.MinimumLevel }).ToArray(),
            Revision = userCanonical.Revision,
            PermissionRevision = userCanonical.PermissionRevision,
            Permissions = userCanonical.Permissions,
            Denials = userCanonical.Denials,
            RoleIds = userCanonical.RoleIds,
            IssuedAt = userCanonical.IssuedAt,
            ValidFrom = userCanonical.ValidFrom,
            ExpiresAt = userCanonical.ExpiresAt,
            OfflineWindowHours = userCanonical.OfflineWindowHours,
            OfflineGraceHours = userCanonical.OfflineGraceHours,
            OfflineAfterExpiry = userCanonical.OfflineAfterExpiry,
            KeyId = userCanonical.KeyId
        });
        Assert.Equal(userCanonical.Payload, userPayload);
        Assert.DoesNotContain("numericLevel", AuthorizationEvaluator.CustomerUpgrade("Commerce Plus"), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Category", "SqlIntegration")]
    public void Production_identity_is_not_taken_from_a_missing_provider()
    {
        var directory = Path.Combine(Path.GetTempPath(), "eaos-auth-" + Guid.NewGuid().ToString("N"));
        var service = new OnboardingService(directory, new TenantDatabaseOptions { NamePrefix = "EAOSIT" }, null, new AuthorizationOptions { DevelopmentIdentity = false });
        var error = Assert.Throws<OnboardingException>(() => service.RuntimeMetadata("commerce-1", "commerce", new AccessActor("dev-operator", true)));
        Assert.Equal(401, error.Status);
        Assert.Equal("Unauthenticated", error.Code);
        Directory.Delete(directory, true);
    }

    [Fact]
    public void Signed_snapshot_rejects_tampering_and_keeps_the_private_key_server_side()
    {
        var directory = Path.Combine(Path.GetTempPath(), "eaos-sign-" + Guid.NewGuid().ToString("N"));
        var signer = new EntitlementSigner(directory);
        var snapshot = signer.Sign(new EntitlementSnapshot
        {
            TenantId = "tenant-a",
            ApplicationCode = "commerce",
            InstanceId = "commerce-1",
            SubscriptionId = "sub-1",
            PlanId = "commerce-silver",
            PlanName = "Starter",
            NumericLevel = 1,
            Plugins = ["product-catalogue"],
            Features = [new EntitlementFeatureState { Id = "sales.item-discount", PluginId = "sales", Enabled = true }],
            Revision = 1,
            IssuedAt = "2026-12-08T00:00:00Z",
            ValidFrom = "2026-12-08T00:00:00Z",
            ExpiresAt = "2026-12-11T00:00:00Z",
            OfflineWindowHours = 72,
            OfflineGraceHours = 24,
            OfflineAfterExpiry = "read-only"
        });
        Assert.True(signer.Verify(snapshot));
        Assert.False(signer.Verify(Clone(snapshot, signature: "not-a-signature")));
        Assert.False(signer.Verify(Clone(snapshot, instanceId: "commerce-other")));
        var keyFile = File.ReadAllText(Path.Combine(directory, "entitlement-signing-key.json"));
        Assert.Contains("pkcs8", keyFile, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pkcs8", signer.PublicKey(), StringComparison.OrdinalIgnoreCase);
        Directory.Delete(directory, true);
    }

    private static AuthorizationInput ToInput(VectorInput input) => new()
    {
        Authenticated = input.Authenticated,
        PluginRequired = input.PluginRequired,
        PluginActive = input.PluginActive,
        FeatureRequired = input.FeatureRequired,
        FeatureEnabled = input.FeatureEnabled ?? true,
        MinimumLevel = input.MinimumLevel,
        PlanLevel = input.PlanLevel,
        Permission = input.Permission,
        Permissions = input.Permissions ?? [],
        PolicyVersion = input.PolicyVersion ?? AuthorizationContract.PolicyVersion,
        SupportedPolicyVersion = input.SupportedPolicyVersion ?? AuthorizationContract.PolicyVersion,
        SignatureValid = input.SignatureValid ?? true,
        InstanceMatches = input.InstanceMatches ?? true,
        Expired = input.Expired,
        WithinGrace = input.WithinGrace,
        AfterExpiry = input.AfterExpiry ?? "read-only",
        Operation = input.Operation ?? "read",
        MembershipStatus = input.MembershipStatus ?? "Active",
        UserBindingMatches = input.UserBindingMatches ?? true,
        MembershipMatches = input.MembershipMatches ?? true,
        TenantMatches = input.TenantMatches ?? true,
        ApplicationMatches = input.ApplicationMatches ?? true,
        KeyStatus = input.KeyStatus ?? "active",
        ExplicitDenial = input.ExplicitDenial,
        CommandOwnerMatches = input.CommandOwnerMatches ?? true,
        DuplicateReplay = input.DuplicateReplay,
        PermissionRevisionCurrent = input.PermissionRevisionCurrent ?? true
    };

    private static EntitlementSnapshot Clone(EntitlementSnapshot snapshot, string? signature = null, string? instanceId = null) => new()
    {
        SchemaVersion = snapshot.SchemaVersion,
        PolicyVersion = snapshot.PolicyVersion,
        TenantId = snapshot.TenantId,
        ApplicationCode = snapshot.ApplicationCode,
        InstanceId = instanceId ?? snapshot.InstanceId,
        SubscriptionId = snapshot.SubscriptionId,
        PlanId = snapshot.PlanId,
        PlanName = snapshot.PlanName,
        NumericLevel = snapshot.NumericLevel,
        Plugins = snapshot.Plugins,
        Features = snapshot.Features,
        Revision = snapshot.Revision,
        IssuedAt = snapshot.IssuedAt,
        ValidFrom = snapshot.ValidFrom,
        ExpiresAt = snapshot.ExpiresAt,
        OfflineWindowHours = snapshot.OfflineWindowHours,
        OfflineGraceHours = snapshot.OfflineGraceHours,
        OfflineAfterExpiry = snapshot.OfflineAfterExpiry,
        KeyId = snapshot.KeyId,
        Signature = signature ?? snapshot.Signature
    };

    private static string Vectors()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "shared", "authorization", "authorization-vectors.json");
            if (File.Exists(candidate))
                return candidate;
            directory = directory.Parent;
        }

        throw new InvalidOperationException("The shared authorization vectors were not found.");
    }

    private sealed class VectorFile
    {
        public DecisionVector[] Decisions { get; set; } = [];
        public PermissionVector[] Permissions { get; set; } = [];
        public OfflineVector[] Offline { get; set; } = [];
        public CanonicalVector Canonical { get; set; } = new();
        public UserCanonicalVector CanonicalUser { get; set; } = new();
    }

    private sealed class DecisionVector
    {
        public string Name { get; set; } = "";
        public VectorInput Input { get; set; } = new();
        public string Outcome { get; set; } = "";
    }

    private sealed class VectorInput
    {
        public bool Authenticated { get; set; }
        public bool PluginRequired { get; set; }
        public bool PluginActive { get; set; }
        public bool FeatureRequired { get; set; }
        public bool? FeatureEnabled { get; set; }
        public int? MinimumLevel { get; set; }
        public int PlanLevel { get; set; }
        public string? Permission { get; set; }
        public string[]? Permissions { get; set; }
        public int? PolicyVersion { get; set; }
        public int? SupportedPolicyVersion { get; set; }
        public bool? SignatureValid { get; set; }
        public bool? InstanceMatches { get; set; }
        public bool Expired { get; set; }
        public bool WithinGrace { get; set; }
        public string? AfterExpiry { get; set; }
        public string? Operation { get; set; }
        public string? MembershipStatus { get; set; }
        public bool? UserBindingMatches { get; set; }
        public bool? MembershipMatches { get; set; }
        public bool? TenantMatches { get; set; }
        public bool? ApplicationMatches { get; set; }
        public string? KeyStatus { get; set; }
        public bool ExplicitDenial { get; set; }
        public bool? CommandOwnerMatches { get; set; }
        public bool DuplicateReplay { get; set; }
        public bool? PermissionRevisionCurrent { get; set; }
    }

    private sealed class PermissionVector
    {
        public string Name { get; set; } = "";
        public string[] Roles { get; set; } = [];
        public string[] Grants { get; set; } = [];
        public string[] Denials { get; set; } = [];
        public string[] Expected { get; set; } = [];
    }

    private sealed class OfflineVector
    {
        public string Name { get; set; } = "";
        public string Now { get; set; } = "";
        public string ExpiresAt { get; set; } = "";
        public int GraceHours { get; set; }
        public string State { get; set; } = "";
    }

    private class CanonicalVector
    {
        public int SchemaVersion { get; set; }
        public int PolicyVersion { get; set; }
        public string TenantId { get; set; } = "";
        public string ApplicationCode { get; set; } = "";
        public string InstanceId { get; set; } = "";
        public string SubscriptionId { get; set; } = "";
        public string PlanId { get; set; } = "";
        public string PlanName { get; set; } = "";
        public int NumericLevel { get; set; }
        public string[] Plugins { get; set; } = [];
        public FeatureVector[] Features { get; set; } = [];
        public int Revision { get; set; }
        public string IssuedAt { get; set; } = "";
        public string ValidFrom { get; set; } = "";
        public string ExpiresAt { get; set; } = "";
        public int OfflineWindowHours { get; set; }
        public int OfflineGraceHours { get; set; }
        public string OfflineAfterExpiry { get; set; } = "";
        public string KeyId { get; set; } = "";
        public string Payload { get; set; } = "";
    }

    private sealed class UserCanonicalVector : CanonicalVector
    {
        public string Issuer { get; set; } = "";
        public string Subject { get; set; } = "";
        public string EaosUserId { get; set; } = "";
        public string MembershipId { get; set; } = "";
        public int MembershipRevision { get; set; }
        public string MembershipStatus { get; set; } = "";
        public string ApplicationProductId { get; set; } = "";
        public int PermissionRevision { get; set; }
        public string[] Permissions { get; set; } = [];
        public string[] Denials { get; set; } = [];
        public string[] RoleIds { get; set; } = [];
    }

    private sealed class FeatureVector
    {
        public string Id { get; set; } = "";
        public string PluginId { get; set; } = "";
        public bool Enabled { get; set; }
        public int? MinimumLevel { get; set; }
    }
}
