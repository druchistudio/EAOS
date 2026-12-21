using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

internal sealed record IdentitySessionMatch(string UserId, string Kind, bool Active, bool ChangePasswordAtFirstLogin);

internal static class IdentityTokenProtector
{
    public static string NewSecret()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public static string Hash(string secret) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));
}

internal sealed partial class TenantSqlDatabase
{
    internal const string IdentitySessionMigrationId = "20261209223000_IdentitySessions";

    internal void EnsureIdentitySecurity(string databaseName, string schemaName, bool recordHistory)
    {
        RequireSchema(schemaName);
        using var connection = OpenDatabase(databaseName);
        EnsureIdentitySecurity(connection, databaseName, schemaName, recordHistory);
    }

    private void EnsureIdentitySecurity(SqlConnection connection, string databaseName, string schemaName, bool recordHistory)
    {
        RequireSchema(schemaName);
        Execute(connection, null, SecurityTables(schemaName));
        if (!recordHistory || IdentityMigrationSucceeded(databaseName, IdentitySessionMigrationId))
            return;
        using var transaction = connection.BeginTransaction();
        try
        {
            if (ReadHistory(connection, transaction, IdentitySessionMigrationId) is null)
            {
                WriteHistory(
                    connection,
                    transaction,
                    new TenantMigration(IdentitySessionMigrationId, IdentityPluginId, "1.0.0", schemaName, "1.0.0", ""),
                    false,
                    Succeeded,
                    DateTimeOffset.UtcNow,
                    DateTimeOffset.UtcNow,
                    null,
                    NextExecutionOrder(connection, transaction));
            }

            transaction.Commit();
        }
        catch (Exception exception) when (exception is not OnboardingException)
        {
            try { transaction.Rollback(); } catch (InvalidOperationException) { }
            throw new OnboardingException(500, "migration-failed", "The identity session migration failed and was not marked successful.");
        }
    }

    internal void AssignBaselineUserRole(string databaseName, string schemaName, string userId) =>
        AssignIdentityRole(databaseName, schemaName, userId, "USER");

    internal void AssignIdentityRole(string databaseName, string schemaName, string userId, string normalizedName)
    {
        RequireSchema(schemaName);
        if (normalizedName is not ("USER" or "ADMIN"))
            throw new OnboardingException(400, "invalid-identity", "The role is not one of the approved identity roles.");
        using var connection = OpenDatabase(databaseName);
        var quoted = Bracket(schemaName);
        Execute(connection, null, $"""
            INSERT INTO {quoted}.[AspNetUserRoles] (UserId, RoleId)
            SELECT @id, roles.Id
            FROM {quoted}.[AspNetRoles] roles
            WHERE roles.NormalizedName = @role
              AND NOT EXISTS (
                SELECT 1 FROM {quoted}.[AspNetUserRoles] existing
                WHERE existing.UserId = @id AND existing.RoleId = roles.Id)
            """,
            new SqlParameter("@id", userId),
            new SqlParameter("@role", normalizedName));
    }

    internal IReadOnlyList<string> IdentityUserRoleNames(IdentityBoundaryScope scope, string userName)
    {
        using var connection = OpenDatabase(scope.DatabaseName);
        var quoted = Bracket(scope.Schema);
        var boundary = scope.IsSmp ? "1 = 1" : "users.TenantId = @tenantId AND users.InstanceId = @instanceId";
        using var command = Command(connection, null, $"""
            SELECT roles.Name
            FROM {quoted}.[AspNetUserRoles] membership
            INNER JOIN {quoted}.[AspNetRoles] roles ON roles.Id = membership.RoleId
            INNER JOIN {quoted}.[AspNetUsers] users ON users.Id = membership.UserId
            WHERE users.NormalizedUserName = @normalized AND {boundary}
            ORDER BY roles.Name
            """);
        command.Parameters.Add(new SqlParameter("@normalized", userName.Trim().ToUpperInvariant()));
        command.Parameters.Add(new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value));
        command.Parameters.Add(new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
        using var reader = command.ExecuteReader();
        var names = new List<string>();
        while (reader.Read())
            names.Add(reader.GetString(0));
        return names;
    }

