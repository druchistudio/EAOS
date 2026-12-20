/*
  EAOS Plugin Registry control-plane migration source.
  Embedded and applied by EAOS.Host startup migration runner to SaaSManagementDB.
  Additive/idempotent; never executed as package content or against tenant databases.
*/
IF SCHEMA_ID(N'registry') IS NULL EXEC(N'CREATE SCHEMA registry AUTHORIZATION dbo');
GO
IF OBJECT_ID(N'registry.Publisher', N'U') IS NULL
CREATE TABLE registry.Publisher
(
    PublisherId nvarchar(64) NOT NULL CONSTRAINT PK_registry_Publisher PRIMARY KEY,
    DisplayName nvarchar(200) NOT NULL,
    Status nvarchar(16) NOT NULL CONSTRAINT CK_registry_Publisher_Status CHECK (Status IN (N'Active',N'Suspended')),
    CreatedAt datetime2(7) NOT NULL CONSTRAINT DF_registry_Publisher_CreatedAt DEFAULT SYSUTCDATETIME()
);
GO
IF OBJECT_ID(N'registry.PublisherKey', N'U') IS NULL
CREATE TABLE registry.PublisherKey
(
    PublisherId nvarchar(64) NOT NULL,
    KeyId nvarchar(128) NOT NULL,
    Algorithm nvarchar(40) NOT NULL,
    PublicKeyPem nvarchar(16384) NOT NULL,
    AuthorizedPluginIds nvarchar(max) NOT NULL,
    Status nvarchar(16) NOT NULL CONSTRAINT CK_registry_PublisherKey_Status CHECK (Status IN (N'Active',N'Revoked')),
    CreatedAt datetime2(7) NOT NULL,
    NotBefore datetime2(7) NULL,
    ExpiresAt datetime2(7) NULL,
    CONSTRAINT PK_registry_PublisherKey PRIMARY KEY(PublisherId,KeyId,Algorithm),
    CONSTRAINT FK_registry_PublisherKey_Publisher FOREIGN KEY(PublisherId) REFERENCES registry.Publisher(PublisherId),
    CONSTRAINT CK_registry_PublisherKey_PluginIds CHECK (ISJSON(AuthorizedPluginIds)=1),
    CONSTRAINT CK_registry_PublisherKey_Validity CHECK (ExpiresAt IS NULL OR NotBefore IS NULL OR ExpiresAt>NotBefore)
);
GO
IF OBJECT_ID(N'registry.PluginRelease', N'U') IS NULL
CREATE TABLE registry.PluginRelease
(
    ReleaseId uniqueidentifier NOT NULL CONSTRAINT PK_registry_PluginRelease PRIMARY KEY,
    PluginId nvarchar(64) NOT NULL,
    PluginCode nvarchar(64) NOT NULL,
    PluginName nvarchar(200) NOT NULL,
    PublisherId nvarchar(64) NOT NULL,
    Version nvarchar(32) NOT NULL,
    PackageSha256 char(64) NOT NULL,
    ManifestSha256 char(64) NOT NULL,
    KeyId nvarchar(128) NOT NULL,
    SignatureAlgorithm nvarchar(40) NOT NULL,
    Status nvarchar(16) NOT NULL CONSTRAINT CK_registry_PluginRelease_Status CHECK (Status IN (N'Draft',N'Published',N'Deprecated',N'Revoked')),
    PackageBytes varbinary(max) NOT NULL,
    CreatedAt datetime2(7) NOT NULL,
    PublishedAt datetime2(7) NULL,
    StatusChangedAt datetime2(7) NULL,
    CONSTRAINT FK_registry_PluginRelease_Publisher FOREIGN KEY(PublisherId) REFERENCES registry.Publisher(PublisherId),
    CONSTRAINT FK_registry_PluginRelease_Key FOREIGN KEY(PublisherId,KeyId,SignatureAlgorithm)
        REFERENCES registry.PublisherKey(PublisherId,KeyId,Algorithm),
    CONSTRAINT CK_registry_PluginRelease_Digests CHECK (PackageSha256 NOT LIKE '%[^0-9a-f]%' AND ManifestSha256 NOT LIKE '%[^0-9a-f]%')
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'registry.PluginRelease') AND name=N'UX_registry_PluginRelease_PackageSha256')
    CREATE UNIQUE INDEX UX_registry_PluginRelease_PackageSha256 ON registry.PluginRelease(PackageSha256);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'registry.PluginRelease') AND name=N'UX_registry_PluginRelease_PluginVersion')
    CREATE UNIQUE INDEX UX_registry_PluginRelease_PluginVersion ON registry.PluginRelease(PluginId,Version);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'registry.PluginRelease') AND name=N'IX_registry_PluginRelease_Catalogue')
    CREATE INDEX IX_registry_PluginRelease_Catalogue ON registry.PluginRelease(PluginId,Status,CreatedAt DESC)
        INCLUDE(PluginCode,PluginName,PublisherId,Version,PackageSha256,PublishedAt);
