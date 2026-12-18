using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

internal sealed partial class TenantSqlDatabase
{
    internal IdentityUserAccount? FindIdentityUser(IdentityBoundaryScope scope, string? userId, string? userName)
    {
        using var connection = OpenDatabase(scope.DatabaseName);
        return ReadAccount(connection, null, scope, userId, userName);
    }

    internal bool IdentityUsernameExists(IdentityBoundaryScope scope, string userName) =>
        FindIdentityUser(scope, null, userName) is not null;

    internal IReadOnlyList<IdentityUserAccount> ListIdentityUsers(IdentityBoundaryScope scope)
    {
        using var connection = OpenDatabase(scope.DatabaseName);
        var boundary = scope.IsSmp ? "1 = 1" : "TenantId = @tenantId AND InstanceId = @instanceId";
        using var command = Command(connection, null, $"""
            SELECT Id, UserName, Email, PhoneNumber, IsActive, ChangePasswordAtFirstLogin
            FROM {TenantDatabaseNames.Bracket(scope.Schema)}.[AspNetUsers]
            WHERE {boundary}
            ORDER BY NormalizedUserName
            """);
        command.Parameters.Add(new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value));
        command.Parameters.Add(new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
        using var reader = command.ExecuteReader();
        var users = new List<IdentityUserAccount>();
        while (reader.Read())
        {
            users.Add(new IdentityUserAccount(
                reader.GetString(0),
                reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.GetBoolean(4),
                reader.GetBoolean(5),
                scope.ApplicationCode,
                scope.TenantId,
                scope.InstanceId));
        }

        return users;
    }

    internal bool IdentityPasswordStoredAsPlaintext(IdentityBoundaryScope scope, string userId, string password)
    {
        using var connection = OpenDatabase(scope.DatabaseName);
        using var command = Command(connection, null, $"""
            SELECT CASE WHEN PasswordHash = @password THEN 1 ELSE 0 END
            FROM {TenantDatabaseNames.Bracket(scope.Schema)}.[AspNetUsers]
            WHERE {BoundaryWhere(scope, byId: true)}
            """);
        BindLookup(command, scope, userId, null);
        command.Parameters.Add(new SqlParameter("@password", password));
        return (int)command.ExecuteScalar()! == 1;
    }

    internal bool EnsureDevelopmentAdministrator(IdentityBoundaryScope scope, string userName, string password, string? email, string? phoneNumber)
    {
        IdentityPasswordPolicy.Require(password);
        var existing = FindIdentityUser(scope, null, userName);
        if (existing is not null)
        {
            AssignIdentityRole(scope.DatabaseName, scope.Schema, existing.UserId, "USER");
            AssignIdentityRole(scope.DatabaseName, scope.Schema, existing.UserId, "ADMIN");
            return false;
        }

        var created = InsertIdentityUser(scope, userName, password, email, phoneNumber, null);
        if (SetFlag(scope, created.UserId, "ChangePasswordAtFirstLogin", true) != 1)
            throw new OnboardingException(500, "identity-boundary", "The administrator could not be marked for a first-login password change.");
        AssignIdentityRole(scope.DatabaseName, scope.Schema, created.UserId, "ADMIN");
        return true;
    }

    /// <summary>
    /// Ensures the initial application administrator in a tenant identity boundary.
    /// Username is always <c>Admin</c> for new accounts. An existing account with the registered email is reused without renaming.
    /// Passwords of existing accounts are never reset.
    /// </summary>
    internal IdentityAdministratorEnsureResult EnsureInitialTenantAdministrator(
        IdentityBoundaryScope scope,
        string email,
        string? phoneNumber,
        string? password)
    {
        if (scope.IsSmp)
            throw new OnboardingException(500, "identity-boundary", "Initial application administrators belong to a tenant identity boundary.");
        var emailValue = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        if (emailValue is null)
            throw new OnboardingException(400, "invalid-identity", "The registered administrator email is required.");

        var byUserName = FindIdentityUser(scope, null, ApplicationAdministratorIdentity.UserName);
        if (byUserName is not null)
        {
            AssignIdentityRole(scope.DatabaseName, scope.Schema, byUserName.UserId, "USER");
            AssignIdentityRole(scope.DatabaseName, scope.Schema, byUserName.UserId, "ADMIN");
            return new IdentityAdministratorEnsureResult(byUserName, Created: false, ReusedExisting: true);
        }

        var byEmail = FindIdentityUserByEmail(scope, emailValue);
        if (byEmail is not null)
        {
            AssignIdentityRole(scope.DatabaseName, scope.Schema, byEmail.UserId, "USER");
            AssignIdentityRole(scope.DatabaseName, scope.Schema, byEmail.UserId, "ADMIN");
            return new IdentityAdministratorEnsureResult(byEmail, Created: false, ReusedExisting: true);
        }

        if (string.IsNullOrWhiteSpace(password))
            return new IdentityAdministratorEnsureResult(null, Created: false, ReusedExisting: false);

        IdentityPasswordPolicy.Require(password);
        var created = InsertIdentityUser(scope, ApplicationAdministratorIdentity.UserName, password, emailValue, phoneNumber, null);
        if (SetFlag(scope, created.UserId, "ChangePasswordAtFirstLogin", true) != 1)
            throw new OnboardingException(500, "identity-boundary", "The administrator could not be marked for a first-login password change.");
        AssignIdentityRole(scope.DatabaseName, scope.Schema, created.UserId, "ADMIN");
        return new IdentityAdministratorEnsureResult(created, Created: true, ReusedExisting: false);
    }

