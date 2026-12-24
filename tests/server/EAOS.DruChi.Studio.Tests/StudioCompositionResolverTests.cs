using System.Text.Json;
using EAOS.DruChi.Studio.Domain;

namespace EAOS.DruChi.Studio.Tests;

public sealed class StudioCompositionResolverTests
{
    private static readonly Guid BlockAsset = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid BlockVersion = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ElementAsset = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid ElementVersion = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private const string Checksum = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    [Fact]
    public async Task Resolves_exact_published_block_and_element_pins_into_manifest()
    {
        var source = new FakeCatalogue(
            Version(BlockAsset, BlockVersion, "Block", BlockDocument(ElementAsset, ElementVersion)),
            Version(ElementAsset, ElementVersion, "Element", ElementDocument));
        var section = Section(Composition(BlockAsset, BlockVersion));

        var manifest = await new StudioCompositionResolver(source).BuildManifestAsync([section], "studio", "tenant-1");

        using var json = JsonDocument.Parse(manifest);
        Assert.Equal(2, json.RootElement.GetProperty("dependencies").GetArrayLength());
        Assert.Equal("Element", json.RootElement.GetProperty("sections")[0].GetProperty("blocks")[0]
            .GetProperty("children")[0].GetProperty("nodeType").GetString());
        Assert.Equal(2, source.Requests.Count);
    }

    [Fact]
    public async Task Repeated_root_placements_have_distinct_paths_and_stable_manifest()
    {
        var source = new FakeCatalogue(
            Version(BlockAsset, BlockVersion, "Block", BlockDocument(ElementAsset, ElementVersion)),
            Version(ElementAsset, ElementVersion, "Element", ElementDocument));
        var firstId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var secondId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var content = $$"""
        {
          "compositionSchemaVersion": 1,
          "blocks": [
            { "instanceId": "{{secondId}}", "assetId": "{{BlockAsset}}", "versionId": "{{BlockVersion}}", "sortOrder": 20 },
            { "instanceId": "{{firstId}}", "assetId": "{{BlockAsset}}", "versionId": "{{BlockVersion}}", "sortOrder": 10 }
          ]
        }
        """;
        var resolver = new StudioCompositionResolver(source);
        var first = await resolver.BuildManifestAsync([Section(content)], "studio", "tenant-1");
        var second = await resolver.BuildManifestAsync([Section(content)], "studio", "tenant-1");

        Assert.Equal(first, second);
        using var json = JsonDocument.Parse(first);
        var blocks = json.RootElement.GetProperty("sections")[0].GetProperty("blocks");
        Assert.Equal(firstId.ToString("D"), blocks[0].GetProperty("instancePath").GetString());
        Assert.Equal(secondId.ToString("D"), blocks[1].GetProperty("instancePath").GetString());
    }

    [Fact]
    public async Task Rejects_unresolved_or_nonpublished_exact_pin()
    {
        var source = new FakeCatalogue(
            Version(BlockAsset, BlockVersion, "Block", BlockDocument(ElementAsset, ElementVersion)) with { Status = "Deprecated" });
        var error = await Assert.ThrowsAsync<StudioDomainException>(() =>
            new StudioCompositionResolver(source).BuildManifestAsync([Section(Composition(BlockAsset, BlockVersion))], "studio", "tenant-1"));
        Assert.Equal("composition-pin-unresolved", error.Code);
    }

    [Fact]
    public async Task Rejects_indirect_or_direct_dependency_cycle()
    {
        var source = new FakeCatalogue(
            Version(BlockAsset, BlockVersion, "Block", BlockDocument(BlockAsset, BlockVersion)));
        var error = await Assert.ThrowsAsync<StudioDomainException>(() =>
            new StudioCompositionResolver(source).BuildManifestAsync([Section(Composition(BlockAsset, BlockVersion))], "studio", "tenant-1"));
        Assert.Equal("composition-cycle", error.Code);
    }

