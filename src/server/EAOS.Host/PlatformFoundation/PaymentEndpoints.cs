using System.Diagnostics;
using EAOS.Contracts.AppConfiguration;

namespace EAOS.Host.PlatformFoundation;

public static class PaymentEndpoints
{
    public static void MapPlatformPayments(this WebApplication app, string? corsPolicy)
    {
        var group = app.MapGroup("/api/v1/platform/payments");
        if (!string.IsNullOrEmpty(corsPolicy))
            group.RequireCors(corsPolicy);

        group.MapGet("/", (HttpContext http, string? status, string? applicationCode, DateOnly? from, DateOnly? to, string? search, OnboardingService service) =>
            Execute(http, () => Results.Ok(new { items = service.ReviewPayments(Actor(http), status, applicationCode, from, to, search) })));
        group.MapGet("/methods", (HttpContext http, OnboardingService service) =>
            Execute(http, () =>
            {
                _ = Actor(http);
                return Results.Ok(new { items = service.PaymentMethods() });
            }));
        group.MapGet("/{paymentId}", (HttpContext http, string paymentId, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.ReviewPayment(Actor(http), paymentId))));
        group.MapGet("/{paymentId}/proof", (HttpContext http, string paymentId, OnboardingService service) =>
            Execute(http, () =>
            {
                var proof = service.AdministratorProof(Actor(http), paymentId);
                return Results.File(proof.Bytes, proof.ContentType);
            }));
        group.MapPost("/{paymentId}/verify", (HttpContext http, string paymentId, PaymentDecisionRequest? request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.VerifyPayment(paymentId, Actor(http), request?.Note))));
        group.MapPost("/{paymentId}/reject", (HttpContext http, string paymentId, PaymentDecisionRequest? request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.RejectPayment(paymentId, Actor(http), request?.Note))));
        group.MapPost("/{paymentId}/resubmission", (HttpContext http, string paymentId, PaymentDecisionRequest? request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.RequestResubmission(paymentId, Actor(http), request?.Note))));
        group.MapPut("/methods/{methodId}", (HttpContext http, string methodId, PaymentMethodUpdate request, OnboardingService service) =>
            Execute(http, () => Results.Ok(service.UpdatePaymentMethod(Actor(http), methodId, request.Instructions, request.Enabled))));
    }

    private static string? Actor(HttpContext http)
    {
        var permission = http.Request.Headers["X-EAOS-Platform-Permission"].ToString();
        if (!string.Equals(permission, PaymentVerificationOptions.Permission, StringComparison.Ordinal))
            throw new OnboardingException(403, "payment-forbidden", "Payment verification requires the payment-verification permission.");
        var actor = http.Request.Headers["X-EAOS-Platform-Actor"].ToString();
        return string.IsNullOrWhiteSpace(actor) ? null : actor.Trim();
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
                "Payment verification rejected",
                exception.Message,
                http.Request.Path.Value ?? "",
                Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
                http.Items["eaos.correlationId"] as string);
            return Results.Json(body, statusCode: exception.Status, contentType: "application/problem+json");
        }
    }
}

public sealed class PaymentMethodUpdate
{
    public string? Instructions { get; set; }
    public bool Enabled { get; set; } = true;
}
