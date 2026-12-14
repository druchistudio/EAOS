namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Development-only tenants for manual testing. Not run on host startup.
/// </summary>
internal static class DevelopmentTenantSeed
{
    private const string Actor = "eaos-admin";

    public static void Run(OnboardingService service)
    {
        var tenants = new (string Name, string Email, string Mobile, string Application, string PlanId)[]
        {
            ("Dev Commerce Silver", "dev.commerce.silver@example.com", "+919800000001", "commerce", "commerce-silver"),
            ("Dev Commerce Gold", "dev.commerce.gold@example.com", "+919800000002", "commerce", "commerce-gold"),
            ("Dev Academy Basic", "dev.academy.basic@example.com", "+919800000003", "academy", "academy-basic"),
            ("Dev Academy Intermediate", "dev.academy.intermediate@example.com", "+919800000004", "academy", "academy-intermediate")
        };

        foreach (var tenantSeed in tenants)
        {
            var tenant = service.RegisterTenant(tenantSeed.Name, tenantSeed.Email, tenantSeed.Mobile);
            var detail = service.ManagementTenant(Actor, ManagementAuthorization.Permission, tenant.Id);
            var ready = detail.Instances.FirstOrDefault(instance => instance.PlanId == tenantSeed.PlanId && instance.ProvisioningState == "Completed");
            if (ready is not null)
            {
                Console.WriteLine($"{tenantSeed.Name} already provisioned. Instance {ready.Id}. Database {ready.DatabaseName}. Plan {ready.PlanId}.");
                continue;
            }

            var quote = service.Quote(new QuoteRequest
            {
                TenantId = tenant.Id,
                ApplicationCode = tenantSeed.Application,
                PlanId = tenantSeed.PlanId,
                SelectedPluginIds = []
            });
            if (tenantSeed.PlanId == "academy-intermediate")
            {
                quote = service.Quote(new QuoteRequest
                {
                    TenantId = tenant.Id,
                    ApplicationCode = tenantSeed.Application,
                    PlanId = tenantSeed.PlanId,
                    CheckoutId = quote.CheckoutId,
                    SelectedPluginIds = [],
                    ApprovedDependencyIds = ["accounts"]
                });
            }
            if (!quote.Payable)
                throw new InvalidOperationException($"Development plan {tenantSeed.PlanId} is not payable. Pending: {string.Join(", ", quote.PendingApprovals.Select(item => item.PluginId))}.");
            var payment = service.Pay(quote.CheckoutId, new PayRequest
            {
                TenantId = tenant.Id,
                MethodId = "cash",
                PaymentDate = "2026-12-10",
                Amount = quote.AmountDue
            });
            service.VerifyPayment(payment.PaymentId, Actor, "Development seed receipt.");
            var launch = service.Provision(quote.CheckoutId);
            Console.WriteLine($"{tenantSeed.Name} | {tenant.Id} | {tenantSeed.Email} | {tenantSeed.Mobile} | plan {tenantSeed.PlanId} | instance {launch.InstanceId} | database {service.RegisteredDatabaseName(launch.InstanceId)}");
        }
    }
}