GO
IF OBJECT_ID(N'registry.Audit', N'U') IS NULL
CREATE TABLE registry.Audit
(
    AuditId uniqueidentifier NOT NULL CONSTRAINT PK_registry_Audit PRIMARY KEY,
    Actor nvarchar(128) NOT NULL,
    Action nvarchar(40) NOT NULL,
    SubjectType nvarchar(32) NOT NULL,
    SubjectId nvarchar(256) NOT NULL,
    DetailsJson nvarchar(max) NOT NULL,
    OccurredAt datetime2(7) NOT NULL CONSTRAINT DF_registry_Audit_OccurredAt DEFAULT SYSUTCDATETIME(),
    CONSTRAINT CK_registry_Audit_DetailsJson CHECK (ISJSON(DetailsJson)=1)
);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'registry.Audit') AND name=N'IX_registry_Audit_Subject')
    CREATE INDEX IX_registry_Audit_Subject ON registry.Audit(SubjectId,OccurredAt);
GO
/* Release identity, signature provenance and bytes are immutable; only status timestamps may change. */
CREATE OR ALTER TRIGGER registry.TR_PluginRelease_Immutable
ON registry.PluginRelease
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(ReleaseId) OR UPDATE(PluginId) OR UPDATE(PluginCode) OR UPDATE(PluginName)
       OR UPDATE(PublisherId) OR UPDATE(Version) OR UPDATE(PackageSha256) OR UPDATE(ManifestSha256)
       OR UPDATE(KeyId) OR UPDATE(SignatureAlgorithm) OR UPDATE(PackageBytes) OR UPDATE(CreatedAt)
        THROW 51001, 'Plugin release package and identity are immutable.', 1;
    IF EXISTS
    (
        SELECT 1 FROM inserted i JOIN deleted d ON d.ReleaseId=i.ReleaseId
        WHERE NOT (
            (d.Status='Draft' AND i.Status='Published')
            OR (d.Status='Published' AND i.Status IN ('Deprecated','Revoked'))
            OR (d.Status='Deprecated' AND i.Status='Revoked')
            OR (d.Status=i.Status)
        )
    )
        THROW 51007, 'Plugin release status transition is not permitted.', 1;
    IF EXISTS
    (
        SELECT 1 FROM inserted i JOIN deleted d ON d.ReleaseId=i.ReleaseId
        WHERE d.PublishedAt IS NOT NULL AND ISNULL(i.PublishedAt,'19000101')<>d.PublishedAt
    )
        THROW 51006, 'Release publication timestamp is immutable once assigned.', 1;
END;
GO
CREATE OR ALTER TRIGGER registry.TR_PluginRelease_NoDelete
ON registry.PluginRelease
INSTEAD OF DELETE
AS
    THROW 51002, 'Plugin releases are retained as immutable registry records.', 1;
GO
/* Key material and scope are immutable. Revocation is a one-way status update. */
CREATE OR ALTER TRIGGER registry.TR_PublisherKey_Immutable
ON registry.PublisherKey
AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;
    IF UPDATE(PublisherId) OR UPDATE(KeyId) OR UPDATE(Algorithm) OR UPDATE(PublicKeyPem)
       OR UPDATE(AuthorizedPluginIds) OR UPDATE(CreatedAt) OR UPDATE(NotBefore) OR UPDATE(ExpiresAt)
        THROW 51003, 'Publisher key identity and public key material are immutable.', 1;
    IF EXISTS (SELECT 1 FROM inserted i JOIN deleted d ON d.PublisherId=i.PublisherId AND d.KeyId=i.KeyId AND d.Algorithm=i.Algorithm WHERE d.Status='Revoked' AND i.Status<>'Revoked')
        THROW 51004, 'Revoked publisher keys cannot be reactivated.', 1;
END;
GO
CREATE OR ALTER TRIGGER registry.TR_Audit_NoMutation
ON registry.Audit
INSTEAD OF UPDATE, DELETE
AS
    THROW 51005, 'Registry audit records are append-only.', 1;
GO
