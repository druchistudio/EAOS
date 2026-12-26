using EAOS.SaaSManagement.AdminExperience;

namespace EAOS.Host.Tests;

public sealed class AdminExperienceStudioBlockSeedTests
{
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
        var element = Assert.Single(elements);
        var elementVersion = Assert.Single((await store.ListVersionsAsync("platform", [element.Id], CancellationToken.None))
            .Where(version => version.Status == AdminExperienceStatuses.Published));

        foreach (var block in blocks)
        {
            var version = Assert.Single((await store.ListVersionsAsync("platform", [block.Id], CancellationToken.None))
                .Where(item => item.Status == AdminExperienceStatuses.Published));
            using var document = System.Text.Json.JsonDocument.Parse(version.Document);
            var result = AdminExperienceDocumentValidator.Validate(
                AdminExperienceAssetTypes.Block, block.AssetKey, document.RootElement, version.Name, version.Description);
            Assert.True(result.Ok, string.Join("; ", result.Issues.Select(issue => issue.Code + ": " + issue.Message)));

            var graphIssues = await AdminExperienceBlockGraphValidator.ValidateAsync(
                "platform", version.Id, document.RootElement, store, CancellationToken.None);
            Assert.DoesNotContain(graphIssues, issue => issue.IsError);

            var child = document.RootElement.GetProperty("children")[0];
            Assert.Equal(element.Id, child.GetProperty("element").GetProperty("assetId").GetGuid());
            Assert.Equal(elementVersion.Id, child.GetProperty("element").GetProperty("versionId").GetGuid());
        }

        Assert.Equal(0, await service.SeedStudioBlocksAsync("platform", CancellationToken.None));
        Assert.Equal(8, (await store.ListAssetsAsync("platform", AdminExperienceAssetTypes.Block, CancellationToken.None)).Count);
    }
}
