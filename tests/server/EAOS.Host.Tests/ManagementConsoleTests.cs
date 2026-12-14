using System.Text.Json;
using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class ManagementConsoleTests
{
    private const string Actor = "eaos-admin";
    private const string Permission = ManagementAuthorization.Permission;

    [Fact]
    public void Catalogue_plans_and_tenants_use_persisted_records_without_exposing_secrets()
    {
        var directory = Path.Combine(Path.GetTempPath(), "eaos-management-" + Guid.NewGuid().ToString("N"));
        var service = new OnboardingService(directory);
        var plugins = service.ManagementPlugins(Actor, Permission);
        Assert.Contains(plugins, item => item.Id == "product-catalogue");
        Assert.Contains(plugins, item => item.Id == "inventory");
        Assert.Contains(plugins, item => item.Id == "purchase");
        Assert.Contains(plugins, item => item.Id == "sales");
        Assert.Contains(plugins, item => item.Id == "accounts");
        var commerce = service.ManagementApplication(Actor, Permission, "commerce");
        Assert.Contains("product-catalogue", commerce.MandatoryPluginIds);
        Assert.Contains("accounts", commerce.OptionalPluginIds);
        var preview = service.PreviewComposition(Actor, Permission, "commerce", new CompositionPreviewRequest { PlanId = "commerce-silver", SelectedPluginIds = ["online-ordering"] });
        Assert.Contains("online-ordering", preview.Selected);
        Assert.Contains("product-catalogue", preview.Mandatory);
        Assert.False(preview.Activated);
        Assert.True(preview.PaidDependencies.Contains("credit-collections") || preview.Issues.Count > 0 || !preview.Valid);

        var before = service.Plans("commerce").Single(item => item.Id == "commerce-silver");
        var tenant = service.RegisterTenant("North Trading", "north@example.com", "+919800000001");
        var quote = service.Quote(new QuoteRequest { TenantId = tenant.Id, ApplicationCode = "commerce", PlanId = "commerce-silver", SelectedPluginIds = [] });
        Assert.Equal(before.PriceAmount, quote.AmountDue);
        var revised = service.SavePlan(Actor, Permission, new PlanDraftRequest { Id = "commerce-silver", DisplayName = "Starter", Description = "Revised store plan.", PriceAmount = 59.00m, Benefits = ["Catalogue and stock"] }, false);
        Assert.Equal(59.00m, revised.PriceAmount);
        Assert.Equal(before.PriceAmount, quote.AmountDue);
        var again = service.Quote(new QuoteRequest { TenantId = tenant.Id, ApplicationCode = "commerce", PlanId = "commerce-silver", CheckoutId = quote.CheckoutId, SelectedPluginIds = [] });
        Assert.Equal(59.00m, again.AmountDue);
        var created = service.SavePlan(Actor, Permission, new PlanDraftRequest { Id = "commerce-counter", ApplicationCode = "commerce", DisplayName = "Counter", Description = "A future counter plan.", PriceAmount = 10.00m, InternalLevel = 1, Benefits = ["Counter selling"] }, true);
        Assert.Equal(1, created.InternalLevel);
        var customer = JsonSerializer.Serialize(service.Plans("commerce"));
        Assert.DoesNotContain("internalLevel", customer, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("numericLevel", customer, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Counter", customer);

        var page = service.ManagementTenants(Actor, Permission, "North", "All", "name", 1, 25);
        Assert.Equal(tenant.Id, page.Items.Single().Id);
        service.SetTenantStatus(Actor, Permission, tenant.Id, "suspended");
        var detail = service.ManagementTenant(Actor, Permission, tenant.Id);
        Assert.Equal("suspended", detail.Summary.Status);
        Assert.Contains(detail.Audits, item => item.Action == "tenant-suspended");
        var databases = service.ManagementDatabases(Actor, Permission);
        var serialized = JsonSerializer.Serialize(databases);
        Assert.DoesNotContain("Password", serialized, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("connectionString", serialized, StringComparison.OrdinalIgnoreCase);
        Assert.Throws<OnboardingException>(() => service.ManagementPlugins("intruder", Permission));
        Assert.Throws<OnboardingException>(() => service.RetryProvisioning(Actor, Permission, "missing"));
        Directory.Delete(directory, true);
    }
}
