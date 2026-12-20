namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Development-only tenant for manual testing. Not run on host startup.
/// Reuses the configured SMP catalogue and an existing Commerce instance when one is already provisioned.
/// </summary>
internal static class DevelopmentTenantSeed
{
    private const string Actor = "eaos-admin";
    private const string Name = "Dev Commerce Silver";
    private const string Email = "dev.commerce.silver@example.com";
    private const string Mobile = "+919800000001";
    private const string Application = "commerce";
    private const string PlanId = "commerce-silver";

    public static void Run(OnboardingService service)
    {
        var tenant = service.RegisterTenant(Name, Email, Mobile);
        var detail = service.ManagementTenant(Actor, ManagementAuthorization.Permission, tenant.Id);
        var ready = detail.Instances.FirstOrDefault(instance => instance.PlanId == PlanId && instance.ProvisioningState == "Completed");
        if (ready is not null)
        {
            Console.WriteLine($"{Name} already provisioned. Instance {ready.Id}. Database {ready.DatabaseName}. Plan {ready.PlanId}.");
            return;
        }

        var quote = service.Quote(new QuoteRequest
        {
            TenantId = tenant.Id,
            ApplicationCode = Application,
            PlanId = PlanId,
            SelectedPluginIds = []
        });
        if (!quote.Payable)
            throw new InvalidOperationException($"Development plan {PlanId} is not payable. Pending: {string.Join(", ", quote.PendingApprovals.Select(item => item.PluginId))}.");
        var payment = service.Pay(quote.CheckoutId, new PayRequest
        {
            TenantId = tenant.Id,
            MethodId = "cash",
            PaymentDate = DateTimeOffset.UtcNow.UtcDateTime.ToString("yyyy-MM-dd"),
            Amount = quote.AmountDue
        });
        service.VerifyPayment(payment.PaymentId, Actor, "Development seed receipt.");
        var launch = service.Provision(quote.CheckoutId);
        Console.WriteLine($"{Name} | {tenant.Id} | {Email} | {Mobile} | plan {PlanId} | instance {launch.InstanceId} | database {service.RegisteredDatabaseName(launch.InstanceId)}");
    }
}
