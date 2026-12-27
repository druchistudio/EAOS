using EAOS.Contracts.AppConfiguration;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Adds the host's request-correlation behavior to the HTTP pipeline.
/// </summary>
internal static class HostRequestDiagnostics
{
    public static IApplicationBuilder UseCorrelationDiagnostics(this IApplicationBuilder app)
    {
        app.Use(async (context, next) =>
        {
            var correlation = CorrelationIds.Resolve(context.Request.Headers["X-Correlation-Id"].ToString());
            context.Items["eaos.correlationId"] = correlation;
            context.Response.Headers["X-Correlation-Id"] = correlation;
            context.Response.OnStarting(() =>
            {
                context.Response.Headers["X-Correlation-Id"] = correlation;
                return Task.CompletedTask;
            });
            await next();
        });

        return app;
    }
}
