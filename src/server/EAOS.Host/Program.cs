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
var tenantDatabases = app.Services.GetRequiredService<TenantDatabaseOptions>();
DevelopmentIdentityProvisioner.EnsureSmpAdministratorAtStartup(
    app.Environment.IsDevelopment(),
    new TenantSqlDatabase(tenantDatabases),
    tenantDatabases.SmpIdentityDatabase);
app.Services.GetRequiredService<OnboardingService>()
    .ConfigureAdminExperience(app.Configuration["AdminExperience:PlatformOwnerId"]);

app.UseExceptionHandler();
app.UseCorrelationDiagnostics();
cors.Use(app);
app.MapEaosHostEndpoints(cors);

if (HostDevelopmentCommandRunner.RunIfRequested(args, app))
    return;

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