    internal IdentityUserAccount? FindIdentityUserByEmail(IdentityBoundaryScope scope, string email)
    {
        var normalized = Normalize(email);
        if (normalized is null)
            return null;
        foreach (var account in ListIdentityUsers(scope))
        {
            if (string.Equals(Normalize(account.Email), normalized, StringComparison.Ordinal))
                return account;
        }

        return null;
    }

    internal IdentityUserAccount InsertIdentityUser(IdentityBoundaryScope scope, string userName, string password, string? email, string? phoneNumber, string? userId)
    {
        if (string.IsNullOrWhiteSpace(userName))
            throw new OnboardingException(400, "invalid-identity", "A username and password are required.");
        IdentityPasswordPolicy.Require(password);
        var id = string.IsNullOrWhiteSpace(userId) ? "user-" + Guid.NewGuid().ToString("N")[..16] : userId.Trim();
        if (!id.StartsWith("user-", StringComparison.Ordinal) || id.Length is < 8 or > 64)
            throw new OnboardingException(400, "invalid-identity", "The identity user id is not valid.");
        var hasher = new PasswordHasher<IdentityUser>();
        var hash = hasher.HashPassword(new IdentityUser { Id = id, UserName = userName.Trim() }, password);
        using var connection = OpenDatabase(scope.DatabaseName);
        var quoted = TenantDatabaseNames.Bracket(scope.Schema);
        var boundary = !scope.IsSmp;
        Execute(connection, null, boundary
            ? $"""
                INSERT INTO {quoted}.[AspNetUsers]
                    (Id, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp,
                     PhoneNumber, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount, TenantId, InstanceId,
                     ChangePasswordAtFirstLogin, IsActive)
                VALUES
                    (@id, @userName, @normalized, @email, @normalizedEmail, 0, @hash, @stamp, @concurrency,
                     @phone, 0, 0, 0, 0, @tenantId, @instanceId, 0, 1)
                """
            : $"""
                INSERT INTO {quoted}.[AspNetUsers]
                    (Id, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp,
                     PhoneNumber, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount,
                     ChangePasswordAtFirstLogin, IsActive)
                VALUES
                    (@id, @userName, @normalized, @email, @normalizedEmail, 0, @hash, @stamp, @concurrency,
                     @phone, 0, 0, 0, 0, 0, 1)
                """,
            UserParameters(scope, id, userName, email, phoneNumber, hash));
        AssignBaselineUserRole(scope.DatabaseName, scope.Schema, id);
        return FindIdentityUser(scope, id, null)
            ?? throw new OnboardingException(500, "identity-boundary", "The identity user could not be read from this boundary.");
    }

    internal IdentityUserAccount UpdateIdentityProfile(IdentityBoundaryScope scope, string userId, string? email, string? phoneNumber)
    {
        using var connection = OpenDatabase(scope.DatabaseName);
        var count = ExecuteCount(connection, null, $"""
            UPDATE {TenantDatabaseNames.Bracket(scope.Schema)}.[AspNetUsers]
            SET Email = @email, NormalizedEmail = @normalizedEmail, PhoneNumber = @phone
            WHERE {BoundaryWhere(scope, byId: true)}
            """,
            new SqlParameter("@email", Db(email)),
            new SqlParameter("@normalizedEmail", Db(Normalize(email))),
            new SqlParameter("@phone", Db(phoneNumber)),
            new SqlParameter("@id", userId),
            new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value),
            new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
        if (count != 1)
            throw new OnboardingException(404, "identity-not-found", "The user was not found in this identity boundary.");
        return FindIdentityUser(scope, userId, null)!;
    }

