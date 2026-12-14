using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using EAOS.Host.PlatformFoundation;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.Tokens;

namespace EAOS.Host.Tests;

public sealed class IdentityIntegrationTests
{
    [Fact]
    public void Oidc_validation_uses_the_token_handler_and_ignores_email()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var parameters = Parameters(key);
        var validator = new OidcIdentityTokenValidator(new IdentityProviderOptions { Authority = "https://issuer.test", Audience = "eaos-api" }, parameters);
        var identity = validator.Validate(Token(key, "subject-a", DateTime.UtcNow.AddMinutes(10), "eaos-api", "token-1"));
        Assert.NotNull(identity);
        Assert.Equal("subject-a", identity.Subject);
        Assert.Equal("https://issuer.test", identity.Issuer);
        Assert.Equal("eaos-api", identity.Audience);
        Assert.Equal("pwd", identity.AuthenticationMethod);
        Assert.Equal("token-1", identity.TokenId);
        Assert.False(identity.Claims.ContainsKey("email"));
        Assert.Null(validator.Validate(Token(key, "subject-a", DateTime.UtcNow.AddHours(-2), "eaos-api", "expired")));
        Assert.Null(validator.Validate(Token(key, "subject-a", DateTime.UtcNow.AddMinutes(10), "other-api", "audience")));
        Assert.Null(validator.Validate(Token(key, "", DateTime.UtcNow.AddMinutes(10), "eaos-api", "missing-sub")));
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        Assert.Null(validator.Validate(Token(other, "subject-a", DateTime.UtcNow.AddMinutes(10), "eaos-api", "wrong-key")));
    }

    [Fact]
    public void Development_header_cannot_authenticate_production_or_carry_authority()
    {
        var directory = Path.Combine(Path.GetTempPath(), "eaos-identity-" + Guid.NewGuid().ToString("N"));
        var production = new OnboardingService(directory, new TenantDatabaseOptions { NamePrefix = "EAOSIT" }, null, new AuthorizationOptions { DevelopmentIdentity = false });
        var http = new DefaultHttpContext();
        http.Request.Headers["X-EAOS-Development-User"] = "dev-operator";
        var rejected = Assert.Throws<OnboardingException>(() => RequestIdentity.Resolve(http, production));
        Assert.Equal(401, rejected.Status);
        Assert.Equal("DevelopmentIdentityRejected", rejected.Code);
        http.Request.Headers.Remove("X-EAOS-Development-User");
        http.Request.Headers["X-EAOS-Roles"] = "admin";
        var forged = Assert.Throws<OnboardingException>(() => RequestIdentity.Resolve(http, production));
        Assert.Equal("untrusted-authority", forged.Code);
        Assert.False(RequestIdentity.IsDevelopmentSubject("person@example.com"));
        Assert.False(RequestIdentity.IsDevelopmentSubject("reader,admin"));
        var development = new OnboardingService(directory + "-dev", new TenantDatabaseOptions { NamePrefix = "EAOSIT" });
        var empty = new DefaultHttpContext();
        var actor = RequestIdentity.Resolve(empty, development);
        Assert.False(actor.Authenticated);
        var unauthenticated = Assert.Throws<OnboardingException>(() => development.RuntimeMetadata("missing", "commerce", actor));
        Assert.Equal(401, unauthenticated.Status);
        Directory.Delete(directory, true);
        Directory.Delete(directory + "-dev", true);
    }

    [Fact]
    public void Signing_keys_rotate_and_the_development_key_is_not_a_production_key()
    {
        var developmentDirectory = Path.Combine(Path.GetTempPath(), "eaos-dev-key-" + Guid.NewGuid().ToString("N"));
        var productionDirectory = Path.Combine(Path.GetTempPath(), "eaos-prod-key-" + Guid.NewGuid().ToString("N"));
        var development = new EntitlementSigner(developmentDirectory);
        var snapshot = development.Sign(UserSnapshot());
        Assert.True(development.Verify(snapshot));
        var rotated = development.Rotate("scheduled");
        Assert.NotEqual(snapshot.KeyId, rotated);
        Assert.Equal("retired", development.KeyStatus(snapshot.KeyId));
        Assert.True(development.Verify(snapshot));
        var resigned = development.Sign(UserSnapshot());
        Assert.Equal(rotated, resigned.KeyId);
        Assert.True(development.Verify(resigned));
        development.Revoke(snapshot.KeyId, "compromised");
        Assert.Equal("revoked", development.KeyStatus(snapshot.KeyId));
        Assert.False(development.Verify(snapshot));
        Assert.False(development.Verify(Copy(resigned, keyId: "missing-key")));
        Assert.Equal("unknown", development.KeyStatus("missing-key"));
        Assert.False(development.Verify(Copy(resigned, userId: "user-b")));
        Assert.False(development.Verify(Copy(resigned, membershipId: "other")));
        Assert.False(development.Verify(Copy(resigned, tenantId: "tenant-b")));
        Assert.False(development.Verify(Copy(resigned, instanceId: "commerce-2")));
        var planted = File.ReadAllText(Path.Combine(developmentDirectory, "entitlement-signing-key.json"));
        Directory.CreateDirectory(productionDirectory);
        File.WriteAllText(Path.Combine(productionDirectory, "entitlement-signing-key.json"), planted);
        var production = EntitlementSigner.ForProduction(productionDirectory);
        Assert.False(production.Verify(resigned));
        Assert.NotEqual(development.PublicKey(), production.PublicKey());
        Assert.DoesNotContain("pkcs8", production.PublicKey(), StringComparison.OrdinalIgnoreCase);
        Assert.False(File.Exists(Path.Combine(productionDirectory, "entitlement-signing-key.json")) && File.ReadAllText(Path.Combine(productionDirectory, "entitlement-signing-key.json")).Contains(production.PublicKey()));
        Directory.Delete(developmentDirectory, true);
        Directory.Delete(productionDirectory, true);
    }

    [Fact]
    public void Two_users_keep_separate_online_and_offline_authority()
    {
        var directory = Path.Combine(Path.GetTempPath(), "eaos-users-" + Guid.NewGuid().ToString("N"));
        var options = new TenantDatabaseOptions { NamePrefix = IntegrationTestDatabases.NewPrefix() };
        var service = new OnboardingService(directory, options);
        try
        {
            var commerce = Provision(service, "commerce", "commerce-silver");
            service.BootstrapDevelopmentFixtures(commerce, "commerce");
            var readerSnapshot = service.IssueEntitlement(commerce, "commerce", "reader");
            var editorSnapshot = service.IssueEntitlement(commerce, "commerce", "editor");
            Assert.Equal(2, readerSnapshot.SchemaVersion);
            Assert.Equal("reader", readerSnapshot.EaosUserId);
            Assert.Equal("editor", editorSnapshot.EaosUserId);
            Assert.Contains("product.read", readerSnapshot.Permissions);
            Assert.DoesNotContain("product.update", readerSnapshot.Permissions);
            Assert.Contains("product.update", editorSnapshot.Permissions);
            Assert.NotEqual(readerSnapshot.MembershipId, editorSnapshot.MembershipId);
            Assert.True(service.VerifyEntitlement(readerSnapshot));
            Assert.False(service.VerifyEntitlement(Copy(readerSnapshot, userId: "editor")));
            var created = service.RuntimeSave(commerce, "commerce", "categories", null, new RuntimeSaveRequest { Values = new Dictionary<string, string?> { ["name"] = "Cloth" } });
            var stolen = service.ReplayCommand(new AccessActor("editor", true), commerce, "commerce", Command(readerSnapshot, "op-stolen", "product.update"));
            Assert.Equal("CommandOwnerMismatch", stolen.Outcome);
            Assert.True(stolen.Preserved);
            Assert.Contains("KEEP", service.RejectedCommands(new AccessActor("reader", true), commerce, "commerce").Single(item => item.OperationId == "op-stolen").Payload);
            var accepted = service.ReplayCommand(new AccessActor("reader", true), commerce, "commerce", Command(readerSnapshot, "op-read", "product.read", "read"));
            Assert.True(accepted.Executed);
            var duplicate = service.ReplayCommand(new AccessActor("reader", true), commerce, "commerce", Command(readerSnapshot, "op-read", "product.read", "read"));
            Assert.Equal("DuplicateCommand", duplicate.Outcome);
            service.SetUserPermissions(null, commerce, "commerce", readerSnapshot.MembershipId, [], ["product.read"]);
            var revoked = service.ReplayCommand(new AccessActor("reader", true), commerce, "commerce", Command(readerSnapshot, "op-revoked", "product.read", "read"));
            Assert.Equal("PermissionDenied", revoked.Outcome);
            Assert.True(revoked.Preserved);
            var preserved = service.RejectedCommands(new AccessActor("reader", true), commerce, "commerce");
            Assert.Contains(preserved, item => item.OperationId == "op-stolen" && item.Payload.Contains("KEEP"));
            Assert.Contains(preserved, item => item.OperationId == "op-revoked" && item.Payload.Contains("KEEP"));
            var downgraded = Assert.Throws<OnboardingException>(() => service.Authorize(commerce, "commerce", null, "read", "inventory.valuation.read", "inventory.advanced-valuation", "inventory"));
            Assert.Equal("UpgradeRequired", downgraded.Code);
            var tampered = service.Synchronize(new AccessActor("reader", true), commerce, "commerce", Copy(readerSnapshot, userId: "editor"));
            Assert.Equal("InvalidEntitlement", tampered.Outcome);
            Assert.Null(tampered.Current);
            var current = service.Synchronize(new AccessActor("editor", true), commerce, "commerce", editorSnapshot);
            Assert.Equal("Synchronized", current.Outcome);
            var stale = service.Synchronize(new AccessActor("editor", true), commerce, "commerce", editorSnapshot);
            Assert.Equal("StaleAuthorization", stale.Outcome);
            Assert.NotNull(stale.Current);
            service.SetMembershipStatus(null, commerce, "commerce", readerSnapshot.MembershipId, "Suspended");
            var suspended = Assert.Throws<OnboardingException>(() => service.RuntimeMetadata(commerce, "commerce", new AccessActor("reader", true)));
            Assert.Equal(403, suspended.Status);
            Assert.Equal("MembershipSuspended", suspended.Code);
            var offline = AuthorizationEvaluator.Decide(new AuthorizationInput
            {
                Authenticated = true,
                MembershipStatus = readerSnapshot.MembershipStatus,
                Permission = "product.read",
                Permissions = readerSnapshot.Permissions,
                Operation = "read"
            });
            Assert.Equal("Available", offline.Outcome);
            Assert.Equal("Cloth", service.RuntimeRecord(commerce, "commerce", "categories", created.Id).Values["name"]);
            var exceeded = Assert.Throws<OnboardingException>(() => service.SaveRole(new AccessActor("access-admin", true), commerce, "commerce", null, "Too broad", ["product.create"]));
            Assert.Equal("AuthorityExceeded", exceeded.Code);
        }
        finally
        {
            new TenantSqlDatabase(options).DropIntegrationDatabases(options.NamePrefix);
            if (Directory.Exists(directory))
                Directory.Delete(directory, true);
        }
    }

    private static QueuedCommand Command(EntitlementSnapshot snapshot, string operationId, string permission, string operation = "write") => new(
        operationId,
        snapshot.TenantId,
        snapshot.ApplicationCode,
        snapshot.InstanceId,
        snapshot.EaosUserId,
        snapshot.MembershipId,
        snapshot.PermissionRevision,
        "2026-12-08T00:00:00Z",
        permission,
        operation,
        "{\"sku\":\"KEEP\"}");

    private static EntitlementSnapshot UserSnapshot() => new()
    {
        SchemaVersion = AuthorizationContract.UserSnapshotSchemaVersion,
        TenantId = "tenant-a",
        ApplicationCode = "commerce",
        ApplicationProductId = "commerce",
        InstanceId = "commerce-1",
        SubscriptionId = "sub-1",
        PlanId = "commerce-silver",
        PlanName = "Starter",
        NumericLevel = 1,
        Plugins = ["product-catalogue"],
        Issuer = "https://issuer.test",
        Subject = "subject-a",
        EaosUserId = "user-a",
        MembershipId = "membership-a",
        MembershipRevision = 1,
        MembershipStatus = "Active",
        Permissions = ["product.read"],
        Denials = [],
        RoleIds = ["role-reader"],
        Revision = 1,
        PermissionRevision = 1,
        IssuedAt = "2026-12-08T00:00:00Z",
        ValidFrom = "2026-12-08T00:00:00Z",
        ExpiresAt = "2026-12-11T00:00:00Z",
        OfflineWindowHours = 72,
        OfflineGraceHours = 24,
        OfflineAfterExpiry = "read-only"
    };

    private static EntitlementSnapshot Copy(EntitlementSnapshot snapshot, string? userId = null, string? membershipId = null, string? tenantId = null, string? instanceId = null, string? keyId = null) => new()
    {
        SchemaVersion = snapshot.SchemaVersion,
        PolicyVersion = snapshot.PolicyVersion,
        Issuer = snapshot.Issuer,
        Subject = snapshot.Subject,
        EaosUserId = userId ?? snapshot.EaosUserId,
        MembershipId = membershipId ?? snapshot.MembershipId,
        MembershipRevision = snapshot.MembershipRevision,
        MembershipStatus = snapshot.MembershipStatus,
        TenantId = tenantId ?? snapshot.TenantId,
        ApplicationCode = snapshot.ApplicationCode,
        ApplicationProductId = snapshot.ApplicationProductId,
        InstanceId = instanceId ?? snapshot.InstanceId,
        SubscriptionId = snapshot.SubscriptionId,
        PlanId = snapshot.PlanId,
        PlanName = snapshot.PlanName,
        NumericLevel = snapshot.NumericLevel,
        Plugins = snapshot.Plugins,
        Features = snapshot.Features,
        Revision = snapshot.Revision,
        PermissionRevision = snapshot.PermissionRevision,
        Permissions = snapshot.Permissions,
        Denials = snapshot.Denials,
        RoleIds = snapshot.RoleIds,
        IssuedAt = snapshot.IssuedAt,
        ValidFrom = snapshot.ValidFrom,
        ExpiresAt = snapshot.ExpiresAt,
        OfflineWindowHours = snapshot.OfflineWindowHours,
        OfflineGraceHours = snapshot.OfflineGraceHours,
        OfflineAfterExpiry = snapshot.OfflineAfterExpiry,
        KeyId = keyId ?? snapshot.KeyId,
        Signature = snapshot.Signature
    };

    private static TokenValidationParameters Parameters(ECDsa key) => new()
    {
        ValidateIssuer = true,
        ValidIssuer = "https://issuer.test",
        ValidateAudience = true,
        ValidAudience = "eaos-api",
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new ECDsaSecurityKey(key),
        ClockSkew = TimeSpan.FromMinutes(1)
    };

    private static string Token(ECDsa key, string subject, DateTime expires, string audience, string tokenId)
    {
        var claims = new List<Claim> { new("amr", "pwd"), new(JwtRegisteredClaimNames.Jti, tokenId) };
        if (subject.Length > 0)
            claims.Add(new Claim("sub", subject));
        else
            claims.Add(new Claim("email", "person@example.com"));
        var jwt = new JwtSecurityToken(
            issuer: "https://issuer.test",
            audience: audience,
            claims: claims,
            notBefore: expires.AddHours(-1),
            expires: expires,
            signingCredentials: new SigningCredentials(new ECDsaSecurityKey(key), SecurityAlgorithms.EcdsaSha256));
        return new JwtSecurityTokenHandler().WriteToken(jwt);
    }

    private static string Provision(OnboardingService service, string application, string plan)
    {
        var tenant = service.RegisterTenant(application + " " + Guid.NewGuid().ToString("N")[..6], Guid.NewGuid().ToString("N")[..8] + "@example.com", "+919800000001");
        var quote = service.Quote(new QuoteRequest { TenantId = tenant.Id, ApplicationCode = application, PlanId = plan, SelectedPluginIds = [] });
        var payment = service.Pay(quote.CheckoutId, new PayRequest { TenantId = tenant.Id, MethodId = "cash", PaymentDate = "2026-12-01", Amount = quote.AmountDue });
        return service.VerifyPayment(payment.PaymentId, "eaos-admin", "Receipt matches the server invoice.").InstanceId
            ?? throw new InvalidOperationException("Provisioning did not return an instance.");
    }
}
