using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Shared authorization decision. Plugin activation, subscription entitlement, and user permission are independent.
/// Customer messages do not include internal plan levels.
/// </summary>
public static class AuthorizationContract
{
    public const int SchemaVersion = 1;
    public const int UserSnapshotSchemaVersion = 2;
    public const int PolicyVersion = 1;
    public const string DevelopmentUserId = "dev-operator";
    public const string DevelopmentIssuer = "eaos-development";
}

public sealed record AuthorizationInput
{
    public bool Authenticated { get; init; }
    public bool PluginRequired { get; init; }
    public bool PluginActive { get; init; }
    public bool FeatureRequired { get; init; }
    public bool FeatureEnabled { get; init; } = true;
    public int? MinimumLevel { get; init; }
    public int PlanLevel { get; init; }
    public string? Permission { get; init; }
    public IReadOnlyCollection<string> Permissions { get; init; } = [];
    public int PolicyVersion { get; init; } = AuthorizationContract.PolicyVersion;
    public int SupportedPolicyVersion { get; init; } = AuthorizationContract.PolicyVersion;
    public bool SignatureValid { get; init; } = true;
    public bool InstanceMatches { get; init; } = true;
    public bool Expired { get; init; }
    public bool WithinGrace { get; init; }
    public string AfterExpiry { get; init; } = "read-only";
    public string Operation { get; init; } = "read";
    public string MembershipStatus { get; init; } = "Active";
    public bool UserBindingMatches { get; init; } = true;
    public bool MembershipMatches { get; init; } = true;
    public bool TenantMatches { get; init; } = true;
    public bool ApplicationMatches { get; init; } = true;
    public string KeyStatus { get; init; } = "active";
    public bool ExplicitDenial { get; init; }
    public bool CommandOwnerMatches { get; init; } = true;
    public bool DuplicateReplay { get; init; }
    public bool PermissionRevisionCurrent { get; init; } = true;
}

public sealed record AuthorizationDecision(string Outcome, string ReasonCode, string Message);

public static class AuthorizationEvaluator
{
    public static AuthorizationDecision Decide(AuthorizationInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (!input.Authenticated)
            return Deny("Unauthenticated", "sign-in-required", "Sign in is required.");
        var membership = MembershipDecision(input.MembershipStatus);
        if (membership is not null)
            return membership;
        if (!input.UserBindingMatches)
            return Deny("UserBindingMismatch", "user-binding", "This authorization belongs to a different user.");
        if (!input.MembershipMatches)
            return Deny("MembershipMismatch", "membership-binding", "This authorization belongs to a different membership.");
        if (!input.TenantMatches)
            return Deny("TenantMismatch", "tenant-binding", "This authorization belongs to a different tenant.");
        if (!input.ApplicationMatches)
            return Deny("ApplicationMismatch", "application-binding", "This authorization belongs to a different application.");
        if (input.KeyStatus == "unknown")
            return Deny("UnknownSigningKey", "signing-key", "The signing key is not recognized.");
        if (input.KeyStatus == "revoked")
            return Deny("RevokedSigningKey", "signing-key", "The signing key has been revoked.");
        if (input.PolicyVersion != input.SupportedPolicyVersion)
            return Deny("PolicyIncompatible", "policy-version", "This application cannot read the entitlement policy.");
        if (!input.SignatureValid)
            return Deny("InvalidEntitlement", "signature", "The entitlement snapshot is not valid.");
        if (!input.InstanceMatches)
            return Deny("ApplicationInstanceMismatch", "instance-binding", "This entitlement belongs to a different application.");
        if (input.Expired && !(input.WithinGrace && input.AfterExpiry == "read-only" && input.Operation == "read"))
            return Deny("EntitlementExpired", "offline-expired", "The offline entitlement has expired. Connect to continue.");
        if (input.PluginRequired && !input.PluginActive)
            return Deny("PluginNotActive", "plugin-inactive", "This capability is not active for the application.");
        if (input.FeatureRequired && !input.FeatureEnabled)
            return Deny("FeatureDisabled", "feature-disabled", "This feature is turned off.");
        if (input.FeatureRequired && input.MinimumLevel is int minimum && input.PlanLevel < minimum)
            return Deny("UpgradeRequired", "subscription-level", "Available on a higher plan.");
        if (input.ExplicitDenial && !string.IsNullOrEmpty(input.Permission))
            return Deny("PermissionDenied", "permission-denied", "You do not have permission for this action.");
        if (!string.IsNullOrEmpty(input.Permission) && !input.Permissions.Contains(input.Permission, StringComparer.Ordinal))
            return Deny("PermissionDenied", "permission", "You do not have permission for this action.");
        if (!input.PermissionRevisionCurrent)
            return Deny("StaleAuthorization", "permission-revision", "The authorization revision is out of date.");
        if (!input.CommandOwnerMatches)
            return Deny("CommandOwnerMismatch", "command-owner", "This queued action belongs to a different user.");
        if (input.DuplicateReplay)
            return Deny("DuplicateCommand", "duplicate-command", "This queued action was already submitted.");
        return new AuthorizationDecision("Available", "allowed", "");
    }

