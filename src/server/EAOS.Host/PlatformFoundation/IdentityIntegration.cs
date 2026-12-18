using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace EAOS.Host.PlatformFoundation;

public sealed class IdentityProviderOptions
{
    public const string SectionName = "Identity";
    public string Authority { get; init; } = "";
    public string Audience { get; init; } = "";
    public string ClientId { get; init; } = "";
    public bool RequireHttpsMetadata { get; init; } = true;
    public int ClockSkewSeconds { get; init; } = 120;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Authority) && !string.IsNullOrWhiteSpace(Audience);
}

public sealed record AuthenticatedIdentity(
    string ProviderId,
    string Issuer,
    string Subject,
    string Audience,
    DateTimeOffset AuthenticatedAt,
    DateTimeOffset ExpiresAt,
    string? AuthenticationMethod,
    string? TokenId,
    IReadOnlyDictionary<string, string> Claims);

public interface IIdentityProvider
{
    string ProviderId { get; }
    string Issuer { get; }
    bool IsConfigured { get; }
}

public interface IIdentityTokenValidator
{
    AuthenticatedIdentity? Validate(string token);
}

public interface IAuthenticatedUserContext
{
    bool Authenticated { get; }
    string? ProviderId { get; }
    string? Issuer { get; }
    string? Subject { get; }
    string? UserId { get; }
    DateTimeOffset? ExpiresAt { get; }
}

public interface IApplicationMembershipResolver
{
    MembershipView? Resolve(string issuer, string subject, string instanceId);
}

public interface IUserSessionService
{
    UserSessionView Start(IAuthenticatedUserContext user, string? tokenId, DateTimeOffset expiresAt);
    void End(string sessionId);
    bool IsEnded(string? tokenId);
}

public sealed record MembershipView(
    string Id,
    string Issuer,
    string Subject,
    string UserId,
    string TenantId,
    string ApplicationProductId,
    string ApplicationCode,
    string InstanceId,
    string Status,
    IReadOnlyList<string> RoleIds,
    IReadOnlyList<string> Grants,
    IReadOnlyList<string> Denials,
    int Revision,
    string CreatedAt,
    string UpdatedAt,
    string? ActivatedAt,
    string? ExpiresAt);

public sealed record UserSessionView(string Id, string UserId, string Issuer, string Subject, string ExpiresAt, bool Ended);

public sealed record UserProfileView(string UserId, string Issuer, string Subject, string DisplayName, IReadOnlyList<MembershipView> Memberships);

public sealed record RoleView(string Id, string Name, string? InstanceId, int Revision, bool Revoked, IReadOnlyList<string> Permissions);

public sealed record EffectiveAccessView(string UserId, string MembershipId, string MembershipStatus, int PermissionRevision, IReadOnlyList<string> Permissions, IReadOnlyList<string> Denials);

public sealed record AuditEntryView(string At, string UserId, string InstanceId, string Outcome, string Resource);

public sealed record CommandReplayView(string OperationId, string Outcome, string ReasonCode, bool Executed, bool Preserved);

public sealed record AuthorizationSyncView(string Outcome, string ReasonCode, EntitlementSnapshot? Current);

public sealed class OidcIdentityProvider : IIdentityProvider
{
    public const string ProviderName = "oidc";

    public OidcIdentityProvider(IdentityProviderOptions options)
    {
        Options = options;
    }

    public IdentityProviderOptions Options { get; }
    public string ProviderId => ProviderName;
    public string Issuer => Options.Authority;
    public bool IsConfigured => Options.IsConfigured;
}

/// <summary>
/// Validates OpenID Connect access tokens with the platform JWT handler.
/// Signature, issuer, audience, expiry, and signing keys are not implemented here.
/// </summary>
public sealed class OidcIdentityTokenValidator : IIdentityTokenValidator
{
    private readonly IdentityProviderOptions _options;
    private readonly TokenValidationParameters? _parameters;
    private readonly ConfigurationManager<OpenIdConnectConfiguration>? _configuration;
    private readonly JwtSecurityTokenHandler _handler = new() { MapInboundClaims = false };

    public OidcIdentityTokenValidator(IdentityProviderOptions options, TokenValidationParameters? parameters = null)
    {
        _options = options;
        _parameters = parameters;
        if (parameters is null && options.IsConfigured)
        {
            var address = options.Authority.TrimEnd('/') + "/.well-known/openid-configuration";
            _configuration = new ConfigurationManager<OpenIdConnectConfiguration>(address, new OpenIdConnectConfigurationRetriever(), new HttpDocumentRetriever { RequireHttps = options.RequireHttpsMetadata });
        }
    }

