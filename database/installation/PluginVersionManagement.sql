/*
  EAOS Phase 6G — additive plugin version ledger and upgrade/rollback journal.
  Embedded and applied by EAOS.Host startup migration runner after PluginInstallation.sql.
  No tenant schema or package execution is performed by this migration.
*/
IF SCHEMA_ID(N'installation') IS NULL
    THROW 51200, 'Deploy PluginInstallation.sql before PluginVersionManagement.sql.', 1;
GO

IF OBJECT_ID(N'installation.PluginInstallationVersion', N'U') IS NULL
CREATE TABLE installation.PluginInstallationVersion
(
    VersionRecordId uniqueidentifier NOT NULL CONSTRAINT PK_installation_PluginInstallationVersion PRIMARY KEY,
    InstallationId uniqueidentifier NOT NULL,
    PluginId nvarchar(64) NOT NULL,
    PluginVersion nvarchar(32) NOT NULL,
    RegistryReleaseId uniqueidentifier NOT NULL,
    PackageSha256 char(64) NOT NULL,
    TrustedProviderId nvarchar(128) NOT NULL,
    State nvarchar(16) NOT NULL,
    MigrationWatermark bigint NOT NULL CONSTRAINT DF_installation_Version_Watermark DEFAULT(0),
    RecordedAt datetime2(7) NOT NULL,
    Actor nvarchar(128) NOT NULL,
    CONSTRAINT FK_installation_Version_Installation FOREIGN KEY(InstallationId)
        REFERENCES installation.PluginInstallation(InstallationId),
    CONSTRAINT CK_installation_Version_State CHECK(State IN(N'Current',N'Previous',N'Retained',N'Retired')),
    CONSTRAINT CK_installation_Version_Digest CHECK(PackageSha256 NOT LIKE '%[^0-9a-f]%')
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'installation.PluginInstallationVersion') AND name=N'UX_installation_Version_Identity')
    CREATE UNIQUE INDEX UX_installation_Version_Identity
      ON installation.PluginInstallationVersion(InstallationId,PluginVersion,PackageSha256);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'installation.PluginInstallationVersion') AND name=N'IX_installation_Version_State')
    CREATE INDEX IX_installation_Version_State
      ON installation.PluginInstallationVersion(InstallationId,State,RecordedAt DESC);
GO

IF OBJECT_ID(N'installation.PluginVersionOperation', N'U') IS NULL
CREATE TABLE installation.PluginVersionOperation
(
    OperationId uniqueidentifier NOT NULL CONSTRAINT PK_installation_PluginVersionOperation PRIMARY KEY,
    InstallationId uniqueidentifier NOT NULL,
    Kind nvarchar(16) NOT NULL,
    Status nvarchar(24) NOT NULL,
    SourceVersionRecordId uniqueidentifier NOT NULL,
    TargetVersionRecordId uniqueidentifier NOT NULL,
    IdempotencyKey nvarchar(128) NOT NULL,
    ConcurrencyToken bigint NOT NULL CONSTRAINT DF_installation_Operation_Token DEFAULT(0),
    CreatedAt datetime2(7) NOT NULL,
    UpdatedAt datetime2(7) NOT NULL,
    Actor nvarchar(128) NOT NULL,
    FailureCode nvarchar(80) NULL,
    FailureDetail nvarchar(2000) NULL,
    CONSTRAINT FK_installation_Operation_Installation FOREIGN KEY(InstallationId)
        REFERENCES installation.PluginInstallation(InstallationId),
    CONSTRAINT FK_installation_Operation_SourceVersion FOREIGN KEY(SourceVersionRecordId)
        REFERENCES installation.PluginInstallationVersion(VersionRecordId),
    CONSTRAINT FK_installation_Operation_TargetVersion FOREIGN KEY(TargetVersionRecordId)
        REFERENCES installation.PluginInstallationVersion(VersionRecordId),
    CONSTRAINT CK_installation_Operation_Kind CHECK(Kind IN(N'Upgrade',N'Rollback')),
    CONSTRAINT CK_installation_Operation_Status CHECK(Status IN
      (N'Requested',N'PreflightPassed',N'Staged',N'CheckpointCaptured',N'MigrationsApplied',
       N'RuntimeSwitched',N'Completed',N'Compensating',N'RolledBack',N'Failed',N'NeedsIntervention'))
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'installation.PluginVersionOperation') AND name=N'UX_installation_Operation_Idempotency')
    CREATE UNIQUE INDEX UX_installation_Operation_Idempotency
      ON installation.PluginVersionOperation(InstallationId,IdempotencyKey);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'installation.PluginVersionOperation') AND name=N'IX_installation_Operation_Status')
    CREATE INDEX IX_installation_Operation_Status
      ON installation.PluginVersionOperation(InstallationId,Status,UpdatedAt);