    internal IdentityUserAccount SetIdentityActive(IdentityBoundaryScope scope, string userId, bool active)
    {
        var count = SetFlag(scope, userId, "IsActive", active);
        if (count != 1)
            throw new OnboardingException(404, "identity-not-found", "The user was not found in this identity boundary.");
        return FindIdentityUser(scope, userId, null)!;
    }

    internal void SetIdentityPasswordChangeRequired(IdentityBoundaryScope scope, string userId, bool required)
    {
        if (SetFlag(scope, userId, "ChangePasswordAtFirstLogin", required) != 1)
            throw new OnboardingException(404, "identity-not-found", "The user was not found in this identity boundary.");
    }

    internal bool ChangeIdentityPassword(IdentityBoundaryScope scope, string userId, string currentPassword, string nextPassword)
    {
        if (string.IsNullOrWhiteSpace(currentPassword) || string.IsNullOrWhiteSpace(nextPassword))
            return false;
        using var connection = OpenDatabase(scope.DatabaseName);
        using var transaction = connection.BeginTransaction();
        var credential = ReadCredential(connection, transaction, scope, userId);
        if (credential is null || !PasswordMatches(credential, currentPassword))
        {
            transaction.Rollback();
            return false;
        }

        try
        {
            IdentityPasswordPolicy.Require(nextPassword);
        }
        catch
        {
            transaction.Rollback();
            throw;
        }

        var next = new PasswordHasher<IdentityUser>().HashPassword(new IdentityUser { Id = credential.Id, UserName = credential.UserName }, nextPassword);
        var count = ExecuteCount(connection, transaction, $"""
            UPDATE {TenantDatabaseNames.Bracket(scope.Schema)}.[AspNetUsers]
            SET PasswordHash = @hash, ChangePasswordAtFirstLogin = 0, SecurityStamp = @stamp
            WHERE {BoundaryWhere(scope, byId: true)} AND PasswordHash = @previous
            """,
            new SqlParameter("@hash", next),
            new SqlParameter("@stamp", Guid.NewGuid().ToString("N")),
            new SqlParameter("@previous", credential.Hash),
            new SqlParameter("@id", userId),
            new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value),
            new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
        if (count != 1)
        {
            transaction.Rollback();
            return false;
        }

        RevokeSessions(connection, transaction, scope, userId);
        transaction.Commit();
        return true;
    }

    internal void ResetIdentityPassword(IdentityBoundaryScope scope, string userId, string nextPassword, bool changePasswordAtFirstLogin)
    {
        IdentityPasswordPolicy.Require(nextPassword);
        using var connection = OpenDatabase(scope.DatabaseName);
        using var transaction = connection.BeginTransaction();
        var credential = ReadCredential(connection, transaction, scope, userId)
            ?? throw new OnboardingException(404, "identity-not-found", "The user was not found in this identity boundary.");
        var next = new PasswordHasher<IdentityUser>().HashPassword(new IdentityUser { Id = credential.Id, UserName = credential.UserName }, nextPassword);
        var count = ExecuteCount(connection, transaction, $"""
            UPDATE {TenantDatabaseNames.Bracket(scope.Schema)}.[AspNetUsers]
            SET PasswordHash = @hash, ChangePasswordAtFirstLogin = @required, SecurityStamp = @stamp
            WHERE {BoundaryWhere(scope, byId: true)}
            """,
            new SqlParameter("@hash", next),
            new SqlParameter("@required", changePasswordAtFirstLogin),
            new SqlParameter("@stamp", Guid.NewGuid().ToString("N")),
            new SqlParameter("@id", userId),
            new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value),
            new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
        if (count != 1)
        {
            transaction.Rollback();
            throw new OnboardingException(404, "identity-not-found", "The user was not found in this identity boundary.");
        }

        RevokeSessions(connection, transaction, scope, userId);
        transaction.Commit();
    }