    public AuthenticatedIdentity? Validate(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;
        var parameters = ResolveParameters();
        if (parameters is null)
            return null;
        try
        {
            var principal = _handler.ValidateToken(token, parameters, out var validated);
            var jwt = validated as JwtSecurityToken ?? new JwtSecurityTokenHandler { MapInboundClaims = false }.ReadJwtToken(token);
            var subject = principal.FindFirst("sub")?.Value ?? jwt.Subject;
            if (string.IsNullOrWhiteSpace(subject))
                return null;
            var audience = jwt.Audiences.FirstOrDefault() ?? _options.Audience;
            var authenticatedAt = ReadTime(jwt, "auth_time") ?? (jwt.IssuedAt == DateTime.MinValue ? DateTimeOffset.UtcNow : new DateTimeOffset(jwt.IssuedAt, TimeSpan.Zero));
            var expires = jwt.ValidTo == DateTime.MinValue ? DateTimeOffset.UtcNow : new DateTimeOffset(jwt.ValidTo, TimeSpan.Zero);
            var method = principal.FindFirst("amr")?.Value;
            var tokenId = jwt.Id;
            var claims = jwt.Claims
                .Where(claim => claim.Type is not ("email" or "name" or "preferred_username"))
                .GroupBy(claim => claim.Type, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.First().Value, StringComparer.Ordinal);
            return new AuthenticatedIdentity(OidcIdentityProvider.ProviderName, jwt.Issuer, subject, audience, authenticatedAt, expires, method, string.IsNullOrWhiteSpace(tokenId) ? null : tokenId, claims);
        }
        catch (Exception exception) when (exception is SecurityTokenException or ArgumentException)
        {
            return null;
        }
    }

    private TokenValidationParameters? ResolveParameters()
    {
        if (_parameters is not null)
            return _parameters;
        if (_configuration is null || !_options.IsConfigured)
            return null;
        var configuration = _configuration.GetConfigurationAsync(CancellationToken.None).GetAwaiter().GetResult();
        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = new[] { configuration.Issuer, _options.Authority.TrimEnd('/') },
            ValidateAudience = true,
            ValidAudience = _options.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = configuration.SigningKeys,
            ClockSkew = TimeSpan.FromSeconds(Math.Clamp(_options.ClockSkewSeconds, 0, 300)),
            NameClaimType = "sub"
        };
    }

    private static DateTimeOffset? ReadTime(JwtSecurityToken jwt, string claim)
    {
        var value = jwt.Claims.FirstOrDefault(item => item.Type == claim)?.Value;
        if (value is null || !long.TryParse(value, out var seconds))
            return null;
        return DateTimeOffset.FromUnixTimeSeconds(seconds);
    }
}

public static class DevelopmentIdentityFixtures
{
    public const string Issuer = AuthorizationContract.DevelopmentIssuer;

    public static readonly (string UserId, string Subject, string DisplayName)[] Users =
    [
        (AuthorizationContract.DevelopmentUserId, AuthorizationContract.DevelopmentUserId, "Development operator"),
        ("reader", "reader", "Catalogue reader"),
        ("editor", "editor", "Catalogue editor"),
        ("denied", "denied", "Denied reader"),
        ("academic", "academic", "Academic reader"),
        ("access-admin", "access-admin", "Access administrator")
    ];
}

public static class RequestIdentity
{
    public const string DevelopmentHeader = "X-EAOS-Development-User";

    private static readonly string[] ForbiddenHeaders =
    [
        "X-EAOS-Roles",
        "X-EAOS-Permissions",
        "X-EAOS-Tenant",
        "X-EAOS-Tenant-Id",
        "X-EAOS-Application",
        "X-EAOS-Instance",
        "X-EAOS-Subscription",
        "X-EAOS-Plan",
        "X-EAOS-User",
        "X-EAOS-Numeric-Level"
    ];

    public static void RejectUntrusted(HttpContext http)
    {
        foreach (var key in http.Request.Query.Keys)
        {
            if (key.Equals("database", StringComparison.OrdinalIgnoreCase)
                || key.Equals("tenantId", StringComparison.OrdinalIgnoreCase)
                || key.Equals("connection", StringComparison.OrdinalIgnoreCase)
                || key.Equals("connectionString", StringComparison.OrdinalIgnoreCase)
                || key.Equals("permissions", StringComparison.OrdinalIgnoreCase)
                || key.Equals("roles", StringComparison.OrdinalIgnoreCase)
                || key.Equals("numericLevel", StringComparison.OrdinalIgnoreCase)
                || key.Equals("subscriptionLevel", StringComparison.OrdinalIgnoreCase)
                || key.Equals("userId", StringComparison.OrdinalIgnoreCase))
                throw new OnboardingException(400, "untrusted-authority", "The application database is resolved by the server.");
        }

        foreach (var header in ForbiddenHeaders)
        {
            if (!string.IsNullOrWhiteSpace(http.Request.Headers[header].ToString()))
                throw new OnboardingException(400, "untrusted-authority", "The client cannot supply roles, permissions, tenant, or subscription authority.");
        }
    }

