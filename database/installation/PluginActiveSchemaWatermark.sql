/*
  Current-version schema watermark is mutable operational state, separate from immutable
  PluginInstallationVersion.MigrationWatermark provenance. Promotion updates this row in the
  same transaction as Current/Previous version states; the binding trigger observes that promotion.
*/
IF SCHEMA_ID(N'installation') IS NULL
    THROW 51410, 'Plugin installation schema is required before active schema watermark deployment.', 1;
GO

IF OBJECT_ID(N'installation.PluginActiveSchemaWatermark', N'U') IS NULL
CREATE TABLE installation.PluginActiveSchemaWatermark
(
    InstallationId uniqueidentifier NOT NULL,
    PluginId nvarchar(64) NOT NULL,
    CurrentVersionRecordId uniqueidentifier NOT NULL,
    SchemaVersion nvarchar(64) NOT NULL,
    MigrationWatermark bigint NOT NULL,
    UpdatedAt datetime2(7) NOT NULL,
    CONSTRAINT PK_installation_PluginActiveSchemaWatermark PRIMARY KEY(InstallationId,PluginId),
    CONSTRAINT FK_installation_ActiveSchemaWatermark_Version FOREIGN KEY(CurrentVersionRecordId)
        REFERENCES installation.PluginInstallationVersion(VersionRecordId),
    CONSTRAINT CK_installation_ActiveSchemaWatermark_Watermark CHECK(MigrationWatermark >= 0)
);
GO

CREATE OR ALTER TRIGGER installation.TR_PluginActiveSchemaWatermark_Identity
ON installation.PluginActiveSchemaWatermark
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS
    (
        SELECT 1
        FROM inserted i
        JOIN installation.PluginInstallationVersion v ON v.VersionRecordId=i.CurrentVersionRecordId
        WHERE v.InstallationId<>i.InstallationId
           OR v.PluginId<>i.PluginId
           OR v.State<>N'Current'
    )
        THROW 51411, 'Active schema watermark must reference the Current version of the same installation and plugin.', 1;
END;
GO

CREATE OR ALTER TRIGGER installation.TR_PluginActiveSchemaWatermark_NoDelete
ON installation.PluginActiveSchemaWatermark
INSTEAD OF DELETE
AS
    THROW 51412, 'Active plugin schema watermark records cannot be deleted.', 1;
GO
