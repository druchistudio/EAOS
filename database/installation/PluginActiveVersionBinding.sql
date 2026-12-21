/*
  EAOS Phase 6G.7 — per-application-instance active plugin version binding.
  Applied after PluginVersionManagement.sql. The binding is control-plane state only.
*/
IF OBJECT_ID(N'installation.PluginActiveVersionBinding', N'U') IS NULL
CREATE TABLE installation.PluginActiveVersionBinding
(
    ApplicationInstanceId nvarchar(128) NOT NULL,
    PluginId nvarchar(64) NOT NULL,
    InstallationId uniqueidentifier NOT NULL,
    VersionRecordId uniqueidentifier NOT NULL,
    PluginVersion nvarchar(32) NOT NULL,
    UpdatedAt datetime2(7) NOT NULL CONSTRAINT DF_installation_ActiveVersion_UpdatedAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT PK_installation_PluginActiveVersionBinding PRIMARY KEY(ApplicationInstanceId, PluginId),
    CONSTRAINT FK_installation_ActiveVersion_Installation FOREIGN KEY(InstallationId)
        REFERENCES installation.PluginInstallation(InstallationId),
    CONSTRAINT FK_installation_ActiveVersion_Version FOREIGN KEY(VersionRecordId)
        REFERENCES installation.PluginInstallationVersion(VersionRecordId)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'installation.PluginInstallationVersion') AND name=N'UX_installation_OneCurrentVersion')
    CREATE UNIQUE INDEX UX_installation_OneCurrentVersion
      ON installation.PluginInstallationVersion(InstallationId) WHERE State=N'Current';
GO
/* Reconcile the binding from the authoritative Current version ledger during first deployment. */
INSERT installation.PluginActiveVersionBinding
  (ApplicationInstanceId,PluginId,InstallationId,VersionRecordId,PluginVersion)
SELECT p.ApplicationInstanceId,v.PluginId,v.InstallationId,v.VersionRecordId,v.PluginVersion
FROM installation.PluginInstallationVersion v
JOIN installation.PluginInstallation p ON p.InstallationId=v.InstallationId
WHERE v.State=N'Current'
  AND NOT EXISTS
  (
      SELECT 1 FROM installation.PluginActiveVersionBinding b
      WHERE b.ApplicationInstanceId=p.ApplicationInstanceId AND b.PluginId=v.PluginId
  );
GO
CREATE OR ALTER TRIGGER installation.TR_PluginVersion_ActiveBinding
ON installation.PluginInstallationVersion
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @current TABLE
    (
        ApplicationInstanceId nvarchar(128) NOT NULL,
        PluginId nvarchar(64) NOT NULL,
        InstallationId uniqueidentifier NOT NULL,
        VersionRecordId uniqueidentifier NOT NULL,
        PluginVersion nvarchar(32) NOT NULL
    );
    INSERT @current(ApplicationInstanceId,PluginId,InstallationId,VersionRecordId,PluginVersion)
    SELECT p.ApplicationInstanceId,i.PluginId,i.InstallationId,i.VersionRecordId,i.PluginVersion
    FROM inserted i
    JOIN installation.PluginInstallation p ON p.InstallationId=i.InstallationId
    WHERE i.State=N'Current';

    UPDATE b
       SET InstallationId=c.InstallationId,
           VersionRecordId=c.VersionRecordId,
           PluginVersion=c.PluginVersion,
           UpdatedAt=SYSUTCDATETIME()
    FROM installation.PluginActiveVersionBinding b
    JOIN @current c
      ON c.ApplicationInstanceId=b.ApplicationInstanceId AND c.PluginId=b.PluginId;

    INSERT installation.PluginActiveVersionBinding
      (ApplicationInstanceId,PluginId,InstallationId,VersionRecordId,PluginVersion)
    SELECT c.ApplicationInstanceId,c.PluginId,c.InstallationId,c.VersionRecordId,c.PluginVersion
    FROM @current c
    WHERE NOT EXISTS
    (
        SELECT 1 FROM installation.PluginActiveVersionBinding b WITH (UPDLOCK,HOLDLOCK)
        WHERE b.ApplicationInstanceId=c.ApplicationInstanceId AND b.PluginId=c.PluginId
    );
END;
GO
CREATE OR ALTER TRIGGER installation.TR_PluginActiveVersionBinding_Validate
ON installation.PluginActiveVersionBinding
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted) AND NOT EXISTS (SELECT 1 FROM inserted)
        THROW 51301, 'Active plugin version bindings cannot be deleted.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM inserted b
        LEFT JOIN installation.PluginInstallationVersion v
          ON v.VersionRecordId=b.VersionRecordId
         AND v.InstallationId=b.InstallationId
         AND v.PluginId=b.PluginId
         AND v.PluginVersion=b.PluginVersion
         AND v.State=N'Current'
        LEFT JOIN installation.PluginInstallation p
          ON p.InstallationId=b.InstallationId
         AND p.ApplicationInstanceId=b.ApplicationInstanceId
         AND p.PluginId=b.PluginId
        WHERE v.VersionRecordId IS NULL OR p.InstallationId IS NULL
    )
        THROW 51302, 'Active plugin version binding must reference the Current version for the same application instance and plugin.', 1;
END;
GO
