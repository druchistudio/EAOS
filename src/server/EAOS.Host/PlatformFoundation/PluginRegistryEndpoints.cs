using System.Diagnostics;
using EAOS.Contracts.AppConfiguration;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Data.SqlClient;
using EAOS.PluginRegistry;

namespace EAOS.Host.PlatformFoundation;

public static class PluginRegistryEndpoints
{
    private const long MaximumPackageBytes = 256L * 1024 * 1024;

    public static void MapPlatformPluginRegistry(this WebApplication app, string? corsPolicy)
    {
        var group = app.MapGroup("/api/v1/platform/registry");
        if (!string.IsNullOrEmpty(corsPolicy)) group.RequireCors(corsPolicy);

        group.MapGet("/releases", (HttpContext http, string? pluginId, PluginRegistryService registry) =>
            Execute(http, () => Results.Ok(new { items = registry.ListReleases(pluginId).Select(x => new { x.ReleaseId, x.PluginId, x.PluginCode, x.PluginName, x.PublisherId, x.Version, x.PackageSha256, status = x.Status.ToString(), x.CreatedAt, x.PublishedAt }) })));

        group.MapGet("/releases/{releaseId:guid}", (HttpContext http, Guid releaseId, IPluginRegistryStore store) =>
            Execute(http, () =>
            {
                var release = store.GetRelease(releaseId) ?? throw new PluginRegistryException("Release was not found.");
                return Results.Ok(new { release.ReleaseId, release.PluginId, release.PluginCode, release.PluginName, release.PublisherId, release.Version, release.PackageSha256, release.ManifestSha256, release.KeyId, release.SignatureAlgorithm, status = release.Status.ToString(), release.CreatedAt, release.PublishedAt, release.StatusChangedAt });
            }));

        group.MapGet("/releases/{releaseId:guid}/download", (HttpContext http, Guid releaseId, PluginRegistryService registry) =>
            Execute(http, () => Results.File(registry.DownloadRelease(releaseId), "application/vnd.eaos.plugin-package", $"{releaseId:D}.eaospkg")));

        group.MapPost("/packages", async (HttpContext http, PluginRegistryService registry) =>
            await ExecuteAsync(http, async () =>
            {
                if (http.Request.ContentLength is > MaximumPackageBytes)
                    throw new PluginRegistryException("Package exceeds the 256 MiB upload limit.");
                var bodyLimit = http.Features.Get<IHttpMaxRequestBodySizeFeature>();
                if (bodyLimit is { IsReadOnly: false })
                    bodyLimit.MaxRequestBodySize = MaximumPackageBytes;
                await using var buffer = new MemoryStream();
                var chunk = new byte[81920];
                while (true)
                {
                    var read = await http.Request.Body.ReadAsync(chunk, http.RequestAborted);
                    if (read == 0) break;
                    if (buffer.Length + read > MaximumPackageBytes)
                        throw new PluginRegistryException("Package exceeds the 256 MiB upload limit.");
                    await buffer.WriteAsync(chunk.AsMemory(0, read), http.RequestAborted);
                }
                var release = registry.SubmitPackage(buffer.ToArray(), Actor(http));
                return Results.Created($"/api/v1/platform/registry/releases/{release.ReleaseId:D}", new
                {
                    release.ReleaseId, release.PluginId, release.Version, release.PackageSha256, status = release.Status.ToString()
                });
            }));

        group.MapPost("/publishers", (HttpContext http, PublisherCreateRequest request, PluginRegistryService registry) =>
            Execute(http, () => Results.Created($"/api/v1/platform/registry/publishers/{request.PublisherId}",
                PublisherSummary(registry.RegisterPublisher(request.PublisherId ?? "", request.DisplayName ?? "", Actor(http))))));

        group.MapGet("/publishers/{publisherId}", (HttpContext http, string publisherId, IPluginRegistryStore store) =>
            Execute(http, () => Results.Ok(PublisherSummary(store.GetPublisher(publisherId) ?? throw new PluginRegistryException("Publisher was not found.")))));

        group.MapPut("/publishers/{publisherId}/status", (HttpContext http, string publisherId, PublisherStatusRequest request, PluginRegistryService registry) =>
            Execute(http, () =>
            {
                var updated = request.Status?.ToLowerInvariant() switch
                {
                    "active" => registry.ReactivatePublisher(publisherId, Actor(http), request.Reason ?? "Reactivated by SMP administrator"),
                    "suspended" => registry.SuspendPublisher(publisherId, Actor(http), request.Reason ?? "Suspended by SMP administrator"),
                    _ => throw new PluginRegistryException("Publisher status must be Active or Suspended.")
                };
                return Results.Ok(PublisherSummary(updated));
            }));

        group.MapGet("/publishers/{publisherId}/keys", (HttpContext http, string publisherId, IPluginRegistryStore store) =>
            Execute(http, () =>
            {
                if (store.GetPublisher(publisherId) is null) throw new PluginRegistryException("Publisher was not found.");
                return Results.Ok(new { items = store.GetKeys(publisherId).Select(key => new
                {
                    key.PublisherId, key.KeyId, key.Algorithm, key.AuthorizedPluginIds, status = key.Status.ToString(), key.CreatedAt, key.NotBefore, key.ExpiresAt
                }) });
            }));

        group.MapPost("/publishers/{publisherId}/keys", (HttpContext http, string publisherId, PublisherKeyEnrollRequest request, PluginRegistryService registry) =>
            Execute(http, () => Results.Created($"/api/v1/platform/registry/publishers/{publisherId}/keys/{request.KeyId}",
                KeySummary(registry.EnrollPublisherKey(publisherId, request.KeyId ?? "", request.Algorithm ?? "", request.PublicKeyPem ?? "",
                    request.AuthorizedPluginIds ?? [], Actor(http), request.NotBefore, request.ExpiresAt)))));

        group.MapPost("/publishers/{publisherId}/keys/{keyId}/revoke", (HttpContext http, string publisherId, string keyId, PublisherKeyRevokeRequest request, PluginRegistryService registry) =>
            Execute(http, () =>
            {
                registry.RevokePublisherKey(publisherId, keyId, request.Algorithm ?? "", Actor(http), request.Reason ?? "Revoked by SMP administrator");
                return Results.NoContent();
            }));

        group.MapPost("/releases/{releaseId:guid}/publish", (HttpContext http, Guid releaseId, RegistryReasonRequest request, PluginRegistryService registry) =>
            Execute(http, () => Results.Ok(ReleaseSummary(registry.PublishRelease(releaseId, Actor(http), request.Reason ?? "Approved by SMP administrator")))));
        group.MapPost("/releases/{releaseId:guid}/deprecate", (HttpContext http, Guid releaseId, RegistryReasonRequest request, PluginRegistryService registry) =>
            Execute(http, () => Results.Ok(ReleaseSummary(registry.DeprecateRelease(releaseId, Actor(http), request.Reason ?? "Deprecated by SMP administrator")))));
        group.MapPost("/releases/{releaseId:guid}/revoke", (HttpContext http, Guid releaseId, RegistryReasonRequest request, PluginRegistryService registry) =>
            Execute(http, () => Results.Ok(ReleaseSummary(registry.RevokeRelease(releaseId, Actor(http), request.Reason ?? "Revoked by SMP administrator")))));

        group.MapGet("/audit", (HttpContext http, string? subjectId, PluginRegistryService registry) =>
            Execute(http, () => Results.Ok(new { items = registry.GetAudit(subjectId) })));
    }

