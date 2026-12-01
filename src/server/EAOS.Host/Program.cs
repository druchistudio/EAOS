using System.Diagnostics;
using EAOS.Contracts.AppConfiguration;

var builder = WebApplication.CreateBuilder(args);
var developmentIdentityEnabled = builder.Configuration.GetValue<bool>($"{DevelopmentIdentityPolicy.SectionName}:Enabled");
DevelopmentIdentityPolicy.EnsureSafe(builder.Environment.IsDevelopment(), developmentIdentityEnabled);
builder.Services.AddProblemDetails();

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

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "EAOS.Host" }));
app.MapGet("/api/v1/platform/info", () => Results.Ok(new
{
    platform = "EAOS",
    product = "DruChi Studio",
    apiVersion = "v1",
    configurationPersistence = "tenant-scope-not-enabled"
}));
app.Map("/api/v1/app-configurations", TenantConfigurationDisabled);
app.Map("/api/v1/app-configurations/{**path}", TenantConfigurationDisabled);
app.Run();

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