    private static AuthorizationDecision? MembershipDecision(string status)
    {
        if (string.Equals(status, "Active", StringComparison.Ordinal))
            return null;
        return status switch
        {
            "Suspended" => Deny("MembershipSuspended", "membership-suspended", "This membership is suspended."),
            "Revoked" => Deny("MembershipRevoked", "membership-revoked", "This membership has been revoked."),
            "Expired" => Deny("MembershipExpired", "membership-expired", "This membership has expired."),
            "Invited" => Deny("MembershipInactive", "membership-invited", "This membership is not active."),
            "Unknown" => Deny("MembershipDenied", "membership-unknown", "This user has no membership for the application."),
            _ => Deny("MembershipInactive", "membership-inactive", "This membership is not active.")
        };
    }

    public static IReadOnlySet<string> EffectivePermissions(IEnumerable<string> roleGrants, IEnumerable<string> userGrants, IEnumerable<string> userDenials)
    {
        var effective = new HashSet<string>(roleGrants, StringComparer.Ordinal);
        effective.UnionWith(userGrants);
        effective.ExceptWith(userDenials);
        return effective;
    }

    public static string OfflineState(DateTimeOffset now, DateTimeOffset expiresAt, int graceHours)
    {
        if (now <= expiresAt)
            return "valid";
        if (now <= expiresAt.AddHours(graceHours))
            return "grace";
        return "expired";
    }

    public static string CustomerUpgrade(string planName) => $"Available on the {planName} plan.";

    private static AuthorizationDecision Deny(string outcome, string reason, string message) => new(outcome, reason, message);
}

public sealed record PermissionDefinition(string Id, string PluginId, string Description, string Resource, string Action, string? Scope, int Version);

