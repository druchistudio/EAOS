using System.Diagnostics;
using System.Text.Json;
using EAOS.Contracts.AppConfiguration;
using EAOS.Contracts.ApplicationContext;
using EAOS.Host.ApplicationContext;
using EAOS.Host.PlatformAuthoring;
using Microsoft.AspNetCore.Cors.Infrastructure;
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
var authoringDirectory = builder.Configuration["PlatformAuthoring:Directory"];
if (string.IsNullOrWhiteSpace(authoringDirectory))
    authoringDirectory = Path.Combine(builder.Environment.ContentRootPath, "data", "platform-authoring");
builder.Services.AddSingleton(new AuthoringDraftStore(authoringDirectory));
builder.Services.AddSingleton(new PluginCatalogueStore(Path.Combine(authoringDirectory, "plugins")));
builder.Services.AddSingleton(serviceProvider => new PlatformAuthoringService(
    serviceProvider.GetRequiredService<AuthoringDraftStore>(),
    serviceProvider.GetRequiredService<PluginCatalogueStore>()));
builder.Services.AddProblemDetails();
const string tenantCorsPolicy = "TenantApplicationDevelopment";
const string studioCorsPolicy = "StudioAuthoringDevelopment";
var developmentOrigins = builder.Environment.IsDevelopment()
    ? builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()?.Where(origin => !string.IsNullOrWhiteSpace(origin)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? []
    : [];
var studioOrigins = builder.Environment.IsDevelopment()
    ? builder.Configuration.GetSection("Cors:StudioOrigins").Get<string[]>()?.Where(origin => !string.IsNullOrWhiteSpace(origin)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? []
    : [];
if (developmentOrigins.Length > 0 || studioOrigins.Length > 0)
{
    builder.Services.AddCors(options =>
    {
        if (developmentOrigins.Length > 0)
        {
            options.AddPolicy(tenantCorsPolicy, policy => policy
                .WithOrigins(developmentOrigins)
                .WithMethods("GET", "OPTIONS")
                .WithHeaders("Accept", "Content-Type", "X-Correlation-Id")
                .WithExposedHeaders("X-Correlation-Id"));
        }

        if (studioOrigins.Length > 0)
        {
            options.AddPolicy(studioCorsPolicy, policy => policy
                .WithOrigins(studioOrigins)
                .WithMethods("GET", "POST", "PUT", "DELETE", "OPTIONS")
                .WithHeaders("Accept", "Content-Type", "X-Correlation-Id")
                .WithExposedHeaders("X-Correlation-Id"));
        }
    });
}

var app = builder.Build();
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
if (developmentOrigins.Length > 0 || studioOrigins.Length > 0)
{
    app.UseRouting();
    app.Use(async (context, next) =>
    {
        var origin = context.Request.Headers.Origin.ToString();
        var requestedMethod = context.Request.Headers.AccessControlRequestMethod.ToString();
        var preflight = HttpMethods.IsOptions(context.Request.Method) && origin.Length > 0 && requestedMethod.Length > 0;
        if (!preflight)
        {
            await next();
            if (origin.Length > 0
                && studioOrigins.Length > 0
                && context.Request.Path.StartsWithSegments("/api/v1/platform/authoring")
                && !context.Response.HasStarted
                && !context.Response.Headers.ContainsKey("Access-Control-Allow-Origin"))
                await ApplyCors(context, studioCorsPolicy);
            return;
        }

        var authoring = context.Request.Path.StartsWithSegments("/api/v1/platform/authoring");
        var policyName = authoring
            ? (studioOrigins.Length > 0 ? studioCorsPolicy : null)
            : (developmentOrigins.Length > 0 ? tenantCorsPolicy : null);
        if (policyName == null)
        {
            await next();
            return;
        }

        if (!await ApplyCors(context, policyName))
        {
            await next();
            return;
        }

        context.Response.StatusCode = StatusCodes.Status204NoContent;
    });
    app.UseCors();
}

var health = app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "EAOS.Host" }));
var platformInfo = app.MapGet("/api/v1/platform/info", () => Results.Ok(new
{
    platform = "EAOS",
    product = "DruChi Studio",
    apiVersion = "v1",
    configurationPersistence = "tenant-scope-not-enabled"
}));
var disabledConfiguration = app.Map("/api/v1/app-configurations", TenantConfigurationDisabled);
var disabledConfigurationPath = app.Map("/api/v1/app-configurations/{**path}", TenantConfigurationDisabled);
if (developmentOrigins.Length > 0)
{
    health.RequireCors(tenantCorsPolicy);
    platformInfo.RequireCors(tenantCorsPolicy);
    disabledConfiguration.RequireCors(tenantCorsPolicy);
    disabledConfigurationPath.RequireCors(tenantCorsPolicy);
}

app.MapDevelopmentApplicationContext(developmentOrigins.Length > 0 ? tenantCorsPolicy : null);
app.MapPlatformAuthoring(studioOrigins.Length > 0 ? studioCorsPolicy : null);
app.Run();

static async Task<bool> ApplyCors(HttpContext context, string policyName)
{
    var cors = context.RequestServices.GetRequiredService<ICorsService>();
    var provider = context.RequestServices.GetRequiredService<ICorsPolicyProvider>();
    var policy = await provider.GetPolicyAsync(context, policyName);
    if (policy == null)
        return false;
    var result = cors.EvaluatePolicy(context, policy);
    cors.ApplyResult(result, context.Response);
    return true;
}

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

static IResult TenantConfigurationDisabled(HttpContext http)
{
    var body = ProblemDetailsDocument.Create(
        StatusCodes.Status501NotImplemented,
        AppConfigurationErrorCodes.FeatureNotEnabled,
        "Feature not enabled",
        "Tenant and product configuration requires trusted tenant context and tenant database routing, which are not implemented.",
        http.Request.Path.Value ?? "",
        Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
        http.Items["eaos.correlationId"] as string);
    return Results.Json(body, statusCode: StatusCodes.Status501NotImplemented, contentType: "application/problem+json");
}

public partial class Program;
