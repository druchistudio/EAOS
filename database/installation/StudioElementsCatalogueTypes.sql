/*
  Add the canonical Studio Element and Block asset types to the existing
  Admin Experience catalogue. This is additive and preserves all current rows.
*/
IF OBJECT_ID(N'[saas].[AdminExperienceAsset]', N'U') IS NULL
    THROW 51420, 'The Admin Experience catalogue must exist before Studio asset types are enabled.', 1;

IF EXISTS
(
    SELECT 1
    FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'[saas].[AdminExperienceAsset]')
      AND name = N'CK_AdminExperienceAsset_Type'
)
    ALTER TABLE [saas].[AdminExperienceAsset] DROP CONSTRAINT [CK_AdminExperienceAsset_Type];

ALTER TABLE [saas].[AdminExperienceAsset]
    ADD CONSTRAINT [CK_AdminExperienceAsset_Type]
    CHECK ([AssetType] IN (N'Template', N'Theme', N'VisualTreatment', N'Element', N'Block'));