public static class PermissionCatalogue
{
    public static IReadOnlyList<PermissionDefinition> All { get; } =
    [
        Permit("product.read", "product-catalogue", "Read products", "product", "read"),
        Permit("product.create", "product-catalogue", "Create products", "product", "create"),
        Permit("product.update", "product-catalogue", "Update products", "product", "update"),
        Permit("product.archive", "product-catalogue", "Archive products", "product", "archive"),
        Permit("product.barcode.manage", "product-catalogue", "Manage barcodes", "barcode", "manage"),
        Permit("product.variant.manage", "product-catalogue", "Manage variants and attributes", "variant", "manage"),
        Permit("product.cost.read", "product-catalogue", "Read product cost", "product", "read", "cost"),
        Permit("category.manage", "product-catalogue", "Manage categories", "category", "manage"),
        Permit("brand.manage", "product-catalogue", "Manage brands", "brand", "manage"),
        Permit("unit.manage", "product-catalogue", "Manage units", "unit", "manage"),
        Permit("inventory.read", "inventory", "Read stock", "inventory", "read"),
        Permit("inventory.opening-stock", "inventory", "Post opening stock", "stock", "opening"),
        Permit("inventory.receive", "inventory", "Receive stock", "stock", "receive"),
        Permit("inventory.issue", "inventory", "Issue stock", "stock", "issue"),
        Permit("inventory.adjust", "inventory", "Adjust stock", "stock", "adjust"),
        Permit("inventory.transfer", "inventory", "Transfer stock", "stock", "transfer"),
        Permit("inventory.reconcile", "inventory", "Reconcile stock", "stock", "reconcile"),
        Permit("inventory.valuation.read", "inventory", "Read valuation amounts", "valuation", "read"),
        Permit("inventory.valuation.configure", "inventory", "Configure valuation", "valuation", "configure"),
        Permit("inventory.serial.manage", "inventory", "Manage serial numbers", "serial", "manage"),
        Permit("inventory.location.manage", "inventory", "Manage stock locations", "location", "manage"),
        Permit("purchase.read", "purchase", "Read purchase records", "purchase", "read"),
        Permit("purchase.order.create", "purchase", "Create purchase orders", "purchase-order", "create"),
        Permit("purchase.order.approve", "purchase", "Approve purchase orders", "purchase-order", "approve"),
        Permit("purchase.receipt.post", "purchase", "Post goods receipts", "goods-receipt", "post"),
        Permit("purchase.invoice.post", "purchase", "Post purchase invoices", "purchase-invoice", "post"),
        Permit("purchase.return.create", "purchase", "Create purchase returns", "purchase-return", "create"),
        Permit("sales.read", "sales", "Read sales records", "sales", "read"),
        Permit("sales.order.create", "sales", "Create sales orders", "sales-order", "create"),
        Permit("sales.invoice.create", "sales", "Create sales invoices", "sales-invoice", "create"),
        Permit("sales.invoice.post", "sales", "Post sales invoices", "sales-invoice", "post"),
        Permit("sales.discount.manage", "sales", "Manage discounts", "discount", "manage"),
        Permit("sales.return.create", "sales", "Create sales returns", "sales-return", "create"),
        Permit("accounts.read", "accounts", "Read accounts", "accounts", "read"),
        Permit("accounts.ledger.manage", "accounts", "Manage ledgers", "ledger", "manage"),
        Permit("accounts.voucher.create", "accounts", "Create vouchers", "voucher", "create"),
        Permit("accounts.voucher.post", "accounts", "Post vouchers", "voucher", "post"),
        Permit("accounts.receipt.manage", "accounts", "Manage receipts", "receipt", "manage"),
        Permit("accounts.payment.manage", "accounts", "Manage payments", "payment", "manage"),
        Permit("accounts.period.close", "accounts", "Close accounting periods", "period", "close"),
        Permit("class.read", "academic-structure", "Read classes", "class", "read"),
        Permit("class.create", "academic-structure", "Create classes", "class", "create"),
        Permit("class.update", "academic-structure", "Update classes", "class", "update"),
        Permit("warehouse.read", "warehouse-management", "Read warehouses", "warehouse", "read"),
        Permit("warehouse.create", "warehouse-management", "Create warehouses", "warehouse", "create"),
        Permit("warehouse.update", "warehouse-management", "Update warehouses", "warehouse", "update"),
        Permit("gst.read", "gst", "Read GST records", "gst", "read"),
        Permit("gst.create", "gst", "Create GST records", "gst", "create"),
        Permit("gst.update", "gst", "Update GST records", "gst", "update"),
        Permit("access.role.manage", "access", "Create and update roles", "role", "manage"),
        Permit("access.role.assign", "access", "Assign and revoke membership roles", "role", "assign"),
        Permit("access.permission.grant", "access", "Grant and deny user permissions", "permission", "grant"),
        Permit("access.membership.manage", "access", "Invite, suspend, and revoke membership", "membership", "manage"),
        Permit("access.audit.read", "access", "Read authorization audit history", "audit", "read"),
        Permit("admin-experience.customize", "access", "Customize the Admin Experience for the application instance", "admin-experience", "customize")
    ];

    public static IReadOnlySet<string> Ids { get; } = All.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);

    public static string ReadFor(string pluginId) => pluginId switch
    {
        "product-catalogue" => "product.read",
        "academic-structure" => "class.read",
        "warehouse-management" => "warehouse.read",
        "gst" => "gst.read",
        _ => pluginId + ".read"
    };

    public static string? StockPostPermission(string? kind) => kind switch
    {
        "opening" => "inventory.opening-stock",
        "receipt" => "inventory.receive",
        "issue" => "inventory.issue",
        "adjustment" => "inventory.adjust",
        "transfer" => "inventory.transfer",
        "return" => "inventory.receive",
        "reconciliation" => "inventory.reconcile",
        _ => null
    };

    public static readonly string[] StockPostPermissions = ["inventory.opening-stock", "inventory.receive", "inventory.issue", "inventory.adjust", "inventory.transfer", "inventory.reconcile"];

    private static PermissionDefinition Permit(string id, string pluginId, string description, string resource, string action, string? scope = null) =>
        new(id, pluginId, description, resource, action, scope, 1);
}

