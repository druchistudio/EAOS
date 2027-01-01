using EAOS.Infrastructure.AppConfiguration;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

internal sealed partial class TenantSqlDatabase
{
    internal const string TenantIdentitySchema = "identity";
    internal const string SmpIdentitySchema = "smp_identity";
    internal const string TenantIdentityMigrationId = "20261209185000_IdentityStore";
    internal const string AccountStateMigrationId = "20261209211000_IdentityAccountState";
    private const string IdentityPluginId = "platform-identity";

    internal void EnsureTenantIdentity(string databaseName, string tenantId, string instanceId)
    {
        RejectSmpDatabase(databaseName);
        RequireIdentifier(tenantId, "tenant");
        RequireIdentifier(instanceId, "instance");
        EnsurePlatform(databaseName);
        if (ObjectExists(databaseName, SmpIdentitySchema, "AspNetUsers"))
            throw new OnboardingException(409, "identity-boundary", "SMP identity storage cannot share a tenant application database.");
        if (!IdentityMigrationSucceeded(databaseName, TenantIdentityMigrationId)
            || !ObjectExists(databaseName, TenantIdentitySchema, "AspNetUsers"))
        {
        using var connection = OpenDatabase(databaseName);
        using var transaction = connection.BeginTransaction();
        try
        {
            Execute(connection, transaction, "SET XACT_ABORT ON; " + IdentityTables(TenantIdentitySchema, includeBoundary: true));
            Execute(connection, transaction, """
                IF NOT EXISTS (SELECT 1 FROM [platform].[SchemaOwner] WHERE SchemaName = @schemaName)
                    INSERT INTO [platform].[SchemaOwner] (SchemaName, PluginId) VALUES (@schemaName, @pluginId)
                """,
                new SqlParameter("@schemaName", TenantIdentitySchema),
                new SqlParameter("@pluginId", IdentityPluginId));
            if (ReadHistory(connection, transaction, TenantIdentityMigrationId) is null)
            {
                WriteHistory(
                    connection,
                    transaction,
                    new TenantMigration(TenantIdentityMigrationId, IdentityPluginId, "1.0.0", TenantIdentitySchema, "1.0.0", ""),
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
            throw new OnboardingException(500, "migration-failed", "The identity schema migration failed and was not marked successful.");
        }
        }

        EnsureAccountState(databaseName, TenantIdentitySchema);
        EnsureIdentityRoles(databaseName, TenantIdentitySchema);
        EnsureIdentitySecurity(databaseName, TenantIdentitySchema, recordHistory: true);
    }

    internal void EnsureSmpIdentity(string databaseName)
    {
        if (!IsSmpIdentityDatabase(databaseName))
            throw new OnboardingException(403, "identity-boundary", "SMP identity can be stored only in the SMP database.");
        if (!Exists(databaseName))
            throw new OnboardingException(409, "identity-boundary", "The SMP database must already exist.");
        if (ObjectExists(databaseName, TenantIdentitySchema, "AspNetUsers"))
            throw new OnboardingException(409, "identity-boundary", "Tenant identity storage cannot share the SMP database.");
        EnsurePlatform(databaseName);
        lock (SchemaInitializationGate.For(databaseName))
        {
            using var connection = OpenDatabase(databaseName);
            HoldIdentityInitialization(connection, databaseName);
            try
            {
                Execute(connection, null, IdentityTables(SmpIdentitySchema, includeBoundary: false));
                RecordIdentityStoreMigration(connection, SmpIdentitySchema);
                Execute(connection, null, AccountStateColumns(SmpIdentitySchema));
                EnsureAccountState(databaseName, SmpIdentitySchema);
                EnsureIdentityRoles(connection, SmpIdentitySchema);
                EnsureIdentitySecurity(connection, databaseName, SmpIdentitySchema, recordHistory: true);
                EnsureUserSetting(databaseName);
            }
            finally
            {
                ReleaseIdentityInitialization(connection, databaseName);
            }
        }
    }

    private void EnsureIdentityRoles(string databaseName, string schemaName)
    {
        using var connection = OpenDatabase(databaseName);
        EnsureIdentityRoles(connection, schemaName);
    }

    private void EnsureIdentityRoles(SqlConnection connection, string schemaName)
    {
        var quoted = Bracket(schemaName);
        Execute(connection, null, $"""
            IF NOT EXISTS (SELECT 1 FROM {quoted}.[AspNetRoles] WHERE NormalizedName = N'USER')
                INSERT INTO {quoted}.[AspNetRoles] (Id, Name, NormalizedName, ConcurrencyStamp)
                VALUES (N'role-user', N'User', N'USER', CONVERT(nvarchar(36), NEWID()));
            IF NOT EXISTS (SELECT 1 FROM {quoted}.[AspNetRoles] WHERE NormalizedName = N'ADMIN')
                INSERT INTO {quoted}.[AspNetRoles] (Id, Name, NormalizedName, ConcurrencyStamp)
                VALUES (N'role-admin', N'Admin', N'ADMIN', CONVERT(nvarchar(36), NEWID()));
            """);
    }
    private void RecordIdentityStoreMigration(SqlConnection connection, string schemaName)
    {
        using var transaction = connection.BeginTransaction();
        try
        {
            if (ReadHistory(connection, transaction, TenantIdentityMigrationId) is null)
            {
                WriteHistory(
                    connection,
                    transaction,
                    new TenantMigration(TenantIdentityMigrationId, IdentityPluginId, "1.0.0", schemaName, "1.0.0", ""),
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
            throw new OnboardingException(500, "migration-failed", "The identity store migration failed and was not marked successful.");
        }
    }

    private static void HoldIdentityInitialization(SqlConnection connection, string databaseName)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            DECLARE @lockResult int;
            EXEC @lockResult = sp_getapplock @Resource = @resource, @LockMode = N'Exclusive', @LockOwner = N'Session', @LockTimeout = 30000;
            SELECT @lockResult;
            """;
        command.Parameters.Add(new SqlParameter("@resource", "eaos-smp-identity-" + databaseName));
        var result = command.ExecuteScalar();
        if (result is not int code || code < 0)
            throw new OnboardingException(409, "identity-boundary", "SMP identity initialization is busy.");
    }

    private static void ReleaseIdentityInitialization(SqlConnection connection, string databaseName)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "EXEC sp_releaseapplock @Resource = @resource, @LockOwner = N'Session'";
        command.Parameters.Add(new SqlParameter("@resource", "eaos-smp-identity-" + databaseName));
        command.ExecuteNonQuery();
    }

    internal string CreateIdentityUser(string databaseName, string schemaName, string? tenantId, string? instanceId, string userName, string password, string? userId = null)
    {
        RequireSchema(schemaName);
        if (string.IsNullOrWhiteSpace(userName))
            throw new OnboardingException(400, "invalid-identity", "A username and password are required.");
        IdentityPasswordPolicy.Require(password);
        var id = string.IsNullOrWhiteSpace(userId) ? "user-" + Guid.NewGuid().ToString("N")[..16] : userId.Trim();
        if (!id.StartsWith("user-", StringComparison.Ordinal) || id.Length is < 8 or > 64)
            throw new OnboardingException(400, "invalid-identity", "The identity user id is not valid.");
        var normalized = userName.Trim().ToUpperInvariant();
        var hasher = new PasswordHasher<IdentityUser>();
        var hash = hasher.HashPassword(new IdentityUser { Id = id, UserName = userName.Trim() }, password);
        using var connection = OpenDatabase(databaseName);
        var boundary = schemaName == TenantIdentitySchema;
        if (boundary)
        {
            RequireIdentifier(tenantId, "tenant");
            RequireIdentifier(instanceId, "instance");
        }

        Execute(connection, null, boundary
            ? $"""
                INSERT INTO {Bracket(schemaName)}.[AspNetUsers]
                    (Id, UserName, NormalizedUserName, EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp,
                     PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount, TenantId, InstanceId)
                VALUES
                    (@id, @userName, @normalized, 0, @hash, @stamp, @concurrency, 0, 0, 0, 0, @tenantId, @instanceId)
                """
            : $"""
                INSERT INTO {Bracket(schemaName)}.[AspNetUsers]
                    (Id, UserName, NormalizedUserName, EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp,
                     PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
                VALUES
                    (@id, @userName, @normalized, 0, @hash, @stamp, @concurrency, 0, 0, 0, 0)
                """,
            new SqlParameter("@id", id),
            new SqlParameter("@userName", userName.Trim()),
            new SqlParameter("@normalized", normalized),
            new SqlParameter("@hash", hash),
            new SqlParameter("@stamp", Guid.NewGuid().ToString("N")),
            new SqlParameter("@concurrency", Guid.NewGuid().ToString("N")),
            new SqlParameter("@tenantId", (object?)tenantId ?? DBNull.Value),
            new SqlParameter("@instanceId", (object?)instanceId ?? DBNull.Value));
        AssignBaselineUserRole(databaseName, schemaName, id);
        return id;
    }

    internal bool VerifyIdentityPassword(string databaseName, string schemaName, string? tenantId, string? instanceId, string userName, string password)
    {
        RequireSchema(schemaName);
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
            return false;
        using var connection = OpenDatabase(databaseName);
        var boundary = schemaName == TenantIdentitySchema;
        using var command = Command(connection, null, boundary
            ? $"""
                SELECT Id, UserName, PasswordHash
                FROM {Bracket(schemaName)}.[AspNetUsers]
                WHERE NormalizedUserName = @normalized AND TenantId = @tenantId AND InstanceId = @instanceId
                """
            : $"""
                SELECT Id, UserName, PasswordHash
                FROM {Bracket(schemaName)}.[AspNetUsers]
                WHERE NormalizedUserName = @normalized
                """);
        command.Parameters.Add(new SqlParameter("@normalized", userName.Trim().ToUpperInvariant()));
        if (boundary)
        {
            command.Parameters.Add(new SqlParameter("@tenantId", tenantId ?? ""));
            command.Parameters.Add(new SqlParameter("@instanceId", instanceId ?? ""));
        }

        using var reader = command.ExecuteReader();
        if (!reader.Read() || reader.IsDBNull(2))
            return false;
        var id = reader.GetString(0);
        var name = reader.GetString(1);
        var hash = reader.GetString(2);
        reader.Close();
        var result = new PasswordHasher<IdentityUser>().VerifyHashedPassword(new IdentityUser { Id = id, UserName = name }, hash, password);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }

    private bool IdentityMigrationSucceeded(string databaseName, string migrationId)
    {
        using var connection = OpenDatabase(databaseName);
        var history = ReadHistory(connection, null, migrationId);
        return history is { Status: Succeeded };
    }

    private static void RejectSmpDatabase(string databaseName)
    {
        if (IsSmpIdentityDatabase(databaseName))
            throw new OnboardingException(403, "identity-boundary", "A tenant application cannot use the SMP identity database.");
    }

    internal static bool IsSmpIdentityDatabaseName(string databaseName) =>
        string.Equals(databaseName, "SaaSManagementDB", StringComparison.OrdinalIgnoreCase)
        || (databaseName.StartsWith("EAOSIT", StringComparison.Ordinal)
            && (databaseName.EndsWith("_SmpIdentity", StringComparison.Ordinal) || databaseName.EndsWith("Control", StringComparison.Ordinal)))
        || IntegrationTestOwnership.IsControlCatalog(databaseName)
        || (string.Equals(Environment.GetEnvironmentVariable("EAOS_CI_SQLSERVER"), "true", StringComparison.OrdinalIgnoreCase)
            && databaseName is "SaaSManagementDB_DEV002_ApiTests" or "SaaSManagementDB_DEV002_AppContextTests");

    private static bool IsSmpIdentityDatabase(string databaseName) => IsSmpIdentityDatabaseName(databaseName);

    private static void RequireSchema(string schemaName)
    {
        if (schemaName is not (TenantIdentitySchema or SmpIdentitySchema))
            throw new OnboardingException(500, "identity-boundary", "The identity schema is not valid.");
    }

    private void EnsureAccountState(string databaseName, string schemaName)
    {
        if (IdentityMigrationSucceeded(databaseName, AccountStateMigrationId))
            return;
        using var connection = OpenDatabase(databaseName);
        using var transaction = connection.BeginTransaction();
        try
        {
            Execute(connection, transaction, "SET XACT_ABORT ON; " + AccountStateColumns(schemaName));
            if (ReadHistory(connection, transaction, AccountStateMigrationId) is null)
            {
                WriteHistory(
                    connection,
                    transaction,
                    new TenantMigration(AccountStateMigrationId, IdentityPluginId, "1.0.0", schemaName, "1.0.0", ""),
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
            throw new OnboardingException(500, "migration-failed", "The identity account-state migration failed and was not marked successful.");
        }
    }

    private static string AccountStateColumns(string schema)
    {
        var quoted = Bracket(schema);
        return $"""
            IF COL_LENGTH(N'{schema}.AspNetUsers', N'ChangePasswordAtFirstLogin') IS NULL
                ALTER TABLE {quoted}.[AspNetUsers] ADD ChangePasswordAtFirstLogin bit NOT NULL CONSTRAINT DF_{schema}_ChangePassword DEFAULT 0;
            IF COL_LENGTH(N'{schema}.AspNetUsers', N'IsActive') IS NULL
                ALTER TABLE {quoted}.[AspNetUsers] ADD IsActive bit NOT NULL CONSTRAINT DF_{schema}_IsActive DEFAULT 1;
            """;
    }

    private static void RequireIdentifier(string? value, string role)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 64 || value.Contains('\'', StringComparison.Ordinal))
            throw new OnboardingException(400, "invalid-identity", $"The {role} identifier is not valid.");
    }

    private static string Bracket(string identifier) => TenantDatabaseNames.Bracket(identifier);

    private static string CreateIndexIfMissing(string indexName, string objectName, string createStatement) => $"""
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'{indexName}' AND object_id = OBJECT_ID(N'{objectName}'))
        BEGIN
            BEGIN TRY
                {createStatement}
            END TRY
            BEGIN CATCH
                IF ERROR_NUMBER() NOT IN (1913, 1911)
                    THROW;
            END CATCH
        END
        """;

    private static string IdentityTables(string schema, bool includeBoundary)
    {
        var quoted = Bracket(schema);
        var boundaryColumns = includeBoundary
            ? """
                ,
                    TenantId nvarchar(64) NOT NULL,
                    InstanceId nvarchar(64) NOT NULL
                """
            : "";
        var accountColumns = $"""
            ,
                ChangePasswordAtFirstLogin bit NOT NULL CONSTRAINT DF_{schema}_ChangePassword DEFAULT 0,
                IsActive bit NOT NULL CONSTRAINT DF_{schema}_IsActive DEFAULT 1
            """;
        return $"""
            IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'{schema}')
                EXEC(N'CREATE SCHEMA {quoted}');
            IF OBJECT_ID(N'{schema}.AspNetUsers', N'U') IS NULL
            CREATE TABLE {quoted}.[AspNetUsers] (
                Id nvarchar(450) NOT NULL CONSTRAINT PK_{schema}_AspNetUsers PRIMARY KEY,
                UserName nvarchar(256) NULL,
                NormalizedUserName nvarchar(256) NULL,
                Email nvarchar(256) NULL,
                NormalizedEmail nvarchar(256) NULL,
                EmailConfirmed bit NOT NULL,
                PasswordHash nvarchar(max) NULL,
                SecurityStamp nvarchar(max) NULL,
                ConcurrencyStamp nvarchar(max) NULL,
                PhoneNumber nvarchar(max) NULL,
                PhoneNumberConfirmed bit NOT NULL,
                TwoFactorEnabled bit NOT NULL,
                LockoutEnd datetimeoffset NULL,
                LockoutEnabled bit NOT NULL,
                AccessFailedCount int NOT NULL{boundaryColumns}{accountColumns}
            );
            {CreateIndexIfMissing("UserNameIndex", $"{schema}.AspNetUsers", $"CREATE UNIQUE INDEX UserNameIndex ON {quoted}.[AspNetUsers] (NormalizedUserName) WHERE NormalizedUserName IS NOT NULL")}
            {CreateIndexIfMissing("EmailIndex", $"{schema}.AspNetUsers", $"CREATE INDEX EmailIndex ON {quoted}.[AspNetUsers] (NormalizedEmail)")}
            IF OBJECT_ID(N'{schema}.AspNetRoles', N'U') IS NULL
            CREATE TABLE {quoted}.[AspNetRoles] (
                Id nvarchar(450) NOT NULL CONSTRAINT PK_{schema}_AspNetRoles PRIMARY KEY,
                Name nvarchar(256) NULL,
                NormalizedName nvarchar(256) NULL,
                ConcurrencyStamp nvarchar(max) NULL
            );
            {CreateIndexIfMissing("RoleNameIndex", $"{schema}.AspNetRoles", $"CREATE UNIQUE INDEX RoleNameIndex ON {quoted}.[AspNetRoles] (NormalizedName) WHERE NormalizedName IS NOT NULL")}
            IF NOT EXISTS (SELECT 1 FROM {quoted}.[AspNetRoles] WHERE NormalizedName = N'USER')
                INSERT INTO {quoted}.[AspNetRoles] (Id, Name, NormalizedName, ConcurrencyStamp)
                VALUES (N'role-user', N'User', N'USER', CONVERT(nvarchar(36), NEWID()));
            IF NOT EXISTS (SELECT 1 FROM {quoted}.[AspNetRoles] WHERE NormalizedName = N'ADMIN')
                INSERT INTO {quoted}.[AspNetRoles] (Id, Name, NormalizedName, ConcurrencyStamp)
                VALUES (N'role-admin', N'Admin', N'ADMIN', CONVERT(nvarchar(36), NEWID()));
            IF OBJECT_ID(N'{schema}.AspNetUserRoles', N'U') IS NULL
            CREATE TABLE {quoted}.[AspNetUserRoles] (
                UserId nvarchar(450) NOT NULL,
                RoleId nvarchar(450) NOT NULL,
                CONSTRAINT PK_{schema}_AspNetUserRoles PRIMARY KEY (UserId, RoleId),
                CONSTRAINT FK_{schema}_AspNetUserRoles_Users FOREIGN KEY (UserId) REFERENCES {quoted}.[AspNetUsers] (Id) ON DELETE CASCADE,
                CONSTRAINT FK_{schema}_AspNetUserRoles_Roles FOREIGN KEY (RoleId) REFERENCES {quoted}.[AspNetRoles] (Id) ON DELETE CASCADE
            );
            IF OBJECT_ID(N'{schema}.AspNetUserClaims', N'U') IS NULL
            CREATE TABLE {quoted}.[AspNetUserClaims] (
                Id int NOT NULL IDENTITY CONSTRAINT PK_{schema}_AspNetUserClaims PRIMARY KEY,
                UserId nvarchar(450) NOT NULL,
                ClaimType nvarchar(max) NULL,
                ClaimValue nvarchar(max) NULL,
                CONSTRAINT FK_{schema}_AspNetUserClaims_Users FOREIGN KEY (UserId) REFERENCES {quoted}.[AspNetUsers] (Id) ON DELETE CASCADE
            );
            IF OBJECT_ID(N'{schema}.AspNetUserLogins', N'U') IS NULL
            CREATE TABLE {quoted}.[AspNetUserLogins] (
                LoginProvider nvarchar(450) NOT NULL,
                ProviderKey nvarchar(450) NOT NULL,
                ProviderDisplayName nvarchar(max) NULL,
                UserId nvarchar(450) NOT NULL,
                CONSTRAINT PK_{schema}_AspNetUserLogins PRIMARY KEY (LoginProvider, ProviderKey),
                CONSTRAINT FK_{schema}_AspNetUserLogins_Users FOREIGN KEY (UserId) REFERENCES {quoted}.[AspNetUsers] (Id) ON DELETE CASCADE
            );
            IF OBJECT_ID(N'{schema}.AspNetUserTokens', N'U') IS NULL
            CREATE TABLE {quoted}.[AspNetUserTokens] (
                UserId nvarchar(450) NOT NULL,
                LoginProvider nvarchar(450) NOT NULL,
                Name nvarchar(450) NOT NULL,
                Value nvarchar(max) NULL,
                CONSTRAINT PK_{schema}_AspNetUserTokens PRIMARY KEY (UserId, LoginProvider, Name),
                CONSTRAINT FK_{schema}_AspNetUserTokens_Users FOREIGN KEY (UserId) REFERENCES {quoted}.[AspNetUsers] (Id) ON DELETE CASCADE
            );
            IF OBJECT_ID(N'{schema}.AspNetRoleClaims', N'U') IS NULL
            CREATE TABLE {quoted}.[AspNetRoleClaims] (
                Id int NOT NULL IDENTITY CONSTRAINT PK_{schema}_AspNetRoleClaims PRIMARY KEY,
                RoleId nvarchar(450) NOT NULL,
                ClaimType nvarchar(max) NULL,
                ClaimValue nvarchar(max) NULL,
                CONSTRAINT FK_{schema}_AspNetRoleClaims_Roles FOREIGN KEY (RoleId) REFERENCES {quoted}.[AspNetRoles] (Id) ON DELETE CASCADE
            );
            """;
    }
}
