using EAOS.Host.PlatformFoundation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace EAOS.Host.Tests;

public sealed class HostCompositionBoundaryTests
{
    [Fact]
    public void Development_command_runner_returns_false_when_no_command_is_requested()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Environment.EnvironmentName = "Production";
        var app = builder.Build();
        try
        {
            Assert.False(HostDevelopmentCommandRunner.RunIfRequested([], app));
        }
        finally
        {
            app.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    [Fact]
    public void Development_tenant_seed_command_is_rejected_outside_development()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Environment.EnvironmentName = "Production";
        var app = builder.Build();
        try
        {
            var exception = Assert.Throws<InvalidOperationException>(
                () => HostDevelopmentCommandRunner.RunIfRequested(["--seed-development-tenants"], app));

            Assert.Equal("Development tenant seed runs only in the Development environment.", exception.Message);
        }
        finally
        {
            app.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }
    }

    [Fact]
    public async Task Correlation_middleware_propagates_request_value_to_items_and_response_header()
    {
        var services = new ServiceCollection().BuildServiceProvider();
        var pipeline = new ApplicationBuilder(services);
        pipeline.UseCorrelationDiagnostics();
        pipeline.Run(async context =>
        {
            Assert.Equal("test-correlation-123", context.Items["eaos.correlationId"]);
            await context.Response.StartAsync();
        });

        var request = new DefaultHttpContext
        {
            RequestServices = services,
            Response = { Body = new MemoryStream() }
        };
        request.Request.Headers["X-Correlation-Id"] = "test-correlation-123";

        await pipeline.Build()(request);

        Assert.Equal("test-correlation-123", request.Response.Headers["X-Correlation-Id"].ToString());
        services.Dispose();
    }
}
