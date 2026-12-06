using EAOS.SaaSManagement.Themes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EAOS.Infrastructure.Themes;

public sealed class ThemeDefinitionConfiguration : IEntityTypeConfiguration<ThemeRow>
{
    public void Configure(EntityTypeBuilder<ThemeRow> builder)
    {
        builder.ToTable("ThemeDefinition", "saas", table =>
        {
            table.HasCheckConstraint("CK_ThemeDefinition_Owner", "[OwnerType] = N'EAOS' AND [PublishingScope] = N'Global'");
            table.HasCheckConstraint("CK_ThemeDefinition_Lifecycle", "[Lifecycle] IN (N'Draft', N'Published', N'Archived')");
            table.HasCheckConstraint("CK_ThemeDefinition_Applicability", "[Applicability] IN (N'admin', N'cms')");
        });
        builder.HasKey(theme => theme.Id);
        builder.Property(theme => theme.Id).ValueGeneratedNever();
        builder.Property(theme => theme.ThemeKey).HasMaxLength(80).UseCollation("Latin1_General_100_BIN2").IsRequired();
        builder.Property(theme => theme.Name).HasMaxLength(80).IsRequired();
        builder.Property(theme => theme.Description).HasMaxLength(280).IsRequired();
        builder.Property(theme => theme.OwnerType).HasMaxLength(16).IsRequired();
        builder.Property(theme => theme.OwnerId).HasMaxLength(64).UseCollation("Latin1_General_100_BIN2").IsRequired();
        builder.Property(theme => theme.PublishingScope).HasMaxLength(16).IsRequired();
        builder.Property(theme => theme.Applicability).HasMaxLength(16).IsRequired();
        builder.Property(theme => theme.Lifecycle).HasMaxLength(16).IsRequired();
        builder.Property(theme => theme.Token).IsRowVersion().HasColumnName("RowVersion");
        builder.Property(theme => theme.CreatedBy).HasMaxLength(64).IsRequired();
        builder.Property(theme => theme.UpdatedBy).HasMaxLength(64).IsRequired();
        builder.HasIndex(theme => new { theme.OwnerId, theme.ThemeKey }).IsUnique();
    }
}

public sealed class ThemeVersionConfiguration : IEntityTypeConfiguration<VersionRow>
{
    public void Configure(EntityTypeBuilder<VersionRow> builder)
    {
        builder.ToTable("ThemeVersion", "saas", table =>
        {
            table.HasTrigger("TR_ThemeVersion_ImmutablePublished");
            table.HasCheckConstraint("CK_ThemeVersion_Status", "[Status] IN (N'Draft', N'Validated', N'Published', N'Archived')");
            table.HasCheckConstraint("CK_ThemeVersion_Schema", "[SchemaVersion] = 1 AND [ProfileVersion] = 1 AND [VersionNumber] >= 1");
        });
        builder.HasKey(version => version.Id);
        builder.Property(version => version.Id).ValueGeneratedNever();
        builder.Property(version => version.Payload).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(version => version.Status).HasMaxLength(16).IsRequired();
        builder.Property(version => version.ValidationSummary).HasColumnType("nvarchar(max)");
        builder.Property(version => version.ValidationPayloadHash).HasMaxLength(64);
        builder.Property(version => version.Token).IsRowVersion().HasColumnName("RowVersion");
        builder.Property(version => version.CreatedBy).HasMaxLength(64).IsRequired();
        builder.Property(version => version.PublishedBy).HasMaxLength(64);
        builder.HasIndex(version => new { version.ThemeDefinitionId, version.VersionNumber }).IsUnique();
        builder.HasOne<ThemeRow>().WithMany().HasForeignKey(version => version.ThemeDefinitionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ThemeAssignmentConfiguration : IEntityTypeConfiguration<AssignmentRow>
{
    public void Configure(EntityTypeBuilder<AssignmentRow> builder)
    {
        builder.ToTable("ThemeAssignment", "saas");
        builder.HasKey(assignment => assignment.OwnerId);
        builder.Property(assignment => assignment.OwnerId).HasMaxLength(64).UseCollation("Latin1_General_100_BIN2");
        builder.Property(assignment => assignment.Token).IsRowVersion().HasColumnName("RowVersion");
        builder.Property(assignment => assignment.UpdatedBy).HasMaxLength(64).IsRequired();
        builder.HasOne<ThemeRow>().WithMany().HasForeignKey(assignment => assignment.ThemeDefinitionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<VersionRow>().WithMany().HasForeignKey(assignment => assignment.ThemeVersionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ThemeAuditConfiguration : IEntityTypeConfiguration<ThemeAuditRow>
{
    public void Configure(EntityTypeBuilder<ThemeAuditRow> builder)
    {
        builder.ToTable("ThemeAudit", "saas", table => table.HasTrigger("TR_ThemeAudit_AppendOnly"));
        builder.HasKey(audit => audit.Id);
        builder.Property(audit => audit.Id).UseIdentityColumn();
        builder.Property(audit => audit.ActorId).HasMaxLength(64).IsRequired();
        builder.Property(audit => audit.OwnerId).HasMaxLength(64).UseCollation("Latin1_General_100_BIN2").IsRequired();
        builder.Property(audit => audit.Action).HasMaxLength(64).IsRequired();
        builder.Property(audit => audit.ThemeKey).HasMaxLength(80).IsRequired();
        builder.Property(audit => audit.Detail).HasMaxLength(280).IsRequired();
        builder.HasIndex(audit => new { audit.OwnerId, audit.ThemeKey, audit.OccurredAtUtc });
    }
}
