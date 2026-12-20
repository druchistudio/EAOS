using Microsoft.Extensions.Configuration;

namespace EAOS.Host.PlatformFoundation;

internal sealed class IdentityTokenOptions
{
    public const string AccessMinutesKey = "IdentityTokens:AccessMinutes";
    public const string RefreshMinutesKey = "IdentityTokens:RefreshMinutes";
    public const string RecoveryMinutesKey = "IdentityTokens:RecoveryMinutes";

    public TimeSpan? AccessLifetime { get; init; }
    public TimeSpan? RefreshLifetime { get; init; }
    public TimeSpan? RecoveryLifetime { get; init; }

    public static IdentityTokenOptions From(IConfiguration configuration) => new()
    {
        AccessLifetime = Minutes(configuration, AccessMinutesKey),
        RefreshLifetime = Minutes(configuration, RefreshMinutesKey),
        RecoveryLifetime = Minutes(configuration, RecoveryMinutesKey)
    };

    public static void RequireConfigured(IConfiguration configuration)
    {
        var access = ReadMinutes(configuration, AccessMinutesKey);
        var refresh = ReadMinutes(configuration, RefreshMinutesKey);
        if (access.Error is not null)
            throw new InvalidOperationException(access.Error);
        if (refresh.Error is not null)
            throw new InvalidOperationException(refresh.Error);
        if (refresh.Minutes < access.Minutes)
            throw new InvalidOperationException($"{RefreshMinutesKey} must not be shorter than {AccessMinutesKey}.");
    }

    public void RequireSession()
    {
        if (AccessLifetime is not { } access || access <= TimeSpan.Zero || RefreshLifetime is not { } refresh || refresh <= TimeSpan.Zero)
            throw new OnboardingException(503, "token-configuration-required", "Access and refresh token lifetimes are not configured.");
    }

    public void RequireRecovery()
    {
        if (RecoveryLifetime is not { } recovery || recovery <= TimeSpan.Zero)
            throw new OnboardingException(503, "recovery-not-configured", "Password recovery lifetime is not configured.");
    }

    private static TimeSpan? Minutes(IConfiguration configuration, string key)
    {
        var minutes = configuration.GetValue<int?>(key);
        return minutes is > 0 ? TimeSpan.FromMinutes(minutes.Value) : null;
    }

    private static (int Minutes, string? Error) ReadMinutes(IConfiguration configuration, string key)
    {
        var text = configuration[key];
        if (string.IsNullOrWhiteSpace(text))
            return (0, $"{key} is missing. Set a positive whole number of minutes.");
        if (!int.TryParse(text, out var minutes) || minutes < 1)
            return (0, $"{key} must be a positive whole number of minutes.");
        return (minutes, null);
    }
}

internal interface IPasswordRecoveryDelivery
{
    bool IsConfigured { get; }

    void Send(string boundary, string userName, string token);
}

internal sealed class UnconfiguredPasswordRecovery : IPasswordRecoveryDelivery
{
    public bool IsConfigured => false;

    public void Send(string boundary, string userName, string token) =>
        throw new OnboardingException(503, "recovery-not-configured", "Password recovery delivery is not configured.");
}

internal sealed record IssuedCredential(string Status, string? AccessToken, string? RefreshToken, string? RestrictedToken);

internal sealed class IdentityAuthenticationService
{
    public const string RecoveryMessage = "If the account can be recovered, instructions will be sent.";
    private readonly TenantSqlDatabase _sql;
    private readonly IdentityBoundaryResolver _resolver;
    private readonly IdentityApplicationService _users;
    private readonly IdentityTokenOptions _tokens;
    private readonly IPasswordRecoveryDelivery _recovery;
    private readonly IdentityLockoutOptions _lockout;

    public IdentityAuthenticationService(TenantDatabaseOptions options, IdentityTokenOptions tokens, IPasswordRecoveryDelivery recovery, IdentityLockoutOptions lockout)
        : this(options, new TenantSqlDatabase(options), tokens, recovery, lockout)
    {
    }

    internal IdentityAuthenticationService(TenantDatabaseOptions options, TenantSqlDatabase sql, IdentityTokenOptions tokens, IPasswordRecoveryDelivery recovery, IdentityLockoutOptions? lockout = null)
    {
        _sql = sql;
        _resolver = new IdentityBoundaryResolver(options, sql);
        _users = new IdentityApplicationService(sql);
        _tokens = tokens;
        _recovery = recovery;
        _lockout = lockout ?? IdentityLockoutOptions.Disabled;
    }

    public IssuedCredential SignInForHost(HostResolution host, string userName, string password)
    {
        if (!string.Equals(host.Kind, "instance", StringComparison.Ordinal) || string.IsNullOrWhiteSpace(host.TenantId) || string.IsNullOrWhiteSpace(host.InstanceId))
            throw new OnboardingException(409, "instance-required", "This address is not an application instance.");
        return SignIn(_resolver.OpenTenant(host.ApplicationCode, host.TenantId, host.InstanceId), userName, password);
    }

