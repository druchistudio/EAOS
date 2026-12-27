using System.Text.Json;
using EAOS.SaaSManagement.AdminExperience;

namespace EAOS.Host.Tests;

public sealed class AdminExperienceStudioBlockSeedTests
{
    private static readonly string[] BlockKeys =
    [
        "manufacturing-hero-cta", "manufacturing-rfq-action", "retail-offer-action", "retail-product-action",
        "healthcare-appointment-action", "hospitality-booking-action", "education-enrolment-action", "real-estate-enquiry-action"
    ];

    [Fact]
    public async Task Studio_block_seed_creates_published_catalogue_assets_with_real_element_pins_and_is_idempotent()
    {
        var store = new MemoryAdminExperienceStore();
        var service = new AdminExperienceCatalogueService(store, TimeProvider.System);

        var added = await service.SeedStudioBlocksAsync("platform", CancellationToken.None);

        Assert.Equal(8, added);
        var blocks = await store.ListAssetsAsync("platform", AdminExperienceAssetTypes.Block, CancellationToken.None);
        var elements = await store.ListAssetsAsync("platform", AdminExperienceAssetTypes.Element, CancellationToken.None);
        Assert.Equal(8, blocks.Count);
        Assert.Equal(BlockKeys.OrderBy(item => item, StringComparer.Ordinal), blocks.Select(item => item.AssetKey).OrderBy(item => item, StringComparer.Ordinal));
        var element = Assert.Single(elements);
        Assert.Equal("studio-button", element.AssetKey);
        var elementVersion = Assert.Single((await store.ListVersionsAsync("platform", [element.Id], CancellationToken.None))
            .Where(version => version.Status == AdminExperienceStatuses.Published));
        using (var elementDocument = JsonDocument.Parse(elementVersion.Document))
        {
            var elementReport = AdminExperienceDocumentValidator.Validate(
                AdminExperienceAssetTypes.Element, element.AssetKey, elementDocument.RootElement, elementVersion.Name, elementVersion.Description);
            Assert.True(elementReport.Ok, string.Join("; ", elementReport.Issues.Select(issue => issue.Code + ": " + issue.Message)));
            Assert.Equal("eaos.ui.Button", elementDocument.RootElement.GetProperty("exportId").GetString());
        }
        Assert.Equal(elementVersion.Checksum, AdminExperienceJson.Sha256Hex(elementVersion.Document));
        Assert.Equal(AdminExperienceScopeKinds.Platform, elementVersion.ScopeKind);

        foreach (var block in blocks)
        {
            var version = Assert.Single((await store.ListVersionsAsync("platform", [block.Id], CancellationToken.None))
                .Where(item => item.Status == AdminExperienceStatuses.Published));
            using var document = JsonDocument.Parse(version.Document);
            var result = AdminExperienceDocumentValidator.Validate(
                AdminExperienceAssetTypes.Block, block.AssetKey, document.RootElement, version.Name, version.Description);
            Assert.True(result.Ok, string.Join("; ", result.Issues.Select(issue => issue.Code + ": " + issue.Message)));

            var graphIssues = await AdminExperienceBlockGraphValidator.ValidateAsync(
                "platform", version.Id, document.RootElement, store, CancellationToken.None);
            Assert.DoesNotContain(graphIssues, issue => issue.IsError);

            var child = document.RootElement.GetProperty("children")[0];
            Assert.Equal(element.Id, child.GetProperty("element").GetProperty("assetId").GetGuid());
            Assert.Equal(elementVersion.Id, child.GetProperty("element").GetProperty("versionId").GetGuid());
            Assert.False(string.IsNullOrWhiteSpace(document.RootElement.GetProperty("display").GetProperty("category").GetString()));
            Assert.Equal(version.Checksum, AdminExperienceJson.Sha256Hex(version.Document));
            Assert.Equal(version.Checksum, version.ValidatedChecksum);
            Assert.Equal(AdminExperienceScopeKinds.Platform, version.ScopeKind);
            using var references = JsonDocument.Parse(version.ReferencesJson);
            var reference = Assert.Single(references.RootElement.EnumerateArray());
            Assert.Equal(AdminExperienceAssetTypes.Element, reference.GetProperty("assetType").GetString());
            Assert.Equal("studio-button", reference.GetProperty("assetKey").GetString());
            Assert.Equal(elementVersion.Id, reference.GetProperty("versionId").GetGuid());
        }

        var firstIds = blocks.Select(item => item.Id).OrderBy(item => item).ToArray();
        var firstVersionIds = (await store.ListVersionsAsync("platform", firstIds, CancellationToken.None)).Select(item => item.Id).OrderBy(item => item).ToArray();
        Assert.Equal(0, await service.SeedStudioBlocksAsync("platform", CancellationToken.None));
        var again = await store.ListAssetsAsync("platform", AdminExperienceAssetTypes.Block, CancellationToken.None);
        Assert.Equal(8, again.Count);
        Assert.Equal(firstIds, again.Select(item => item.Id).OrderBy(item => item).ToArray());
        Assert.Equal(firstVersionIds, (await store.ListVersionsAsync("platform", firstIds, CancellationToken.None)).Select(item => item.Id).OrderBy(item => item).ToArray());
        Assert.Single(await store.ListAssetsAsync("platform", AdminExperienceAssetTypes.Element, CancellationToken.None));
    }

    [Fact]
    public async Task Studio_block_seed_audits_each_published_asset()
    {
        var store = new MemoryAdminExperienceStore();
        var service = new AdminExperienceCatalogueService(store, TimeProvider.System);
        await service.SeedStudioBlocksAsync("platform", CancellationToken.None);
        var (items, total) = await store.ReadAuditsAsync("platform", new AdminExperienceAuditQuery(null, null, "system.seeded", null, 1, 50), CancellationToken.None);
        Assert.Equal(9, total);
        Assert.Contains(items, item => item.AssetType == AdminExperienceAssetTypes.Element && item.AssetKey == "studio-button");
        foreach (var key in BlockKeys)
            Assert.Contains(items, item => item.AssetType == AdminExperienceAssetTypes.Block && item.AssetKey == key && item.Scope == AdminExperienceScopeKinds.Platform);
    }
}
