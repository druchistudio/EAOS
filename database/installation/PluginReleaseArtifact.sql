/*
  EAOS Phase 6G.7.9 — independent immutable target release artifact staging.
  This table is global control-plane release storage metadata, not a tenant installation.
  It intentionally has no InstallationId or ApplicationInstanceId and cannot update active bindings.
*/
IF SCHEMA_ID(N'installation') IS NULL
    THROW 51400, 'Deploy plugin installation control-plane migrations before PluginReleaseArtifact.sql.', 1;
GO

IF OBJECT_ID(N'installation.PluginReleaseArtifact', N'U') IS NULL
CREATE TABLE installation.PluginReleaseArtifact
(
    ArtifactId uniqueidentifier NOT NULL CONSTRAINT PK_installation_PluginReleaseArtifact PRIMARY KEY,
    RegistryReleaseId uniqueidentifier NOT NULL,
    PluginId nvarchar(64) NOT NULL,
    PluginVersion nvarchar(32) NOT NULL,
    PackageSha256 char(64) NOT NULL,
    ManifestSha256 char(64) NOT NULL,
    TrustedProviderId nvarchar(128) NOT NULL,
    PackageLocation nvarchar(1024) NOT NULL,
    StagedAt datetime2(7) NOT NULL,
    Actor nvarchar(128) NOT NULL,
    CONSTRAINT CK_installation_ReleaseArtifact_PackageDigest CHECK(PackageSha256 NOT LIKE '%[^0-9a-f]%'),
    CONSTRAINT CK_installation_ReleaseArtifact_ManifestDigest CHECK(ManifestSha256 NOT LIKE '%[^0-9a-f]%')
);
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id=OBJECT_ID(N'installation.PluginReleaseArtifact')
      AND name=N'UX_installation_ReleaseArtifact_ReleaseDigest'
)
    CREATE UNIQUE INDEX UX_installation_ReleaseArtifact_ReleaseDigest
      ON installation.PluginReleaseArtifact(RegistryReleaseId,PackageSha256);
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id=OBJECT_ID(N'installation.PluginReleaseArtifact')
      AND name=N'IX_installation_ReleaseArtifact_PluginVersion'
)
    CREATE INDEX IX_installation_ReleaseArtifact_PluginVersion
      ON installation.PluginReleaseArtifact(PluginId,PluginVersion,StagedAt DESC);
GO

CREATE OR ALTER TRIGGER installation.TR_PluginReleaseArtifact_IdentityImmutable
ON installation.PluginReleaseArtifact
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    THROW 51401, 'Staged plugin release artifact identity and provenance are immutable.', 1;
END;
GO

CREATE OR ALTER TRIGGER installation.TR_PluginReleaseArtifact_NoDelete
ON installation.PluginReleaseArtifact
INSTEAD OF DELETE
AS
    THROW 51402, 'Staged plugin release artifact records are retained for audit and recovery.', 1;
GO