GO

IF OBJECT_ID(N'installation.PluginVersionOperationEvent', N'U') IS NULL
CREATE TABLE installation.PluginVersionOperationEvent
(
    EventId uniqueidentifier NOT NULL CONSTRAINT PK_installation_PluginVersionOperationEvent PRIMARY KEY,
    OperationId uniqueidentifier NOT NULL,
    FromStatus nvarchar(24) NOT NULL,
    ToStatus nvarchar(24) NOT NULL,
    Sequence bigint NOT NULL,
    Actor nvarchar(128) NOT NULL,
    Reason nvarchar(1000) NOT NULL,
    OccurredAt datetime2(7) NOT NULL,
    CONSTRAINT FK_installation_VersionOperationEvent_Operation FOREIGN KEY(OperationId)
        REFERENCES installation.PluginVersionOperation(OperationId)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'installation.PluginVersionOperationEvent') AND name=N'UX_installation_VersionOperationEvent_Sequence')
    CREATE UNIQUE INDEX UX_installation_VersionOperationEvent_Sequence
      ON installation.PluginVersionOperationEvent(OperationId,Sequence);
GO

IF OBJECT_ID(N'installation.PluginVersionMigrationCheckpoint', N'U') IS NULL
CREATE TABLE installation.PluginVersionMigrationCheckpoint
(
    CheckpointId uniqueidentifier NOT NULL CONSTRAINT PK_installation_PluginVersionMigrationCheckpoint PRIMARY KEY,
    OperationId uniqueidentifier NOT NULL,
    MigrationId nvarchar(256) NOT NULL,
    PluginId nvarchar(64) NOT NULL,
    PluginVersion nvarchar(32) NOT NULL,
    Status nvarchar(16) NOT NULL,
    Watermark bigint NOT NULL,
    FailureCode nvarchar(80) NULL,
    FailureDetail nvarchar(2000) NULL,
    OccurredAt datetime2(7) NOT NULL,
    CONSTRAINT FK_installation_MigrationCheckpoint_Operation FOREIGN KEY(OperationId)
        REFERENCES installation.PluginVersionOperation(OperationId),
    CONSTRAINT CK_installation_MigrationCheckpoint_Status CHECK(Status IN(N'Started',N'Succeeded',N'Failed'))
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'installation.PluginVersionMigrationCheckpoint') AND name=N'IX_installation_MigrationCheckpoint_Operation')
    CREATE INDEX IX_installation_MigrationCheckpoint_Operation
      ON installation.PluginVersionMigrationCheckpoint(OperationId,Watermark,OccurredAt);
GO

CREATE OR ALTER TRIGGER installation.TR_PluginInstallationVersion_IdentityImmutable
ON installation.PluginInstallationVersion
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(VersionRecordId) OR UPDATE(InstallationId) OR UPDATE(PluginId) OR UPDATE(PluginVersion)
       OR UPDATE(RegistryReleaseId) OR UPDATE(PackageSha256) OR UPDATE(TrustedProviderId)
       OR UPDATE(MigrationWatermark) OR UPDATE(RecordedAt) OR UPDATE(Actor)
        THROW 51201, 'Plugin version identity and provenance are immutable.', 1;
    IF EXISTS
    (
        SELECT 1 FROM inserted i JOIN deleted d ON d.VersionRecordId=i.VersionRecordId
        WHERE NOT (
            (d.State='Current' AND i.State IN('Previous','Retained'))
            OR (d.State='Previous' AND i.State IN('Current','Retained','Retired'))
            OR (d.State='Retained' AND i.State IN('Current','Previous','Retired'))
        )
    )
        THROW 51204, 'Plugin version state transition is not permitted.', 1;
END;
GO
CREATE OR ALTER TRIGGER installation.TR_PluginInstallationVersion_NoDelete
ON installation.PluginInstallationVersion
INSTEAD OF DELETE
AS
    THROW 51205, 'Plugin version history is retained for audit and recovery.', 1;
GO
CREATE OR ALTER TRIGGER installation.TR_PluginVersionOperationEvent_NoMutation
ON installation.PluginVersionOperationEvent
INSTEAD OF UPDATE, DELETE
AS
    THROW 51202, 'Plugin version operation events are append-only.', 1;
GO
CREATE OR ALTER TRIGGER installation.TR_PluginVersionMigrationCheckpoint_NoMutation
ON installation.PluginVersionMigrationCheckpoint
INSTEAD OF UPDATE, DELETE
AS
    THROW 51203, 'Plugin migration checkpoints are append-only.', 1;
GO
