using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EAOS.Infrastructure.AppConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class AdminExperienceCatalogue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AdminExperienceAsset",
                schema: "saas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OwnerId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    AssetType = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    AssetKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(280)", maxLength: 280, nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminExperienceAsset", x => x.Id);
                    table.CheckConstraint("CK_AdminExperienceAsset_Type", "[AssetType] IN (N'Template', N'Theme', N'VisualTreatment')");
                });

            migrationBuilder.CreateTable(
                name: "AdminExperienceAudit",
                schema: "saas",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    OwnerId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    ActorId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Action = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    AssetType = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                    AssetKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    VersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ApplicationCode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    Scope = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Detail = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminExperienceAudit", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AdminExperienceVersion",
                schema: "saas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Major = table.Column<int>(type: "int", nullable: false),
                    Minor = table.Column<int>(type: "int", nullable: false),
                    Patch = table.Column<int>(type: "int", nullable: false),
                    SchemaVersion = table.Column<int>(type: "int", nullable: false),
                    RuntimeMin = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    RuntimeMaxMajor = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(280)", maxLength: 280, nullable: false),
                    Document = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ReferencesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Checksum = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    BaseVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ValidationSummary = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ValidatedChecksum = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    CreatedBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SubmittedBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PublishedBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ScopeKind = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    ScopeValuesJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DeprecatedBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    DeprecatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RetiredBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    RetiredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReplacementVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminExperienceVersion", x => x.Id);
                    table.CheckConstraint("CK_AdminExperienceVersion_Json", "ISJSON([Document]) = 1 AND ISJSON([ReferencesJson]) = 1");
                    table.CheckConstraint("CK_AdminExperienceVersion_Number", "[Major] >= 0 AND [Minor] >= 0 AND [Patch] >= 0 AND [SchemaVersion] = 1");
                    table.CheckConstraint("CK_AdminExperienceVersion_PublishedScope", "[Status] IN (N'Draft', N'Submitted', N'ValidationFailed', N'Validated') OR [ScopeKind] IS NOT NULL");
                    table.CheckConstraint("CK_AdminExperienceVersion_Scope", "[ScopeKind] IS NULL OR [ScopeKind] IN (N'Platform', N'Applications', N'Restricted')");
                    table.CheckConstraint("CK_AdminExperienceVersion_Status", "[Status] IN (N'Draft', N'Submitted', N'ValidationFailed', N'Validated', N'Published', N'Deprecated', N'Retired')");
                    table.ForeignKey(
                        name: "FK_AdminExperienceVersion_AdminExperienceAsset_AssetId",
                        column: x => x.AssetId,
                        principalSchema: "saas",
                        principalTable: "AdminExperienceAsset",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AdminExperienceApplicationPolicy",
                schema: "saas",
                columns: table => new
                {
                    OwnerId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    ApplicationCode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false, collation: "Latin1_General_100_BIN2"),
                    DefaultTemplateKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    DefaultTemplateVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DefaultThemeKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    DefaultThemeVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    AllowedTemplatesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AllowedThemesJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AllowedTreatmentsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AllowTenantTemplateSelection = table.Column<bool>(type: "bit", nullable: false),
                    AllowTenantThemeCustomization = table.Column<bool>(type: "bit", nullable: false),
                    AllowTenantTreatmentCustomization = table.Column<bool>(type: "bit", nullable: false),
                    AllowUserOverride = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminExperienceApplicationPolicy", x => new { x.OwnerId, x.ApplicationCode });
                    table.ForeignKey(
                        name: "FK_AdminExperienceApplicationPolicy_AdminExperienceVersion_DefaultTemplateVersionId",
                        column: x => x.DefaultTemplateVersionId,
                        principalSchema: "saas",
                        principalTable: "AdminExperienceVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AdminExperienceApplicationPolicy_AdminExperienceVersion_DefaultThemeVersionId",
                        column: x => x.DefaultThemeVersionId,
                        principalSchema: "saas",
                        principalTable: "AdminExperienceVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdminExperienceApplicationPolicy_DefaultTemplateVersionId",
                schema: "saas",
                table: "AdminExperienceApplicationPolicy",
                column: "DefaultTemplateVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_AdminExperienceApplicationPolicy_DefaultThemeVersionId",
                schema: "saas",
                table: "AdminExperienceApplicationPolicy",
                column: "DefaultThemeVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_AdminExperienceAsset_OwnerId_AssetType_AssetKey",
                schema: "saas",
                table: "AdminExperienceAsset",
                columns: new[] { "OwnerId", "AssetType", "AssetKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdminExperienceAudit_OwnerId_AssetType_AssetKey_OccurredAtUtc",
                schema: "saas",
                table: "AdminExperienceAudit",
                columns: new[] { "OwnerId", "AssetType", "AssetKey", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AdminExperienceAudit_OwnerId_OccurredAtUtc",
                schema: "saas",
                table: "AdminExperienceAudit",
                columns: new[] { "OwnerId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AdminExperienceVersion_AssetId_Major_Minor_Patch",
                schema: "saas",
                table: "AdminExperienceVersion",
                columns: new[] { "AssetId", "Major", "Minor", "Patch" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdminExperienceVersion_AssetId_Status",
                schema: "saas",
                table: "AdminExperienceVersion",
                columns: new[] { "AssetId", "Status" });

            // The database enforces the same rules as the application: audit is append-only, and a published version never changes its content.
            migrationBuilder.Sql("""
                CREATE TRIGGER [saas].[TR_AdminExperienceAudit_AppendOnly]
                ON [saas].[AdminExperienceAudit]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    THROW 50002, N'Admin Experience audit is append-only.', 1;
                END;
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER [saas].[TR_AdminExperienceVersion_Immutable]
                ON [saas].[AdminExperienceVersion]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (
                        SELECT 1
                        FROM deleted AS d
                        WHERE d.[Status] IN (N'Published', N'Deprecated', N'Retired')
                          AND NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.[Id] = d.[Id])
                    )
                        THROW 50003, N'Published Admin Experience versions cannot be deleted.', 1;
                    IF EXISTS (
                        SELECT 1
                        FROM inserted AS i
                        INNER JOIN deleted AS d ON i.[Id] = d.[Id]
                        WHERE d.[Status] IN (N'Published', N'Deprecated', N'Retired')
                          AND (
                              i.[AssetId] <> d.[AssetId]
                              OR i.[Major] <> d.[Major] OR i.[Minor] <> d.[Minor] OR i.[Patch] <> d.[Patch]
                              OR i.[Document] <> d.[Document]
                              OR i.[Checksum] <> d.[Checksum]
                              OR i.[Name] <> d.[Name]
                              OR i.[Description] <> d.[Description]
                              OR i.[ReferencesJson] <> d.[ReferencesJson]
                              OR i.[RuntimeMin] <> d.[RuntimeMin]
                              OR i.[RuntimeMaxMajor] <> d.[RuntimeMaxMajor]
                              OR ISNULL(i.[ScopeKind], N'') <> ISNULL(d.[ScopeKind], N'')
                              OR ISNULL(i.[ScopeValuesJson], N'') <> ISNULL(d.[ScopeValuesJson], N'')
                              OR i.[Status] NOT IN (N'Published', N'Deprecated', N'Retired')
                              OR (d.[Status] = N'Retired' AND i.[Status] <> N'Retired')
                              OR (d.[Status] = N'Deprecated' AND i.[Status] = N'Published')
                          )
                    )
                        THROW 50003, N'Published Admin Experience versions are immutable.', 1;
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [saas].[TR_AdminExperienceVersion_Immutable];");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [saas].[TR_AdminExperienceAudit_AppendOnly];");

            migrationBuilder.DropTable(
                name: "AdminExperienceApplicationPolicy",
                schema: "saas");

            migrationBuilder.DropTable(
                name: "AdminExperienceAudit",
                schema: "saas");

            migrationBuilder.DropTable(
                name: "AdminExperienceVersion",
                schema: "saas");

            migrationBuilder.DropTable(
                name: "AdminExperienceAsset",
                schema: "saas");
        }
    }
}
