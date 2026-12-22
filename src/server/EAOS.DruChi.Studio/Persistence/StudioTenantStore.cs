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
        using var command = connection.CreateCommand();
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
        using var command = connection.CreateCommand();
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
                WHERE [Id] = @revisionId AND [PageId] = @pageId AND [State] = N'Approved'
                  AND [RevisionNumber] = @revisionNumber;
                """;
            Add(update, "@revisionId", snapshot.RevisionId);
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

    private static void Add(DbCommand command, string name, object? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value ?? DBNull.Value;
        command.Parameters.Add(parameter);
    }
}
