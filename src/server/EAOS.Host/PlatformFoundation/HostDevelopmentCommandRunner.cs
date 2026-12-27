using EAOS.Infrastructure.AppConfiguration;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Dispatches explicit development maintenance commands after host composition.
/// Command names, guards, service resolution, output, and execution order mirror the
/// original host entry point; these commands are never run during normal host startup.
/// </summary>
internal static class HostDevelopmentCommandRunner
{
    public static bool RunIfRequested(string[] args, WebApplication app)
    {
        if (args.Contains("--seed-development-tenants"))
        {
            if (!app.Environment.IsDevelopment())
                throw new InvalidOperationException("Development tenant seed runs only in the Development environment.");
            DevelopmentTenantSeed.Run(app.Services.GetRequiredService<OnboardingService>());
            return true;
        }

        if (args.Contains("--provision-development-identities"))
        {
            var service = app.Services.GetRequiredService<OnboardingService>();
            var databases = app.Services.GetRequiredService<TenantDatabaseOptions>();
            foreach (var line in DevelopmentIdentityProvisioner.Run(
                app.Environment.IsDevelopment(),
                new TenantSqlDatabase(databases),
                databases.SmpIdentityDatabase,
                DevelopmentIdentityProvisioner.TargetsFrom(service),
                service))
                Console.WriteLine(line);
            return true;
        }

        if (args.Contains("--remediate-application-administrators"))
        {
            var service = app.Services.GetRequiredService<OnboardingService>();
            foreach (var target in DevelopmentIdentityProvisioner.TargetsFrom(service))
            {
                var result = service.EnsureInitialApplicationAdministrator(target.InstanceId);
                Console.WriteLine($"{result.InstanceId}: {result.Outcome}; user={result.UserName}; membership={result.MembershipId}; identityCreated={result.IdentityCreated}; membershipCreated={result.MembershipCreated}");
            }
            return true;
        }

        return false;
    }
}
