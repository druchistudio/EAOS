using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using EAOS.Contracts.AppConfiguration;
using EAOS.Infrastructure.AppConfiguration;
using EAOS.Infrastructure.Database;
using EAOS.SaaSManagement.AppConfiguration;
using EAOS.SaaSManagement.Host.AdminExperience;
using EAOS.SaaSManagement.Host.AppConfiguration;
using EAOS.SaaSManagement.Host.Themes;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

var identityOptions = builder.Configuration.GetSection(DevelopmentIdentityOptions.SectionName).Get<DevelopmentIdentityOptions>() ?? new DevelopmentIdentityOptions();
builder.Services.AddSingleton(DevelopmentIdentityRegistration.CreateAccessor(builder.Environment.IsDevelopment(), identityOptions));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IRequestCorrelationContext, HttpRequestCorrelationContext>();

var connectionString = builder.Configuration.GetConnectionString("SaaSManagementDB");
var databaseConfigured = !string.IsNullOrWhiteSpace(connectionString);
if (databaseConfigured)
{
    builder.Services.AddDbContext<SaaSManagementDbContext>(options => options.UseSqlServer(connectionString, sql =>
        sql.MigrationsHistoryTable(SaaSManagementDbContext.MigrationsHistoryTable, SaaSManagementDbContext.Schema)));
}

// Explicit capability composition. The host owns shared database infrastructure;
// each capability owns its store adapter, services, identity and lifecycle.
builder.Services.AddAppConfigurationCapability(databaseConfigured);
builder.Services.AddThemeCatalogueCapability(databaseConfigured);
builder.Services.AddAdminExperienceCapability(
    builder.Configuration,
    builder.Environment,
    identityOptions,
    databaseConfigured);

builder.Services.AddProblemDetails();
var developmentOrigins = builder.Environment.IsDevelopment()
    ? builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()?.Where(origin => !string.IsNullOrWhiteSpace(origin)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? []
    : [];
if (developmentOrigins.Length > 0)
{
    builder.Services.AddCors(options => options.AddPolicy("StudioDevelopment", policy => policy
        .WithOrigins(developmentOrigins)
        .WithMethods("GET", "POST", "PUT", "DELETE", "OPTIONS")
        .WithHeaders("Accept", "Authorization", "Content-Type", "If-Match", "X-Correlation-Id")
        .WithExposedHeaders("ETag", "X-Correlation-Id")));
}

var app = builder.Build();
if (databaseConfigured)
{
    var startupMigrations = new SaaSManagementStartupMigrationRunner(
        connectionString!,
        app.Services.GetRequiredService<ILogger<SaaSManagementStartupMigrationRunner>>(),
        createDatabaseIfMissing: app.Environment.IsDevelopment());
    await startupMigrations.ApplyPendingAsync();
}
app.UseExceptionHandler(handler => handler.Run(async context =>
{
    var trace = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
    var correlation = context.Items["eaos.correlationId"] as string;
    var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("EAOS.Unhandled");
    if (IsClientCancellation(context, error))
    {
        logger.LogInformation("Request cancelled. TraceId {TraceId}", trace);
        return;
    }

    logger.LogError(error, "Unhandled {ExceptionType}. TraceId {TraceId}", error?.GetType().Name, trace);
    if (context.Response.HasStarted)
        return;

    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    var jsonOptions = context.RequestServices.GetRequiredService<IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>>().Value.SerializerOptions;
    await context.Response.WriteAsJsonAsync(ProblemDetailsDocument.Create(
        StatusCodes.Status500InternalServerError,
        AppConfigurationErrorCodes.UnexpectedFailure,
        "Unexpected failure",
        "The request could not be completed.",
        context.Request.Path.Value ?? "",
        trace,
        correlation), jsonOptions, "application/problem+json");
}));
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
if (developmentOrigins.Length > 0)
    app.UseCors("StudioDevelopment");

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "EAOS.SaaSManagement.Host" }));
app.MapAppConfigurationApi();
app.MapThemeCatalogueApi();
app.MapAdminExperienceApi();
app.Run();

static bool IsClientCancellation(HttpContext context, Exception? error)
{
    if (context.RequestAborted.IsCancellationRequested)
        return true;
    for (var current = error; current is not null; current = current.InnerException)
    {
        if (current is OperationCanceledException)
            return true;
        if (current.Message.Contains("Operation cancelled by user", StringComparison.OrdinalIgnoreCase))
            return true;
    }
    return false;
}

public partial class Program;
