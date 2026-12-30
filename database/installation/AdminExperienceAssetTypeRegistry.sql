/*
  Platform-owned registry for Admin Experience asset kinds.
  Asset kinds are registered data, not a finite CHECK constraint.
*/
IF OBJECT_ID(N'[saas].[AdminExperienceAssetTypeRegistry]', N'U') IS NULL
BEGIN
    CREATE TABLE [saas].[AdminExperienceAssetTypeRegistry]
    (
        [AssetTypeKey] nvarchar(24) NOT NULL,
        [DisplayName] nvarchar(80) NOT NULL,
        [Segment] nvarchar(64) NOT NULL,
        [Lifecycle] nvarchar(16) NOT NULL CONSTRAINT [DF_AdminExperienceAssetTypeRegistry_Lifecycle] DEFAULT N'Active',
        [IsPlatformOwned] bit NOT NULL CONSTRAINT [DF_AdminExperienceAssetTypeRegistry_IsPlatformOwned] DEFAULT 1,
        [CreatedAtUtc] datetimeoffset(7) NOT NULL CONSTRAINT [DF_AdminExperienceAssetTypeRegistry_CreatedAtUtc] DEFAULT SYSUTCDATETIME(),
        [UpdatedAtUtc] datetimeoffset(7) NOT NULL CONSTRAINT [DF_AdminExperienceAssetTypeRegistry_UpdatedAtUtc] DEFAULT SYSUTCDATETIME(),
        CONSTRAINT [PK_AdminExperienceAssetTypeRegistry] PRIMARY KEY ([AssetTypeKey]),
        CONSTRAINT [UQ_AdminExperienceAssetTypeRegistry_Segment] UNIQUE ([Segment]),
        CONSTRAINT [CK_AdminExperienceAssetTypeRegistry_Lifecycle] CHECK ([Lifecycle] IN (N'Active', N'Deprecated', N'Retired'))
    );
END;

MERGE [saas].[AdminExperienceAssetTypeRegistry] AS target
USING (VALUES
    (N'AdminTemplate', N'Admin Template', N'admin-templates'),
    (N'Theme', N'Theme', N'themes'),
    (N'VisualTreatment', N'Visual Treatment', N'treatments'),
    (N'Element', N'Element', N'elements'),
    (N'Block', N'Block', N'blocks'),
    (N'Section', N'Section', N'sections'),
    (N'PageTemplate', N'Page Template', N'page-templates'),
    (N'WebsiteTemplate', N'Website Template', N'website-templates')
) AS source ([AssetTypeKey], [DisplayName], [Segment])
ON target.[AssetTypeKey] = source.[AssetTypeKey]
WHEN MATCHED THEN UPDATE SET
    [DisplayName] = source.[DisplayName],
    [Segment] = source.[Segment],
    [Lifecycle] = N'Active',
    [IsPlatformOwned] = 1,
    [UpdatedAtUtc] = SYSUTCDATETIME()
WHEN NOT MATCHED THEN INSERT ([AssetTypeKey], [DisplayName], [Segment], [Lifecycle], [IsPlatformOwned])
    VALUES (source.[AssetTypeKey], source.[DisplayName], source.[Segment], N'Active', 1);

IF EXISTS
(
    SELECT 1 FROM sys.foreign_keys
    WHERE [parent_object_id] = OBJECT_ID(N'[saas].[AdminExperienceAsset]')
      AND [name] = N'FK_AdminExperienceAsset_AssetTypeRegistry'
)
    ALTER TABLE [saas].[AdminExperienceAsset] DROP CONSTRAINT [FK_AdminExperienceAsset_AssetTypeRegistry];

ALTER TABLE [saas].[AdminExperienceAsset] WITH CHECK
    ADD CONSTRAINT [FK_AdminExperienceAsset_AssetTypeRegistry]
    FOREIGN KEY ([AssetType]) REFERENCES [saas].[AdminExperienceAssetTypeRegistry] ([AssetTypeKey]);
ALTER TABLE [saas].[AdminExperienceAsset] CHECK CONSTRAINT [FK_AdminExperienceAsset_AssetTypeRegistry];