    private static object ReleaseSummary(PluginReleaseRecord release) => new
    {
        release.ReleaseId, release.PluginId, release.PluginCode, release.PluginName, release.PublisherId,
        release.Version, release.PackageSha256, release.ManifestSha256, release.KeyId, release.SignatureAlgorithm,
        status = release.Status.ToString(), release.CreatedAt, release.PublishedAt, release.StatusChangedAt
    };


    private static object PublisherSummary(PublisherRecord publisher) => new
    {
        publisher.PublisherId, publisher.DisplayName, status = publisher.Status.ToString(), publisher.CreatedAt
    };

    private static object KeySummary(PublisherKeyRecord key) => new
    {
        key.PublisherId, key.KeyId, key.Algorithm, key.AuthorizedPluginIds,
        status = key.Status.ToString(), key.CreatedAt, key.NotBefore, key.ExpiresAt
    };

    private static string Actor(HttpContext http) => http.Items["eaos.smp.administrator"] as string
        ?? throw new OnboardingException(401, "invalid-session", "An authenticated SMP administrator is required.");

    private static void RequireSmpAdministrator(HttpContext http)
    {
        var header = http.Request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        var token = header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? header[prefix.Length..].Trim() : "";
        var session = http.RequestServices.GetRequiredService<IdentityAuthenticationService>().RequireSmpAdministrator(token);
        http.Items["eaos.smp.administrator"] = session.UserId;
    }

