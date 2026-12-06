using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EAOS.Infrastructure.AppConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class AdminThemeCatalogue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ThemeAudit",
                schema: "saas",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ActorId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    OwnerId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Action = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ThemeKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: true),
                    Detail = table.Column<string>(type: "nvarchar(280)", maxLength: 280, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThemeAudit", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ThemeDefinition",
                schema: "saas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ThemeKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false, collation: "Latin1_General_100_BIN2"),
                    Name = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(280)", maxLength: 280, nullable: false),
                    OwnerType = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    OwnerId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    PublishingScope = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Applicability = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Lifecycle = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    CurrentDraftVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PublishedVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThemeDefinition", x => x.Id);
                    table.CheckConstraint("CK_ThemeDefinition_Applicability", "[Applicability] IN (N'admin', N'cms')");
                    table.CheckConstraint("CK_ThemeDefinition_Lifecycle", "[Lifecycle] IN (N'Draft', N'Published', N'Archived')");
                    table.CheckConstraint("CK_ThemeDefinition_Owner", "[OwnerType] = N'EAOS' AND [PublishingScope] = N'Global'");
                });

            migrationBuilder.CreateTable(
                name: "ThemeVersion",
                schema: "saas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ThemeDefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    SchemaVersion = table.Column<int>(type: "int", nullable: false),
                    ProfileVersion = table.Column<int>(type: "int", nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    ValidationSummary = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ValidationPayloadHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    PublishedBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThemeVersion", x => x.Id);
                    table.CheckConstraint("CK_ThemeVersion_Schema", "[SchemaVersion] = 1 AND [ProfileVersion] = 1 AND [VersionNumber] >= 1");
                    table.CheckConstraint("CK_ThemeVersion_Status", "[Status] IN (N'Draft', N'Validated', N'Published', N'Archived')");
                    table.ForeignKey(
                        name: "FK_ThemeVersion_ThemeDefinition_ThemeDefinitionId",
                        column: x => x.ThemeDefinitionId,
                        principalSchema: "saas",
                        principalTable: "ThemeDefinition",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ThemeAssignment",
                schema: "saas",
                columns: table => new
                {
                    OwnerId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    ThemeDefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ThemeVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThemeAssignment", x => x.OwnerId);
                    table.ForeignKey(
                        name: "FK_ThemeAssignment_ThemeDefinition_ThemeDefinitionId",
                        column: x => x.ThemeDefinitionId,
                        principalSchema: "saas",
                        principalTable: "ThemeDefinition",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ThemeAssignment_ThemeVersion_ThemeVersionId",
                        column: x => x.ThemeVersionId,
                        principalSchema: "saas",
                        principalTable: "ThemeVersion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ThemeAssignment_ThemeDefinitionId",
                schema: "saas",
                table: "ThemeAssignment",
                column: "ThemeDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_ThemeAssignment_ThemeVersionId",
                schema: "saas",
                table: "ThemeAssignment",
                column: "ThemeVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_ThemeAudit_OwnerId_ThemeKey_OccurredAtUtc",
                schema: "saas",
                table: "ThemeAudit",
                columns: new[] { "OwnerId", "ThemeKey", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ThemeDefinition_OwnerId_ThemeKey",
                schema: "saas",
                table: "ThemeDefinition",
                columns: new[] { "OwnerId", "ThemeKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThemeVersion_ThemeDefinitionId_VersionNumber",
                schema: "saas",
                table: "ThemeVersion",
                columns: new[] { "ThemeDefinitionId", "VersionNumber" },
                unique: true);

            migrationBuilder.Sql("""
                CREATE TRIGGER [saas].[TR_ThemeAudit_AppendOnly]
                ON [saas].[ThemeAudit]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    THROW 50002, N'Theme audit is append-only.', 1;
                END;
                """);
            migrationBuilder.Sql("""
                CREATE TRIGGER [saas].[TR_ThemeVersion_ImmutablePublished]
                ON [saas].[ThemeVersion]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    IF EXISTS (
                        SELECT 1
                        FROM inserted AS i
                        INNER JOIN deleted AS d ON i.Id = d.Id
                        WHERE d.Status IN (N'Published', N'Archived')
                          AND (
                            i.Payload <> d.Payload
                            OR i.VersionNumber <> d.VersionNumber
                            OR i.ThemeDefinitionId <> d.ThemeDefinitionId
                            OR (d.Status = N'Archived' AND i.Status <> N'Archived')
                            OR (d.Status = N'Published' AND i.Status NOT IN (N'Published', N'Archived'))
                          )
                    )
                    OR EXISTS (SELECT 1 FROM deleted AS d WHERE d.Status IN (N'Published', N'Archived') AND NOT EXISTS (SELECT 1 FROM inserted AS i WHERE i.Id = d.Id))
                        THROW 50003, N'Published theme versions are immutable.', 1;
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [saas].[TR_ThemeVersion_ImmutablePublished];");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [saas].[TR_ThemeAudit_AppendOnly];");

            migrationBuilder.DropTable(
                name: "ThemeAssignment",
                schema: "saas");

            migrationBuilder.DropTable(
                name: "ThemeAudit",
                schema: "saas");

            migrationBuilder.DropTable(
                name: "ThemeVersion",
                schema: "saas");

            migrationBuilder.DropTable(
                name: "ThemeDefinition",
                schema: "saas");
        }
    }
}