    [Fact]
    public async Task Rejects_unknown_element_override_property()
    {
        var block = BlockDocument(ElementAsset, ElementVersion)
            .Replace("\"content\": \"Continue\"", "\"unknown\": \"x\"", StringComparison.Ordinal);
        var source = new FakeCatalogue(
            Version(BlockAsset, BlockVersion, "Block", block),
            Version(ElementAsset, ElementVersion, "Element", ElementDocument));
        var error = await Assert.ThrowsAsync<StudioDomainException>(() =>
            new StudioCompositionResolver(source).BuildManifestAsync([Section(Composition(BlockAsset, BlockVersion))], "studio", "tenant-1"));
        Assert.Equal("composition-element-property-unknown", error.Code);
    }

    [Fact]
    public async Task Rejects_slot_cardinality_violation()
    {
        var block = BlockDocument(ElementAsset, ElementVersion)
            .Replace("\"minItems\": 1", "\"minItems\": 2", StringComparison.Ordinal);
        var source = new FakeCatalogue(
            Version(BlockAsset, BlockVersion, "Block", block),
            Version(ElementAsset, ElementVersion, "Element", ElementDocument));
        var error = await Assert.ThrowsAsync<StudioDomainException>(() =>
            new StudioCompositionResolver(source).BuildManifestAsync([Section(Composition(BlockAsset, BlockVersion))], "studio", "tenant-1"));
        Assert.Equal("composition-slot-cardinality", error.Code);
    }

    [Fact]
    public async Task Legacy_sections_are_included_without_changing_legacy_payload()
    {
        const string legacy = """{"headline":"Welcome","cta":"Explore"}""";
        var manifest = await new StudioCompositionResolver(new FakeCatalogue())
            .BuildManifestAsync([Section(legacy)], "studio", "tenant-1");
        using var json = JsonDocument.Parse(manifest);
        Assert.Equal(legacy, json.RootElement.GetProperty("sections")[0].GetProperty("legacyContentJson").GetString());
    }

    private static WebsiteSection Section(string content) => WebsiteSection.Create(
        Guid.Parse("55555555-5555-5555-5555-555555555555"),
        Guid.Parse("66666666-6666-6666-6666-666666666666"),
        "content", "studio.content", 1, 0, content);

    private static string Composition(Guid assetId, Guid versionId) => $$"""
    {
      "compositionSchemaVersion": 1,
      "blocks": [
        { "instanceId": "77777777-7777-7777-7777-777777777777", "assetId": "{{assetId}}", "versionId": "{{versionId}}", "sortOrder": 10 }
      ]
    }
    """;

    private static string BlockDocument(Guid assetId, Guid versionId) => $$"""
    {
      "schemaVersion": 1,
      "display": { "name": "Test Block", "category": "Layout" },
      "layout": { "kind": "stack" },
      "slots": [{ "id": "content", "allowedChildTypes": ["Element"], "minItems": 1, "maxItems": 2 }],
      "children": [
        { "slotId": "content", "order": 10, "element": { "assetId": "{{assetId}}", "versionId": "{{versionId}}" }, "propertyDefaults": { "content": "Continue" } }
      ]
    }
    """;

    private const string ElementDocument = """
    {
      "schemaVersion": 1,
      "exportId": "eaos.ui.Button",
      "display": { "name": "Button", "category": "Actions" },
      "compatibility": { "uiPackage": "@eaos/ui", "runtimeMin": "1.0.0", "runtimeMaxMajor": 1 },
      "properties": {
        "type": "object",
        "additionalProperties": false,
        "properties": { "content": { "type": "string" }, "disabled": { "type": "boolean" } },
        "required": ["content"]
      },
      "slots": []
    }
    """;

    private static StudioCatalogueVersion Version(Guid assetId, Guid versionId, string type, string document, string status = "Published")
        => new(assetId, versionId, type, type.ToLowerInvariant(), status, Checksum, document, "1.0.0", 1, "Platform", []);

    private sealed class FakeCatalogue(params StudioCatalogueVersion[] versions) : IStudioCatalogueVersionSource
    {
        public List<(Guid AssetId, Guid VersionId, string AssetType)> Requests { get; } = [];
        public Task<StudioCatalogueVersion?> FindPublishedVersionAsync(Guid assetId, Guid versionId, string assetType,
            string applicationCode, string tenantId, CancellationToken cancellationToken)
        {
            Requests.Add((assetId, versionId, assetType));
            return Task.FromResult(versions.FirstOrDefault(item => item.AssetId == assetId && item.VersionId == versionId
                && item.AssetType == assetType && item.Status == "Published"));
        }
    }
}
