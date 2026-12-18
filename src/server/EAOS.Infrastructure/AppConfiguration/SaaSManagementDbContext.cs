using EAOS.Infrastructure.AdminExperience;
using EAOS.Infrastructure.Themes;
using EAOS.SaaSManagement.AdminExperience;
using EAOS.SaaSManagement.Themes;
using Microsoft.EntityFrameworkCore;

namespace EAOS.Infrastructure.AppConfiguration;

public sealed class SaaSManagementDbContext : DbContext
{
    public const string MigrationsHistoryTable = "__SaaSManagementMigrations";
    public const string Schema = "saas";

    public SaaSManagementDbContext(DbContextOptions<SaaSManagementDbContext> options) : base(options)
    {
    }

    public DbSet<AppConfigurationEntry> AppConfigurations => Set<AppConfigurationEntry>();
    public DbSet<AppConfigurationHistoryEntry> AppConfigurationHistory => Set<AppConfigurationHistoryEntry>();
    public DbSet<ThemeRow> ThemeDefinitions => Set<ThemeRow>();
    public DbSet<VersionRow> ThemeVersions => Set<VersionRow>();
    public DbSet<AssignmentRow> ThemeAssignments => Set<AssignmentRow>();
    public DbSet<ThemeAuditRow> ThemeAudits => Set<ThemeAuditRow>();
    public DbSet<AdminAssetRow> AdminExperienceAssets => Set<AdminAssetRow>();
    public DbSet<AdminAssetVersionRow> AdminExperienceVersions => Set<AdminAssetVersionRow>();
    public DbSet<AdminApplicationPolicyRow> AdminExperiencePolicies => Set<AdminApplicationPolicyRow>();
    public DbSet<AdminExperienceAuditRow> AdminExperienceAudits => Set<AdminExperienceAuditRow>();

    public static DbContextOptions<SaaSManagementDbContext> CreateOptions(string connectionString)
    {
        return new DbContextOptionsBuilder<SaaSManagementDbContext>()
            .UseSqlServer(connectionString, sql => sql.MigrationsHistoryTable(MigrationsHistoryTable, Schema))
            .Options;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new AppConfigurationEntryConfiguration());
        modelBuilder.ApplyConfiguration(new AppConfigurationHistoryEntryConfiguration());
        modelBuilder.ApplyConfiguration(new ThemeDefinitionConfiguration());
        modelBuilder.ApplyConfiguration(new ThemeVersionConfiguration());
        modelBuilder.ApplyConfiguration(new ThemeAssignmentConfiguration());
        modelBuilder.ApplyConfiguration(new ThemeAuditConfiguration());
        modelBuilder.ApplyConfiguration(new AdminExperienceAssetConfiguration());
        modelBuilder.ApplyConfiguration(new AdminExperienceVersionConfiguration());
        modelBuilder.ApplyConfiguration(new AdminExperiencePolicyConfiguration());
        modelBuilder.ApplyConfiguration(new AdminExperienceAuditConfiguration());
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        RejectHistoryMutation();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        RejectHistoryMutation();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void RejectHistoryMutation()
    {
        foreach (var entry in ChangeTracker.Entries<AppConfigurationHistoryEntry>())
        {
            if (entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("AppConfiguration history is append-only.");
        }
        foreach (var entry in ChangeTracker.Entries<ThemeAuditRow>())
        {
            if (entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("Theme audit is append-only.");
        }
        foreach (var entry in ChangeTracker.Entries<AdminExperienceAuditRow>())
        {
            if (entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("Admin Experience audit is append-only.");
        }
        foreach (var entry in ChangeTracker.Entries<AdminAssetVersionRow>())
        {
            if (entry.State == EntityState.Added) continue;
            var status = entry.OriginalValues.GetValue<string>(nameof(AdminAssetVersionRow.Status));
            if (!AdminExperienceStatuses.IsImmutable(status)) continue;
            if (entry.State == EntityState.Deleted)
                throw new InvalidOperationException("Published Admin Experience versions are immutable.");
            // Only lifecycle fields may change after publication. The document, its checksum, identity, and scope never do.
            foreach (var column in new[]
            {
                nameof(AdminAssetVersionRow.Document), nameof(AdminAssetVersionRow.Checksum), nameof(AdminAssetVersionRow.Name), nameof(AdminAssetVersionRow.Description),
                nameof(AdminAssetVersionRow.ReferencesJson), nameof(AdminAssetVersionRow.Major), nameof(AdminAssetVersionRow.Minor), nameof(AdminAssetVersionRow.Patch),
                nameof(AdminAssetVersionRow.RuntimeMin), nameof(AdminAssetVersionRow.RuntimeMaxMajor), nameof(AdminAssetVersionRow.ScopeKind), nameof(AdminAssetVersionRow.ScopeValuesJson),
                nameof(AdminAssetVersionRow.AssetId), nameof(AdminAssetVersionRow.PublishedBy), nameof(AdminAssetVersionRow.PublishedAtUtc)
            })
            {
                if (!Equals(entry.OriginalValues[column], entry.CurrentValues[column]))
                    throw new InvalidOperationException("Published Admin Experience versions are immutable.");
            }
            var next = entry.CurrentValues.GetValue<string>(nameof(AdminAssetVersionRow.Status));
            if (!AdminExperienceStatuses.IsImmutable(next) || (status == AdminExperienceStatuses.Retired && next != AdminExperienceStatuses.Retired)
                || (status == AdminExperienceStatuses.Deprecated && next == AdminExperienceStatuses.Published))
                throw new InvalidOperationException("Published Admin Experience versions are immutable.");
        }
        foreach (var entry in ChangeTracker.Entries<VersionRow>())
        {
            if (entry.State == EntityState.Added) continue;
            var status = entry.OriginalValues.GetValue<string>(nameof(VersionRow.Status));
            if (status is not ("Published" or "Archived")) continue;
            if (entry.State == EntityState.Deleted)
                throw new InvalidOperationException("Published theme versions are immutable.");
            var payload = entry.OriginalValues.GetValue<string>(nameof(VersionRow.Payload));
            var number = entry.OriginalValues.GetValue<int>(nameof(VersionRow.VersionNumber));
            if (entry.Entity.Payload != payload || entry.Entity.VersionNumber != number || entry.Entity.Status == "Draft" || entry.Entity.Status == "Validated")
                throw new InvalidOperationException("Published theme versions are immutable.");
            if (status == "Archived" && entry.Entity.Status != "Archived")
                throw new InvalidOperationException("Published theme versions are immutable.");
        }
    }
}
