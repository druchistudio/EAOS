using EAOS.Infrastructure.AppConfiguration;
using EAOS.SaaSManagement.Themes;
using Microsoft.EntityFrameworkCore;

namespace EAOS.Infrastructure.Themes;

public sealed class EfThemeCatalogueStore : IThemeCatalogueStore
{
    private readonly SaaSManagementDbContext _database;

    public EfThemeCatalogueStore(SaaSManagementDbContext database) => _database = database;
    public bool DatabaseConfigured => true;

    public async Task<ThemeCatalogueRead> ReadAsync(string ownerId, CancellationToken cancellationToken)
    {
        var themes = await _database.ThemeDefinitions.AsNoTracking().Where(theme => theme.OwnerId == ownerId).ToListAsync(cancellationToken);
        var ids = themes.Select(theme => theme.Id).ToArray();
        var versions = await _database.ThemeVersions.AsNoTracking().Where(version => ids.Contains(version.ThemeDefinitionId)).ToListAsync(cancellationToken);
        var assignment = await _database.ThemeAssignments.AsNoTracking().FirstOrDefaultAsync(item => item.OwnerId == ownerId, cancellationToken);
        return new ThemeCatalogueRead { Themes = themes, Versions = versions, Assignment = assignment };
    }

    public async Task<IReadOnlyList<ThemeAuditRow>> ReadAuditsAsync(string ownerId, CancellationToken cancellationToken)
        => await _database.ThemeAudits.AsNoTracking().Where(audit => audit.OwnerId == ownerId).OrderByDescending(audit => audit.OccurredAtUtc).Take(100).ToListAsync(cancellationToken);

    public async Task<ThemeCatalogueRead?> TryWriteAsync(string ownerId, ThemeCatalogueRead before, ThemeCatalogueRead after, ThemeAuditRow audit, CancellationToken cancellationToken)
    {
        var themes = await _database.ThemeDefinitions.Where(theme => theme.OwnerId == ownerId).ToListAsync(cancellationToken);
        var ids = themes.Select(theme => theme.Id).ToArray();
        var versions = await _database.ThemeVersions.Where(version => ids.Contains(version.ThemeDefinitionId)).ToListAsync(cancellationToken);
        var assignment = await _database.ThemeAssignments.FirstOrDefaultAsync(item => item.OwnerId == ownerId, cancellationToken);
        if (!Matches(themes, versions, assignment, before)) return null;
        foreach (var version in versions.Where(version => version.Status is "Published" or "Archived"))
        {
            var next = after.Versions.FirstOrDefault(item => item.Id == version.Id);
            if (next is null || next.Payload != version.Payload || next.VersionNumber != version.VersionNumber)
                throw new InvalidOperationException("Published theme versions are immutable.");
        }
        foreach (var version in after.Versions)
        {
            var tracked = versions.FirstOrDefault(item => item.Id == version.Id);
            if (tracked is null)
            {
                version.Token = [];
                _database.ThemeVersions.Add(version);
            }
            else
            {
                tracked.Payload = version.Payload;
                tracked.Status = version.Status;
                tracked.ValidationSummary = version.ValidationSummary;
                tracked.ValidationPayloadHash = version.ValidationPayloadHash;
                tracked.PublishedAtUtc = version.PublishedAtUtc;
                tracked.PublishedBy = version.PublishedBy;
            }
        }
        foreach (var tracked in versions.Where(version => after.Versions.All(item => item.Id != version.Id)))
        {
            if (tracked.Status is "Published" or "Archived")
                throw new InvalidOperationException("Published theme versions are immutable.");
            _database.ThemeVersions.Remove(tracked);
        }
        foreach (var theme in after.Themes)
        {
            var tracked = themes.FirstOrDefault(item => item.Id == theme.Id);
            if (tracked is null)
            {
                theme.Token = [];
                _database.ThemeDefinitions.Add(theme);
            }
            else
            {
                tracked.Name = theme.Name;
                tracked.Description = theme.Description;
                tracked.Applicability = theme.Applicability;
                tracked.Lifecycle = theme.Lifecycle;
                tracked.CurrentDraftVersionId = theme.CurrentDraftVersionId;
                tracked.PublishedVersionId = theme.PublishedVersionId;
                tracked.UpdatedAtUtc = theme.UpdatedAtUtc;
                tracked.UpdatedBy = theme.UpdatedBy;
            }
        }
        foreach (var tracked in themes.Where(theme => after.Themes.All(item => item.Id != theme.Id)))
            _database.ThemeDefinitions.Remove(tracked);
        if (after.Assignment is null)
        {
            if (assignment is not null) _database.ThemeAssignments.Remove(assignment);
        }
        else if (assignment is null)
        {
            after.Assignment.Token = [];
            _database.ThemeAssignments.Add(after.Assignment);
        }
        else
        {
            assignment.ThemeDefinitionId = after.Assignment.ThemeDefinitionId;
            assignment.ThemeVersionId = after.Assignment.ThemeVersionId;
            assignment.UpdatedAtUtc = after.Assignment.UpdatedAtUtc;
            assignment.UpdatedBy = after.Assignment.UpdatedBy;
        }
        try
        {
            await _database.SaveChangesAsync(cancellationToken);
            _database.ThemeAudits.Add(audit);
            await _database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return null;
        }
        return await ReadAsync(ownerId, cancellationToken);
    }

    private static bool Matches(List<ThemeRow> themes, List<VersionRow> versions, AssignmentRow? assignment, ThemeCatalogueRead before)
    {
        if (themes.Count != before.Themes.Count || versions.Count != before.Versions.Count) return false;
        foreach (var theme in before.Themes)
        {
            var actual = themes.FirstOrDefault(item => item.Id == theme.Id);
            if (actual is null || !actual.Token.SequenceEqual(theme.Token)) return false;
        }
        foreach (var version in before.Versions)
        {
            var actual = versions.FirstOrDefault(item => item.Id == version.Id);
            if (actual is null || !actual.Token.SequenceEqual(version.Token)) return false;
        }
        if ((assignment is null) != (before.Assignment is null)) return false;
        return assignment is null || before.Assignment is null || assignment.Token.SequenceEqual(before.Assignment.Token);
    }
}