    private static IResult Execute(HttpContext http, Func<IResult> action)
    {
        try
        {
            RequireSmpAdministrator(http);
            return action();
        }
        catch (OnboardingException ex) { return Error(http, ex.Status, ex.Code, ex.Message); }
        catch (PluginRegistryException ex) { return Error(http, 400, "plugin-registry-rejected", ex.Message); }
        catch (InvalidOperationException ex) { return Error(http, 409, "plugin-registry-conflict", ex.Message); }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return Error(http, 409, "plugin-registry-conflict", "A publisher key, package digest or plugin version already exists."); }
        catch (SqlException) { return Error(http, 503, "plugin-registry-storage-unavailable", "Plugin Registry storage is unavailable. Verify that the registry schema is deployed to the configured SaaS Management database."); }
    }

    private static async Task<IResult> ExecuteAsync(HttpContext http, Func<Task<IResult>> action)
    {
        try
        {
            RequireSmpAdministrator(http);
            return await action();
        }
        catch (OnboardingException ex) { return Error(http, ex.Status, ex.Code, ex.Message); }
        catch (PluginRegistryException ex) { return Error(http, 400, "plugin-registry-rejected", ex.Message); }
        catch (InvalidOperationException ex) { return Error(http, 409, "plugin-registry-conflict", ex.Message); }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return Error(http, 409, "plugin-registry-conflict", "A publisher key, package digest or plugin version already exists."); }
        catch (SqlException) { return Error(http, 503, "plugin-registry-storage-unavailable", "Plugin Registry storage is unavailable. Verify that the registry schema is deployed to the configured SaaS Management database."); }
    }

    private static IResult Error(HttpContext http, int status, string code, string detail)
    {
        var body = ProblemDetailsDocument.Create(status, code, "Plugin registry rejected", detail,
            http.Request.Path.Value ?? "", Activity.Current?.TraceId.ToString() ?? http.TraceIdentifier,
            http.Items["eaos.correlationId"] as string);
        return Results.Json(body, statusCode: status, contentType: "application/problem+json");
    }
}

public sealed class PublisherCreateRequest { public string? PublisherId { get; set; } public string? DisplayName { get; set; } }
public sealed class PublisherStatusRequest { public string? Status { get; set; } public string? Reason { get; set; } }
public sealed class PublisherKeyEnrollRequest
{
    public string? KeyId { get; set; }
    public string? Algorithm { get; set; }
    public string? PublicKeyPem { get; set; }
    public string[]? AuthorizedPluginIds { get; set; }
    public DateTimeOffset? NotBefore { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
}
public sealed class PublisherKeyRevokeRequest { public string? Algorithm { get; set; } public string? Reason { get; set; } }
public sealed class RegistryReasonRequest { public string? Reason { get; set; } }