    private IdentityUserAccount? ReadAccount(SqlConnection connection, SqlTransaction? transaction, IdentityBoundaryScope scope, string? userId, string? userName)
    {
        using var command = Command(connection, transaction, $"""
            SELECT Id, UserName, Email, PhoneNumber, IsActive, ChangePasswordAtFirstLogin
            FROM {TenantDatabaseNames.Bracket(scope.Schema)}.[AspNetUsers]
            WHERE {BoundaryWhere(scope, userId is not null)}
            """);
        BindLookup(command, scope, userId, userName);
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;
        return new IdentityUserAccount(
            reader.GetString(0),
            reader.GetString(1),
            reader.IsDBNull(2) ? null : reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetString(3),
            reader.GetBoolean(4),
            reader.GetBoolean(5),
            scope.ApplicationCode,
            scope.TenantId,
            scope.InstanceId);
    }

    private int SetFlag(IdentityBoundaryScope scope, string userId, string column, bool value)
    {
        if (column is not ("IsActive" or "ChangePasswordAtFirstLogin"))
            throw new OnboardingException(500, "identity-boundary", "The identity field is not valid.");
        using var connection = OpenDatabase(scope.DatabaseName);
        return ExecuteCount(connection, null, $"""
            UPDATE {TenantDatabaseNames.Bracket(scope.Schema)}.[AspNetUsers]
            SET {column} = @value
            WHERE {BoundaryWhere(scope, byId: true)}
            """,
            new SqlParameter("@value", value),
            new SqlParameter("@id", userId),
            new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value),
            new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
    }

    private CredentialRow? ReadCredential(SqlConnection connection, SqlTransaction transaction, IdentityBoundaryScope scope, string userId)
    {
        using var command = Command(connection, transaction, $"""
            SELECT Id, UserName, PasswordHash
            FROM {TenantDatabaseNames.Bracket(scope.Schema)}.[AspNetUsers] WITH (UPDLOCK, ROWLOCK)
            WHERE {BoundaryWhere(scope, byId: true)}
            """);
        BindLookup(command, scope, userId, null);
        using var reader = command.ExecuteReader();
        if (!reader.Read() || reader.IsDBNull(2))
            return null;
        return new CredentialRow(reader.GetString(0), reader.GetString(1), reader.GetString(2));
    }

    private static bool PasswordMatches(CredentialRow credential, string password)
    {
        var result = new PasswordHasher<IdentityUser>().VerifyHashedPassword(
            new IdentityUser { Id = credential.Id, UserName = credential.UserName },
            credential.Hash,
            password);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }

    private static string BoundaryWhere(IdentityBoundaryScope scope, bool byId)
    {
        var match = byId ? "Id = @id" : "NormalizedUserName = @normalized";
        return scope.IsSmp ? match : match + " AND TenantId = @tenantId AND InstanceId = @instanceId";
    }

    private static void BindLookup(SqlCommand command, IdentityBoundaryScope scope, string? userId, string? userName)
    {
        command.Parameters.Add(new SqlParameter("@id", (object?)userId ?? DBNull.Value));
        command.Parameters.Add(new SqlParameter("@normalized", (object?)Normalize(userName) ?? DBNull.Value));
        command.Parameters.Add(new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value));
        command.Parameters.Add(new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
    }

    private static SqlParameter[] UserParameters(IdentityBoundaryScope scope, string id, string userName, string? email, string? phoneNumber, string hash) =>
    [
        new SqlParameter("@id", id),
        new SqlParameter("@userName", userName.Trim()),
        new SqlParameter("@normalized", Normalize(userName)!),
        new SqlParameter("@email", Db(email)),
        new SqlParameter("@normalizedEmail", Db(Normalize(email))),
        new SqlParameter("@hash", hash),
        new SqlParameter("@stamp", Guid.NewGuid().ToString("N")),
        new SqlParameter("@concurrency", Guid.NewGuid().ToString("N")),
        new SqlParameter("@phone", Db(phoneNumber)),
        new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value),
        new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value)
    ];

    private int ExecuteCount(SqlConnection connection, SqlTransaction? transaction, string sql, params SqlParameter[] parameters)
    {
        using var command = Command(connection, transaction, sql);
        foreach (var parameter in parameters)
            command.Parameters.Add(parameter);
        return command.ExecuteNonQuery();
    }

    private static object Db(string? value) => string.IsNullOrWhiteSpace(value) ? DBNull.Value : value.Trim();

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

    private sealed record CredentialRow(string Id, string UserName, string Hash);
}