    internal bool IdentityUserHasRole(IdentityBoundaryScope scope, string userId, string normalizedRole)
    {
        if (normalizedRole is not ("USER" or "ADMIN"))
            throw new OnboardingException(400, "invalid-identity", "The role is not one of the approved identity roles.");
        using var connection = OpenDatabase(scope.DatabaseName);
        var quoted = Bracket(scope.Schema);
        var boundary = scope.IsSmp ? "users.IsActive = 1" : "users.IsActive = 1 AND users.TenantId = @tenantId AND users.InstanceId = @instanceId";
        using var command = Command(connection, null, $"""
            SELECT CASE WHEN EXISTS (
                SELECT 1
                FROM {quoted}.[AspNetUserRoles] membership
                INNER JOIN {quoted}.[AspNetRoles] roles ON roles.Id = membership.RoleId
                INNER JOIN {quoted}.[AspNetUsers] users ON users.Id = membership.UserId
                WHERE users.Id = @id AND roles.NormalizedName = @role AND {boundary}
            ) THEN 1 ELSE 0 END
            """);
        command.Parameters.Add(new SqlParameter("@id", userId));
        command.Parameters.Add(new SqlParameter("@role", normalizedRole));
        command.Parameters.Add(new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value));
        command.Parameters.Add(new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
        return (int)command.ExecuteScalar()! == 1;
    }

