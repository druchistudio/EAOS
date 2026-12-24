using System.Data;
using System.Data.Common;
using System.Text.Json;
using EAOS.DruChi.Studio.Domain;

namespace EAOS.DruChi.Studio.Persistence;

/// <summary>
/// Tenant-database persistence primitives for Studio content. Callers must supply a
/// connection obtained from the Host's authorized tenant boundary.
/// </summary>
public sealed class StudioTenantStore
{
    public void EnsureSchema(DbConnection connection) => StudioTenantSchema.EnsureCreated(connection);

    public void SaveWebsite(DbConnection connection, Website website)
    {
        ArgumentNullException.ThrowIfNull(website);
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO [studio].[Website]
                ([Id], [TenantId], [ApplicationInstanceId], [Name], [PrimaryHost], [CreatedAtUtc])
            VALUES (@id, @tenantId, @instanceId, @name, @host, @createdAt);
            """;
        Add(command, "@id", website.Id);
        Add(command, "@tenantId", website.TenantId);
        Add(command, "@instanceId", website.ApplicationInstanceId);
        Add(command, "@name", website.Name);
        Add(command, "@host", website.PrimaryHost);
        Add(command, "@createdAt", website.CreatedAtUtc);
        command.ExecuteNonQuery();
    }

    public void SavePage(DbConnection connection, WebsitePage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        using (var validate = connection.CreateCommand())
        {
            validate.Transaction = transaction;
            validate.CommandText = """
                IF NOT EXISTS (SELECT 1 FROM [studio].[Website] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = @websiteId)
                    THROW 51001, 'Website does not exist.', 1;
                IF @parentId IS NOT NULL AND NOT EXISTS
                    (SELECT 1 FROM [studio].[WebsitePage] WITH (UPDLOCK, HOLDLOCK)
                     WHERE [Id] = @parentId AND [WebsiteId] = @websiteId)
                    THROW 51002, 'Parent page must belong to the same website.', 1;
                """;
            Add(validate, "@websiteId", page.WebsiteId);
            Add(validate, "@parentId", page.ParentPageId);
            validate.ExecuteNonQuery();
        }
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO [studio].[WebsitePage]
                    ([Id], [WebsiteId], [ParentPageId], [Title], [Slug], [SortOrder], [Status])
                VALUES (@id, @websiteId, @parentId, @title, @slug, @sortOrder, @status);
                """;
            Add(command, "@id", page.Id);
            Add(command, "@websiteId", page.WebsiteId);
            Add(command, "@parentId", page.ParentPageId);
            Add(command, "@title", page.Title);
            Add(command, "@slug", page.Slug);
            Add(command, "@sortOrder", page.SortOrder);
            Add(command, "@status", page.Status.ToString());
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    public void SaveSection(DbConnection connection, WebsiteSection section, SectionComposition? composition = null)
    {
        ArgumentNullException.ThrowIfNull(section);
        var compositionJson = JsonSerializer.Serialize(composition ?? new SectionComposition(section.Id, null, null));
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO [studio].[WebsiteSection]
                ([Id], [PageId], [SectionType], [SchemaId], [SchemaVersion], [SortOrder], [ContentJson], [CompositionJson])
            VALUES (@id, @pageId, @sectionType, @schemaId, @schemaVersion, @sortOrder, @content, @composition);
            """;
        Add(command, "@id", section.Id);
        Add(command, "@pageId", section.PageId);
        Add(command, "@sectionType", section.SectionType);
        Add(command, "@schemaId", section.SchemaId);
        Add(command, "@schemaVersion", section.SchemaVersion);
        Add(command, "@sortOrder", section.SortOrder);
        Add(command, "@content", section.ContentJson);
        Add(command, "@composition", compositionJson);
        command.ExecuteNonQuery();
    }

    public void SaveRevision(DbConnection connection, ContentRevision revision)
    {
        ArgumentNullException.ThrowIfNull(revision);
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        using (var validate = connection.CreateCommand())
        {
            validate.Transaction = transaction;
            validate.CommandText = """
                IF NOT EXISTS (SELECT 1 FROM [studio].[WebsitePage] WITH (UPDLOCK, HOLDLOCK)
                               WHERE [Id] = @pageId AND [WebsiteId] = @websiteId)
                    THROW 51004, 'Revision page must belong to the specified website.', 1;
                """;
            Add(validate, "@pageId", revision.PageId);
            Add(validate, "@websiteId", revision.WebsiteId);
            validate.ExecuteNonQuery();
        }
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO [studio].[ContentRevision]
                    ([Id], [WebsiteId], [PageId], [RevisionNumber], [ContentSnapshotJson], [State], [CreatedAtUtc], [CreatedBy])
                VALUES (@id, @websiteId, @pageId, @number, @snapshot, @state, @createdAt, @createdBy);
                """;
            Add(command, "@id", revision.Id);
            Add(command, "@websiteId", revision.WebsiteId);
            Add(command, "@pageId", revision.PageId);
            Add(command, "@number", revision.RevisionNumber);
            Add(command, "@snapshot", revision.ContentSnapshotJson);
            Add(command, "@state", revision.State.ToString());
            Add(command, "@createdAt", revision.CreatedAtUtc);
            Add(command, "@createdBy", revision.CreatedBy);
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    public ContentRevision CreateRevision(DbConnection connection, Guid websiteId, Guid pageId, string snapshotJson, string createdBy, DateTimeOffset createdAtUtc)
    {
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        using (var validate = connection.CreateCommand())
        {
            validate.Transaction = transaction;
            validate.CommandText = """
                IF NOT EXISTS (SELECT 1 FROM [studio].[WebsitePage] WITH (UPDLOCK, HOLDLOCK)
                               WHERE [Id] = @pageId AND [WebsiteId] = @websiteId)
                    THROW 51004, 'Revision page must belong to the specified website.', 1;
                """;
            Add(validate, "@pageId", pageId);
            Add(validate, "@websiteId", websiteId);
            validate.ExecuteNonQuery();
        }

        var revision = ContentRevision.Create(Guid.NewGuid(), websiteId, pageId,
            NextRevisionNumber(connection, transaction, pageId), snapshotJson, createdBy, createdAtUtc);
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO [studio].[ContentRevision]
                    ([Id], [WebsiteId], [PageId], [RevisionNumber], [ContentSnapshotJson], [State], [CreatedAtUtc], [CreatedBy])
                VALUES (@id, @websiteId, @pageId, @number, @snapshot, @state, @createdAt, @createdBy);
                """;
            Add(command, "@id", revision.Id);
            Add(command, "@websiteId", revision.WebsiteId);
            Add(command, "@pageId", revision.PageId);
            Add(command, "@number", revision.RevisionNumber);
            Add(command, "@snapshot", revision.ContentSnapshotJson);
            Add(command, "@state", revision.State.ToString());
            Add(command, "@createdAt", revision.CreatedAtUtc);
            Add(command, "@createdBy", revision.CreatedBy);
            command.ExecuteNonQuery();
        }
        transaction.Commit();
        return revision;
    }

    /// <summary>
    /// Persists a revision whose render manifest was generated by the trusted server-side
    /// composition resolver. Content and manifest are embedded in one immutable snapshot.
    /// </summary>
    public ContentRevision CreatePreparedRevision(DbConnection connection, Guid websiteId, Guid pageId,
        string contentSnapshotJson, string serverGeneratedManifestJson, string createdBy, DateTimeOffset createdAtUtc)
    {
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        using (var validate = connection.CreateCommand())
        {
            validate.Transaction = transaction;
            validate.CommandText = """
                IF NOT EXISTS (SELECT 1 FROM [studio].[WebsitePage] WITH (UPDLOCK, HOLDLOCK)
                               WHERE [Id] = @pageId AND [WebsiteId] = @websiteId)
                    THROW 51004, 'Revision page must belong to the specified website.', 1;
                """;
            Add(validate, "@pageId", pageId);
            Add(validate, "@websiteId", websiteId);
            validate.ExecuteNonQuery();
        }

        var revision = ContentRevision.CreatePrepared(Guid.NewGuid(), websiteId, pageId,
            NextRevisionNumber(connection, transaction, pageId), contentSnapshotJson,
            serverGeneratedManifestJson, createdBy, createdAtUtc);
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO [studio].[ContentRevision]
                    ([Id], [WebsiteId], [PageId], [RevisionNumber], [ContentSnapshotJson], [State], [CreatedAtUtc], [CreatedBy])
                VALUES (@id, @websiteId, @pageId, @number, @snapshot, @state, @createdAt, @createdBy);
                """;
            Add(command, "@id", revision.Id);
            Add(command, "@websiteId", revision.WebsiteId);
            Add(command, "@pageId", revision.PageId);
            Add(command, "@number", revision.RevisionNumber);
            Add(command, "@snapshot", revision.ContentSnapshotJson);
            Add(command, "@state", revision.State.ToString());
            Add(command, "@createdAt", revision.CreatedAtUtc);
            Add(command, "@createdBy", revision.CreatedBy);
            command.ExecuteNonQuery();
        }
        transaction.Commit();
        return revision;
    }

    /// <summary>
    /// Loads only the revision currently selected by the page's published pointer.
    /// Draft and approved-but-unpublished revisions are never returned. The
    /// returned render document is verified from the immutable stored snapshot;
    /// this method never resolves current catalogue state.
    /// </summary>
    public StudioPublishedRenderDocument? GetPublishedRenderDocument(
        DbConnection connection, Guid websiteId, Guid pageId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT r.[ContentSnapshotJson]
            FROM [studio].[PublishedWebsiteSnapshot] p
            INNER JOIN [studio].[ContentRevision] r
                ON r.[Id] = p.[RevisionId]
                AND r.[WebsiteId] = p.[WebsiteId]
                AND r.[PageId] = p.[PageId]
                AND r.[RevisionNumber] = p.[RevisionNumber]
            WHERE p.[WebsiteId] = @websiteId
              AND p.[PageId] = @pageId
              AND r.[State] = N'Published';
            """;
        Add(command, "@websiteId", websiteId);
        Add(command, "@pageId", pageId);
        var snapshot = command.ExecuteScalar() as string;
        return snapshot is null ? null : StudioPublishedRenderDocument.Parse(snapshot);
    }

    /// <summary>
    /// Resolves a public page by the already-verified request host and normalized slug,
    /// returning only the immutable revision selected by its publication pointer.
    /// </summary>
    public StudioPublishedRenderDocument? GetPublishedRenderDocumentByHostAndSlug(
        DbConnection connection, string tenantId, string applicationInstanceId, string host, string slug)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT TOP (2) r.[ContentSnapshotJson]
            FROM [studio].[Website] w
            INNER JOIN [studio].[WebsitePage] page ON page.[WebsiteId] = w.[Id]
            INNER JOIN [studio].[PublishedWebsiteSnapshot] p
                ON p.[WebsiteId] = w.[Id] AND p.[PageId] = page.[Id]
            INNER JOIN [studio].[ContentRevision] r
                ON r.[Id] = p.[RevisionId]
                AND r.[WebsiteId] = p.[WebsiteId]
                AND r.[PageId] = p.[PageId]
                AND r.[RevisionNumber] = p.[RevisionNumber]
            WHERE w.[TenantId] = @tenantId
              AND w.[ApplicationInstanceId] = @instanceId
              AND (
                    LOWER(w.[PrimaryHost]) = LOWER(@host)
                    OR (
                        SELECT COUNT_BIG(1)
                        FROM [studio].[Website] hostScope
                        WHERE hostScope.[TenantId] = @tenantId
                          AND hostScope.[ApplicationInstanceId] = @instanceId
                    ) = 1
              )
              AND page.[Slug] = @slug
              AND page.[Status] <> N'Archived'
              AND r.[State] = N'Published'
            ORDER BY page.[SortOrder], page.[Id];
            """;
        Add(command, "@tenantId", tenantId);
        Add(command, "@instanceId", applicationInstanceId);
        Add(command, "@host", host);
        Add(command, "@slug", slug);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;
        var snapshot = reader.GetString(0);
        if (reader.Read())
            throw new InvalidOperationException("The public host and page slug resolve to multiple published pages.");
        return StudioPublishedRenderDocument.Parse(snapshot);
    }

    public ContentRevision? GetRevision(DbConnection connection, Guid websiteId, Guid pageId, Guid revisionId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT [Id], [WebsiteId], [PageId], [RevisionNumber], [ContentSnapshotJson], [State], [CreatedAtUtc], [CreatedBy]
            FROM [studio].[ContentRevision]
            WHERE [WebsiteId] = @websiteId AND [PageId] = @pageId AND [Id] = @revisionId;
            """;
        Add(command, "@websiteId", websiteId);
        Add(command, "@pageId", pageId);
        Add(command, "@revisionId", revisionId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadRevision(reader) : null;
    }

    public IReadOnlyList<ContentRevision> ListRevisions(DbConnection connection, Guid websiteId, Guid pageId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT [Id], [WebsiteId], [PageId], [RevisionNumber], [ContentSnapshotJson], [State], [CreatedAtUtc], [CreatedBy]
            FROM [studio].[ContentRevision]
            WHERE [WebsiteId] = @websiteId AND [PageId] = @pageId
            ORDER BY [RevisionNumber] DESC;
            """;
        Add(command, "@websiteId", websiteId);
        Add(command, "@pageId", pageId);
        using var reader = command.ExecuteReader();
        var revisions = new List<ContentRevision>();
        while (reader.Read()) revisions.Add(ReadRevision(reader));
        return revisions;
    }

    public ContentRevision TransitionRevision(DbConnection connection, Guid websiteId, Guid pageId,
        Guid revisionId, ContentRevisionState expectedState, ContentRevisionState nextState)
    {
        if (nextState == ContentRevisionState.Published)
            throw new InvalidOperationException("Use the transactional publication operation to publish a revision.");
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        var revision = GetRevisionForUpdate(connection, transaction, websiteId, pageId, revisionId)
            ?? throw new DBConcurrencyException("The revision does not exist in this website and page.");
        if (revision.State != expectedState)
            throw new DBConcurrencyException("The revision state changed before the requested transition.");
        var transitioned = revision.TransitionTo(nextState);
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                UPDATE [studio].[ContentRevision] SET [State] = @nextState
                WHERE [Id] = @revisionId AND [WebsiteId] = @websiteId AND [PageId] = @pageId AND [State] = @expectedState;
                """;
            Add(command, "@nextState", nextState.ToString());
            Add(command, "@revisionId", revisionId);
            Add(command, "@websiteId", websiteId);
            Add(command, "@pageId", pageId);
            Add(command, "@expectedState", expectedState.ToString());
            if (command.ExecuteNonQuery() != 1)
                throw new DBConcurrencyException("The revision state changed before the requested transition.");
        }
        transaction.Commit();
        return transitioned;
    }

    private static ContentRevision? GetRevisionForUpdate(DbConnection connection, DbTransaction transaction,
        Guid websiteId, Guid pageId, Guid revisionId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT [Id], [WebsiteId], [PageId], [RevisionNumber], [ContentSnapshotJson], [State], [CreatedAtUtc], [CreatedBy]
            FROM [studio].[ContentRevision] WITH (UPDLOCK, HOLDLOCK)
            WHERE [WebsiteId] = @websiteId AND [PageId] = @pageId AND [Id] = @revisionId;
            """;
        Add(command, "@websiteId", websiteId);
        Add(command, "@pageId", pageId);
        Add(command, "@revisionId", revisionId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadRevision(reader) : null;
    }

    private static ContentRevision ReadRevision(DbDataReader reader)
    {
        if (!Enum.TryParse<ContentRevisionState>(reader.GetString(5), out var state))
            throw new InvalidOperationException("The stored revision state is invalid.");
        return ContentRevision.Restore(reader.GetGuid(0), reader.GetGuid(1), reader.GetGuid(2),
            reader.GetInt32(3), reader.GetString(4), state, reader.GetFieldValue<DateTimeOffset>(6), reader.GetString(7));
    }

    /// <summary>
    /// Publishes an approved revision atomically and replaces the page's current publication
    /// pointer. The revision state and pointer cannot diverge on transaction failure.
    /// </summary>
    public void Publish(DbConnection connection, DbTransaction transaction, PublishedWebsiteSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        using (var update = connection.CreateCommand())
        {
            update.Transaction = transaction;
            update.CommandText = """
                UPDATE [studio].[ContentRevision]
                SET [State] = N'Published'
                WHERE [Id] = @revisionId AND [WebsiteId] = @websiteId AND [PageId] = @pageId AND [State] = N'Approved'
                  AND [RevisionNumber] = @revisionNumber;
                """;
            Add(update, "@revisionId", snapshot.RevisionId);
            Add(update, "@websiteId", snapshot.WebsiteId);
            Add(update, "@pageId", snapshot.PageId);
            Add(update, "@revisionNumber", snapshot.RevisionNumber);
            if (update.ExecuteNonQuery() != 1)
                throw new DBConcurrencyException("The approved revision changed or is no longer available for publication.");
        }

        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE [studio].[PublishedWebsiteSnapshot]
            SET [WebsiteId] = @websiteId, [RevisionId] = @revisionId,
                [RevisionNumber] = @revisionNumber, [PublishedAtUtc] = @publishedAt, [PublishedBy] = @publishedBy
            WHERE [PageId] = @pageId;
            IF @@ROWCOUNT = 0
                INSERT INTO [studio].[PublishedWebsiteSnapshot]
                    ([Id], [WebsiteId], [PageId], [RevisionId], [RevisionNumber], [PublishedAtUtc], [PublishedBy])
                VALUES (@id, @websiteId, @pageId, @revisionId, @revisionNumber, @publishedAt, @publishedBy);
            """;
        Add(command, "@id", snapshot.Id);
        Add(command, "@websiteId", snapshot.WebsiteId);
        Add(command, "@pageId", snapshot.PageId);
        Add(command, "@revisionId", snapshot.RevisionId);
        Add(command, "@revisionNumber", snapshot.RevisionNumber);
        Add(command, "@publishedAt", snapshot.PublishedAtUtc);
        Add(command, "@publishedBy", snapshot.PublishedBy);
        command.ExecuteNonQuery();
    }


    public Website? GetWebsite(DbConnection connection, Guid websiteId, string tenantId, string applicationInstanceId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT [Id], [TenantId], [ApplicationInstanceId], [Name], [PrimaryHost], [CreatedAtUtc]
            FROM [studio].[Website]
            WHERE [Id] = @id AND [TenantId] = @tenantId AND [ApplicationInstanceId] = @instanceId;
            """;
        Add(command, "@id", websiteId);
        Add(command, "@tenantId", tenantId);
        Add(command, "@instanceId", applicationInstanceId);
        using var reader = command.ExecuteReader();
        return reader.Read()
            ? Website.Create(reader.GetGuid(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.IsDBNull(4) ? "" : reader.GetString(4), reader.GetFieldValue<DateTimeOffset>(5))
            : null;
    }

    public IReadOnlyList<Website> ListWebsites(DbConnection connection, string tenantId, string applicationInstanceId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT [Id], [TenantId], [ApplicationInstanceId], [Name], [PrimaryHost], [CreatedAtUtc]
            FROM [studio].[Website]
            WHERE [TenantId] = @tenantId AND [ApplicationInstanceId] = @instanceId
            ORDER BY [CreatedAtUtc] DESC, [Name], [Id];
            """;
        Add(command, "@tenantId", tenantId);
        Add(command, "@instanceId", applicationInstanceId);
        using var reader = command.ExecuteReader();
        var websites = new List<Website>();
        while (reader.Read())
            websites.Add(Website.Create(reader.GetGuid(0), reader.GetString(1), reader.GetString(2),
                reader.GetString(3), reader.GetString(4), reader.GetFieldValue<DateTimeOffset>(5)));
        return websites;
    }

    public IReadOnlyList<WebsitePage> ListPages(DbConnection connection, Guid websiteId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT [Id], [WebsiteId], [ParentPageId], [Title], [Slug], [SortOrder], [Status]
            FROM [studio].[WebsitePage] WHERE [WebsiteId] = @websiteId ORDER BY [SortOrder], [Title];
            """;
        Add(command, "@websiteId", websiteId);
        using var reader = command.ExecuteReader();
        var pages = new List<WebsitePage>();
        while (reader.Read())
        {
            var page = WebsitePage.Create(reader.GetGuid(0), reader.GetGuid(1),
                reader.IsDBNull(2) ? null : reader.GetGuid(2), reader.GetString(3),
                reader.GetString(4), reader.GetInt32(5));
            if (Enum.TryParse<WebsitePageStatus>(reader.GetString(6), out var status))
                page = page.WithStatus(status);
            pages.Add(page);
        }
        return pages;
    }

    public WebsitePage? GetPage(DbConnection connection, Guid websiteId, Guid pageId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT [Id], [WebsiteId], [ParentPageId], [Title], [Slug], [SortOrder], [Status]
            FROM [studio].[WebsitePage] WHERE [WebsiteId] = @websiteId AND [Id] = @pageId;
            """;
        Add(command, "@websiteId", websiteId);
        Add(command, "@pageId", pageId);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;
        var page = WebsitePage.Create(reader.GetGuid(0), reader.GetGuid(1),
            reader.IsDBNull(2) ? null : reader.GetGuid(2), reader.GetString(3),
            reader.GetString(4), reader.GetInt32(5));
        return Enum.TryParse<WebsitePageStatus>(reader.GetString(6), out var status) ? page.WithStatus(status) : page;
    }

    public void UpdatePage(DbConnection connection, WebsitePage page)
    {
        ArgumentNullException.ThrowIfNull(page);
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        using (var validate = connection.CreateCommand())
        {
            validate.Transaction = transaction;
            validate.CommandText = """
                IF NOT EXISTS (SELECT 1 FROM [studio].[Website] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = @websiteId)
                    THROW 51001, 'Website does not exist.', 1;
                IF @parentId IS NOT NULL AND NOT EXISTS
                    (SELECT 1 FROM [studio].[WebsitePage] WITH (UPDLOCK, HOLDLOCK)
                     WHERE [Id] = @parentId AND [WebsiteId] = @websiteId AND [Id] <> @pageId)
                    THROW 51002, 'Parent page must belong to the same website.', 1;
                DECLARE @cursor uniqueidentifier = @parentId;
                WHILE @cursor IS NOT NULL
                BEGIN
                    IF @cursor = @pageId
                        THROW 51003, 'Page hierarchy cycle detected.', 1;
                    SELECT @cursor = [ParentPageId]
                    FROM [studio].[WebsitePage]
                    WHERE [Id] = @cursor AND [WebsiteId] = @websiteId;
                END;
                """;
            Add(validate, "@websiteId", page.WebsiteId);
            Add(validate, "@parentId", page.ParentPageId);
            Add(validate, "@pageId", page.Id);
            validate.ExecuteNonQuery();
        }
        using (var update = connection.CreateCommand())
        {
            update.Transaction = transaction;
            update.CommandText = """
                UPDATE [studio].[WebsitePage]
                SET [ParentPageId] = @parentId, [Title] = @title, [Slug] = @slug,
                    [SortOrder] = @sortOrder, [Status] = @status
                WHERE [Id] = @pageId AND [WebsiteId] = @websiteId;
                """;
            Add(update, "@parentId", page.ParentPageId);
            Add(update, "@title", page.Title);
            Add(update, "@slug", page.Slug);
            Add(update, "@sortOrder", page.SortOrder);
            Add(update, "@status", page.Status.ToString());
            Add(update, "@pageId", page.Id);
            Add(update, "@websiteId", page.WebsiteId);
            if (update.ExecuteNonQuery() != 1)
                throw new DBConcurrencyException("The page does not exist in this website.");
        }
        transaction.Commit();
    }

    public bool ArchivePage(DbConnection connection, Guid websiteId, Guid pageId)
    {
        using var transaction = connection.BeginTransaction(IsolationLevel.Serializable);
        using var archive = connection.CreateCommand();
        archive.Transaction = transaction;
        archive.CommandText = """
            IF NOT EXISTS (SELECT 1 FROM [studio].[WebsitePage] WITH (UPDLOCK, HOLDLOCK)
                           WHERE [Id] = @pageId AND [WebsiteId] = @websiteId)
                THROW 51006, 'Page does not exist in this website.', 1;
            IF EXISTS (SELECT 1 FROM [studio].[WebsitePage] WITH (UPDLOCK, HOLDLOCK)
                       WHERE [ParentPageId] = @pageId AND [WebsiteId] = @websiteId AND [Status] <> 'Archived')
                SELECT CAST(0 AS bit);
            ELSE
            BEGIN
                UPDATE [studio].[WebsitePage] SET [Status] = 'Archived'
                WHERE [Id] = @pageId AND [WebsiteId] = @websiteId;
                SELECT CAST(1 AS bit);
            END;
            """;
        Add(archive, "@websiteId", websiteId);
        Add(archive, "@pageId", pageId);
        var archived = Convert.ToBoolean(archive.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
        transaction.Commit();
        return archived;
    }

    public IReadOnlyList<WebsiteSection> ListSections(DbConnection connection, Guid websiteId, Guid pageId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT s.[Id], s.[PageId], s.[SectionType], s.[SchemaId], s.[SchemaVersion], s.[SortOrder], s.[ContentJson]
            FROM [studio].[WebsiteSection] s
            INNER JOIN [studio].[WebsitePage] p ON p.[Id] = s.[PageId]
            WHERE p.[WebsiteId] = @websiteId AND p.[Id] = @pageId
            ORDER BY s.[SortOrder], s.[Id];
            """;
        Add(command, "@websiteId", websiteId);
        Add(command, "@pageId", pageId);
        using var reader = command.ExecuteReader();
        var sections = new List<WebsiteSection>();
        while (reader.Read())
            sections.Add(WebsiteSection.Create(reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2),
                reader.GetString(3), reader.GetInt32(4), reader.GetInt32(5), reader.GetString(6)));
        return sections;
    }

    public int NextRevisionNumber(DbConnection connection, DbTransaction transaction, Guid pageId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT ISNULL(MAX([RevisionNumber]), 0) + 1
            FROM [studio].[ContentRevision] WITH (UPDLOCK, HOLDLOCK)
            WHERE [PageId] = @pageId;
            """;
        Add(command, "@pageId", pageId);
        return Convert.ToInt32(command.ExecuteScalar(), System.Globalization.CultureInfo.InvariantCulture);
    }

    private static void Add(DbCommand command, string name, object? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value ?? DBNull.Value;
        command.Parameters.Add(parameter);
    }
}
