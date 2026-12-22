using System.Data.Common;

namespace EAOS.DruChi.Studio.Persistence;

/// <summary>
/// Creates the Studio-owned content schema in the resolved tenant application database.
/// This is deliberately not an SMP migration.
/// </summary>
public static class StudioTenantSchema
{
    public const int CurrentVersion = 1;

    public static bool IsCurrent(DbConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        if (connection.State != System.Data.ConnectionState.Open)
            throw new InvalidOperationException("The tenant database connection must be open.");

        using (var exists = connection.CreateCommand())
        {
            exists.CommandText = "SELECT OBJECT_ID(N'[studio].[SchemaVersion]', N'U')";
            if (exists.ExecuteScalar() is null or DBNull)
                return false;
        }

        using var command = connection.CreateCommand();
        command.CommandText = "SELECT CASE WHEN EXISTS (SELECT 1 FROM [studio].[SchemaVersion] WHERE [Version] >= @version) THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@version";
        parameter.Value = CurrentVersion;
        command.Parameters.Add(parameter);
        return Convert.ToBoolean(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    public static void EnsureCreated(DbConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        if (connection.State != System.Data.ConnectionState.Open)
            throw new InvalidOperationException("The tenant database connection must be open.");

        using var transaction = connection.BeginTransaction(System.Data.IsolationLevel.Serializable);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            DECLARE @studioSchemaLockResult int;
            EXEC @studioSchemaLockResult = sys.sp_getapplock
                @Resource = N'EAOS.DruChi.Studio.TenantSchema',
                @LockMode = N'Exclusive',
                @LockOwner = N'Transaction',
                @LockTimeout = 30000;
            IF @studioSchemaLockResult < 0
                THROW 51010, 'Could not acquire the Studio tenant schema initialization lock.', 1;

            IF SCHEMA_ID(N'studio') IS NULL EXEC(N'CREATE SCHEMA [studio]');
            IF OBJECT_ID(N'[studio].[SchemaVersion]', N'U') IS NULL
            BEGIN
                CREATE TABLE [studio].[SchemaVersion] (
                    [Version] int NOT NULL CONSTRAINT [PK_studio_SchemaVersion] PRIMARY KEY,
                    [AppliedAtUtc] datetimeoffset NOT NULL
                );
            END;

            IF OBJECT_ID(N'[studio].[Website]', N'U') IS NULL
            BEGIN
                CREATE TABLE [studio].[Website] (
                    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_studio_Website] PRIMARY KEY,
                    [TenantId] nvarchar(64) NOT NULL,
                    [ApplicationInstanceId] nvarchar(64) NOT NULL,
                    [Name] nvarchar(160) NOT NULL,
                    [PrimaryHost] nvarchar(253) NOT NULL,
                    [CreatedAtUtc] datetimeoffset NOT NULL,
                    CONSTRAINT [UQ_studio_Website_Tenant_Instance_Name] UNIQUE ([TenantId], [ApplicationInstanceId], [Name])
                );
            END;

            IF OBJECT_ID(N'[studio].[WebsitePage]', N'U') IS NULL
            BEGIN
                CREATE TABLE [studio].[WebsitePage] (
                    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_studio_WebsitePage] PRIMARY KEY,
                    [WebsiteId] uniqueidentifier NOT NULL,
                    [ParentPageId] uniqueidentifier NULL,
                    [Title] nvarchar(160) NOT NULL,
                    [Slug] nvarchar(240) NOT NULL,
                    [SortOrder] int NOT NULL,
                    [Status] nvarchar(24) NOT NULL,
                    CONSTRAINT [FK_studio_WebsitePage_Website] FOREIGN KEY ([WebsiteId]) REFERENCES [studio].[Website]([Id]),
                    CONSTRAINT [FK_studio_WebsitePage_Parent] FOREIGN KEY ([ParentPageId]) REFERENCES [studio].[WebsitePage]([Id]),
                    CONSTRAINT [UQ_studio_WebsitePage_Website_Slug] UNIQUE ([WebsiteId], [Slug])
                );
            END;

            IF OBJECT_ID(N'[studio].[WebsiteSection]', N'U') IS NULL
            BEGIN
                CREATE TABLE [studio].[WebsiteSection] (
                    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_studio_WebsiteSection] PRIMARY KEY,
                    [PageId] uniqueidentifier NOT NULL,
                    [SectionType] nvarchar(80) NOT NULL,
                    [SchemaId] nvarchar(120) NOT NULL,
                    [SchemaVersion] int NOT NULL,
                    [SortOrder] int NOT NULL,
                    [ContentJson] nvarchar(max) NOT NULL,
                    [CompositionJson] nvarchar(max) NOT NULL CONSTRAINT [DF_studio_WebsiteSection_Composition] DEFAULT N'{}',
                    CONSTRAINT [FK_studio_WebsiteSection_Page] FOREIGN KEY ([PageId]) REFERENCES [studio].[WebsitePage]([Id]),
                    CONSTRAINT [CK_studio_WebsiteSection_ContentJson] CHECK (ISJSON([ContentJson]) = 1 AND LEFT(LTRIM([ContentJson]), 1) = N'{'),
                    CONSTRAINT [CK_studio_WebsiteSection_CompositionJson] CHECK (ISJSON([CompositionJson]) = 1)
                );
            END;

