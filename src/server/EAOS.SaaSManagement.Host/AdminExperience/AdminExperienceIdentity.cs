using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EAOS.SaaSManagement.AdminExperience;
using EAOS.SaaSManagement.AppConfiguration;

namespace EAOS.SaaSManagement.Host.AdminExperience;

public enum AdminIdentityStatus
{
    Authenticated,
    Unauthenticated,
    /// <summary>The host is not configured with a trusted identity source. Every request is denied.</summary>
    NotConfigured,
    /// <summary>The identity source could not be reached. The request is denied and can be retried.</summary>
    Unavailable
}

public sealed record AdminIdentityResult(AdminIdentityStatus Status, AdminExperienceActor? Actor = null, string Detail = "")
{
    public static AdminIdentityResult Unauthenticated(string detail = "") => new(AdminIdentityStatus.Unauthenticated, null, detail);
}

/// <summary>Resolves the caller of one request. The answer comes from the server and never from the request body.</summary>
public interface IAdminExperienceIdentity
{
    Task<AdminIdentityResult> ResolveAsync(HttpContext http, CancellationToken cancellationToken);
}

/// <summary>Development only. It uses the existing development identity and the configured actor map.</summary>
public sealed class DevelopmentAdminExperienceIdentity(IPlatformExecutionContextAccessor accessor, IAdminExperienceAuthorizer authorizer) : IAdminExperienceIdentity
{
    public Task<AdminIdentityResult> ResolveAsync(HttpContext http, CancellationToken cancellationToken)
    {
        var actor = authorizer.Resolve(accessor.Current?.ActorId, accessor.Current?.PlatformOwnerId);
        return Task.FromResult(actor is null ? AdminIdentityResult.Unauthenticated() : new AdminIdentityResult(AdminIdentityStatus.Authenticated, actor));
    }
}

/// <summary>Denies every request. It is used when production identity is not configured, so a missing setting never opens the catalogue.</summary>
public sealed class UnconfiguredAdminExperienceIdentity(string reason) : IAdminExperienceIdentity
{
    public string Reason { get; } = reason;
    public Task<AdminIdentityResult> ResolveAsync(HttpContext http, CancellationToken cancellationToken)
        => Task.FromResult(new AdminIdentityResult(AdminIdentityStatus.NotConfigured, null, Reason));
}

/// <summary>
/// Maps SMP operator claims (the approved SMP identity roles) to Admin Experience roles. Unknown claims map to nothing.
/// </summary>
public sealed class AdminExperienceOperatorRoleMap
{
    public static readonly IReadOnlyDictionary<string, string[]> Default = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
    {
        ["ADMIN"] = [AdminExperienceRoles.Administrator],
        ["USER"] = [AdminExperienceRoles.Consumer]
    };

    private readonly IReadOnlyDictionary<string, string[]> map;

    public AdminExperienceOperatorRoleMap(IReadOnlyDictionary<string, string[]>? configured)
    {
        map = configured is { Count: > 0 } ? new Dictionary<string, string[]>(configured, StringComparer.OrdinalIgnoreCase) : Default;
    }

    /// <summary>Returns the first role name that Admin Experience does not know, or null when the map is valid.</summary>
    public string? FirstUnknownRole() => map.Values.SelectMany(roles => roles).FirstOrDefault(role => !AdminExperienceRoles.Permissions.ContainsKey(role));

    public IReadOnlySet<string> Permissions(IEnumerable<string> claims)
    {
        var permissions = new HashSet<string>(StringComparer.Ordinal);
        foreach (var claim in claims)
            if (map.TryGetValue(claim, out var roles))
                foreach (var role in roles)
                    if (AdminExperienceRoles.Permissions.TryGetValue(role, out var granted))
                        foreach (var permission in granted) permissions.Add(permission);
        return permissions;
    }
}

public sealed class SmpIdentityOptions
{
    /// <summary>Address of the EAOS Host that owns SMP operator sign-in. Must be https unless it is a loopback address.</summary>
    public string HostUrl { get; set; } = "";
    public int TimeoutSeconds { get; set; } = 5;
    /// <summary>How long a verified session is reused. A revoked session stops working after this time at the latest.</summary>
    public int CacheSeconds { get; set; } = 15;

    public static bool IsAcceptableHostUrl(string? value)
        => Uri.TryCreate(value, UriKind.Absolute, out var uri)
           && (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback))
           && string.IsNullOrEmpty(uri.UserInfo);
}

