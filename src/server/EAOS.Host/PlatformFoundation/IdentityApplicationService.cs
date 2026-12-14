using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Owner-approved password policy. All four character categories are mandatory.
/// </summary>
internal static class IdentityPasswordPolicy
{
    public const string Requirement = "Use at least 6 characters with an uppercase letter, a lowercase letter, a number, and a special character.";

    public static void Require(string? password)
    {
        if (!Accepts(password))
            throw new OnboardingException(400, "invalid-password", Requirement);
    }

    public static bool Accepts(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 6)
            return false;
        var upper = false;
        var lower = false;
        var digit = false;
        var special = false;
        foreach (var character in password)
        {
            if (character is >= 'A' and <= 'Z') upper = true;
            else if (character is >= 'a' and <= 'z') lower = true;
            else if (character is >= '0' and <= '9') digit = true;
            else special = true;
        }

        return upper && lower && digit && special;
    }
}

internal sealed class IdentityBoundaryScope
{
    private IdentityBoundaryScope(bool isSmp, string applicationCode, string? tenantId, string? instanceId, string databaseName, string schema)
    {
        IsSmp = isSmp;
        ApplicationCode = applicationCode;
        TenantId = tenantId;
        InstanceId = instanceId;
        DatabaseName = databaseName;
        Schema = schema;
    }

    public bool IsSmp { get; }
    public string ApplicationCode { get; }
    public string? TenantId { get; }
    public string? InstanceId { get; }
    public string DatabaseName { get; }
    public string Schema { get; }

    public static IdentityBoundaryScope Tenant(string databaseName, string applicationCode, string tenantId, string instanceId) =>
        new(false, applicationCode, tenantId, instanceId, databaseName, TenantSqlDatabase.TenantIdentitySchema);

    public static IdentityBoundaryScope Smp(string databaseName) =>
        new(true, "smp", null, null, databaseName, TenantSqlDatabase.SmpIdentitySchema);
}

internal sealed record IdentityAdministrator(bool Authenticated, IReadOnlyCollection<string> Permissions);

internal sealed record IdentityUserAccount(
    string UserId,
    string UserName,
    string? Email,
    string? PhoneNumber,
    bool Active,
    bool ChangePasswordAtFirstLogin,
    string ApplicationCode,
    string? TenantId,
    string? InstanceId);

internal sealed class IdentityBoundaryResolver
{
    private readonly TenantDatabaseOptions _options;
    private readonly TenantSqlDatabase _sql;

    public IdentityBoundaryResolver(TenantDatabaseOptions options)
        : this(options, new TenantSqlDatabase(options))
    {
    }

    internal IdentityBoundaryResolver(TenantDatabaseOptions options, TenantSqlDatabase sql)
    {
        _options = options;
        _sql = sql;
    }

    public IdentityBoundaryScope OpenTenant(string? applicationCode, string? tenantId, string? instanceId)
    {
        if (string.IsNullOrWhiteSpace(applicationCode) || string.IsNullOrWhiteSpace(tenantId) || string.IsNullOrWhiteSpace(instanceId))
            throw Closed();
        if (applicationCode is not ("commerce" or "academy"))
            throw new OnboardingException(403, "identity-boundary", "Tenant identity cannot be opened for this application.");
        string database;
        try
        {
            database = TenantDatabaseNames.Create(_options.NamePrefix, applicationCode, tenantId, instanceId);
        }
        catch (OnboardingException)
        {
            throw Closed();
        }

        if (!_sql.Exists(database) || !_sql.ObjectExists(database, TenantSqlDatabase.TenantIdentitySchema, "AspNetUsers"))
            throw Closed();
        return IdentityBoundaryScope.Tenant(database, applicationCode, tenantId, instanceId);
    }

    public IdentityBoundaryScope OpenSmp()
    {
        var database = string.IsNullOrWhiteSpace(_options.SmpIdentityDatabase) ? "SaaSManagementDB" : _options.SmpIdentityDatabase;
        if (!TenantSqlDatabase.IsSmpIdentityDatabaseName(database))
            throw new OnboardingException(403, "identity-boundary", "SMP identity cannot be opened for a tenant application.");
        if (!_sql.Exists(database) || !_sql.ObjectExists(database, TenantSqlDatabase.SmpIdentitySchema, "AspNetUsers"))
            throw Closed();
        return IdentityBoundaryScope.Smp(database);
    }

    private static OnboardingException Closed() =>
        new(409, "identity-boundary", "The identity boundary could not be resolved.");
}

internal sealed class IdentityApplicationService
{
    public const string MembershipAdministration = "access.membership.manage";
    private readonly TenantSqlDatabase _sql;

    public IdentityApplicationService(TenantDatabaseOptions options)
        : this(new TenantSqlDatabase(options))
    {
    }

    internal IdentityApplicationService(TenantSqlDatabase sql)
    {
        if (!PermissionCatalogue.Ids.Contains(MembershipAdministration))
            throw new InvalidOperationException("The membership administration permission is not in the catalogue.");
        _sql = sql;
    }

    public IdentityUserAccount CreateTenantUser(IdentityBoundaryScope scope, IdentityAdministrator administrator, string userName, string password, string? email, string? phoneNumber, string? userId = null)
    {
        RequireTenant(scope);
        RequireAdministrator(administrator);
        return Create(scope, userName, password, email, phoneNumber, userId);
    }