public sealed class EntitlementFeatureState
{
    public string Id { get; init; } = "";
    public string PluginId { get; init; } = "";
    public bool Enabled { get; init; } = true;
    public int? MinimumLevel { get; init; }
}

public sealed class EntitlementSnapshot
{
    public int SchemaVersion { get; init; } = AuthorizationContract.SchemaVersion;
    public int PolicyVersion { get; init; } = AuthorizationContract.PolicyVersion;
    public string Issuer { get; init; } = "";
    public string Subject { get; init; } = "";
    public string EaosUserId { get; init; } = "";
    public string MembershipId { get; init; } = "";
    public int MembershipRevision { get; init; }
    public string MembershipStatus { get; init; } = "";
    public string TenantId { get; init; } = "";
    public string ApplicationCode { get; init; } = "";
    public string ApplicationProductId { get; init; } = "";
    public string InstanceId { get; init; } = "";
    public string SubscriptionId { get; init; } = "";
    public string PlanId { get; init; } = "";
    public string PlanName { get; init; } = "";
    public int NumericLevel { get; init; }
    public string[] Plugins { get; init; } = [];
    public EntitlementFeatureState[] Features { get; init; } = [];
    public int Revision { get; init; }
    public int PermissionRevision { get; init; }
    public string[] Permissions { get; init; } = [];
    public string[] Denials { get; init; } = [];
    public string[] RoleIds { get; init; } = [];
    public string IssuedAt { get; init; } = "";
    public string ValidFrom { get; init; } = "";
    public string ExpiresAt { get; init; } = "";
    public int OfflineWindowHours { get; init; }
    public int OfflineGraceHours { get; init; }
    public string OfflineAfterExpiry { get; init; } = "read-only";
    public string KeyId { get; set; } = "";
    public string Signature { get; set; } = "";
}

public sealed class FeatureEntitlementContract
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string ApplicationCode { get; init; } = "";
    public string PluginId { get; init; } = "";
    public string Scope { get; init; } = "page";
    public string Description { get; init; } = "";
    public int? MinimumSubscriptionLevel { get; init; }
    public bool EnabledByDefault { get; init; } = true;
    public string PlanId { get; init; } = "";
    public string UpgradeDescription { get; init; } = "";
}

