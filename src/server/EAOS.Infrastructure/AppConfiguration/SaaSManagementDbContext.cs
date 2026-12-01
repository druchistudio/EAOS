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
    }
}
