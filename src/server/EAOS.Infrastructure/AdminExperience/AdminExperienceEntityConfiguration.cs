using EAOS.SaaSManagement.AdminExperience;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EAOS.Infrastructure.AdminExperience;

/// <summary>
/// Platform catalogue tables for Admin Experience and Studio Elements/Blocks. They live in the SaaS management database, schema `saas`.
/// They are separate from tenant data and from the Commerce and Academy tables.
/// </summary>
public sealed class AdminExperienceAssetConfiguration : IEntityTypeConfiguration<AdminAssetRow>
{
    public void Configure(EntityTypeBuilder<AdminAssetRow> builder)
    {
        builder.ToTable("AdminExperienceAsset", "saas", table =>
            table.HasCheckConstraint("CK_AdminExperienceAsset_Type", "[AssetType] IN (N'Template', N'Theme', N'VisualTreatment', N'Element', N'Block')"));
        builder.HasKey(asset => asset.Id);
        builder.Property(asset => asset.Id).ValueGeneratedNever();
        builder.Property(asset => asset.OwnerId).HasMaxLength(64).UseCollation("Latin1_General_100_BIN2").IsRequired();
        builder.Property(asset => asset.AssetType).HasMaxLength(24).IsRequired();
        builder.Property(asset => asset.AssetKey).HasMaxLength(64).UseCollation("Latin1_General_100_BIN2").IsRequired();
        builder.Property(asset => asset.Name).HasMaxLength(80).IsRequired();
        builder.Property(asset => asset.Description).HasMaxLength(280).IsRequired();
        builder.Property(asset => asset.CreatedBy).HasMaxLength(64).IsRequired();
        builder.Property(asset => asset.UpdatedBy).HasMaxLength(64).IsRequired();
        builder.Property(asset => asset.Token).IsRowVersion().HasColumnName("RowVersion");
        builder.HasIndex(asset => new { asset.OwnerId, asset.AssetType, asset.AssetKey }).IsUnique();
    }
}