    public IdentityUserAccount CreateSmpUser(IdentityBoundaryScope scope, IdentityAdministrator administrator, string userName, string password, string? email, string? phoneNumber, string? userId = null)
    {
        RequireSmp(scope);
        RequireAdministrator(administrator);
        return Create(scope, userName, password, email, phoneNumber, userId);
    }

    public IdentityUserAccount? FindTenantUserById(IdentityBoundaryScope scope, string userId)
    {
        RequireTenant(scope);
        return _sql.FindIdentityUser(scope, userId, null);
    }

    public IdentityUserAccount? FindTenantUserByName(IdentityBoundaryScope scope, string userName)
    {
        RequireTenant(scope);
        return _sql.FindIdentityUser(scope, null, userName);
    }

    public IdentityUserAccount? FindSmpUserByName(IdentityBoundaryScope scope, string userName)
    {
        RequireSmp(scope);
        return _sql.FindIdentityUser(scope, null, userName);
    }

    public bool TenantUsernameAvailable(IdentityBoundaryScope scope, string userName)
    {
        RequireTenant(scope);
        return !_sql.IdentityUsernameExists(scope, userName);
    }

    public IdentityUserAccount UpdateTenantProfile(IdentityBoundaryScope scope, IdentityAdministrator administrator, string userId, string? email, string? phoneNumber)
    {
        RequireTenant(scope);
        RequireAdministrator(administrator);
        return _sql.UpdateIdentityProfile(scope, userId, email, phoneNumber);
    }

    public IdentityUserAccount SetTenantActive(IdentityBoundaryScope scope, IdentityAdministrator administrator, string userId, bool active)
    {
        RequireTenant(scope);
        RequireAdministrator(administrator);
        var account = _sql.SetIdentityActive(scope, userId, active);
        if (!active)
            _sql.RevokeIdentitySessions(scope, userId);
        return account;
    }

    public bool VerifyTenantPassword(IdentityBoundaryScope scope, string userName, string password)
    {
        RequireTenant(scope);
        return _sql.VerifyIdentityPassword(scope.DatabaseName, scope.Schema, scope.TenantId, scope.InstanceId, userName, password);
    }

    public bool VerifySmpPassword(IdentityBoundaryScope scope, string userName, string password)
    {
        RequireSmp(scope);
        return _sql.VerifyIdentityPassword(scope.DatabaseName, scope.Schema, null, null, userName, password);
    }

    public bool ChangeTenantPassword(IdentityBoundaryScope scope, string userId, string currentPassword, string nextPassword)
    {
        RequireTenant(scope);
        IdentityPasswordPolicy.Require(nextPassword);
        return _sql.ChangeIdentityPassword(scope, userId, currentPassword, nextPassword);
    }

    public void ResetTenantPassword(IdentityBoundaryScope scope, IdentityAdministrator administrator, string userId, string nextPassword, bool changePasswordAtFirstLogin)
    {
        RequireTenant(scope);
        RequireAdministrator(administrator);
        IdentityPasswordPolicy.Require(nextPassword);
        _sql.ResetIdentityPassword(scope, userId, nextPassword, changePasswordAtFirstLogin);
    }

    public void SetTenantPasswordChangeRequired(IdentityBoundaryScope scope, IdentityAdministrator administrator, string userId, bool required)
    {
        RequireTenant(scope);
        RequireAdministrator(administrator);
        _sql.SetIdentityPasswordChangeRequired(scope, userId, required);
    }

    public IReadOnlyList<IdentityUserAccount> ListTenantUsers(IdentityBoundaryScope scope, IdentityAdministrator administrator)
    {
        RequireTenant(scope);
        RequireAdministrator(administrator);
        return _sql.ListIdentityUsers(scope);
    }

    public bool TenantPasswordChangeRequired(IdentityBoundaryScope scope, string userId)
    {
        RequireTenant(scope);
        return _sql.FindIdentityUser(scope, userId, null)?.ChangePasswordAtFirstLogin
            ?? throw new OnboardingException(404, "identity-not-found", "The user was not found in this identity boundary.");
    }

    private IdentityUserAccount Create(IdentityBoundaryScope scope, string userName, string password, string? email, string? phoneNumber, string? userId)
    {
        IdentityPasswordPolicy.Require(password);
        try
        {
            return _sql.InsertIdentityUser(scope, userName, password, email, phoneNumber, userId);
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            throw new OnboardingException(409, "username-taken", "That username is already in use.");
        }
    }

    private static void RequireTenant(IdentityBoundaryScope scope)
    {
        if (scope.IsSmp)
            throw new OnboardingException(403, "identity-boundary", "A tenant identity operation cannot use the SMP identity boundary.");
    }

    private static void RequireSmp(IdentityBoundaryScope scope)
    {
        if (!scope.IsSmp)
            throw new OnboardingException(403, "identity-boundary", "An SMP identity operation cannot use a tenant identity boundary.");
    }

    private static void RequireAdministrator(IdentityAdministrator administrator)
    {
        var decision = AuthorizationEvaluator.Decide(new AuthorizationInput
        {
            Authenticated = administrator.Authenticated,
            Permission = MembershipAdministration,
            Permissions = administrator.Permissions,
            MembershipStatus = "Active"
        });
        if (decision.Outcome != "Available")
            throw new OnboardingException(403, decision.ReasonCode, decision.Message);
    }
}
