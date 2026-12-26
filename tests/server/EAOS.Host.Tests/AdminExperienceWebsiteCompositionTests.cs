using System.Text.Json;
using EAOS.SaaSManagement.AdminExperience;

namespace EAOS.Host.Tests;

public sealed class AdminExperienceWebsiteCompositionTests
{
    [Theory]
    [InlineData("Section", "sections", "blocks", "Block")]
    [InlineData("PageTemplate", "page-templates", "sections", "Section")]
    [InlineData("WebsiteTemplate", "website-templates", "pages", "PageTemplate")]
    public void Website_composition_asset_types_are_registered(string assetType, string segment, string collection, string targetType)
    {
        Assert.True(AdminExperienceAssetTypes.IsValid(assetType));
        Assert.Equal(assetType, AdminExperienceAssetTypes.FromSegment(segment));
        Assert.Equal(segment, AdminExperienceAssetTypes.ToSegment(assetType));
    }

    [Theory]
    [InlineData("Section", "blocks")]
    [InlineData("PageTemplate", "sections")]
    [InlineData("WebsiteTemplate", "pages")]
    public void Website_composition_documents_validate_with_pinned_version_references(string assetType, string collection)
    {
        using var document = JsonDocument.Parse($$"""
        {
          "schemaVersion": 1,
          "display": { "name": "Reusable {{assetType}}", "category": "Website", "description": "A governed reusable website composition asset." },
          "{{collection}}": [
            { "assetKey": "starter-asset", "versionId": "11111111-1111-1111-1111-111111111111", "order": 0 }
          ]
        }
        """);

        var result = AdminExperienceDocumentValidator.Validate(
            assetType,
            "starter-asset",
            document.RootElement,
            "Reusable " + assetType,
            "A governed reusable website composition asset.");

        Assert.True(result.Ok, string.Join("; ", result.Issues.Select(issue => issue.Path + ": " + issue.Message)));
    }

    [Fact]
    public void Website_composition_document_rejects_unpinned_dependencies()
    {
        using var document = JsonDocument.Parse("""
        {
          "schemaVersion": 1,
          "display": { "name": "Home Page", "category": "Pages", "description": "A reusable home page." },
          "sections": [
            { "assetKey": "hero", "order": 0 }
          ]
        }
        """);

        var result = AdminExperienceDocumentValidator.Validate("PageTemplate", "home-page", document.RootElement, "Home Page", "A reusable home page.");

        Assert.False(result.Ok);
        Assert.Contains(result.Issues, issue => issue.Code == "COMPOSITION_VERSION_REQUIRED");
    }
}