public static class EntitlementCanonical
{
    public static string Payload(EntitlementSnapshot snapshot)
    {
        var plugins = snapshot.Plugins.OrderBy(item => item, StringComparer.Ordinal).Select(Json);
        var features = snapshot.Features.OrderBy(item => item.Id, StringComparer.Ordinal).Select(Feature);
        var entitlement = "{\"schemaVersion\":" + snapshot.SchemaVersion
            + ",\"policyVersion\":" + snapshot.PolicyVersion
            + ",\"tenantId\":" + Json(snapshot.TenantId)
            + ",\"applicationCode\":" + Json(snapshot.ApplicationCode)
            + ",\"instanceId\":" + Json(snapshot.InstanceId)
            + ",\"subscriptionId\":" + Json(snapshot.SubscriptionId)
            + ",\"planId\":" + Json(snapshot.PlanId)
            + ",\"planName\":" + Json(snapshot.PlanName)
            + ",\"numericLevel\":" + snapshot.NumericLevel
            + ",\"plugins\":[" + string.Join(",", plugins) + "]"
            + ",\"features\":[" + string.Join(",", features) + "]"
            + ",\"revision\":" + snapshot.Revision
            + ",\"issuedAt\":" + Json(snapshot.IssuedAt)
            + ",\"validFrom\":" + Json(snapshot.ValidFrom)
            + ",\"expiresAt\":" + Json(snapshot.ExpiresAt)
            + ",\"offlineWindowHours\":" + snapshot.OfflineWindowHours
            + ",\"offlineGraceHours\":" + snapshot.OfflineGraceHours
            + ",\"offlineAfterExpiry\":" + Json(snapshot.OfflineAfterExpiry)
            + ",\"keyId\":" + Json(snapshot.KeyId) + "}";
        if (snapshot.SchemaVersion < AuthorizationContract.UserSnapshotSchemaVersion)
            return entitlement;
        var permissions = snapshot.Permissions.OrderBy(item => item, StringComparer.Ordinal).Select(Json);
        var denials = snapshot.Denials.OrderBy(item => item, StringComparer.Ordinal).Select(Json);
        var roles = snapshot.RoleIds.OrderBy(item => item, StringComparer.Ordinal).Select(Json);
        return "{\"schemaVersion\":" + snapshot.SchemaVersion
            + ",\"policyVersion\":" + snapshot.PolicyVersion
            + ",\"issuer\":" + Json(snapshot.Issuer)
            + ",\"subject\":" + Json(snapshot.Subject)
            + ",\"eaosUserId\":" + Json(snapshot.EaosUserId)
            + ",\"membershipId\":" + Json(snapshot.MembershipId)
            + ",\"membershipRevision\":" + snapshot.MembershipRevision
            + ",\"membershipStatus\":" + Json(snapshot.MembershipStatus)
            + ",\"tenantId\":" + Json(snapshot.TenantId)
            + ",\"applicationCode\":" + Json(snapshot.ApplicationCode)
            + ",\"applicationProductId\":" + Json(string.IsNullOrEmpty(snapshot.ApplicationProductId) ? snapshot.ApplicationCode : snapshot.ApplicationProductId)
            + ",\"instanceId\":" + Json(snapshot.InstanceId)
            + ",\"subscriptionId\":" + Json(snapshot.SubscriptionId)
            + ",\"planId\":" + Json(snapshot.PlanId)
            + ",\"planName\":" + Json(snapshot.PlanName)
            + ",\"numericLevel\":" + snapshot.NumericLevel
            + ",\"plugins\":[" + string.Join(",", plugins) + "]"
            + ",\"features\":[" + string.Join(",", features) + "]"
            + ",\"revision\":" + snapshot.Revision
            + ",\"permissionRevision\":" + snapshot.PermissionRevision
            + ",\"permissions\":[" + string.Join(",", permissions) + "]"
            + ",\"denials\":[" + string.Join(",", denials) + "]"
            + ",\"roleIds\":[" + string.Join(",", roles) + "]"
            + ",\"issuedAt\":" + Json(snapshot.IssuedAt)
            + ",\"validFrom\":" + Json(snapshot.ValidFrom)
            + ",\"expiresAt\":" + Json(snapshot.ExpiresAt)
            + ",\"offlineWindowHours\":" + snapshot.OfflineWindowHours
            + ",\"offlineGraceHours\":" + snapshot.OfflineGraceHours
            + ",\"offlineAfterExpiry\":" + Json(snapshot.OfflineAfterExpiry)
            + ",\"keyId\":" + Json(snapshot.KeyId) + "}";
    }

    private static string Feature(EntitlementFeatureState feature) =>
        "{\"id\":" + Json(feature.Id) + ",\"pluginId\":" + Json(feature.PluginId) + ",\"enabled\":" + (feature.Enabled ? "true" : "false") + ",\"minimumLevel\":" + (feature.MinimumLevel?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "null") + "}";

    private static string Json(string value) => JsonSerializer.Serialize(value);
}

public sealed record VerificationKey(string KeyId, string PublicKey, string Status);

public sealed class EntitlementSigner
{
    public const string DevelopmentKeyId = "eaos-entitlement-1";
    private readonly object _gate = new();
    private readonly string _directory;
    private readonly bool _developmentFile;
    private SecretRing _ring;

    public EntitlementSigner(string directory) : this(directory, developmentFile: true)
    {
    }

    private EntitlementSigner(string directory, bool developmentFile)
    {
        _directory = directory;
        _developmentFile = developmentFile;
        Directory.CreateDirectory(directory);
        _ring = developmentFile ? LoadDevelopment(directory) : LoadProduction(directory);
    }

    public static EntitlementSigner ForProduction(string directory) => new(directory, developmentFile: false);

    public Action<string>? Audit { get; set; }

    public string KeyIdentifier => _ring.ActiveKeyId;

    public string PublicKey() => PublicKey(_ring.ActiveKeyId);

    public string PublicKey(string keyId)
    {
        var key = Find(keyId) ?? throw new InvalidOperationException("The signing key is not recognized.");
        return key.PublicKey;
    }

    public string KeyStatus(string keyId) => Find(keyId)?.Status ?? "unknown";

    public IReadOnlyList<VerificationKey> VerificationKeys()
    {
        lock (_gate)
            return _ring.Keys.Select(key => new VerificationKey(key.KeyId, key.PublicKey, key.Status)).ToArray();
    }

