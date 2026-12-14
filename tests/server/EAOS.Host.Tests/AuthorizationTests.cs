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

    [Fact]
    public void Commerce_and_academic_authorization_stay_independent()
    {
        var directory = Path.Combine(Path.GetTempPath(), "eaos-authz-" + Guid.NewGuid().ToString("N"));
        var options = new TenantDatabaseOptions { NamePrefix = IntegrationTestDatabases.NewPrefix() };
        var service = new OnboardingService(directory, options);
        try
        {
            var commerce = Provision(service, "commerce", "commerce-silver");
            var academy = Provision(service, "academy", "academy-basic");
            service.AssignAccess("reader", commerce, ["product.read"]);
            service.AssignAccess("editor", commerce, ["product.read", "product.update"]);
            service.AssignAccess("denied", commerce, ["product.read"], denials: ["product.read"]);
            service.AssignAccess("academic", academy, ["class.read"]);
            var reader = new AccessActor("reader", true);
            var editor = new AccessActor("editor", true);

            var metadata = service.RuntimeMetadata(commerce, "commerce", reader);
            Assert.Contains(metadata.Menus, menu => menu.RouteKey == "products");
            Assert.DoesNotContain(metadata.Menus, menu => menu.Id == "inventory-advanced");
            var valuation = service.RuntimeMetadata(commerce, "commerce").Menus.Single(menu => menu.Id == "inventory-advanced");
            Assert.Equal("UpgradeRequired", valuation.AccessOutcome);
            Assert.DoesNotContain(valuation.AccessMessage ?? "", character => char.IsDigit(character));
            Assert.Equal("Available on the Diamond plan.", valuation.AccessMessage);

            var category = service.RuntimeSave(commerce, "commerce", "categories", null, Body(("name", "Cloth")));
            var brand = service.RuntimeSave(commerce, "commerce", "brands", null, Body(("name", "Loom")));
            var unit = service.RuntimeSave(commerce, "commerce", "units", null, Body(("code", "pcs"), ("name", "Pieces"), ("quantityPrecision", "0")));
            var created = service.RuntimeSave(commerce, "commerce", "products", null, Product("SAREE-6", category.Id, brand.Id, unit.Id));
            var hidden = service.RuntimeRecord(commerce, "commerce", "products", created.Id, reader);
            Assert.False(hidden.Values.ContainsKey("costPrice"));
            Assert.Equal("SAREE-6", hidden.Values["sku"]);
            var deniedRead = Assert.Throws<OnboardingException>(() => service.RuntimeRecords(commerce, "commerce", "products", new RuntimeListRequest(), new AccessActor("denied", true)));
            Assert.Equal("PermissionDenied", deniedRead.Code);
            var deniedCreate = Assert.Throws<OnboardingException>(() => service.RuntimeSave(commerce, "commerce", "products", null, Product("SAREE-7", category.Id, brand.Id, unit.Id), reader));
            Assert.Equal("PermissionDenied", deniedCreate.Code);
            var visible = service.RuntimeRecord(commerce, "commerce", "products", created.Id, editor);
            visible.Values["name"] = "Edited saree";
            var leaked = Assert.Throws<RuntimeValidationException>(() => service.RuntimeSave(commerce, "commerce", "products", created.Id, new RuntimeSaveRequest
            {
                Version = visible.Version,
                Values = new Dictionary<string, string?>(visible.Values) { ["costPrice"] = "1.00" }
            }, editor));
            Assert.Equal("invalid-field", leaked.Code);
            var updated = service.RuntimeSave(commerce, "commerce", "products", created.Id, new RuntimeSaveRequest { Version = visible.Version, Values = visible.Values }, editor);
            Assert.Equal("Edited saree", updated.Values["name"]);
            Assert.False(updated.Values.ContainsKey("costPrice"));
            Assert.Equal("6.00", service.RuntimeRecord(commerce, "commerce", "products", created.Id).Values["costPrice"]);
            var archive = Assert.Throws<OnboardingException>(() => service.RuntimeCommand(commerce, "commerce", "products", "product-catalogue.archive", new RuntimeSaveRequest { Version = updated.Version, Values = new Dictionary<string, string?> { ["id"] = created.Id } }, editor));
            Assert.Equal("PermissionDenied", archive.Code);
            var deleteReader = Assert.Throws<OnboardingException>(() => service.RuntimeDelete(commerce, "commerce", "products", created.Id, reader));
            Assert.Equal("PermissionDenied", deleteReader.Code);
            var deleteEditor = Assert.Throws<OnboardingException>(() => service.RuntimeDelete(commerce, "commerce", "products", created.Id, editor));
            Assert.Equal("PermissionDenied", deleteEditor.Code);
            var preference = service.SaveListPreference(commerce, "commerce", "products", new ListViewPreference { VisibleColumns = ["name", "sku"], PageSize = 10 }, reader);
            Assert.Equal(10, preference.PageSize);
            Assert.Equal(10, service.ReadListPreference(commerce, "commerce", "products", reader)!.PageSize);
            Assert.Null(service.ReadListPreference(commerce, "commerce", "products", editor));
            Assert.Equal("invalid-preference", Assert.Throws<RuntimeValidationException>(() => service.SaveListPreference(commerce, "commerce", "products", new ListViewPreference { VisibleColumns = ["secret"], PageSize = 25 }, reader)).Code);
            var inactive = Assert.Throws<OnboardingException>(() => service.RuntimeRecords(commerce, "commerce", "classes", new RuntimeListRequest(), reader));
            Assert.Equal("PluginNotActive", inactive.Code);

            var discount = Assert.Throws<OnboardingException>(() => service.RuntimeCommand(commerce, "commerce", "sales-invoices", "sales.bulk-discount", new RuntimeSaveRequest { Values = [] }, new AccessActor("dev-operator", true)));
            Assert.Equal("UpgradeRequired", discount.Code);
            Assert.DoesNotContain(discount.Message, character => char.IsDigit(character));

            var before = service.IssueEntitlement(commerce, "commerce");
            Assert.Equal(72, before.OfflineWindowHours);
            Assert.Equal("read-only", before.OfflineAfterExpiry);
            Assert.True(service.VerifyEntitlement(before));
            service.ApplyCataloguePlan(commerce, "commerce-diamond");
            var upgraded = service.IssueEntitlement(commerce, "commerce");
            Assert.True(upgraded.Revision > before.Revision);
            Assert.Equal(3, upgraded.NumericLevel);
            var unlocked = service.RuntimeMetadata(commerce, "commerce").Menus.Single(menu => menu.Id == "inventory-advanced");
            Assert.True(string.IsNullOrEmpty(unlocked.AccessOutcome));
            var authorizedDiscount = Assert.Throws<RuntimeValidationException>(() => service.RuntimeCommand(commerce, "commerce", "sales-invoices", "sales.bulk-discount", new RuntimeSaveRequest { Values = [] }));
            Assert.Equal("foundation", authorizedDiscount.Code);
            service.SetFeatureEnabled(commerce, "sales.bulk-discount", false);
            var disabled = Assert.Throws<OnboardingException>(() => service.RuntimeCommand(commerce, "commerce", "sales-invoices", "sales.bulk-discount", new RuntimeSaveRequest { Values = [] }));
            Assert.Equal("FeatureDisabled", disabled.Code);
            service.ApplyCataloguePlan(commerce, "commerce-silver");
            Assert.Equal("SAREE-6", service.RuntimeRecord(commerce, "commerce", "products", created.Id).Values["sku"]);
            var archived = service.RuntimeDelete(commerce, "commerce", "products", created.Id);
            Assert.Equal("archived", archived.Values["status"]);
            Assert.Equal("already-archived", Assert.Throws<RuntimeValidationException>(() => service.RuntimeDelete(commerce, "commerce", "products", created.Id)).Code);
            var downgraded = service.RuntimeMetadata(commerce, "commerce").Menus.Single(menu => menu.Id == "inventory-advanced");
            Assert.Equal("UpgradeRequired", downgraded.AccessOutcome);

            Assert.Contains(service.RuntimeMetadata(academy, "academy", new AccessActor("academic", true)).Entities, entity => entity.Id == "academic-structure.class");
            var createdClass = service.RuntimeSave(academy, "academy", "classes", null, Body(("title", "Grade 1")), new AccessActor("dev-operator", true));
            Assert.Equal("Grade 1", createdClass.Values["title"]);
            Assert.Equal("delete-not-supported", Assert.Throws<RuntimeValidationException>(() => service.RuntimeDelete(academy, "academy", "classes", createdClass.Id)).Code);
            var classDenied = Assert.Throws<OnboardingException>(() => service.RuntimeSave(academy, "academy", "classes", null, Body(("title", "Grade 2")), new AccessActor("academic", true)));
            Assert.Equal("PermissionDenied", classDenied.Code);
            var crossed = Assert.Throws<OnboardingException>(() => service.RuntimeMetadata(commerce, "commerce", new AccessActor("academic", true)));
            Assert.Equal("ApplicationInstanceMismatch", crossed.Code);
            var academicSnapshot = service.IssueEntitlement(academy, "academy");
            Assert.Equal(48, academicSnapshot.OfflineWindowHours);
            Assert.Equal("deny", academicSnapshot.OfflineAfterExpiry);
            Assert.Equal(1, academicSnapshot.NumericLevel);
            var analytics = academicSnapshot.Features.Single(feature => feature.Id == "examination.analytics");
            Assert.Equal(2, analytics.MinimumLevel);
            Assert.Equal("UpgradeRequired", AuthorizationEvaluator.Decide(new AuthorizationInput
            {
                Authenticated = true,
                PluginRequired = true,
                PluginActive = true,
                FeatureRequired = true,
                FeatureEnabled = true,
                MinimumLevel = analytics.MinimumLevel,
                PlanLevel = academicSnapshot.NumericLevel,
                Permission = "class.read",
                Permissions = ["class.read"]
            }).Outcome);
            Assert.NotEqual(before.InstanceId, academicSnapshot.InstanceId);

            var contract = service.FeatureContracts("commerce").Single(feature => feature.Id == "inventory.advanced-valuation");
            Assert.Equal(3, contract.MinimumSubscriptionLevel);
            Assert.DoesNotContain(contract.UpgradeDescription, character => char.IsDigit(character));
            Assert.Null(service.FeatureContracts("commerce").Single(feature => feature.Id == "sales.item-discount").MinimumSubscriptionLevel);
            var audit = File.ReadAllText(Path.Combine(directory, "authorization-audit.log"));
            Assert.DoesNotContain("pkcs8", audit, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            new TenantSqlDatabase(options).DropIntegrationDatabases(options.NamePrefix);
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }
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

    private static string Provision(OnboardingService service, string application, string plan)
    {
        var tenant = service.RegisterTenant(application + " " + Guid.NewGuid().ToString("N")[..6], Guid.NewGuid().ToString("N")[..8] + "@example.com", "+919800000001");
        var quote = service.Quote(new QuoteRequest { TenantId = tenant.Id, ApplicationCode = application, PlanId = plan, SelectedPluginIds = [] });
        var payment = service.Pay(quote.CheckoutId, new PayRequest { TenantId = tenant.Id, MethodId = "cash", PaymentDate = "2026-12-01", Amount = quote.AmountDue });
        return service.VerifyPayment(payment.PaymentId, "eaos-admin", "Receipt matches the server invoice.").InstanceId
            ?? throw new InvalidOperationException("Provisioning did not return an instance.");
    }

    private static RuntimeSaveRequest Body(params (string Key, string Value)[] pairs) => new()
    {
        Values = pairs.ToDictionary(pair => pair.Key, pair => (string?)pair.Value)
    };

    private static RuntimeSaveRequest Product(string sku, string categoryId, string brandId, string unitId) => new()
    {
        Values = new Dictionary<string, string?>
        {
            ["sku"] = sku,
            ["name"] = sku,
            ["productType"] = "simple",
            ["categoryId"] = categoryId,
            ["brandId"] = brandId,
            ["unitId"] = unitId,
            ["mrp"] = "10.00",
            ["sellingPrice"] = "9.00",
            ["purchasePrice"] = "6.00",
            ["costPrice"] = "6.00"
        }
    };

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
