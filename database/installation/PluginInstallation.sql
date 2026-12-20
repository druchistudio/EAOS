/*
  EAOS Plugin Installation control-plane migration source.
  Embedded and applied by EAOS.Host startup migration runner to SaaSManagementDB.
  Stores control-plane state only; it does not execute package content.
*/
IF SCHEMA_ID(N'installation') IS NULL EXEC(N'CREATE SCHEMA installation AUTHORIZATION dbo');
GO
IF OBJECT_ID(N'installation.PluginInstallation', N'U') IS NULL
CREATE TABLE installation.PluginInstallation
(
    InstallationId uniqueidentifier NOT NULL CONSTRAINT PK_installation_PluginInstallation PRIMARY KEY,
    RegistryReleaseId uniqueidentifier NOT NULL,
    PluginId nvarchar(64) NOT NULL,
    PluginVersion nvarchar(32) NOT NULL,
    ApplicationInstanceId nvarchar(128) NOT NULL,
    ApplicationCode nvarchar(64) NOT NULL,
    PackageSha256 char(64) NOT NULL,
    PackageLocation nvarchar(1024) NOT NULL,
    Status nvarchar(16) NOT NULL,
    CreatedAt datetime2(7) NOT NULL,
    UpdatedAt datetime2(7) NOT NULL,
    Actor nvarchar(128) NOT NULL,
    FailureCode nvarchar(80) NULL,
    FailureDetail nvarchar(2000) NULL,
    CONSTRAINT CK_installation_PluginInstallation_Status CHECK (Status IN (N'Staged',N'Installed',N'Active',N'Deactivated',N'Failed',N'Revoked')),
    CONSTRAINT CK_installation_PluginInstallation_Digest CHECK (PackageSha256 NOT LIKE '%[^0-9a-f]%')
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'installation.PluginInstallation') AND name=N'UX_installation_PluginInstance')
    CREATE UNIQUE INDEX UX_installation_PluginInstance
      ON installation.PluginInstallation(ApplicationInstanceId,PluginId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'installation.PluginInstallation') AND name=N'IX_installation_Release')
    CREATE INDEX IX_installation_Release ON installation.PluginInstallation(RegistryReleaseId,Status);
GO
IF OBJECT_ID(N'installation.PluginInstallationEvent', N'U') IS NULL
CREATE TABLE installation.PluginInstallationEvent
(
    EventId uniqueidentifier NOT NULL CONSTRAINT PK_installation_PluginInstallationEvent PRIMARY KEY,
    InstallationId uniqueidentifier NOT NULL,
    FromStatus nvarchar(16) NOT NULL,
    ToStatus nvarchar(16) NOT NULL,
    Actor nvarchar(128) NOT NULL,
    Reason nvarchar(1000) NOT NULL,
    OccurredAt datetime2(7) NOT NULL,
    CONSTRAINT FK_installation_Event_Installation FOREIGN KEY(InstallationId)
      REFERENCES installation.PluginInstallation(InstallationId)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'installation.PluginInstallationEvent') AND name=N'IX_installation_Event_Installation')
    CREATE INDEX IX_installation_Event_Installation
      ON installation.PluginInstallationEvent(InstallationId,OccurredAt,EventId);
GO
CREATE OR ALTER TRIGGER installation.TR_PluginInstallation_IdentityImmutable
ON installation.PluginInstallation
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(InstallationId) OR UPDATE(RegistryReleaseId) OR UPDATE(PluginId) OR UPDATE(PluginVersion)
       OR UPDATE(ApplicationInstanceId) OR UPDATE(ApplicationCode) OR UPDATE(PackageSha256)
       OR UPDATE(PackageLocation) OR UPDATE(CreatedAt)
        THROW 51101, 'Plugin installation identity and staged package reference are immutable.', 1;
    IF EXISTS
    (
        SELECT 1 FROM inserted i JOIN deleted d ON d.InstallationId=i.InstallationId
        WHERE NOT (
            (d.Status='Staged' AND i.Status IN ('Installed','Failed'))
            OR (d.Status='Installed' AND i.Status IN ('Active','Failed'))
            OR (d.Status='Active' AND i.Status IN ('Deactivated','Revoked'))
            OR (d.Status='Deactivated' AND i.Status IN ('Active','Revoked'))
            OR (d.Status='Failed' AND i.Status='Staged')
        )
    )
        THROW 51102, 'Plugin installation state transition is not permitted.', 1;
END;
GO
CREATE OR ALTER TRIGGER installation.TR_PluginInstallation_NoDelete
ON installation.PluginInstallation
INSTEAD OF DELETE
AS
    THROW 51103, 'Plugin installation records are retained for audit and recovery.', 1;
GO
CREATE OR ALTER TRIGGER installation.TR_PluginInstallationEvent_NoMutation
ON installation.PluginInstallationEvent
INSTEAD OF UPDATE, DELETE
AS
    THROW 51104, 'Plugin installation events are append-only.', 1;
GO