            IF OBJECT_ID(N'[studio].[ContentRevision]', N'U') IS NULL
            BEGIN
                CREATE TABLE [studio].[ContentRevision] (
                    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_studio_ContentRevision] PRIMARY KEY,
                    [WebsiteId] uniqueidentifier NOT NULL,
                    [PageId] uniqueidentifier NOT NULL,
                    [RevisionNumber] int NOT NULL,
                    [ContentSnapshotJson] nvarchar(max) NOT NULL,
                    [State] nvarchar(24) NOT NULL,
                    [CreatedAtUtc] datetimeoffset NOT NULL,
                    [CreatedBy] nvarchar(128) NOT NULL,
                    [RowVersion] rowversion NOT NULL,
                    CONSTRAINT [FK_studio_ContentRevision_Website] FOREIGN KEY ([WebsiteId]) REFERENCES [studio].[Website]([Id]),
                    CONSTRAINT [FK_studio_ContentRevision_Page] FOREIGN KEY ([PageId]) REFERENCES [studio].[WebsitePage]([Id]),
                    CONSTRAINT [UQ_studio_ContentRevision_Page_Number] UNIQUE ([PageId], [RevisionNumber]),
                    CONSTRAINT [CK_studio_ContentRevision_SnapshotJson] CHECK (ISJSON([ContentSnapshotJson]) = 1 AND LEFT(LTRIM([ContentSnapshotJson]), 1) = N'{')
                );
            END;

            IF OBJECT_ID(N'[studio].[PublishedWebsiteSnapshot]', N'U') IS NULL
            BEGIN
                CREATE TABLE [studio].[PublishedWebsiteSnapshot] (
                    [Id] uniqueidentifier NOT NULL CONSTRAINT [PK_studio_PublishedWebsiteSnapshot] PRIMARY KEY,
                    [WebsiteId] uniqueidentifier NOT NULL,
                    [PageId] uniqueidentifier NOT NULL,
                    [RevisionId] uniqueidentifier NOT NULL,
                    [RevisionNumber] int NOT NULL,
                    [PublishedAtUtc] datetimeoffset NOT NULL,
                    [PublishedBy] nvarchar(128) NOT NULL,
                    CONSTRAINT [FK_studio_PublishedSnapshot_Website] FOREIGN KEY ([WebsiteId]) REFERENCES [studio].[Website]([Id]),
                    CONSTRAINT [FK_studio_PublishedSnapshot_Page] FOREIGN KEY ([PageId]) REFERENCES [studio].[WebsitePage]([Id]),
                    CONSTRAINT [FK_studio_PublishedSnapshot_Revision] FOREIGN KEY ([RevisionId]) REFERENCES [studio].[ContentRevision]([Id]),
                    CONSTRAINT [UQ_studio_PublishedSnapshot_Page] UNIQUE ([PageId])
                );
            END;

            IF NOT EXISTS (SELECT 1 FROM [studio].[SchemaVersion] WHERE [Version] = 1)
                INSERT INTO [studio].[SchemaVersion] ([Version], [AppliedAtUtc]) VALUES (1, SYSUTCDATETIME());
            """;
        command.ExecuteNonQuery();
        transaction.Commit();
    }
}
