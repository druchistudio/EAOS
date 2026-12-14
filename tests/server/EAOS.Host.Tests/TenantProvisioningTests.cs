using System.Text.Json;
using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class TenantProvisioningTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-tenant-sql-" + Guid.NewGuid().ToString("N"));
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();
    private TenantDatabaseOptions Options => new() { NamePrefix = _prefix };
    private OnboardingService Create() => new(_directory, Options);

    [Fact]
    public void One_tenant_gets_independent_databases_and_a_busy_lease_is_retryable()
    {
        var service = Create();
        var tenant = service.RegisterTenant("Two Shops", "shops@example.com", "+919800000001");
        var first = Pay(service, tenant.Id, "commerce-silver", ["accounts"]);
        var second = Pay(service, tenant.Id, "commerce-silver", ["accounts"]);
        var north = service.Provision(first);
        var south = service.Provision(second);
        Assert.NotEqual(north.InstanceId, south.InstanceId);
        var northDatabase = service.RegisteredDatabaseName(north.InstanceId);
        var southDatabase = service.RegisteredDatabaseName(south.InstanceId);
        Assert.NotEqual(northDatabase, southDatabase);
        Assert.Contains(tenant.Id.Replace("-", "", StringComparison.Ordinal), northDatabase, StringComparison.Ordinal);
        Assert.DoesNotContain("Two Shops", northDatabase, StringComparison.Ordinal);
        Assert.Equal("Completed", new OnboardingStore(_directory).Load().Instances[0].ProvisioningState);

        var sql = new TenantSqlDatabase(Options);
        service.PostRecord(north.InstanceId, "accounts", new PluginRecordInput { Kind = "ledger-entry", Title = "North ledger", Amount = 5m });
        Assert.Empty(sql.List(southDatabase, "accounts"));
        Assert.Equal("North ledger", sql.List(northDatabase, "accounts").Single().Title);

        var other = service.RegisterTenant("Other Campus", "other@example.com", "+919800000001");
        var otherLaunch = service.Provision(Pay(service, other.Id, "academy-basic"));
        Assert.NotEqual(northDatabase, service.RegisteredDatabaseName(otherLaunch.InstanceId));
        var mismatch = Assert.Throws<OnboardingException>(() => service.Launch(north.InstanceId, "academy"));
        Assert.Equal("application-mismatch", mismatch.Code);
        Assert.Throws<OnboardingException>(() => service.ListRecords(north.InstanceId, "accounts", "academy"));
        Assert.Equal("ready", service.Launch(north.InstanceId, "commerce").Status);

        var store = new OnboardingStore(_directory);
        var state = store.Load();
        var instance = state.Instances.Single(item => item.Id == north.InstanceId);
        instance.Status = "provisioning";
        instance.ProvisioningState = "Migrating";
        instance.ProvisioningOwner = "other-worker";
        instance.ProvisioningStartedAtUtc = DateTimeOffset.UtcNow;
        store.Save(state);
        var busy = Assert.Throws<OnboardingException>(() => service.Provision(first));
        Assert.Equal("provisioning-in-progress", busy.Code);
        var before = service.MigrationHistory(north.InstanceId).Count;

        state = store.Load();
        instance = state.Instances.Single(item => item.Id == north.InstanceId);
        instance.ProvisioningStartedAtUtc = DateTimeOffset.UtcNow.AddMinutes(-10);
        store.Save(state);
        var retried = service.Provision(first);
        Assert.Equal("ready", retried.Status);
        Assert.Equal(before, service.MigrationHistory(north.InstanceId).Count);
        Assert.All(service.MigrationHistory(north.InstanceId), item => Assert.Equal("Succeeded", item.Status));
    }

    [Fact]
    public void Missing_completed_database_requires_recovery_and_filesystem_rows_import_once()
    {
        var service = Create();
        var tenant = service.RegisterTenant("Import Trading", "import@example.com", "+919800000001");
        var launch = service.Provision(Pay(service, tenant.Id, "commerce-silver", ["accounts"]));
        var root = Path.Combine(_directory, "databases", launch.TenantId, "commerce", launch.InstanceId, "plugins", "accounts-data");
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "records.json"), """{"records":[{"id":"opening-1","kind":"ledger-entry","title":"Opening balance","amount":100.00}]}""");
        service.Launch(launch.InstanceId);
        Assert.Equal("Opening balance", service.ListRecords(launch.InstanceId, "accounts").Single().Title);
        Assert.Equal(100.00m, service.ListRecords(launch.InstanceId, "accounts").Single().Amount);
        service.Launch(launch.InstanceId);
        Assert.Single(service.ListRecords(launch.InstanceId, "accounts"));

        var database = service.RegisteredDatabaseName(launch.InstanceId);
        new TenantSqlDatabase(Options).DropIntegrationDatabases(_prefix);
        var recovery = Assert.Throws<OnboardingException>(() => service.Launch(launch.InstanceId));
        Assert.Equal("recovery-required", recovery.Code);
        Assert.False(new TenantSqlDatabase(Options).Exists(database));
    }

    [Fact]
    public async Task Parallel_provision_calls_create_one_database()
    {
        var service = Create();
        var tenant = service.RegisterTenant("Parallel Trading", "parallel@example.com", "+919800000001");
        var checkout = Pay(service, tenant.Id, "commerce-silver");
        var results = await Task.WhenAll(
            Task.Run(() => service.Provision(checkout)),
            Task.Run(() => service.Provision(checkout)));
        Assert.Equal(results[0].InstanceId, results[1].InstanceId);
        Assert.Equal("Completed", new OnboardingStore(_directory).Load().Instances.Single().ProvisioningState);
    }

    public void Dispose()
    {
        new TenantSqlDatabase(Options).DropIntegrationDatabases(_prefix);
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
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
        Assert.True(quote.Payable);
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
