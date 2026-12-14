using System.Diagnostics;
using EAOS.Contracts.AppConfiguration;

namespace EAOS.Host.PlatformFoundation;

public static class OnboardingEndpoints
{
    public static void MapPlatformOnboarding(this WebApplication app, string? corsPolicy)
    {
        var group = app.MapGroup("/api/v1/platform/onboarding");
        if (!string.IsNullOrEmpty(corsPolicy))
            group.RequireCors(corsPolicy);

        group.MapGet("/applications", (OnboardingService service) => Results.Ok(new { items = service.Applications() }));
        group.MapGet("/host", (HttpContext http, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.DescribeRequest(http.Request.Host.Host, http.Request.Host.Port, http.Request.Headers["X-Forwarded-Host"].ToString(), http.Connection.RemoteIpAddress?.ToString()))));
        group.MapPost("/discovery", (HttpContext http, DiscoveryRequest request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.BeginDiscovery(request.Contact, request.ClientId))));
        group.MapPost("/discovery/verify", (HttpContext http, DiscoveryVerifyRequest request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.CompleteDiscovery(request.Contact, request.Code, request.ClientId))));
        group.MapGet("/workspaces", (HttpContext http, string? clientId, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.DiscoverWorkspaces(RequestIdentity.Resolve(http, service), clientId))));
        group.MapPost("/workspaces/open", (HttpContext http, OpenWorkspaceRequest request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.OpenWorkspace(RequestIdentity.Resolve(http, service), request.ClientId, request.InstanceId))));
        group.MapPost("/web/session", (HttpContext http, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.OpenWeb(RequestIdentity.Resolve(http, service), http.Request.Host.Host, http.Request.Host.Port, http.Request.Headers["X-Forwarded-Host"].ToString(), http.Connection.RemoteIpAddress?.ToString()))));
        group.MapGet("/applications/{applicationCode}/plans", (HttpContext http, string applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(new { items = service.Plans(applicationCode) })));
        group.MapGet("/applications/{applicationCode}/plugins", (HttpContext http, string applicationCode, string? planId, OnboardingService service) =>
            Execute(http, () => Results.Ok(new { items = service.Plugins(applicationCode, planId) })));
        group.MapPost("/tenants", (HttpContext http, RegisterTenantRequest request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.RegisterTenant(request.OrganizationName, request.AdminEmail, request.MobileNumber))));
        group.MapPost("/quotes", (HttpContext http, QuoteRequest request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.Quote(request))));
        group.MapGet("/payment-methods", (OnboardingService service) => Results.Ok(new { items = service.PaymentMethods() }));
        group.MapPost("/checkouts/{checkoutId}/pay", async (HttpContext http, string checkoutId, OnboardingService service) =>
        {
            var (request, proof) = await ReadPaymentSubmission(http);
            return Execute(http, () => Results.Ok(service.SubmitPayment(checkoutId, request, proof)));
        });
        group.MapGet("/checkouts/{checkoutId}/payment", (HttpContext http, string checkoutId, string? tenantId, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.CustomerPaymentStatus(checkoutId, tenantId))));
        group.MapGet("/checkouts/{checkoutId}/payment-proof", (HttpContext http, string checkoutId, string? tenantId, OnboardingService service) =>
            Execute(http, () =>
            {
                var proof = service.CustomerProof(checkoutId, tenantId);
                return Results.File(proof.Bytes, proof.ContentType);
            }));
        group.MapPost("/checkouts/{checkoutId}/provision", (HttpContext http, string checkoutId, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.Provision(checkoutId))));
        group.MapGet("/instances/{instanceId}", (HttpContext http, string instanceId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.Launch(instanceId, applicationCode))));
        group.MapGet("/instances/{instanceId}/plugins/{pluginId}/records", (HttpContext http, string instanceId, string pluginId, string? applicationCode, OnboardingService service) =>
            Execute(http, () => Results.Ok(new { items = service.ListRecords(instanceId, pluginId, applicationCode) })));
        group.MapPost("/instances/{instanceId}/plugins/{pluginId}/records", (HttpContext http, string instanceId, string pluginId, string? applicationCode, PluginRecordInput input, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.PostRecord(instanceId, pluginId, input, applicationCode))));
    }

    private static async Task<(PayRequest Request, PaymentProof? Proof)> ReadPaymentSubmission(HttpContext http)
    {
        if (http.Request.HasFormContentType)
        {
            var form = await http.Request.ReadFormAsync();
            decimal? amount = decimal.TryParse(form["amount"], System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var parsed) ? parsed : null;
            PaymentProof? proof = null;
            var file = form.Files.GetFile("proof");
            if (file is not null)
            {
                using var memory = new MemoryStream();
                await file.CopyToAsync(memory);
                proof = new PaymentProof(file.ContentType, memory.ToArray());
            }

            return (new PayRequest
            {
                TenantId = form["tenantId"],
                MethodId = form["methodId"],
                Reference = form["reference"],
                PaymentDate = form["paymentDate"],
                Amount = amount,
                Notes = form["notes"]
            }, proof);
        }

        var request = await http.Request.ReadFromJsonAsync<PayRequest>() ?? new PayRequest();
        return (request, null);
    }

    private static IResult Execute(HttpContext http, Func<IResult> action)
    {
        try
        {
            return action();
        }
        catch (OnboardingException exception)
        {
            var body = ProblemDetailsDocument.Create(
                exception.Status,
                exception.Code,
                "Onboarding rejected",
                exception.Message,
                http.Request.Path.Value ?? "",
                Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
                http.Items["eaos.correlationId"] as string);
            return Results.Json(body, statusCode: exception.Status, contentType: "application/problem+json");
        }
    }
}
