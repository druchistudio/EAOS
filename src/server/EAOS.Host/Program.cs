using System.Text.Json;
using EAOS.Contracts.AppConfiguration;
using EAOS.Contracts.ApplicationContext;
using EAOS.Host.ApplicationContext;
using EAOS.Host.PlatformFoundation;
using Microsoft.Extensions.Configuration;

var builder = WebApplication.CreateBuilder(args);
var developmentIdentityEnabled = builder.Configuration.GetValue<bool>($"{DevelopmentIdentityPolicy.SectionName}:Enabled");
DevelopmentIdentityPolicy.EnsureSafe(builder.Environment.IsDevelopment(), developmentIdentityEnabled);

var applicationContextSection = builder.Configuration.GetSection(DevelopmentApplicationContextPolicy.SectionName);
DevelopmentApplicationContextPolicy.RejectForbiddenKeys(RelativeKeys(applicationContextSection));
var applicationContextOptions = applicationContextSection.Get<DevelopmentApplicationContextOptions>() ?? new DevelopmentApplicationContextOptions();
var applicationContextDocument = DevelopmentApplicationContextPolicy.CreateIfEnabled(
    builder.Environment.IsDevelopment(),
    applicationContextOptions.Enabled,
    applicationContextOptions);
builder.Services.AddSingleton(new DevelopmentApplicationContextState(builder.Environment.IsDevelopment(), applicationContextDocument));

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.PropertyNameCaseInsensitive = true;
});
builder.Services.AddEaosPlatformServices(builder.Configuration, builder.Environment);
var cors = HostCorsConfiguration.Register(builder.Services, builder.Configuration, builder.Environment);

var app = builder.Build();
await app.ApplyAsync();

app.UseExceptionHandler();
app.Use(async (context, next) =>
{
    var correlation = CorrelationIds.Resolve(context.Request.Headers["X-Correlation-Id"].ToString());
    context.Items["eaos.correlationId"] = correlation;
    context.Response.OnStarting(() =>
    {
        context.Response.Headers["X-Correlation-Id"] = correlation;
        return Task.CompletedTask;
    });
    await next();
});
cors.Use(app);
app.MapEaosHostEndpoints(cors);

if (args.Contains("--seed-development-tenants"))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Development tenant seed runs only in the Development environment.");
    DevelopmentTenantSeed.Run(app.Services.GetRequiredService<OnboardingService>());
    return;
}

if (args.Contains("--provision-development-identities"))
{
    var service = app.Services.GetRequiredService<OnboardingService>();
    var databases = app.Services.GetRequiredService<TenantDatabaseOptions>();
    foreach (var line in DevelopmentIdentityProvisioner.Run(app.Environment.IsDevelopment(), new TenantSqlDatabase(databases), databases.SmpIdentityDatabase, DevelopmentIdentityProvisioner.TargetsFrom(service), service))
        Console.WriteLine(line);
    return;
}

if (args.Contains("--remediate-application-administrators"))
{
    var service = app.Services.GetRequiredService<OnboardingService>();
    foreach (var target in DevelopmentIdentityProvisioner.TargetsFrom(service))
    {
        var result = service.EnsureInitialApplicationAdministrator(target.InstanceId);
        Console.WriteLine($"{result.InstanceId}: {result.Outcome}; user={result.UserName}; membership={result.MembershipId}; identityCreated={result.IdentityCreated}; membershipCreated={result.MembershipCreated}");
    }
    return;
}

app.Run();

static IEnumerable<string> RelativeKeys(IConfiguration section, string prefix = "")
{
    foreach (var child in section.GetChildren())
    {
        var relative = prefix.Length == 0 ? child.Key : prefix + ":" + child.Key;
        yield return relative;
        foreach (var nested in RelativeKeys(child, relative))
            yield return nested;
    }
}

public partial class Program;