public sealed class AdminExperienceVersionConfiguration : IEntityTypeConfiguration<AdminAssetVersionRow>
{
    public void Configure(EntityTypeBuilder<AdminAssetVersionRow> builder)
    {
        builder.ToTable("AdminExperienceVersion", "saas", table =>
        {
            table.HasTrigger("TR_AdminExperienceVersion_Immutable");
            table.HasCheckConstraint("CK_AdminExperienceVersion_Status", "[Status] IN (N'Draft', N'Submitted', N'ValidationFailed', N'Validated', N'Published', N'Deprecated', N'Retired')");
            table.HasCheckConstraint("CK_AdminExperienceVersion_Number", "[Major] >= 0 AND [Minor] >= 0 AND [Patch] >= 0 AND [SchemaVersion] = 1");
            table.HasCheckConstraint("CK_AdminExperienceVersion_Scope", "[ScopeKind] IS NULL OR [ScopeKind] IN (N'Platform', N'Applications', N'Restricted')");
            table.HasCheckConstraint("CK_AdminExperienceVersion_PublishedScope", "[Status] IN (N'Draft', N'Submitted', N'ValidationFailed', N'Validated') OR [ScopeKind] IS NOT NULL");
            table.HasCheckConstraint("CK_AdminExperienceVersion_Json", "ISJSON([Document]) = 1 AND ISJSON([ReferencesJson]) = 1");
        });
        builder.HasKey(version => version.Id);
        builder.Property(version => version.Id).ValueGeneratedNever();
        builder.Property(version => version.RuntimeMin).HasMaxLength(16).IsRequired();
        builder.Property(version => version.Name).HasMaxLength(80).IsRequired();
        builder.Property(version => version.Description).HasMaxLength(280).IsRequired();
        builder.Property(version => version.Document).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(version => version.ReferencesJson).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(version => version.Checksum).HasMaxLength(64).IsRequired();
        builder.Property(version => version.Status).HasMaxLength(24).IsRequired();
        builder.Property(version => version.ValidationSummary).HasMaxLength(1000);
        builder.Property(version => version.ValidatedChecksum).HasMaxLength(64);
        builder.Property(version => version.CreatedBy).HasMaxLength(64).IsRequired();
        builder.Property(version => version.SubmittedBy).HasMaxLength(64);
        builder.Property(version => version.PublishedBy).HasMaxLength(64);
        builder.Property(version => version.DeprecatedBy).HasMaxLength(64);
        builder.Property(version => version.RetiredBy).HasMaxLength(64);
        builder.Property(version => version.ScopeKind).HasMaxLength(16);
        builder.Property(version => version.ScopeValuesJson).HasColumnType("nvarchar(max)");
        builder.Property(version => version.Token).IsRowVersion().HasColumnName("RowVersion");
        builder.Ignore(version => version.SemanticVersion);
        builder.HasIndex(version => new { version.AssetId, version.Major, version.Minor, version.Patch }).IsUnique();
        builder.HasIndex(version => new { version.AssetId, version.Status });
        builder.HasOne<AdminAssetRow>().WithMany().HasForeignKey(version => version.AssetId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AdminExperiencePolicyConfiguration : IEntityTypeConfiguration<AdminApplicationPolicyRow>
{
    public void Configure(EntityTypeBuilder<AdminApplicationPolicyRow> builder)
    {
        builder.ToTable("AdminExperienceApplicationPolicy", "saas");
        builder.HasKey(policy => new { policy.OwnerId, policy.ApplicationCode });
        builder.Property(policy => policy.OwnerId).HasMaxLength(64).UseCollation("Latin1_General_100_BIN2");
        builder.Property(policy => policy.ApplicationCode).HasMaxLength(32).UseCollation("Latin1_General_100_BIN2");
        builder.Property(policy => policy.DefaultTemplateKey).HasMaxLength(64);
        builder.Property(policy => policy.DefaultThemeKey).HasMaxLength(64);
        builder.Property(policy => policy.AllowedTemplatesJson).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(policy => policy.AllowedThemesJson).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(policy => policy.AllowedTreatmentsJson).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(policy => policy.UpdatedBy).HasMaxLength(64).IsRequired();
        builder.Property(policy => policy.Token).IsRowVersion().HasColumnName("RowVersion");
        // A default is always one exact published version. The foreign key keeps a default from pointing at a version that does not exist.
        builder.HasOne<AdminAssetVersionRow>().WithMany().HasForeignKey(policy => policy.DefaultTemplateVersionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AdminAssetVersionRow>().WithMany().HasForeignKey(policy => policy.DefaultThemeVersionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AdminExperienceAuditConfiguration : IEntityTypeConfiguration<AdminExperienceAuditRow>
{
    public void Configure(EntityTypeBuilder<AdminExperienceAuditRow> builder)
    {
        builder.ToTable("AdminExperienceAudit", "saas", table => table.HasTrigger("TR_AdminExperienceAudit_AppendOnly"));
        builder.HasKey(audit => audit.Id);
        builder.Property(audit => audit.Id).UseIdentityColumn();
        builder.Property(audit => audit.OwnerId).HasMaxLength(64).UseCollation("Latin1_General_100_BIN2").IsRequired();
        builder.Property(audit => audit.ActorId).HasMaxLength(64).IsRequired();
        builder.Property(audit => audit.Action).HasMaxLength(64).IsRequired();
        builder.Property(audit => audit.AssetType).HasMaxLength(24);
        builder.Property(audit => audit.AssetKey).HasMaxLength(64);
        builder.Property(audit => audit.ApplicationCode).HasMaxLength(32);
        builder.Property(audit => audit.Scope).HasMaxLength(512);
        builder.Property(audit => audit.Outcome).HasMaxLength(16).IsRequired();
        builder.Property(audit => audit.Detail).HasMaxLength(1000).IsRequired();
        builder.HasIndex(audit => new { audit.OwnerId, audit.OccurredAtUtc });
        builder.HasIndex(audit => new { audit.OwnerId, audit.AssetType, audit.AssetKey, audit.OccurredAtUtc });
    }
}