/// <summary>
/// Production identity. The operator's bearer token is verified by the existing SMP session endpoint of the EAOS Host
/// (<c>GET /api/v1/platform/identity/smp/session</c>). That endpoint returns the operator's id and SMP roles. This class maps them to Admin Experience roles.
/// No token is parsed or trusted here, no second sign-in exists, and nothing in a request body can name an actor or a role.
/// </summary>
public sealed class SmpSessionAdminExperienceIdentity(
    IHttpClientFactory clients,
    SmpIdentityOptions options,
    AdminExperienceOperatorRoleMap roleMap,
    string ownerId,
    TimeProvider clock) : IAdminExperienceIdentity
{
    public const string ClientName = "eaos-smp-identity";
    private readonly ConcurrentDictionary<string, (DateTimeOffset ExpiresAt, AdminExperienceActor Actor)> verified = new(StringComparer.Ordinal);

    public async Task<AdminIdentityResult> ResolveAsync(HttpContext http, CancellationToken cancellationToken)
    {
        var header = http.Request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        if (!header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || header.Length == prefix.Length)
            return AdminIdentityResult.Unauthenticated();
        var token = header[prefix.Length..].Trim();
        if (token.Length == 0) return AdminIdentityResult.Unauthenticated();

        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        var now = clock.GetUtcNow();
        if (verified.TryGetValue(key, out var cached) && cached.ExpiresAt > now)
            return new AdminIdentityResult(AdminIdentityStatus.Authenticated, cached.Actor);
        verified.TryRemove(key, out _);

        try
        {
            var client = clients.CreateClient(ClientName);
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/platform/identity/smp/session");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            using var response = await client.SendAsync(request, cancellationToken);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
                return AdminIdentityResult.Unauthenticated();
            if (!response.IsSuccessStatusCode)
                return new AdminIdentityResult(AdminIdentityStatus.Unavailable, null, "The SMP identity service did not accept the request.");

            using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            var root = document.RootElement;
            var userId = root.TryGetProperty("userId", out var id) && id.ValueKind == JsonValueKind.String ? id.GetString() : null;
            if (string.IsNullOrWhiteSpace(userId) || userId.Length > 64) return AdminIdentityResult.Unauthenticated();
            var claims = root.TryGetProperty("roles", out var roles) && roles.ValueKind == JsonValueKind.Array
                ? roles.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String).Select(item => item.GetString()!).ToArray()
                : [];

            var actor = new AdminExperienceActor(userId, ownerId, roleMap.Permissions(claims));
            if (options.CacheSeconds > 0) verified[key] = (now.AddSeconds(options.CacheSeconds), actor);
            Prune(now);
            return new AdminIdentityResult(AdminIdentityStatus.Authenticated, actor);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException && !cancellationToken.IsCancellationRequested)
        {
            return new AdminIdentityResult(AdminIdentityStatus.Unavailable, null, "The SMP identity service could not be reached.");
        }
    }

    private void Prune(DateTimeOffset now)
    {
        if (verified.Count < 256) return;
        foreach (var item in verified.Where(entry => entry.Value.ExpiresAt <= now).ToArray())
            verified.TryRemove(item.Key, out _);
    }
}

/// <summary>Chooses the identity source for the environment. A missing production setting denies access. It never falls back to development identity.</summary>
public static class AdminExperienceIdentityComposition
{
    public sealed record Choice(IAdminExperienceIdentity Identity, string Mode, IReadOnlyList<string> Warnings);

    public static Choice Choose(
        bool isDevelopmentEnvironment,
        bool developmentIdentityEnabled,
        AdminExperienceHostOptions options,
        Func<IAdminExperienceIdentity> development,
        Func<IAdminExperienceIdentity> smp)
    {
        var warnings = new List<string>();
        if (isDevelopmentEnvironment && developmentIdentityEnabled)
            return new Choice(development(), "development", warnings);

        if (options.Actors.Count > 0)
            warnings.Add("AdminExperience:Actors is a development-only actor map and is ignored outside development identity.");
        if (string.IsNullOrWhiteSpace(options.OwnerId))
            return new Choice(new UnconfiguredAdminExperienceIdentity("AdminExperience:OwnerId is not configured."), "denied", warnings);
        if (!SmpIdentityOptions.IsAcceptableHostUrl(options.SmpIdentity.HostUrl))
            return new Choice(new UnconfiguredAdminExperienceIdentity("AdminExperience:SmpIdentity:HostUrl must be an https address of the EAOS Host."), "denied", warnings);
        var map = new AdminExperienceOperatorRoleMap(options.OperatorRoleMap);
        if (map.FirstUnknownRole() is { } unknown)
            return new Choice(new UnconfiguredAdminExperienceIdentity($"AdminExperience:OperatorRoleMap names an unknown role '{unknown}'."), "denied", warnings);
        return new Choice(smp(), "smp-session", warnings);
    }
}
