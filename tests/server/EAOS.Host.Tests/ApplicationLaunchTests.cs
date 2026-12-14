using System.Reflection;
using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class ApplicationLaunchTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-launch-" + Guid.NewGuid().ToString("N"));
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();
    private TenantDatabaseOptions Options => new() { NamePrefix = _prefix };
    private OnboardingService Create() => new(_directory, Options);

    [Fact]
    public void Discovery_authenticates_then_returns_only_authorized_instances_for_the_installed_application()
    {
        var service = Create();
        var north = service.RegisterTenant("North Retail", "north-admin@example.com", "+919800000001");
        var south = service.RegisterTenant("South Retail", "south-admin@example.com", "+919800000001");
        var main = service.Provision(Pay(service, north.Id, "commerce-silver"));
        var wholesale = service.Provision(Pay(service, north.Id, "commerce-gold"));
        var campus = service.Provision(Pay(service, north.Id, "academy-basic"));
        var southStore = service.Provision(Pay(service, south.Id, "commerce-silver"));

        Assert.Equal("invalid-contact", Assert.Throws<OnboardingException>(() => service.BeginDiscovery("not-an-email", "druchi-commerce-desktop")).Code);
        Assert.Equal("invalid-contact", Assert.Throws<OnboardingException>(() => service.BeginDiscovery("9876543210", "druchi-commerce-desktop")).Code);
        var hidden = service.BeginDiscovery("north-admin@example.com", "druchi-commerce-desktop");
        var missing = service.BeginDiscovery("nobody@example.com", "druchi-commerce-desktop");
        Assert.Equal(hidden.Message, missing.Message);
        Assert.Equal(OnboardingService.DiscoveryMessage, hidden.Message);
        Assert.Null(service.ReadDevelopmentOtp("north-admin@example.com"));
        Assert.Null(service.ReadDevelopmentOtp("nobody@example.com"));

        service.GrantVerifiedAccess(main.InstanceId, "Asha", "asha@example.com", "+91 98765 43210");
        var expired = service.BeginDiscovery("asha@example.com", "druchi-commerce-desktop");
        Assert.Equal(OnboardingService.DiscoveryMessage, expired.Message);
        var issued = service.ReadDevelopmentOtp("asha@example.com");
        Assert.False(string.IsNullOrWhiteSpace(issued));
        service.UseClock(() => DateTimeOffset.UtcNow.AddMinutes(6));
        Assert.Equal("invalid-code", Assert.Throws<OnboardingException>(() => service.CompleteDiscovery("asha@example.com", issued, "druchi-commerce-desktop")).Code);
        service.UseClock(() => DateTimeOffset.UtcNow);

        for (var attempt = 0; attempt < 5; attempt++)
            Assert.Equal("invalid-code", Assert.Throws<OnboardingException>(() => service.CompleteDiscovery("limited@example.com", "000000", "druchi-commerce-mobile")).Code);
        Assert.Equal("attempt-limit", Assert.Throws<OnboardingException>(() => service.CompleteDiscovery("limited@example.com", "000000", "druchi-commerce-mobile")).Code);

        var mobileSession = SignIn(service, "00919876543210", "druchi-commerce-mobile");
        var actor = service.BindIdentity(service.ValidateDiscoverySession(mobileSession.SessionToken)!);
        var single = service.DiscoverWorkspaces(actor, "druchi-commerce-mobile");
        Assert.Equal("commerce", single.ApplicationCode);
        Assert.Single(single.Organizations);
        Assert.Single(single.Organizations[0].Instances);
        Assert.True(single.Organizations[0].Instances[0].CanOpen);
        Assert.DoesNotContain(typeof(OpenedWorkspaceView).GetProperties(), property => property.Name.Contains("Database", StringComparison.OrdinalIgnoreCase));

        service.GrantVerifiedAccess(wholesale.InstanceId, "Asha", "asha@example.com", null);
        service.GrantVerifiedAccess(southStore.InstanceId, "Asha", "asha@example.com", null);
        service.GrantVerifiedAccess(campus.InstanceId, "Student", "student@example.com", null);
        var workspaces = service.DiscoverWorkspaces(actor, "druchi-commerce-desktop");
        Assert.Equal(2, workspaces.Organizations.Count);
        Assert.Equal(2, workspaces.Organizations.Single(item => item.OrganizationName == "North Retail").Instances.Count);
        Assert.DoesNotContain(workspaces.Organizations.SelectMany(item => item.Instances), item => item.ApplicationName.Contains("Academic", StringComparison.Ordinal));
        Assert.Empty(service.DiscoverWorkspaces(actor, "druchi-academic-desktop").Organizations);

        var opened = service.OpenWorkspace(actor, "druchi-commerce-desktop", main.InstanceId);
        Assert.Equal(main.InstanceId, opened.InstanceId);
        Assert.Equal("available", opened.Availability);
        Assert.Equal("application-mismatch", Assert.Throws<OnboardingException>(() => service.OpenWorkspace(actor, "druchi-commerce-desktop", campus.InstanceId)).Code);
        Assert.Equal("application-mismatch", Assert.Throws<OnboardingException>(() => service.OpenWorkspace(actor, "druchi-academic-desktop", main.InstanceId)).Code);
        Assert.Equal("MembershipDenied", Assert.Throws<OnboardingException>(() => service.OpenWorkspace(actor, "druchi-commerce-desktop", "commerce-not-real")).Code);

        var store = new OnboardingStore(_directory);
        var state = store.Load();
        state.Instances.Single(item => item.Id == wholesale.InstanceId).ProvisioningState = "RecoveryRequired";
        store.Save(state);
        var recovered = service.DiscoverWorkspaces(actor, "druchi-commerce-desktop").Organizations.SelectMany(item => item.Instances).Single(item => item.InstanceId == wholesale.InstanceId);
        Assert.Equal("recovery-required", recovered.Availability);
        Assert.False(recovered.CanOpen);
        Assert.Equal("recovery-required", Assert.Throws<OnboardingException>(() => service.OpenWorkspace(actor, "druchi-commerce-desktop", wholesale.InstanceId)).Code);

        state = store.Load();
        state.Instances.Single(item => item.Id == wholesale.InstanceId).ProvisioningState = "Completed";
        state.Checkouts.Single(item => item.InstanceId == wholesale.InstanceId).Paid = false;
        store.Save(state);
        var restricted = service.DiscoverWorkspaces(actor, "druchi-commerce-desktop").Organizations.SelectMany(item => item.Instances).Single(item => item.InstanceId == wholesale.InstanceId);
        Assert.Equal("subscription-restricted", restricted.Availability);
        Assert.Equal("subscription-restricted", Assert.Throws<OnboardingException>(() => service.OpenWorkspace(actor, "druchi-commerce-desktop", wholesale.InstanceId)).Code);

        service.SetTenantStatus("eaos-admin", "platform-management", north.Id, "suspended");
        var suspended = service.DiscoverWorkspaces(actor, "druchi-commerce-desktop").Organizations.Single(item => item.OrganizationName == "North Retail");
        Assert.All(suspended.Instances, item => Assert.Equal("suspended", item.Availability));
        Assert.Equal("suspended", Assert.Throws<OnboardingException>(() => service.OpenWorkspace(actor, "druchi-commerce-desktop", main.InstanceId)).Code);
        Assert.True(service.DiscoverWorkspaces(actor, "druchi-commerce-desktop").Organizations.Single(item => item.OrganizationName == "South Retail").Instances.Single().CanOpen);
        Assert.Equal("Unauthenticated", Assert.Throws<OnboardingException>(() => service.DiscoverWorkspaces(new AccessActor("asha", false), "druchi-commerce-desktop")).Code);
    }

    [Fact]
    public void Port_qualified_localhost_resolves_one_instance_and_hides_the_database()
    {
        var service = Create();
        var tenant = service.RegisterTenant("North Retail", "north-admin@example.com", "+919800000001");
        var commerce = service.Provision(Pay(service, tenant.Id, "commerce-silver"));
        var academy = service.Provision(Pay(service, tenant.Id, "academy-basic"));
        var store = new OnboardingStore(_directory);
        var state = store.Load();
        state.Instances.Single(item => item.Id == commerce.InstanceId).InstanceCode = "north-retail";
        state.Domains.Single(item => item.InstanceId == commerce.InstanceId && item.DomainType == "subdomain").Hostname = "north-retail.commerce.localhost";
        state.Instances.Single(item => item.Id == academy.InstanceId).InstanceCode = "north-retail";
        state.Domains.Single(item => item.InstanceId == academy.InstanceId && item.DomainType == "subdomain").Hostname = "north-retail.academy.localhost";
        store.Save(state);

        var commerceRoot = service.ResolveHost("localhost:5174");
        Assert.Equal("product-root", commerceRoot.Kind);
        Assert.Equal("commerce", commerceRoot.ApplicationCode);
        Assert.Null(commerceRoot.DatabaseName);
        var academyRoot = service.ResolveHost("academy.localhost");
        Assert.Equal("product-root", academyRoot.Kind);
        Assert.Null(academyRoot.DatabaseName);
        Assert.Equal("academy", service.ResolveHost("127.0.0.1:5175").ApplicationCode);

        var commerceHost = service.ResolveHost("north-retail.localhost:5174");
        var academyHost = service.ResolveHost("north-retail.localhost:5175");
        Assert.Equal(commerce.InstanceId, commerceHost.InstanceId);
        Assert.Equal(academy.InstanceId, academyHost.InstanceId);
        Assert.Equal(service.RegisteredDatabaseName(commerce.InstanceId), commerceHost.DatabaseName);
        Assert.NotEqual(commerceHost.DatabaseName, academyHost.DatabaseName);
        var described = service.DescribeRequest("north-retail.localhost", 5174, null, null);
        Assert.Equal(commerce.InstanceId, described.InstanceId);
        Assert.DoesNotContain(typeof(PublicHostView).GetProperties(), property => property.Name.Contains("Database", StringComparison.OrdinalIgnoreCase));

        var spoofed = service.ResolveRequest("127.0.0.1:5174", "north-retail.localhost:5174", "203.0.113.9");
        Assert.Equal("product-root", spoofed.Kind);
        Assert.Null(spoofed.DatabaseName);
        var trusted = new OnboardingService(_directory, Options, trustedProxies: ["127.0.0.1"]);
        Assert.Equal(commerce.InstanceId, trusted.ResolveRequest("127.0.0.1:5000", "north-retail.localhost:5174", "::ffff:127.0.0.1").InstanceId);

        Assert.Equal("unknown-host", Assert.Throws<OnboardingException>(() => service.ResolveHost("missing.localhost:5174")).Code);
        Assert.Equal("unknown-host", Assert.Throws<OnboardingException>(() => service.ResolveHost("north-retail.localhost")).Code);
        var token = service.BeginCustomDomain("eaos-admin", "platform-management", commerce.InstanceId, "shop.example.com");
        Assert.Equal("unverified-host", Assert.Throws<OnboardingException>(() => service.ResolveHost("shop.example.com")).Code);
        service.ConfirmCustomDomain("eaos-admin", "platform-management", commerce.InstanceId, "shop.example.com", token);
        Assert.Equal(commerce.InstanceId, service.ResolveHost("shop.example.com").InstanceId);
        Assert.Equal(service.RegisteredDatabaseName(commerce.InstanceId), service.ResolveHost("shop.example.com").DatabaseName);
    }

    [Fact]
    public void Root_hosts_register_and_instance_subdomains_require_a_verified_mapping()
    {
        var service = Create();
        AssertProductRoot(service, "localhost:5174", "commerce");
        AssertProductRoot(service, "localhost:5175", "academy");
        AssertProductRoot(service, "127.0.0.1:5174", "commerce");
        AssertProductRoot(service, "127.0.0.1:5175", "academy");

        Assert.Equal("unknown-host", Code(() => service.ResolveHost("north-retail.localhost:5174")));
        Assert.Equal("unknown-host", Code(() => service.ResolveHost("unknown.localhost:5175")));
        Assert.Equal("invalid-host", Code(() => service.ResolveHost("-bad.localhost:5174")));
        Assert.Equal("invalid-host", Code(() => service.ResolveHost("bad..localhost")));

        var tenant = service.RegisterTenant("North Retail", "root-subdomain@example.com", "+919800000001");
        var commerce = service.Provision(Pay(service, tenant.Id, "commerce-silver"));
        var academy = service.Provision(Pay(service, tenant.Id, "academy-basic"));
        var commerceHost = service.ResolveHost(commerce.InstanceId + ".localhost:5174");
        var academyHost = service.ResolveHost(academy.InstanceId + ".localhost:5175");
        Assert.Equal("instance", commerceHost.Kind);
        Assert.Equal("commerce", commerceHost.ApplicationCode);
        Assert.Equal(commerce.InstanceId, commerceHost.InstanceId);
        Assert.Equal("instance", academyHost.Kind);
        Assert.Equal("academy", academyHost.ApplicationCode);
        Assert.Equal(academy.InstanceId, academyHost.InstanceId);
        Assert.Equal("unknown-host", Code(() => service.ResolveHost(commerce.InstanceId + ".localhost:5175")));
        var described = service.DescribeRequest(commerce.InstanceId + ".localhost", 5174, null, null);
        Assert.Equal(commerce.InstanceId, described.InstanceId);
        Assert.DoesNotContain(typeof(PublicHostView).GetProperties(), property => property.Name.Contains("Database", StringComparison.OrdinalIgnoreCase));

        var store = new OnboardingStore(_directory);
        var state = store.Load();
        state.Domains.Single(item => item.InstanceId == commerce.InstanceId).ApplicationCode = "academy";
        store.Save(state);
        var mismatch = Assert.Throws<OnboardingException>(() => service.ResolveHost(commerce.InstanceId + ".commerce.localhost"));
        Assert.Equal("ambiguous-host", mismatch.Code);
        Assert.DoesNotContain(service.RegisteredDatabaseName(commerce.InstanceId), mismatch.Message, StringComparison.Ordinal);

        state = store.Load();
        state.Domains.Single(item => item.InstanceId == commerce.InstanceId).ApplicationCode = "commerce";
        store.Save(state);
        service.SetTenantStatus("eaos-admin", "platform-management", tenant.Id, "suspended");
        var suspended = Assert.Throws<OnboardingException>(() => service.ResolveHost(commerce.InstanceId + ".localhost:5174"));
        Assert.Equal("suspended-host", suspended.Code);
        Assert.DoesNotContain(commerce.InstanceId, suspended.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(service.RegisteredDatabaseName(commerce.InstanceId), suspended.Message, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        new OnboardingStore(_directory).DeleteStore();
        new TenantSqlDatabase(Options).DropIntegrationDatabases(_prefix);
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, true);
    }

    private static void AssertProductRoot(OnboardingService service, string host, string application)
    {
        var resolved = service.ResolveHost(host);
        Assert.Equal("product-root", resolved.Kind);
        Assert.Equal(application, resolved.ApplicationCode);
        Assert.Null(resolved.InstanceId);
        Assert.Null(resolved.TenantId);
        Assert.Null(resolved.DatabaseName);
    }

    private static string Code(Action action) => Assert.Throws<OnboardingException>(action).Code;

    private static DiscoverySession SignIn(OnboardingService service, string contact, string clientId)
    {
        service.BeginDiscovery(contact, clientId);
        var code = service.ReadDevelopmentOtp(contact);
        Assert.False(string.IsNullOrWhiteSpace(code));
        return service.CompleteDiscovery(contact, code, clientId);
    }

    private static string Pay(OnboardingService service, string tenantId, string planId)
    {
        var application = planId.StartsWith("academy", StringComparison.Ordinal) ? "academy" : "commerce";
        var quote = service.Quote(new QuoteRequest
        {
            TenantId = tenantId,
            ApplicationCode = application,
            PlanId = planId,
            SelectedPluginIds = []
        });
        var payment = service.Pay(quote.CheckoutId, new PayRequest
        {
            TenantId = tenantId,
            MethodId = "cash",
            PaymentDate = "2026-12-01",
            Amount = quote.AmountDue
        });
        service.VerifyPayment(payment.PaymentId, "eaos-admin", "Receipt matches the server invoice.");
        return quote.CheckoutId;
    }
}
