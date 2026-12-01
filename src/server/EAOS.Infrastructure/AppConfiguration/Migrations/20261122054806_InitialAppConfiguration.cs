using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EAOS.Infrastructure.AppConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class InitialAppConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "saas");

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS [saas].[TR_AppConfigurationHistory_AppendOnly];");

            migrationBuilder.DropTable(
                name: "AppConfigurationHistory",
                schema: "saas");

            migrationBuilder.DropTable(
                name: "AppConfiguration",
                schema: "saas");
        }
    }
}
