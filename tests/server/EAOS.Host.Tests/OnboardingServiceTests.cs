using System.Text.Json;
using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class OnboardingServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-onboarding-" + Guid.NewGuid().ToString("N"));
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();
    private TenantDatabaseOptions Options => new() { NamePrefix = _prefix };
    private OnboardingService Create() => new(_directory, Options);

    [Fact]
    public void Commerce_and_academic_checkout_provision_and_keep_accounts_isolated()
    {
        var service = Create();
        var plans = JsonSerializer.Serialize(service.Plans("commerce"));
        Assert.Contains("Silver", plans, StringComparison.Ordinal);
        Assert.Contains("Gold", plans, StringComparison.Ordinal);
        Assert.DoesNotContain("numericLevel", plans, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Level 1", plans, StringComparison.Ordinal);
        var academicPlans = JsonSerializer.Serialize(service.Plans("academy"));
        Assert.Contains("Basic", academicPlans, StringComparison.Ordinal);
        Assert.Contains("Intermediate", academicPlans, StringComparison.Ordinal);
        Assert.DoesNotContain("numericLevel", academicPlans, StringComparison.OrdinalIgnoreCase);

        var starterPlugins = service.Plugins("commerce", "commerce-silver");
        Assert.Contains(starterPlugins, plugin => plugin.Id == "accounts" && plugin.AdditionalPrice == 30.00m && !plugin.IncludedInPlan);
        Assert.Contains(starterPlugins, plugin => plugin.Id == "credit-collections" && plugin.AdditionalPrice == 25.00m);
        var growthPlugins = service.Plugins("commerce", "commerce-gold");
        Assert.Contains(growthPlugins, plugin => plugin.Id == "credit-collections" && plugin.IncludedInPlan && plugin.AdditionalPrice is null);

        var tenant = service.RegisterTenant("North Trading", "north@example.com", "+919800000001");
        var blocked = service.Quote(new QuoteRequest
        {
            TenantId = tenant.Id,
            ApplicationCode = "commerce",
            PlanId = "commerce-silver",
            SelectedPluginIds = ["online-ordering"]
        });
        Assert.False(blocked.Payable);
        Assert.Equal("credit-collections", blocked.PendingApprovals.Single().PluginId);
        Assert.Equal(25.00m, blocked.PendingApprovals.Single().Amount);
        Assert.Equal("Online Ordering", blocked.PendingApprovals.Single().RequiredBy);
        var premature = Assert.Throws<OnboardingException>(() => service.Pay(blocked.CheckoutId, new PayRequest { PaymentSucceeded = true, Amount = blocked.AmountDue }));
        Assert.Equal("approval-required", premature.Code);
        Assert.False(Directory.Exists(Path.Combine(_directory, "databases")));

        var commerceQuote = service.Quote(new QuoteRequest
        {
            TenantId = tenant.Id,
            ApplicationCode = "commerce",
            PlanId = "commerce-silver",
            CheckoutId = blocked.CheckoutId,
            SelectedPluginIds = ["online-ordering", "accounts"],
            ApprovedDependencyIds = ["credit-collections"]
        });
        Assert.True(commerceQuote.Payable);
        Assert.Empty(commerceQuote.PendingApprovals);
        Assert.Equal(49.00m + 20.00m + 30.00m + 25.00m, commerceQuote.AmountDue);
        Assert.Equal(1, commerceQuote.Lines.Count(line => line.PluginId == "credit-collections" && line.Amount == 25.00m));
        Assert.Equal(0m, commerceQuote.Lines.Single(line => line.PluginId == "sales").Amount);
        var flagged = Assert.Throws<OnboardingException>(() => service.Pay(commerceQuote.CheckoutId, new PayRequest { PaymentSucceeded = true, Amount = 0m }));
        Assert.Equal("payment-mismatch", flagged.Code);
        Assert.Throws<OnboardingException>(() => service.Provision(commerceQuote.CheckoutId));

        var commercePayment = service.Pay(commerceQuote.CheckoutId, Cash(tenant.Id, commerceQuote.AmountDue));
        Assert.Equal("Verification in Progress", commercePayment.Status);
        var pending = Assert.Throws<OnboardingException>(() => service.Pay(commerceQuote.CheckoutId, new PayRequest { PaymentSucceeded = true, TenantId = tenant.Id, MethodId = "cash", PaymentDate = "2026-12-01", Amount = 1m }));
        Assert.Equal("payment-pending", pending.Code);
        var unpaid = Assert.Throws<OnboardingException>(() => service.Provision(commerceQuote.CheckoutId));
        Assert.Equal("payment-required", unpaid.Code);
        var verified = service.VerifyPayment(commercePayment.PaymentId, "eaos-admin", "Cash receipt matches the server invoice.");
        Assert.Equal("Payment Verified", verified.Status);
        Assert.True(verified.Provisioned);
        var commerceAgain = service.Pay(commerceQuote.CheckoutId, new PayRequest { PaymentSucceeded = true, TenantId = tenant.Id, MethodId = "cash", PaymentDate = "2026-12-01", Amount = 1m });
        Assert.Equal(commercePayment.PaymentId, commerceAgain.PaymentId);
        Assert.Equal(commerceQuote.AmountDue, commerceAgain.Amount);

        var commerce = service.Provision(commerceQuote.CheckoutId);
        var firstHistory = service.MigrationHistory(commerce.InstanceId);
        var commerceRetry = service.Provision(commerceQuote.CheckoutId);
        var secondHistory = service.MigrationHistory(commerce.InstanceId);
        Assert.Equal(commerce.InstanceId, commerceRetry.InstanceId);
        Assert.Equal(firstHistory.Select(item => item.MigrationId), secondHistory.Select(item => item.MigrationId));
        Assert.Equal(firstHistory.Select(item => item.StartedAtUtc), secondHistory.Select(item => item.StartedAtUtc));
        Assert.Equal("ready", commerce.Status);
        Assert.Equal("DruChi Commerce", commerce.ApplicationName);
        Assert.Equal("Silver", commerce.PlanName);
        Assert.Contains(commerce.Plugins, plugin => plugin.PluginId == "accounts" && plugin.State == "active");
        Assert.Contains(commerce.Plugins, plugin => plugin.PluginId == "online-ordering" && plugin.State == "active");
        Assert.DoesNotContain(commerce.Plugins, plugin => plugin.PluginId == "academic-structure");
        Assert.Contains(commerce.Features, feature => feature.FeatureId == "sales.bulk-discount" && !feature.Entitled && feature.UpgradePlanName == "Gold");
        Assert.DoesNotContain("numericLevel", JsonSerializer.Serialize(commerce), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(TenantDatabaseNames.Create(_prefix, "commerce", commerce.TenantId, commerce.InstanceId), service.RegisteredDatabaseName(commerce.InstanceId));
        Assert.DoesNotContain("-", service.RegisteredDatabaseName(commerce.InstanceId), StringComparison.Ordinal);
        Assert.Contains(secondHistory, item => item.MigrationId == "20261207120700_AccountsOwnership" && item.PluginId == "accounts" && item.Status == "Succeeded");
        Assert.DoesNotContain(secondHistory, item => item.PluginId == "academic-structure");
        Assert.Equal(secondHistory.Count, secondHistory.Select(item => item.MigrationId).Distinct(StringComparer.Ordinal).Count());
        var commerceOrder = secondHistory.Select(item => item.PluginId).ToList();
        Assert.True(commerceOrder.IndexOf("product-catalogue") < commerceOrder.IndexOf("inventory"));
        Assert.True(commerceOrder.IndexOf("inventory") < commerceOrder.IndexOf("sales"));
        Assert.True(commerceOrder.IndexOf("sales") < commerceOrder.IndexOf("credit-collections"));
        Assert.True(commerceOrder.IndexOf("credit-collections") < commerceOrder.IndexOf("online-ordering"));
        Assert.Contains("\"applicationCode\":\"commerce\"", service.ApplicationConfiguration(commerce.InstanceId), StringComparison.Ordinal);
        Assert.DoesNotContain("Password=", service.ApplicationConfiguration(commerce.InstanceId), StringComparison.OrdinalIgnoreCase);

        var product = service.PostRecord(commerce.InstanceId, "product-catalogue", new PluginRecordInput { Kind = "product", Title = "Rice 1kg" });
        var sale = service.PostRecord(commerce.InstanceId, "sales", new PluginRecordInput { Kind = "sale", Title = "Counter sale", ReferenceId = product.Id, Amount = 12.50m });
        Assert.Equal(product.Id, sale.ReferenceId);
        var commerceLedger = service.PostRecord(commerce.InstanceId, "accounts", new PluginRecordInput { Kind = "ledger-entry", Title = "Opening balance", Amount = 100m });
        Assert.Equal("accounts", commerceLedger.PluginId);

        var covered = service.Quote(new QuoteRequest
        {
            TenantId = tenant.Id,
            ApplicationCode = "commerce",
            PlanId = "commerce-gold",
            SelectedPluginIds = ["online-ordering", "credit-collections"]
        });
        Assert.True(covered.Payable);
        Assert.Equal(99.00m + 20.00m, covered.AmountDue);
        Assert.Equal(0m, covered.Lines.Single(line => line.PluginId == "credit-collections").Amount);

        var academicQuote = service.Quote(new QuoteRequest
        {
            TenantId = tenant.Id,
            ApplicationCode = "academy",
            PlanId = "academy-intermediate",
            SelectedPluginIds = []
        });
        Assert.False(academicQuote.Payable);
        Assert.Equal("accounts", academicQuote.PendingApprovals.Single().PluginId);
        Assert.Equal("Fees", academicQuote.PendingApprovals.Single().RequiredBy);
        var academicApproved = service.Quote(new QuoteRequest
        {
            TenantId = tenant.Id,
            ApplicationCode = "academy",
            PlanId = "academy-intermediate",
            CheckoutId = academicQuote.CheckoutId,
            ApprovedDependencyIds = ["accounts"]
        });
        Assert.True(academicApproved.Payable);
        Assert.Equal(89.00m + 30.00m, academicApproved.AmountDue);
        Assert.Equal(0m, academicApproved.Lines.Single(line => line.PluginId == "fees").Amount);
        var academicPayment = service.Pay(academicApproved.CheckoutId, Cash(tenant.Id, academicApproved.AmountDue));
        Assert.Equal("Verification in Progress", academicPayment.Status);
        service.VerifyPayment(academicPayment.PaymentId, "eaos-admin", "Cash receipt matches the academic invoice.");
        var academic = service.Provision(academicApproved.CheckoutId);
        Assert.Equal("DruChi Academy", academic.ApplicationName);
        Assert.Equal("Intermediate", academic.PlanName);
        Assert.NotEqual(commerce.DatabaseKey, academic.DatabaseKey);
        Assert.Contains("/academy/", academic.DatabaseKey, StringComparison.Ordinal);
        Assert.Contains(academic.Plugins, plugin => plugin.PluginId == "accounts" && plugin.State == "active");
        Assert.Contains(academic.Plugins, plugin => plugin.PluginId == "examination" && plugin.State == "active");
        Assert.DoesNotContain(academic.Plugins, plugin => plugin.PluginId == "product-catalogue");
        Assert.Contains(academic.Features, feature => feature.FeatureId == "examination.grade-moderation" && !feature.Entitled && feature.UpgradePlanName == "Advanced");
        Assert.Contains(academic.Features, feature => feature.FeatureId == "fees.installments" && feature.Entitled);
        var academicDatabase = service.RegisteredDatabaseName(academic.InstanceId);
        Assert.NotEqual(service.RegisteredDatabaseName(commerce.InstanceId), academicDatabase);
        Assert.StartsWith(_prefix + "_academy_", academicDatabase, StringComparison.Ordinal);
        Assert.DoesNotContain(service.MigrationHistory(academic.InstanceId), item => item.PluginId == "product-catalogue");
        Assert.Contains("\"applicationCode\":\"academy\"", service.ApplicationConfiguration(academic.InstanceId), StringComparison.Ordinal);
        Assert.DoesNotContain("commerce", service.ApplicationConfiguration(academic.InstanceId) ?? "", StringComparison.Ordinal);

        var classes = service.ListRecords(academic.InstanceId, "academic-structure");
        Assert.Equal("grade-1", classes.Single().Id);
        var admission = service.PostRecord(academic.InstanceId, "student-admission", new PluginRecordInput { Kind = "admission", Title = "Asha", ReferenceId = "grade-1" });
        var demand = service.PostRecord(academic.InstanceId, "fees", new PluginRecordInput { Kind = "fee-demand", Title = "Asha term fee", ReferenceId = admission.Id, Amount = 250m });
        Assert.False(string.IsNullOrWhiteSpace(demand.LinkedRecordId));
        var academicLedger = service.ListRecords(academic.InstanceId, "accounts");
        Assert.Equal(250m, academicLedger.Single().Amount);
        Assert.Equal("Fee demand Asha term fee", academicLedger.Single().Title);
        Assert.Equal("Opening balance", service.ListRecords(commerce.InstanceId, "accounts").Single().Title);
        Assert.DoesNotContain(service.ListRecords(commerce.InstanceId, "accounts"), record => record.Amount == 250m);
        Assert.DoesNotContain(academicLedger, record => record.Id == commerceLedger.Id);

        var reloaded = new OnboardingService(_directory, Options);
        Assert.Equal("Opening balance", reloaded.ListRecords(commerce.InstanceId, "accounts").Single().Title);
        Assert.Equal(250m, reloaded.ListRecords(academic.InstanceId, "accounts").Single().Amount);
        Assert.Equal("ready", reloaded.Launch(academic.InstanceId).Status);
    }

    [Fact]
    public void Rejects_a_plugin_from_the_other_application()
    {
        var service = Create();
        var tenant = service.RegisterTenant("Campus Academy", "campus@example.com", "+919800000001");
        var error = Assert.Throws<OnboardingException>(() => service.Quote(new QuoteRequest
        {
            TenantId = tenant.Id,
            ApplicationCode = "academy",
            PlanId = "academy-basic",
            SelectedPluginIds = ["product-catalogue"]
        }));
        Assert.Equal("incompatible-plugin", error.Code);
        var commercePlan = Assert.Throws<OnboardingException>(() => service.Quote(new QuoteRequest
        {
            TenantId = tenant.Id,
            ApplicationCode = "commerce",
            PlanId = "academy-basic"
        }));
        Assert.Equal("plan-application", commercePlan.Code);
    }

    private static PayRequest Cash(string tenantId, decimal amount) => new()
    {
        TenantId = tenantId,
        MethodId = "cash",
        PaymentDate = "2026-12-01",
        Amount = amount
    };

    public void Dispose()
    {
        new TenantSqlDatabase(Options).DropIntegrationDatabases(_prefix);
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}
