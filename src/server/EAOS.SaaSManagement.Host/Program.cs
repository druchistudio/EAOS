using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using EAOS.Contracts.AppConfiguration;
using EAOS.Infrastructure.AppConfiguration;
using EAOS.SaaSManagement.AppConfiguration;
using EAOS.SaaSManagement.Host.AppConfiguration;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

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
if (!string.IsNullOrWhiteSpace(connectionString))
{
    builder.Services.AddDbContext<SaaSManagementDbContext>(options => options.UseSqlServer(connectionString, sql =>
        sql.MigrationsHistoryTable(SaaSManagementDbContext.MigrationsHistoryTable, SaaSManagementDbContext.Schema)));
    builder.Services.AddScoped<IAppConfigurationStore, EfAppConfigurationStore>();
}
else
{
    builder.Services.AddScoped<IAppConfigurationStore, UnconfiguredAppConfigurationStore>();
}

builder.Services.AddScoped<AppConfigurationService>();
builder.Services.AddProblemDetails();
var developmentOrigins = builder.Environment.IsDevelopment()
    ? builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()?.Where(origin => !string.IsNullOrWhiteSpace(origin)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? []
    : [];
if (developmentOrigins.Length > 0)
{
    builder.Services.AddCors(options => options.AddPolicy("StudioDevelopment", policy => policy
        .WithOrigins(developmentOrigins)
        .WithMethods("GET", "POST", "PUT", "OPTIONS")
        .WithHeaders("Accept", "Content-Type", "If-Match", "X-Correlation-Id")
        .WithExposedHeaders("ETag", "X-Correlation-Id")));
}

var app = builder.Build();
app.UseExceptionHandler(handler => handler.Run(async context =>
{
    var trace = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
    var correlation = context.Items["eaos.correlationId"] as string;
    var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("EAOS.Unhandled");
    logger.LogError("Unhandled {ExceptionType}. TraceId {TraceId}", error?.GetType().Name, trace);
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    var jsonOptions = context.RequestServices.GetRequiredService<Microsoft.AspNetCore.Http.Json.JsonOptions>().SerializerOptions;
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
app.Run();

public partial class Program;
