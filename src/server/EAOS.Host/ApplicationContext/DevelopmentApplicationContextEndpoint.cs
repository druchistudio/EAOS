using System.Diagnostics;
using EAOS.Contracts.AppConfiguration;
using EAOS.Contracts.ApplicationContext;

namespace EAOS.Host.ApplicationContext;

/// <summary>
/// Serves the server-configured development catalogue.
/// Production authentication and tenant resolution remain unimplemented.
/// Query, header, and body values are never copied into the response.
/// </summary>
public sealed class DevelopmentApplicationContextState
{
    public DevelopmentApplicationContextState(bool isDevelopmentEnvironment, DevelopmentApplicationContextDocument? document)
    {
        IsDevelopmentEnvironment = isDevelopmentEnvironment;
        Document = document;
    }

    public bool IsDevelopmentEnvironment { get; }
    public DevelopmentApplicationContextDocument? Document { get; }
}

public static class DevelopmentApplicationContextEndpoint
{
    public static void MapDevelopmentApplicationContext(this WebApplication app, string? corsPolicy = null)
    {
        var route = app.MapGet("/api/v1/development/application-context", Resolve);
        if (!string.IsNullOrEmpty(corsPolicy))
            route.RequireCors(corsPolicy);
    }

    private static IResult Resolve(HttpContext http, DevelopmentApplicationContextState state)
    {
        if (HasRequestBody(http) || HasUntrustedIdentifier(http))
        {
            return Problem(
                http,
                StatusCodes.Status400BadRequest,
                DevelopmentApplicationContextPolicy.UntrustedContextCode,
                "Untrusted context identifier",
                "Browser-supplied tenant, instance, firm, or database identifiers are not authoritative. Development context is resolved only from server configuration.");
        }

        if (!state.IsDevelopmentEnvironment || state.Document is null)
        {
            return Problem(
                http,
                StatusCodes.Status404NotFound,
                DevelopmentApplicationContextPolicy.UnavailableCode,
                "Development context unavailable",
                "Development application context is not available. Production authentication and tenant resolution are not implemented.");
        }

        return Results.Ok(state.Document);
    }

    private static bool HasRequestBody(HttpContext http)
    {
        if (http.Request.ContentLength is > 0)
            return true;
        return http.Request.Headers.TryGetValue("Transfer-Encoding", out var transfer) && !string.IsNullOrWhiteSpace(transfer.ToString());
    }

    private static bool HasUntrustedIdentifier(HttpContext http)
    {
        foreach (var key in http.Request.Query.Keys)
        {
            if (DevelopmentApplicationContextPolicy.IsUntrustedRequestName(key))
                return true;
        }

        foreach (var header in http.Request.Headers)
        {
            if (DevelopmentApplicationContextPolicy.IsUntrustedRequestName(header.Key))
                return true;
        }

        return false;
    }

    private static IResult Problem(HttpContext http, int status, string code, string title, string detail)
    {
        var body = ProblemDetailsDocument.Create(
            status,
            code,
            title,
            detail,
            http.Request.Path.Value ?? "",
            Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
            http.Items["eaos.correlationId"] as string);
        return Results.Json(body, statusCode: status, contentType: "application/problem+json");
    }
}
