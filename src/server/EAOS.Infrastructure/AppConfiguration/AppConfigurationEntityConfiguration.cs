using EAOS.Contracts.AppConfiguration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EAOS.Infrastructure.AppConfiguration;

public sealed class AppConfigurationEntryConfiguration : IEntityTypeConfiguration<AppConfigurationEntry>
{
    public const string CaseSensitiveCollation = "Latin1_General_100_BIN2";

    public void Configure(EntityTypeBuilder<AppConfigurationEntry> builder)
    {
        builder.ToTable("AppConfiguration", "saas", table =>
        {
            table.HasCheckConstraint("CK_AppConfiguration_PlatformOwner", "[OwnerType] = N'Platform'");
            table.HasCheckConstraint(
                "CK_AppConfiguration_Scope",
                "([ScopeType] = N'Application' AND [ScopeIdKey] = N'' AND [ScopeId] IS NULL) OR ([ScopeType] IN (N'Module', N'Feature', N'Plugin') AND [ScopeIdKey] <> N'' AND [ScopeId] = [ScopeIdKey])");
            table.HasCheckConstraint(
                "CK_AppConfiguration_Taxonomy",
                "[ScopeType] IN (N'Application', N'Module', N'Feature', N'Plugin') AND [ValueType] IN (N'String', N'Boolean', N'Integer', N'Decimal', N'DateTime', N'Json', N'SecretReference') AND [Status] IN (N'Active', N'Deprecated') AND [SchemaVersion] >= 1");
            table.HasCheckConstraint(
                "CK_AppConfiguration_SecretShape",
                "([ValueType] = N'SecretReference' AND [ConfigurationValue] IS NULL AND [SecretReference] IS NOT NULL) OR ([ValueType] <> N'SecretReference' AND [SecretReference] IS NULL AND [ConfigurationValue] IS NOT NULL)");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.OwnerType).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.OwnerId).HasMaxLength(AppConfigurationLimits.OwnerIdMaxLength).UseCollation(CaseSensitiveCollation).IsRequired();
        builder.Property(x => x.ScopeType).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.ScopeId).HasMaxLength(AppConfigurationLimits.ScopeIdMaxLength).UseCollation(CaseSensitiveCollation);
        builder.Property(x => x.ScopeIdKey).HasMaxLength(AppConfigurationLimits.ScopeIdMaxLength).UseCollation(CaseSensitiveCollation).IsRequired();
        builder.Property(x => x.EnvironmentKey).HasMaxLength(AppConfigurationLimits.EnvironmentKeyMaxLength).UseCollation(CaseSensitiveCollation).IsRequired();
        builder.Property(x => x.ConfigurationKey).HasMaxLength(AppConfigurationLimits.KeyMaxLength).UseCollation(CaseSensitiveCollation).IsRequired();
        builder.Property(x => x.ValueType).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(x => x.ConfigurationValue).HasColumnType("nvarchar(max)");
        builder.Property(x => x.SecretReference).HasMaxLength(AppConfigurationLimits.SecretReferenceMaxLength).UseCollation(CaseSensitiveCollation);
        builder.Property(x => x.SchemaVersion).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.Property(x => x.CreatedAtUtc).HasColumnType("datetimeoffset(7)").IsRequired();
        builder.Property(x => x.CreatedBy).HasMaxLength(AppConfigurationLimits.ActorMaxLength).IsRequired();
        builder.Property(x => x.UpdatedAtUtc).HasColumnType("datetimeoffset(7)").IsRequired();
        builder.Property(x => x.UpdatedBy).HasMaxLength(AppConfigurationLimits.ActorMaxLength).IsRequired();
        builder.Property(x => x.Label).HasMaxLength(AppConfigurationLimits.LabelMaxLength).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(AppConfigurationLimits.DescriptionMaxLength);
        builder.Property(x => x.Category).HasMaxLength(AppConfigurationLimits.CategoryMaxLength);

        builder.HasIndex(x => new { x.OwnerType, x.OwnerId, x.ScopeType, x.ScopeIdKey, x.EnvironmentKey, x.ConfigurationKey })
            .IsUnique()
            .HasDatabaseName("UX_AppConfiguration_Identity");
        builder.HasIndex(x => new { x.OwnerId, x.Status, x.ScopeType })
            .HasDatabaseName("IX_AppConfiguration_OwnerLookup");
    }
}

public sealed class AppConfigurationHistoryEntryConfiguration : IEntityTypeConfiguration<AppConfigurationHistoryEntry>
{
    public void Configure(EntityTypeBuilder<AppConfigurationHistoryEntry> builder)
    {
        builder.ToTable("AppConfigurationHistory", "saas", table =>
        {
            table.HasTrigger("TR_AppConfigurationHistory_AppendOnly");
            table.HasCheckConstraint("CK_AppConfigurationHistory_Operation", "[Operation] IN (N'Created', N'Updated', N'Deprecated')");
        });

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Operation).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(x => x.PreviousValue).HasColumnType("nvarchar(max)");
        builder.Property(x => x.NewValue).HasColumnType("nvarchar(max)");
        builder.Property(x => x.PreviousValueType).HasMaxLength(32);
        builder.Property(x => x.NewValueType).HasMaxLength(32).IsRequired();
        builder.Property(x => x.PreviousStatus).HasMaxLength(16);
        builder.Property(x => x.NewStatus).HasMaxLength(16).IsRequired();
        builder.Property(x => x.PreviousRowVersion).HasColumnType("varbinary(8)");
        builder.Property(x => x.NewRowVersion).HasColumnType("varbinary(8)").IsRequired();
        builder.Property(x => x.ActorId).HasMaxLength(AppConfigurationLimits.ActorMaxLength).IsRequired();
        builder.Property(x => x.OccurredAtUtc).HasColumnType("datetimeoffset(7)").IsRequired();
        builder.Property(x => x.CorrelationId).HasMaxLength(AppConfigurationLimits.CorrelationMaxLength).IsRequired();
        builder.Property(x => x.TraceId).HasMaxLength(AppConfigurationLimits.CorrelationMaxLength).IsRequired();

        builder.HasOne<AppConfigurationEntry>()
            .WithMany()
            .HasForeignKey(x => x.ConfigurationId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_AppConfigurationHistory_AppConfiguration");

        builder.HasIndex(x => new { x.ConfigurationId, x.OccurredAtUtc })
            .HasDatabaseName("IX_AppConfigurationHistory_Configuration");
    }
}