    public IssuedCredential SignIn(IdentityBoundaryScope scope, string userName, string password)
    {
        _tokens.RequireSession();
        var account = _sql.FindIdentityUser(scope, null, userName);
        if (account is not null && IdentityLocked(scope, account.UserId))
        {
            _sql.InsertSecurityAudit(scope, account.UserId, "sign-in", "locked");
            throw new OnboardingException(403, "account-locked", "This account is temporarily locked.");
        }

        var verified = account is not null && Verify(scope, userName, password);
        if (!verified || account is null)
        {
            if (account is not null)
                RecordFailure(scope, account.UserId);
            _sql.InsertSecurityAudit(scope, account?.UserId, "sign-in", "rejected");
            throw new OnboardingException(401, "invalid-credentials", "The username or password is not valid.");
        }

        if (!account.Active)
        {
            _sql.InsertSecurityAudit(scope, account.UserId, "sign-in", "inactive");
            throw new OnboardingException(403, "account-inactive", "This account is not active.");
        }

        ClearFailures(scope, account.UserId);
        if (account.ChangePasswordAtFirstLogin)
        {
            var restricted = Issue(scope, account.UserId, "restricted", _tokens.AccessLifetime!.Value);
            _sql.InsertSecurityAudit(scope, account.UserId, "sign-in", "password-change-required");
            return new IssuedCredential("password-change-required", null, null, restricted);
        }

        var issued = IssuePair(scope, account.UserId);
        _sql.InsertSecurityAudit(scope, account.UserId, "sign-in", "accepted");
        return issued;
    }

    public IssuedCredential Refresh(IdentityBoundaryScope scope, string? refreshToken)
    {
        _tokens.RequireSession();
        var session = Find(scope, refreshToken);
        if (session is null || session.Kind != "refresh" || !session.Active || session.ChangePasswordAtFirstLogin)
            throw new OnboardingException(401, "invalid-session", "The session is not valid.");
        _sql.RevokeIdentitySession(scope, IdentityTokenProtector.Hash(refreshToken!));
        var issued = IssuePair(scope, session.UserId);
        _sql.InsertSecurityAudit(scope, session.UserId, "refresh", "accepted");
        return issued;
    }

    public void SignOut(IdentityBoundaryScope scope, string? rawToken)
    {
        var session = Find(scope, rawToken);
        if (session is null)
            return;
        _sql.RevokeIdentitySessions(scope, session.UserId);
        _sql.InsertSecurityAudit(scope, session.UserId, "sign-out", "accepted");
    }

    public IssuedCredential ChangePassword(IdentityBoundaryScope scope, string? rawToken, string currentPassword, string nextPassword)
    {
        _tokens.RequireSession();
        IdentityPasswordPolicy.Require(nextPassword);
        var session = Find(scope, rawToken);
        if (session is null || session.Kind is not ("access" or "restricted") || !session.Active)
            throw new OnboardingException(401, "invalid-session", "The session is not valid.");
        if (!_sql.ChangeIdentityPassword(scope, session.UserId, currentPassword, nextPassword))
        {
            _sql.InsertSecurityAudit(scope, session.UserId, "password-change", "rejected");
            throw new OnboardingException(401, "invalid-credentials", "The current password is not valid.");
        }

        var issued = IssuePair(scope, session.UserId);
        _sql.InsertSecurityAudit(scope, session.UserId, "password-change", "accepted");
        return issued;
    }

    public void RequestRecovery(IdentityBoundaryScope scope, string userName)
    {
        if (!_recovery.IsConfigured || _tokens.RecoveryLifetime is not { } lifetime || lifetime <= TimeSpan.Zero)
        {
            _sql.InsertSecurityAudit(scope, null, "recovery-request", "not-configured");
            return;
        }

        var account = _sql.FindIdentityUser(scope, null, userName);
        if (account is null || !account.Active)
        {
            _sql.InsertSecurityAudit(scope, account?.UserId, "recovery-request", "rejected");
            return;
        }

        var secret = IdentityTokenProtector.NewSecret();
        _sql.InsertRecoveryToken(scope, "rec-" + Guid.NewGuid().ToString("N")[..16], account.UserId, IdentityTokenProtector.Hash(secret), DateTimeOffset.UtcNow.Add(lifetime));
        _recovery.Send(scope.DatabaseName, account.UserName, secret);
        _sql.InsertSecurityAudit(scope, account.UserId, "recovery-request", "accepted");
    }

    public void CompleteRecovery(IdentityBoundaryScope scope, string userName, string token, string nextPassword)
    {
        IdentityPasswordPolicy.Require(nextPassword);
        if (string.IsNullOrWhiteSpace(token))
            throw new OnboardingException(400, "invalid-recovery", "The recovery token is not valid.");
        var userId = _sql.ConsumeRecoveryToken(scope, IdentityTokenProtector.Hash(token));
        var account = userId is null ? null : _sql.FindIdentityUser(scope, userId, null);
        if (account is null || !string.Equals(account.UserName, userName, StringComparison.OrdinalIgnoreCase))
            throw new OnboardingException(400, "invalid-recovery", "The recovery token is not valid.");
        if (!account.Active)
            throw new OnboardingException(403, "account-inactive", "This account is not active.");
        _sql.ResetIdentityPassword(scope, account.UserId, nextPassword, false);
        _sql.InsertSecurityAudit(scope, account.UserId, "password-reset", "accepted");
    }