    internal string IdentityPasswordFingerprint(IdentityBoundaryScope scope, string userName)
    {
        using var connection = OpenDatabase(scope.DatabaseName);
        var boundary = scope.IsSmp ? "NormalizedUserName = @normalized" : "NormalizedUserName = @normalized AND TenantId = @tenantId AND InstanceId = @instanceId";
        using var command = Command(connection, null, $"""
            SELECT PasswordHash
            FROM {Bracket(scope.Schema)}.[AspNetUsers]
            WHERE {boundary}
            """);
        command.Parameters.Add(new SqlParameter("@normalized", userName.Trim().ToUpperInvariant()));
        command.Parameters.Add(new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value));
        command.Parameters.Add(new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
        var hash = command.ExecuteScalar() as string;
        return string.IsNullOrEmpty(hash) ? "" : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(hash)));
    }

    internal IReadOnlyList<string> IdentityRoleNames(string databaseName, string schemaName)
    {
        RequireSchema(schemaName);
        using var connection = OpenDatabase(databaseName);
        using var command = Command(connection, null, $"SELECT Name FROM {Bracket(schemaName)}.[AspNetRoles] ORDER BY Name");
        using var reader = command.ExecuteReader();
        var names = new List<string>();
        while (reader.Read())
            names.Add(reader.GetString(0));
        return names;
    }

    internal bool InsertIdentitySession(IdentityBoundaryScope scope, string sessionId, string userId, string tokenHash, string kind, DateTimeOffset expiresAt)
    {
        using var connection = OpenDatabase(scope.DatabaseName);
        var quoted = Bracket(scope.Schema);
        var boundary = scope.IsSmp ? "u.Id = @userId" : "u.Id = @userId AND u.TenantId = @tenantId AND u.InstanceId = @instanceId";
        var count = ExecuteCount(connection, null, $"""
            INSERT INTO {quoted}.[AuthenticationSession]
                (Id, UserId, TokenHash, Kind, ExpiresAt, Revoked, SecurityStamp, TenantId, InstanceId)
            SELECT @id, u.Id, @hash, @kind, @expires, 0, u.SecurityStamp, @tenantId, @instanceId
            FROM {quoted}.[AspNetUsers] u
            WHERE {boundary}
            """,
            new SqlParameter("@id", sessionId),
            new SqlParameter("@userId", userId),
            new SqlParameter("@hash", tokenHash),
            new SqlParameter("@kind", kind),
            new SqlParameter("@expires", expiresAt),
            new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value),
            new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
        return count == 1;
    }

    internal IdentitySessionMatch? FindIdentitySession(IdentityBoundaryScope scope, string tokenHash)
    {
        using var connection = OpenDatabase(scope.DatabaseName);
        var quoted = Bracket(scope.Schema);
        var boundary = scope.IsSmp
            ? "s.UserId = u.Id"
            : "s.UserId = u.Id AND s.TenantId = @tenantId AND s.InstanceId = @instanceId AND u.TenantId = @tenantId AND u.InstanceId = @instanceId";
        using var command = Command(connection, null, $"""
            SELECT s.UserId, s.Kind, s.ExpiresAt, s.Revoked, s.SecurityStamp, u.SecurityStamp, u.IsActive, u.ChangePasswordAtFirstLogin
            FROM {quoted}.[AuthenticationSession] s
            INNER JOIN {quoted}.[AspNetUsers] u ON {boundary}
            WHERE s.TokenHash = @hash
            """);
        command.Parameters.Add(new SqlParameter("@hash", tokenHash));
        command.Parameters.Add(new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value));
        command.Parameters.Add(new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
        using var reader = command.ExecuteReader();
        if (!reader.Read() || reader.GetBoolean(3) || reader.GetFieldValue<DateTimeOffset>(2) <= DateTimeOffset.UtcNow)
            return null;
        var sessionStamp = reader.IsDBNull(4) ? "" : reader.GetString(4);
        var userStamp = reader.IsDBNull(5) ? "" : reader.GetString(5);
        if (sessionStamp.Length == 0 || !string.Equals(sessionStamp, userStamp, StringComparison.Ordinal))
            return null;
        return new IdentitySessionMatch(reader.GetString(0), reader.GetString(1), reader.GetBoolean(6), reader.GetBoolean(7));
    }

    internal void RevokeIdentitySession(IdentityBoundaryScope scope, string tokenHash)
    {
        using var connection = OpenDatabase(scope.DatabaseName);
        var boundary = scope.IsSmp ? "1 = 1" : "TenantId = @tenantId AND InstanceId = @instanceId";
        Execute(connection, null, $"""
            UPDATE {Bracket(scope.Schema)}.[AuthenticationSession]
            SET Revoked = 1
            WHERE TokenHash = @hash AND {boundary}
            """,
            new SqlParameter("@hash", tokenHash),
            new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value),
            new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
    }

    internal void RevokeIdentitySessions(IdentityBoundaryScope scope, string userId)
    {
        using var connection = OpenDatabase(scope.DatabaseName);
        using var transaction = connection.BeginTransaction();
        RevokeSessions(connection, transaction, scope, userId);
        transaction.Commit();
    }

    internal void InsertRecoveryToken(IdentityBoundaryScope scope, string recoveryId, string userId, string tokenHash, DateTimeOffset expiresAt)
    {
        using var connection = OpenDatabase(scope.DatabaseName);
        Execute(connection, null, $"""
            INSERT INTO {Bracket(scope.Schema)}.[RecoveryToken]
                (Id, UserId, TokenHash, ExpiresAt, Consumed, TenantId, InstanceId)
            VALUES (@id, @userId, @hash, @expires, 0, @tenantId, @instanceId)
            """,
            new SqlParameter("@id", recoveryId),
            new SqlParameter("@userId", userId),
            new SqlParameter("@hash", tokenHash),
            new SqlParameter("@expires", expiresAt),
            new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value),
            new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
    }

    internal string? ConsumeRecoveryToken(IdentityBoundaryScope scope, string tokenHash)
    {
        using var connection = OpenDatabase(scope.DatabaseName);
        var boundary = scope.IsSmp ? "1 = 1" : "TenantId = @tenantId AND InstanceId = @instanceId";
        using var command = Command(connection, null, $"""
            UPDATE {Bracket(scope.Schema)}.[RecoveryToken]
            SET Consumed = 1
            OUTPUT inserted.UserId
            WHERE TokenHash = @hash AND Consumed = 0 AND ExpiresAt > @now AND {boundary}
            """);
        command.Parameters.Add(new SqlParameter("@hash", tokenHash));
        command.Parameters.Add(new SqlParameter("@now", DateTimeOffset.UtcNow));
        command.Parameters.Add(new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value));
        command.Parameters.Add(new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
        using var reader = command.ExecuteReader();
        return reader.Read() && !reader.IsDBNull(0) ? reader.GetString(0) : null;
    }

    internal void InsertSecurityAudit(IdentityBoundaryScope scope, string? userId, string action, string outcome)
    {
        using var connection = OpenDatabase(scope.DatabaseName);
        Execute(connection, null, $"""
            INSERT INTO {Bracket(scope.Schema)}.[SecurityAudit]
                (Id, OccurredAt, Action, UserId, Outcome, TenantId, InstanceId)
            VALUES (@id, @at, @action, @userId, @outcome, @tenantId, @instanceId)
            """,
            new SqlParameter("@id", "aud-" + Guid.NewGuid().ToString("N")[..16]),
            new SqlParameter("@at", DateTimeOffset.UtcNow),
            new SqlParameter("@action", action),
            new SqlParameter("@userId", (object?)userId ?? DBNull.Value),
            new SqlParameter("@outcome", outcome),
            new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value),
            new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
    }

    internal bool IdentityMaterialStored(IdentityBoundaryScope scope, string secret)
    {
        using var connection = OpenDatabase(scope.DatabaseName);
        var quoted = Bracket(scope.Schema);
        using var command = Command(connection, null, $"""
            SELECT CASE WHEN EXISTS (
                SELECT 1 FROM {quoted}.[AuthenticationSession] WHERE TokenHash = @secret OR SecurityStamp = @secret
                UNION ALL SELECT 1 FROM {quoted}.[RecoveryToken] WHERE TokenHash = @secret
                UNION ALL SELECT 1 FROM {quoted}.[SecurityAudit] WHERE Action = @secret OR Outcome = @secret
                UNION ALL SELECT 1 FROM {quoted}.[AspNetUsers] WHERE PasswordHash = @secret
            ) THEN 1 ELSE 0 END
            """);
        command.Parameters.Add(new SqlParameter("@secret", secret));
        return (int)command.ExecuteScalar()! == 1;
    }

    private void RevokeSessions(SqlConnection connection, SqlTransaction transaction, IdentityBoundaryScope scope, string userId)
    {
        var boundary = scope.IsSmp ? "1 = 1" : "TenantId = @tenantId AND InstanceId = @instanceId";
        Execute(connection, transaction, $"""
            UPDATE {Bracket(scope.Schema)}.[AuthenticationSession]
            SET Revoked = 1
            WHERE UserId = @id AND {boundary}
            """,
            new SqlParameter("@id", userId),
            new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value),
            new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
    }

    private static string SecurityTables(string schema)
    {
        var quoted = Bracket(schema);
        return $"""
            IF NOT EXISTS (SELECT 1 FROM {quoted}.[AspNetRoles] WHERE NormalizedName = N'ADMIN')
                INSERT INTO {quoted}.[AspNetRoles] (Id, Name, NormalizedName, ConcurrencyStamp)
                VALUES (N'role-admin', N'Admin', N'ADMIN', CONVERT(nvarchar(64), NEWID()));
            IF NOT EXISTS (SELECT 1 FROM {quoted}.[AspNetRoles] WHERE NormalizedName = N'USER')
                INSERT INTO {quoted}.[AspNetRoles] (Id, Name, NormalizedName, ConcurrencyStamp)
                VALUES (N'role-user', N'User', N'USER', CONVERT(nvarchar(64), NEWID()));
            IF OBJECT_ID(N'{schema}.AuthenticationSession', N'U') IS NULL
            CREATE TABLE {quoted}.[AuthenticationSession] (
                Id nvarchar(64) NOT NULL CONSTRAINT PK_{schema}_AuthenticationSession PRIMARY KEY,
                UserId nvarchar(450) NOT NULL,
                TokenHash nvarchar(128) NOT NULL,
                Kind nvarchar(32) NOT NULL,
                ExpiresAt datetimeoffset NOT NULL,
                Revoked bit NOT NULL,
                SecurityStamp nvarchar(max) NULL,
                TenantId nvarchar(64) NULL,
                InstanceId nvarchar(64) NULL
            );
            {CreateIndexIfMissing($"IX_{schema}_AuthenticationSession_Token", $"{schema}.AuthenticationSession", $"CREATE UNIQUE INDEX IX_{schema}_AuthenticationSession_Token ON {quoted}.[AuthenticationSession] (TokenHash)")}
            IF OBJECT_ID(N'{schema}.RecoveryToken', N'U') IS NULL
            CREATE TABLE {quoted}.[RecoveryToken] (
                Id nvarchar(64) NOT NULL CONSTRAINT PK_{schema}_RecoveryToken PRIMARY KEY,
                UserId nvarchar(450) NOT NULL,
                TokenHash nvarchar(128) NOT NULL,
                ExpiresAt datetimeoffset NOT NULL,
                Consumed bit NOT NULL,
                TenantId nvarchar(64) NULL,
                InstanceId nvarchar(64) NULL
            );
            {CreateIndexIfMissing($"IX_{schema}_RecoveryToken_Token", $"{schema}.RecoveryToken", $"CREATE UNIQUE INDEX IX_{schema}_RecoveryToken_Token ON {quoted}.[RecoveryToken] (TokenHash)")}
            IF OBJECT_ID(N'{schema}.SecurityAudit', N'U') IS NULL
            CREATE TABLE {quoted}.[SecurityAudit] (
                Id nvarchar(64) NOT NULL CONSTRAINT PK_{schema}_SecurityAudit PRIMARY KEY,
                OccurredAt datetimeoffset NOT NULL,
                Action nvarchar(64) NOT NULL,
                UserId nvarchar(450) NULL,
                Outcome nvarchar(64) NOT NULL,
                TenantId nvarchar(64) NULL,
                InstanceId nvarchar(64) NULL
            );
            """;
    }

    internal IdentityLockoutState ReadIdentityLockout(IdentityBoundaryScope scope, string userId)
    {
        using var connection = OpenDatabase(scope.DatabaseName);
        var boundary = scope.IsSmp ? "Id = @userId" : "Id = @userId AND TenantId = @tenantId AND InstanceId = @instanceId";
        using var command = Command(connection, null, $"SELECT AccessFailedCount, LockoutEnd FROM {Bracket(scope.Schema)}.[AspNetUsers] WHERE {boundary}");
        command.Parameters.Add(new SqlParameter("@userId", userId));
        command.Parameters.Add(new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value));
        command.Parameters.Add(new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return new IdentityLockoutState(0, null);
        var failures = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
        var end = reader.IsDBNull(1) ? (DateTimeOffset?)null : reader.GetFieldValue<DateTimeOffset>(1);
        return new IdentityLockoutState(failures, end);
    }

    internal void WriteIdentityLockout(IdentityBoundaryScope scope, string userId, int failures, DateTimeOffset? lockoutEnd)
    {
        using var connection = OpenDatabase(scope.DatabaseName);
        var boundary = scope.IsSmp ? "Id = @userId" : "Id = @userId AND TenantId = @tenantId AND InstanceId = @instanceId";
        Execute(connection, null, $"""
            UPDATE {Bracket(scope.Schema)}.[AspNetUsers]
            SET AccessFailedCount = @failures, LockoutEnd = @end
            WHERE {boundary}
            """,
            new SqlParameter("@failures", failures),
            new SqlParameter("@end", (object?)lockoutEnd ?? DBNull.Value),
            new SqlParameter("@userId", userId),
            new SqlParameter("@tenantId", (object?)scope.TenantId ?? DBNull.Value),
            new SqlParameter("@instanceId", (object?)scope.InstanceId ?? DBNull.Value));
    }
}
