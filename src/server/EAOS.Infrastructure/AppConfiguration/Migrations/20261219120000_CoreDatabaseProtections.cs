using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EAOS.Infrastructure.AppConfiguration.Migrations
{
    /// <summary>
    /// Additive protection for databases that already applied InitialEaosCore
    /// before that migration installed the model-declared triggers.
    /// Fresh databases receive the same triggers from InitialEaosCore; this
    /// migration creates a trigger only when it is absent.
    /// </summary>
    public partial class CoreDatabaseProtections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            CreateTriggerIfMissing(migrationBuilder, "TR_AppConfigurationHistory_AppendOnly", """
                CREATE TRIGGER [saas].[TR_AppConfigurationHistory_AppendOnly]
                ON [saas].[AppConfigurationHistory]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    THROW 50001, N'AppConfiguration history is append-only.', 1;
                END;
                """);

            CreateTriggerIfMissing(migrationBuilder, "TR_ThemeAudit_AppendOnly", """
                CREATE TRIGGER [saas].[TR_ThemeAudit_AppendOnly]
                ON [saas].[ThemeAudit]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    THROW 50002, N'Theme audit is append-only.', 1;
                END;
                """);

            CreateTriggerIfMissing(migrationBuilder, "TR_ThemeVersion_ImmutablePublished", """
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

            CreateTriggerIfMissing(migrationBuilder, "TR_AdminExperienceAudit_AppendOnly", """
                CREATE TRIGGER [saas].[TR_AdminExperienceAudit_AppendOnly]
                ON [saas].[AdminExperienceAudit]
                AFTER UPDATE, DELETE
                AS
                BEGIN
                    SET NOCOUNT ON;
                    THROW 50002, N'Admin Experience audit is append-only.', 1;
                END;
                """);

            CreateTriggerIfMissing(migrationBuilder, "TR_AdminExperienceVersion_Immutable", """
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
        }

        private static void CreateTriggerIfMissing(MigrationBuilder migrationBuilder, string triggerName, string createSql)
        {
            var escaped = createSql.Replace("'", "''", StringComparison.Ordinal);
            migrationBuilder.Sql($"""
                IF OBJECT_ID(N'[saas].[{triggerName}]', N'TR') IS NULL
                BEGIN
                    EXEC(N'{escaped}');
                END
                """);
        }
    }
}
