using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EAOS.Infrastructure.AppConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class InitialSaaSManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "saas");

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
                    table.CheckConstraint("CK_AdminExperienceAsset_Type", "[AssetType] IN (N'Template', N'Theme', N'VisualTreatment', N'Element', N'Block')");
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
                name: "AppConfiguration",
                schema: "saas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OwnerType = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    OwnerId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    ScopeType = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    ScopeId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true, collation: "Latin1_General_100_BIN2"),
                    ScopeIdKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    EnvironmentKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, collation: "Latin1_General_100_BIN2"),
                    ConfigurationKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false, collation: "Latin1_General_100_BIN2"),
                    ValueType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ConfigurationValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecretReference = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true, collation: "Latin1_General_100_BIN2"),
                    SchemaVersion = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Label = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppConfiguration", x => x.Id);
                    table.CheckConstraint("CK_AppConfiguration_PlatformOwner", "[OwnerType] = N'Platform'");
                    table.CheckConstraint("CK_AppConfiguration_Scope", "([ScopeType] = N'Application' AND [ScopeIdKey] = N'' AND [ScopeId] IS NULL) OR ([ScopeType] IN (N'Module', N'Feature', N'Plugin') AND [ScopeIdKey] <> N'' AND [ScopeId] = [ScopeIdKey])");
                    table.CheckConstraint("CK_AppConfiguration_SecretShape", "([ValueType] = N'SecretReference' AND [ConfigurationValue] IS NULL AND [SecretReference] IS NOT NULL) OR ([ValueType] <> N'SecretReference' AND [SecretReference] IS NULL AND [ConfigurationValue] IS NOT NULL)");
                    table.CheckConstraint("CK_AppConfiguration_Taxonomy", "[ScopeType] IN (N'Application', N'Module', N'Feature', N'Plugin') AND [ValueType] IN (N'String', N'Boolean', N'Integer', N'Decimal', N'DateTime', N'Json', N'SecretReference') AND [Status] IN (N'Active', N'Deprecated') AND [SchemaVersion] >= 1");
                });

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
                name: "AppConfigurationHistory",
                schema: "saas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConfigurationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Operation = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    PreviousValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PreviousSecretReferenceConfigured = table.Column<bool>(type: "bit", nullable: false),
                    NewSecretReferenceConfigured = table.Column<bool>(type: "bit", nullable: false),
                    PreviousSchemaVersion = table.Column<int>(type: "int", nullable: true),
                    NewSchemaVersion = table.Column<int>(type: "int", nullable: false),
                    PreviousValueType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    NewValueType = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    PreviousStatus = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: true),
                    NewStatus = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    PreviousRowVersion = table.Column<byte[]>(type: "varbinary(8)", nullable: true),
                    NewRowVersion = table.Column<byte[]>(type: "varbinary(8)", nullable: false),
                    ActorId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    CorrelationId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TraceId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppConfigurationHistory", x => x.Id);
                    table.CheckConstraint("CK_AppConfigurationHistory_Operation", "[Operation] IN (N'Created', N'Updated', N'Deprecated')");
                    table.ForeignKey(
                        name: "FK_AppConfigurationHistory_AppConfiguration",
                        column: x => x.ConfigurationId,
                        principalSchema: "saas",
                        principalTable: "AppConfiguration",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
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
                    AllowTenantThemeSelection = table.Column<bool>(type: "bit", nullable: false),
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

            migrationBuilder.CreateIndex(
                name: "IX_AppConfiguration_OwnerLookup",
                schema: "saas",
                table: "AppConfiguration",
                columns: new[] { "OwnerId", "Status", "ScopeType" });

            migrationBuilder.CreateIndex(
                name: "UX_AppConfiguration_Identity",
                schema: "saas",
                table: "AppConfiguration",
                columns: new[] { "OwnerType", "OwnerId", "ScopeType", "ScopeIdKey", "EnvironmentKey", "ConfigurationKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AppConfigurationHistory_Configuration",
                schema: "saas",
                table: "AppConfigurationHistory",
                columns: new[] { "ConfigurationId", "OccurredAtUtc" });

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

            migrationBuilder.Sql(
                """
                CREATE TRIGGER [saas].[TR_AppConfigurationHistory_AppendOnly]
                ON [saas].[AppConfigurationHistory]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    THROW 50001, N'AppConfiguration history is append-only.', 1;
                END;
                """);

            migrationBuilder.Sql(
                """
                CREATE TRIGGER [saas].[TR_ThemeAudit_AppendOnly]
                ON [saas].[ThemeAudit]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    THROW 50002, N'Theme audit is append-only.', 1;
                END;
                """);

            migrationBuilder.Sql(
                """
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

            migrationBuilder.Sql(
                """
                CREATE TRIGGER [saas].[TR_AdminExperienceAudit_AppendOnly]
                ON [saas].[AdminExperienceAudit]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    THROW 50002, N'Admin Experience audit is append-only.', 1;
                END;
                """);

            migrationBuilder.Sql(
                """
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
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [saas].[TR_ThemeVersion_ImmutablePublished];");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [saas].[TR_ThemeAudit_AppendOnly];");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [saas].[TR_AppConfigurationHistory_AppendOnly];");

            migrationBuilder.DropTable(
                name: "AdminExperienceApplicationPolicy",
                schema: "saas");

            migrationBuilder.DropTable(
                name: "AdminExperienceAudit",
                schema: "saas");

            migrationBuilder.DropTable(
                name: "AppConfigurationHistory",
                schema: "saas");

            migrationBuilder.DropTable(
                name: "ThemeAssignment",
                schema: "saas");

            migrationBuilder.DropTable(
                name: "ThemeAudit",
                schema: "saas");

            migrationBuilder.DropTable(
                name: "AdminExperienceVersion",
                schema: "saas");

            migrationBuilder.DropTable(
                name: "AppConfiguration",
                schema: "saas");

            migrationBuilder.DropTable(
                name: "ThemeVersion",
                schema: "saas");

            migrationBuilder.DropTable(
                name: "AdminExperienceAsset",
                schema: "saas");

            migrationBuilder.DropTable(
                name: "ThemeDefinition",
                schema: "saas");
        }
    }
}