    public IdentitySessionMatch RequireAccess(IdentityBoundaryScope scope, string? rawToken)
    {
        var session = Find(scope, rawToken) ?? throw new OnboardingException(401, "invalid-session", "The session is not valid.");
        if (!session.Active)
            throw new OnboardingException(403, "account-inactive", "This account is not active.");
        if (session.Kind != "access" || session.ChangePasswordAtFirstLogin)
            throw new OnboardingException(403, "password-change-required", "A password change is required before this action.");
        return session;
    }

    /// <summary>
    /// Looks up an opaque access session in the tenant identity boundary. Returns null when the token is missing, unknown,
    /// expired, or revoked. Does not invent claims from the raw secret — only the hashed session row is authoritative.
    /// </summary>
    public IdentitySessionMatch? FindAccessSession(IdentityBoundaryScope scope, string? rawToken) => Find(scope, rawToken);

    public void RequireAuthorized(IdentityBoundaryScope scope, string? rawToken, AuthorizationInput authorization)
    {
        RequireAccess(scope, rawToken);
        var decision = AuthorizationEvaluator.Decide(authorization with { Authenticated = true });
        if (!string.Equals(decision.Outcome, "Available", StringComparison.Ordinal))
            throw new OnboardingException(403, decision.ReasonCode, decision.Message);
    }

    public IdentityBoundaryScope OpenTenant(string applicationCode, string tenantId, string instanceId) =>
        _resolver.OpenTenant(applicationCode, tenantId, instanceId);

    public IdentitySessionMatch RequireSmpManagement(string? rawToken) => RequireAccess(OpenSmp(), rawToken);

    public IdentitySessionMatch RequireSmpAdministrator(string? rawToken)
    {
        var session = RequireSmpManagement(rawToken);
        if (!_sql.IdentityUserHasRole(OpenSmp(), session.UserId, "ADMIN"))
            throw new OnboardingException(403, "management-forbidden", "SMP administration requires the Admin role.");
        return session;
    }

    /// <summary>
    /// The approved SMP identity roles (USER, ADMIN) of an operator whose session was already verified. Other services read this
    /// through GET /smp/session and map it to their own permissions. It adds no role and no second identity store.
    /// </summary>
    public IReadOnlyList<string> SmpOperatorRoles(string userId)
    {
        var scope = OpenSmp();
        var roles = new List<string>();
        foreach (var role in new[] { "ADMIN", "USER" })
            if (_sql.IdentityUserHasRole(scope, userId, role))
                roles.Add(role);
        return roles;
    }

    public IdentityBoundaryScope OpenSmp() => _resolver.OpenSmp();

    public IdentityApplicationService Users => _users;

    private bool IdentityLocked(IdentityBoundaryScope scope, string userId)
    {
        if (!_lockout.IsConfigured)
            return false;
        var end = _sql.ReadIdentityLockout(scope, userId).LockoutEnd;
        return end is not null && end > DateTimeOffset.UtcNow;
    }

    private void RecordFailure(IdentityBoundaryScope scope, string userId)
    {
        if (!_lockout.IsConfigured)
            return;
        var failures = _sql.ReadIdentityLockout(scope, userId).Failures + 1;
        DateTimeOffset? end = null;
        if (failures >= _lockout.FailedAttemptLimit)
        {
            failures = 0;
            end = DateTimeOffset.UtcNow.Add(_lockout.Duration);
        }

        _sql.WriteIdentityLockout(scope, userId, failures, end);
    }

    private void ClearFailures(IdentityBoundaryScope scope, string userId)
    {
        if (_lockout.IsConfigured)
            _sql.WriteIdentityLockout(scope, userId, 0, null);
    }

    private IssuedCredential IssuePair(IdentityBoundaryScope scope, string userId)
    {
        var access = Issue(scope, userId, "access", _tokens.AccessLifetime!.Value);
        var refresh = Issue(scope, userId, "refresh", _tokens.RefreshLifetime!.Value);
        return new IssuedCredential("authenticated", access, refresh, null);
    }

    private string Issue(IdentityBoundaryScope scope, string userId, string kind, TimeSpan lifetime)
    {
        var secret = IdentityTokenProtector.NewSecret();
        if (!_sql.InsertIdentitySession(scope, "ses-" + Guid.NewGuid().ToString("N")[..16], userId, IdentityTokenProtector.Hash(secret), kind, DateTimeOffset.UtcNow.Add(lifetime)))
            throw new OnboardingException(409, "identity-boundary", "The session could not be issued in this identity boundary.");
        return secret;
    }

    private IdentitySessionMatch? Find(IdentityBoundaryScope scope, string? rawToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
            return null;
        return _sql.FindIdentitySession(scope, IdentityTokenProtector.Hash(rawToken));
    }

    private bool Verify(IdentityBoundaryScope scope, string userName, string password) =>
        scope.IsSmp
            ? _users.VerifySmpPassword(scope, userName, password)
            : _users.VerifyTenantPassword(scope, userName, password);
}
