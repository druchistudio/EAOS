using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class ControlPlaneIsolationTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-control-plane-" + Guid.NewGuid().ToString("N"));
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();
    private TenantDatabaseOptions Options => new() { NamePrefix = _prefix };
    private OnboardingService Create() => new(_directory, Options);

    [Fact]
    public void Sql_control_plane_keeps_one_tenant_many_instances_and_resolves_hosts()
    {
        var service = Create();
        var tenant = service.RegisterTenant("North Trading", "north@example.com", "+919800000001");
        var again = service.RegisterTenant("north trading", "North@example.com", "+919800000001");
        Assert.Equal(tenant.Id, again.Id);
        Assert.Throws<OnboardingException>(() => service.RegisterTenant("Other Trading", "north@example.com", "+919800000001"));

        var commerce = service.Provision(Pay(service, tenant.Id, "commerce-silver", ["accounts"]));
        var wholesale = service.Provision(Pay(service, tenant.Id, "commerce-gold"));
        var academy = service.Provision(Pay(service, tenant.Id, "academy-basic"));
        Assert.Equal(tenant.Id, commerce.TenantId);
        Assert.NotEqual(commerce.InstanceId, wholesale.InstanceId);
        Assert.NotEqual(service.RegisteredDatabaseName(commerce.InstanceId), service.RegisteredDatabaseName(wholesale.InstanceId));
        Assert.NotEqual(service.RegisteredDatabaseName(commerce.InstanceId), service.RegisteredDatabaseName(academy.InstanceId));

        var store = new OnboardingStore(_directory);
        Assert.True(store.UsesSql);
        Assert.False(File.Exists(Path.Combine(_directory, "control-plane.json")));
        var state = store.Load();
        Assert.Single(state.Tenants);
        Assert.Equal(3, state.Instances.Count);
        Assert.Equal(2, state.Instances.Count(item => item.ApplicationCode == "commerce"));
        Assert.Contains(state.Instances, item => item.Id == commerce.InstanceId && item.PluginIds.Contains("accounts"));
        Assert.DoesNotContain(state.Instances.Single(item => item.Id == wholesale.InstanceId).PluginIds, item => item == "accounts");

        var commerceHost = state.Domains.Single(item => item.InstanceId == commerce.InstanceId && item.DomainType == "subdomain").Hostname;
        var wholesaleHost = state.Domains.Single(item => item.InstanceId == wholesale.InstanceId && item.DomainType == "subdomain").Hostname;
        var commerceResolved = service.ResolveHost(commerceHost);
        var wholesaleResolved = service.ResolveHost(wholesaleHost);
        Assert.Equal(service.RegisteredDatabaseName(commerce.InstanceId), commerceResolved.DatabaseName);
        Assert.Equal(wholesale.InstanceId, wholesaleResolved.InstanceId);
        Assert.NotEqual(commerceResolved.DatabaseName, wholesaleResolved.DatabaseName);
        var root = service.ResolveHost("commerce.localhost");
        Assert.Equal("product-root", root.Kind);
        Assert.Null(root.DatabaseName);
        Assert.Equal("unknown-host", Assert.Throws<OnboardingException>(() => service.ResolveHost("missing.commerce.localhost")).Code);
        var spoofed = service.ResolveRequest("commerce.localhost", commerceHost, "203.0.113.8");
        Assert.Equal("product-root", spoofed.Kind);
        Assert.Null(spoofed.DatabaseName);

        var token = service.BeginCustomDomain("eaos-admin", "platform-management", commerce.InstanceId, "shop.example.com");
        Assert.Equal("unverified-host", Assert.Throws<OnboardingException>(() => service.ResolveHost("shop.example.com")).Code);
        Assert.Equal("unverified-host", Assert.Throws<OnboardingException>(() => service.ConfirmCustomDomain("eaos-admin", "platform-management", commerce.InstanceId, "shop.example.com", "not-the-token")).Code);
        service.ConfirmCustomDomain("eaos-admin", "platform-management", commerce.InstanceId, "shop.example.com", token);
        Assert.Equal(commerce.InstanceId, service.ResolveHost("shop.example.com").InstanceId);
        var reloaded = new OnboardingService(_directory, Options);
        Assert.Equal(commerce.InstanceId, reloaded.ResolveHost("shop.example.com").InstanceId);
        Assert.False(File.Exists(Path.Combine(_directory, "control-plane.json")));

        service.SetTenantStatus("eaos-admin", "platform-management", tenant.Id, "suspended");
        Assert.Equal("suspended-host", Assert.Throws<OnboardingException>(() => service.ResolveHost(commerceHost)).Code);
    }

    [Fact]
    public void PreCreated_mode_does_not_create_a_database_and_mode_changes_do_not_move_one()
    {
        var service = Create();
        var tenant = service.RegisterTenant("Shared Host", "shared@example.com", "+919800000001");
        var automaticCheckout = Pay(service, tenant.Id, "commerce-silver");
        var automatic = service.Provision(automaticCheckout);
        var automaticDatabase = service.RegisteredDatabaseName(automatic.InstanceId);
        Assert.True(new TenantSqlDatabase(Options).Exists(automaticDatabase));

        service.SetDefaultProvisioningMode("eaos-admin", "platform-management", "PreCreatedDatabase");
        Assert.Equal("AutomaticDatabase", new OnboardingStore(_directory).Load().Instances.Single(item => item.Id == automatic.InstanceId).ProvisioningMode);
        service.SetInstanceProvisioningMode("eaos-admin", "platform-management", automatic.InstanceId, "PreCreatedDatabase");
        Assert.True(new TenantSqlDatabase(Options).Exists(automaticDatabase));

        var waitingCheckout = Pay(service, tenant.Id, "academy-basic");
        var waiting = Assert.Throws<OnboardingException>(() => service.Provision(waitingCheckout));
        Assert.Equal("database-awaiting-creation", waiting.Code);
        var assigned = new OnboardingStore(_directory).Load().Instances.Single(item => item.ApplicationCode == "academy");
        Assert.Equal("AwaitingCreation", assigned.DatabaseAvailability);
        Assert.False(new TenantSqlDatabase(Options).Exists(assigned.DatabaseName!));
        new TenantSqlDatabase(Options).CreateIfMissing(assigned.DatabaseName!);
        var ready = service.Provision(waitingCheckout);
        Assert.Equal("ready", ready.Status);
        Assert.Equal(assigned.DatabaseName, service.RegisteredDatabaseName(ready.InstanceId));
        Assert.Equal("PreCreatedDatabase", new OnboardingStore(_directory).Load().Instances.Single(item => item.Id == ready.InstanceId).ProvisioningMode);
    }

    [Fact]
    public void Local_sqlite_and_desktop_windows_stay_bound_to_one_instance()
    {
        var root = Path.Combine(_directory, "device");
        using var north = LocalInstanceDatabase.Open(root, "commerce-north001", "tenant-1", "commerce");
        using var south = LocalInstanceDatabase.Open(root, "commerce-south001", "tenant-1", "commerce");
        Assert.Equal("password-change-required", Assert.Throws<OnboardingException>(() => north.Enqueue("cmd-blocked", "user-1", "blocked")).Code);
        north.SetAuthentication("access");
        south.SetAuthentication("access");
        north.Enqueue("cmd-north", "user-1", "north-sale");
        north.SetCursor("sync", "north-cursor");
        south.Enqueue("cmd-south", "user-1", "south-sale");
        south.SetCursor("sync", "south-cursor");
        Assert.Equal("north-sale", north.Pending().Single().Payload);
        Assert.Equal("south-sale", south.Pending().Single().Payload);
        Assert.Equal("north-cursor", north.Cursor("sync"));
        Assert.Equal("south-cursor", south.Cursor("sync"));
        north.Dispose();
        Assert.Equal("local-binding", Assert.Throws<OnboardingException>(() => LocalInstanceDatabase.Open(root, "commerce-north001", "tenant-2", "commerce")).Code);
        using var reopened = LocalInstanceDatabase.Open(root, "commerce-north001", "tenant-1", "commerce");
        Assert.Equal("north-sale", reopened.Pending().Single().Payload);

        var windows = new DesktopWindowRegistry();
        windows.Open("window-a", "commerce-north001");
        windows.Open("window-b", "commerce-south001");
        windows.Require("window-a", "commerce-north001");
        Assert.NotEqual(windows.Worker("window-a"), windows.Worker("window-b"));
        Assert.Equal("window-bound", Assert.Throws<OnboardingException>(() => windows.Require("window-a", "commerce-south001")).Code);
        windows.Close("window-a");
        Assert.Equal("commerce-south001", windows.InstanceFor("window-b"));
        Assert.Equal("sync-window-b", windows.Worker("window-b"));
        Assert.Equal("south-sale", south.Pending().Single().Payload);
        Assert.Equal(1, reopened.SchemaVersion);
        reopened.SetAuthentication("restricted");
        Assert.Equal("password-change-required", Assert.Throws<OnboardingException>(() => reopened.Enqueue("cmd-later", "user-1", "later")).Code);
        Assert.Equal("south-sale", south.Pending().Single().Payload);
    }

    [Fact]
    public void Connection_profiles_store_references_and_cleanup_rejects_other_databases()
    {
        var service = Create();
        var tenant = service.RegisterTenant("Profile Trading", "profile@example.com", "+919800000001");
        var launch = service.Provision(Pay(service, tenant.Id, "commerce-silver"));
        Assert.Throws<OnboardingException>(() => service.RegisterConnectionProfile("eaos-admin", "platform-management", launch.InstanceId, "runtime", "Server=localhost;Password=secret"));
        var profileId = service.RegisterConnectionProfile("eaos-admin", "platform-management", launch.InstanceId, "runtime", "secret:tenant-runtime");
        Assert.Equal(profileId, new OnboardingStore(_directory).Load().Instances.Single().ConnectionProfileId);
        Assert.Equal("database-not-authorized", Assert.Throws<OnboardingException>(() => DevelopmentDatabaseCleanup.RejectUnauthorized("SaaSManagementDB")).Code);
        Assert.Equal("database-not-authorized", Assert.Throws<OnboardingException>(() => DevelopmentDatabaseCleanup.RejectUnauthorized(_prefix + "_commerce_not_on_the_list")).Code);
        Assert.True(DevelopmentDatabaseCleanup.IsAuthorized("EAOS_commerce_tenant577feefb_commerce01f9ac84"));
    }

    [Fact]
    public void Development_reset_requires_confirmation_and_writes_a_backup()
    {
        var service = Create();
        service.RegisterTenant("Reset Trading", "reset@example.com", "+919800000001");
        var store = new OnboardingStore(_directory);
        var previous = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
        try
        {
            Assert.Throws<InvalidOperationException>(() => store.ResetDevelopmentStore("no", Path.Combine(_directory, "backup.json")));
            var backup = Path.Combine(_directory, "control-plane-backup.json");
            store.ResetDevelopmentStore("RESET-DEVELOPMENT-CONTROL-PLANE", backup);
            Assert.Contains("Reset Trading", File.ReadAllText(backup), StringComparison.Ordinal);
            Assert.Empty(store.Load().Tenants);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", previous);
        }
    }

    public void Dispose()
    {
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        new OnboardingStore(_directory).DeleteStore();
        new TenantSqlDatabase(Options).DropIntegrationDatabases(_prefix);
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, true);
    }

    private static string Pay(OnboardingService service, string tenantId, string planId, string[]? selected = null)
    {
        var application = planId.StartsWith("academy", StringComparison.Ordinal) ? "academy" : "commerce";
        var quote = service.Quote(new QuoteRequest
        {
            TenantId = tenantId,
            ApplicationCode = application,
            PlanId = planId,
            SelectedPluginIds = selected ?? []
        });
        Assert.True(quote.Payable, string.Join("; ", quote.PendingApprovals.Select(item => item.PluginId)));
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