    public EntitlementSnapshot Sign(EntitlementSnapshot snapshot)
    {
        lock (_gate)
        {
            var active = _ring.Keys.SingleOrDefault(key => key.KeyId == _ring.ActiveKeyId && key.Status == "active")
                ?? throw new InvalidOperationException("The active signing key is not available.");
            snapshot.KeyId = active.KeyId;
            snapshot.Signature = Convert.ToBase64String(Material(active).SignData(Encoding.UTF8.GetBytes(EntitlementCanonical.Payload(snapshot)), HashAlgorithmName.SHA256));
            return snapshot;
        }
    }

    public bool Verify(EntitlementSnapshot snapshot)
    {
        if (string.IsNullOrWhiteSpace(snapshot.Signature))
            return false;
        var key = Find(snapshot.KeyId);
        if (key is null || key.Status == "revoked")
            return false;
        try
        {
            return Material(key).VerifyData(Encoding.UTF8.GetBytes(EntitlementCanonical.Payload(snapshot)), Convert.FromBase64String(snapshot.Signature), HashAlgorithmName.SHA256);
        }
        catch (Exception exception) when (exception is FormatException or CryptographicException)
        {
            Audit?.Invoke("signature-rejected");
            return false;
        }
    }

    public string Rotate(string reason)
    {
        lock (_gate)
        {
            var active = _ring.Keys.Single(key => key.KeyId == _ring.ActiveKeyId);
            active.Status = "retired";
            var created = CreateKey("eaos-entitlement-" + (_ring.Keys.Count + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
            created.Status = "active";
            _ring.Keys.Add(created);
            _ring.ActiveKeyId = created.KeyId;
            Persist();
            Audit?.Invoke("rotated:" + created.KeyId + ":" + reason);
            return created.KeyId;
        }
    }

    public void Revoke(string keyId, string reason)
    {
        lock (_gate)
        {
            var key = _ring.Keys.SingleOrDefault(item => item.KeyId == keyId) ?? throw new InvalidOperationException("The signing key is not recognized.");
            key.Status = "revoked";
            if (_ring.ActiveKeyId == keyId)
                _ring.ActiveKeyId = "";
            Persist();
            Audit?.Invoke("revoked:" + keyId + ":" + reason);
        }
    }

    private SecretKey? Find(string keyId)
    {
        lock (_gate)
            return _ring.Keys.SingleOrDefault(key => key.KeyId == keyId);
    }

    private static ECDsa Material(SecretKey key)
    {
        var algorithm = ECDsa.Create();
        algorithm.ImportPkcs8PrivateKey(Convert.FromBase64String(key.Pkcs8), out _);
        return algorithm;
    }

    private static SecretKey CreateKey(string keyId)
    {
        using var created = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var pkcs8 = Convert.ToBase64String(created.ExportPkcs8PrivateKey());
        return new SecretKey { KeyId = keyId, Pkcs8 = pkcs8, Status = "active", PublicKey = Convert.ToBase64String(created.ExportSubjectPublicKeyInfo()) };
    }

    private static SecretRing LoadDevelopment(string directory)
    {
        var path = Path.Combine(directory, "entitlement-signing-key.json");
        var ringPath = Path.Combine(directory, "entitlement-key-ring.json");
        if (File.Exists(ringPath))
            return JsonSerializer.Deserialize<SecretRing>(File.ReadAllText(ringPath), Json) ?? throw new InvalidOperationException("The signing key ring is empty.");
        SecretKey key;
        if (!File.Exists(path))
        {
            key = CreateKey(DevelopmentKeyId);
            File.WriteAllText(path, JsonSerializer.Serialize(new { keyId = key.KeyId, pkcs8 = key.Pkcs8 }));
        }
        else
        {
            var stored = JsonSerializer.Deserialize<KeyFile>(File.ReadAllText(path), Json) ?? throw new InvalidOperationException("The signing key file is empty.");
            using var algorithm = ECDsa.Create();
            algorithm.ImportPkcs8PrivateKey(Convert.FromBase64String(stored.Pkcs8 ?? ""), out _);
            key = new SecretKey
            {
                KeyId = string.IsNullOrWhiteSpace(stored.KeyId) ? DevelopmentKeyId : stored.KeyId,
                Pkcs8 = stored.Pkcs8 ?? "",
                Status = "active",
                PublicKey = Convert.ToBase64String(algorithm.ExportSubjectPublicKeyInfo())
            };
        }

        return new SecretRing { ActiveKeyId = key.KeyId, Keys = [key] };
    }

    private static SecretRing LoadProduction(string directory)
    {
        var environmentKey = Environment.GetEnvironmentVariable("EAOS_ENTITLEMENT_SIGNING_KEY_PKCS8");
        var environmentId = Environment.GetEnvironmentVariable("EAOS_ENTITLEMENT_KEY_ID");
        if (!string.IsNullOrWhiteSpace(environmentKey) && !string.IsNullOrWhiteSpace(environmentId))
        {
            using var algorithm = ECDsa.Create();
            algorithm.ImportPkcs8PrivateKey(Convert.FromBase64String(environmentKey), out _);
            var key = new SecretKey
            {
                KeyId = environmentId,
                Pkcs8 = environmentKey,
                Status = "active",
                PublicKey = Convert.ToBase64String(algorithm.ExportSubjectPublicKeyInfo())
            };
            return new SecretRing { ActiveKeyId = key.KeyId, Keys = [key], EnvironmentKey = true };
        }

        if (!OperatingSystem.IsWindows())
            throw new InvalidOperationException("Production signing requires EAOS_ENTITLEMENT_SIGNING_KEY_PKCS8 and EAOS_ENTITLEMENT_KEY_ID, or Windows protected key storage.");
        var protectedPath = Path.Combine(directory, "entitlement-signing-ring.protected");
        if (File.Exists(protectedPath))
            return Unprotect(File.ReadAllBytes(protectedPath));
        var created = CreateKey("eaos-entitlement-production-1");
        var ring = new SecretRing { ActiveKeyId = created.KeyId, Keys = [created] };
        File.WriteAllBytes(protectedPath, Protect(ring));
        WritePublic(directory, ring);
        return ring;
    }

    private void Persist()
    {
        if (_ring.EnvironmentKey)
            throw new InvalidOperationException("An environment signing key cannot be rotated in process. Provision a new key identifier through the secret store.");
        if (_developmentFile)
        {
            var active = _ring.Keys.Single(key => key.KeyId == _ring.ActiveKeyId);
            File.WriteAllText(Path.Combine(_directory, "entitlement-signing-key.json"), JsonSerializer.Serialize(new { keyId = active.KeyId, pkcs8 = active.Pkcs8 }));
            File.WriteAllText(Path.Combine(_directory, "entitlement-key-ring.json"), JsonSerializer.Serialize(_ring, Json));
            return;
        }

        if (!OperatingSystem.IsWindows())
            throw new InvalidOperationException("Production key rotation requires Windows protected key storage or a managed secret store.");
        File.WriteAllBytes(Path.Combine(_directory, "entitlement-signing-ring.protected"), Protect(_ring));
        WritePublic(_directory, _ring);
    }

    private static void WritePublic(string directory, SecretRing ring)
    {
        var published = ring.Keys.Select(key => new { keyId = key.KeyId, publicKey = key.PublicKey, status = key.Status });
        File.WriteAllText(Path.Combine(directory, "entitlement-public-keys.json"), JsonSerializer.Serialize(published, Json));
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static byte[] Protect(SecretRing ring)
    {
        foreach (var key in ring.Keys)
            key.PublicKey ??= "";
        var payload = JsonSerializer.SerializeToUtf8Bytes(ring, Json);
        return ProtectedData.Protect(payload, Entropy, DataProtectionScope.CurrentUser);
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static SecretRing Unprotect(byte[] protectedBytes)
    {
        var payload = ProtectedData.Unprotect(protectedBytes, Entropy, DataProtectionScope.CurrentUser);
        return JsonSerializer.Deserialize<SecretRing>(payload, Json) ?? throw new InvalidOperationException("The protected signing key ring is empty.");
    }

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true };
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("eaos-entitlement-ring-v1");

    private sealed class KeyFile
    {
        public string? KeyId { get; set; }
        public string? Pkcs8 { get; set; }
    }

    private sealed class SecretRing
    {
        public string ActiveKeyId { get; set; } = "";
        public List<SecretKey> Keys { get; set; } = [];
        public bool EnvironmentKey { get; set; }
    }

    private sealed class SecretKey
    {
        public string KeyId { get; set; } = "";
        public string Pkcs8 { get; set; } = "";
        public string Status { get; set; } = "active";
        public string PublicKey { get; set; } = "";
    }
}

public sealed class AuthorizationOptions
{
    public bool DevelopmentIdentity { get; init; } = true;
    public bool? AllowDevelopmentSigningKey { get; init; }
}