    public static AccessActor Resolve(HttpContext http, OnboardingService service)
    {
        RejectUntrusted(http);
        var developmentHeader = http.Request.Headers[DevelopmentHeader].ToString().Trim();
        if (!service.DevelopmentIdentityEnabled)
        {
            if (developmentHeader.Length > 0)
                throw new OnboardingException(401, "DevelopmentIdentityRejected", "Development identity is not accepted.");
            return ResolveBearer(http, service, required: true);
        }

        if (ReadBearer(http) is not null)
            return ResolveBearer(http, service, required: true);
        if (developmentHeader.Length == 0)
            return new AccessActor("", false);
        if (!IsDevelopmentSubject(developmentHeader))
            throw new OnboardingException(400, "untrusted-authority", "The development user id is not valid.");
        return new AccessActor(developmentHeader, true)
        {
            ProviderId = "development",
            Issuer = AuthorizationContract.DevelopmentIssuer,
            Subject = developmentHeader
        };
    }

    private static AccessActor ResolveBearer(HttpContext http, OnboardingService service, bool required)
    {
        var token = ReadBearer(http);
        if (token is null)
        {
            if (required)
                throw new OnboardingException(401, service.IdentityConfigured ? "Unauthenticated" : "IdentityProviderNotConfigured", "Sign in is required.");
            return new AccessActor("", false);
        }

        var identity = service.IdentityConfigured ? service.ValidateBearer(token) : null;
        identity ??= service.ValidateDiscoverySession(token);
        if (identity is not null)
        {
            if (service.IsTokenRevoked(identity.TokenId))
                throw new OnboardingException(401, "SessionEnded", "The session has ended.");
            return service.BindIdentity(identity);
        }

        var opaque = TryBindOpaqueTenantAccess(http, service, token);
        if (opaque is not null)
            return opaque;

        throw new OnboardingException(401, "Unauthenticated", "Sign in is required.");
    }

    /// <summary>
    /// Accepts the existing EAOS tenant opaque access token issued by <see cref="IdentityAuthenticationService"/>.
    /// Validation is local SQL session lookup (hash of the secret). Identity is never taken from the unvalidated payload.
    /// Host resolution selects the tenant identity boundary; a token from another instance does not match.
    /// </summary>
    private static AccessActor? TryBindOpaqueTenantAccess(HttpContext http, OnboardingService service, string token)
    {
        var authentication = http.RequestServices.GetService(typeof(IdentityAuthenticationService)) as IdentityAuthenticationService;
        if (authentication is null)
            return null;

        HostResolution host;
        try
        {
            host = service.ResolveRequest(
                http.Request.Host.Value,
                http.Request.Headers["X-Forwarded-Host"].ToString(),
                http.Connection.RemoteIpAddress?.ToString());
        }
        catch (OnboardingException)
        {
            return null;
        }

        if (!string.Equals(host.Kind, "instance", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(host.ApplicationCode)
            || string.IsNullOrWhiteSpace(host.TenantId)
            || string.IsNullOrWhiteSpace(host.InstanceId))
            return null;

        IdentitySessionMatch? session;
        try
        {
            var scope = authentication.OpenTenant(host.ApplicationCode, host.TenantId, host.InstanceId);
            session = authentication.FindAccessSession(scope, token);
        }
        catch (Exception exception) when (exception is not OnboardingException)
        {
            throw new OnboardingException(503, "IdentityUnavailable", "The identity service could not be reached.");
        }

        if (session is null)
            return null;
        if (!session.Active)
            throw new OnboardingException(403, "account-inactive", "This account is not active.");
        if (session.Kind != "access" || session.ChangePasswordAtFirstLogin)
            throw new OnboardingException(403, "password-change-required", "A password change is required before this action.");

        return new AccessActor(session.UserId, true)
        {
            ProviderId = "eaos-identity",
            Issuer = "eaos-identity",
            Subject = session.UserId,
            TokenValidated = true,
            TokenId = IdentityTokenProtector.Hash(token)
        };
    }

    private static string? ReadBearer(HttpContext http)
    {
        var header = http.Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return null;
        var token = header["Bearer ".Length..].Trim();
        return token.Length == 0 ? null : token;
    }

    public static bool IsDevelopmentSubject(string value)
    {
        if (value.Length is < 3 or > 64)
            return false;
        foreach (var character in value)
        {
            if (!char.IsAsciiLetterOrDigit(character) && character != '-')
                return false;
        }

        return value[0] != '-';
    }
}
