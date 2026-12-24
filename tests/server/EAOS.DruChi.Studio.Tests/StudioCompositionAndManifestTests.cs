using EAOS.DruChi.Studio.Domain;

namespace EAOS.DruChi.Studio.Tests;

public sealed class StudioCompositionAndManifestTests
{
    [Fact]
    public void Legacy_section_content_is_not_misclassified_as_block_composition()
    {
        var parsed = StudioCompositionDocument.ParseSectionContent("""{"blocks":[{"legacy":true}],"title":"old"}""");
        Assert.Null(parsed);
    }

    [Fact]
    public void V1_composition_is_parsed_and_sorted_deterministically()
    {
        var first = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var second = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var json = $$"""
        {
          "compositionSchemaVersion": 1,
          "blocks": [
            { "instanceId": "{{second}}", "assetId": "{{second}}", "versionId": "{{second}}", "sortOrder": 20 },
            { "instanceId": "{{first}}", "assetId": "{{first}}", "versionId": "{{first}}", "sortOrder": 10 }
          ]
        }
        """;

        var parsed = StudioCompositionDocument.ParseSectionContent(json);

        Assert.NotNull(parsed);
        Assert.Equal(new[] { first, second }, parsed!.Blocks.Select(item => item.InstanceId));
    }

    [Fact]
    public void Unsupported_composition_version_fails_closed()
    {
        var error = Assert.Throws<StudioDomainException>(() =>
            StudioCompositionDocument.ParseSectionContent("""{"compositionSchemaVersion":2,"blocks":[]}"""));
        Assert.Equal("composition-schema-unsupported", error.Code);
    }

    [Fact]
    public void Unknown_composition_properties_are_rejected()
    {
        var json = """{"compositionSchemaVersion":1,"blocks":[],"manifest":{"trusted":true}}""";
        var error = Assert.Throws<StudioDomainException>(() => StudioCompositionDocument.ParseSectionContent(json));
        Assert.Equal("composition-property-unknown", error.Code);
    }

    [Fact]
    public void Duplicate_instance_ids_and_orders_are_rejected()
    {
        var id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var json = $$"""
        {
          "compositionSchemaVersion": 1,
          "blocks": [
            { "instanceId": "{{id}}", "assetId": "{{id}}", "versionId": "{{id}}", "sortOrder": 10 },
            { "instanceId": "{{id}}", "assetId": "{{id}}", "versionId": "{{id}}", "sortOrder": 20 }
          ]
        }
        """;
        var error = Assert.Throws<StudioDomainException>(() => StudioCompositionDocument.ParseSectionContent(json));
        Assert.Equal("composition-instance-duplicate", error.Code);
    }

    [Fact]
    public void Duplicate_json_keys_are_rejected()
    {
        var error = Assert.Throws<StudioDomainException>(() =>
            StudioCompositionDocument.ParseSectionContent("""{"compositionSchemaVersion":1,"compositionSchemaVersion":1,"blocks":[]}"""));
        Assert.Equal("composition-property-duplicate", error.Code);
    }

    [Fact]
    public void Manifest_canonicalization_sorts_object_keys_but_preserves_array_order()
    {
        const string left = """{"z":1,"items":[{"b":2,"a":1},{"a":3}],"a":true}""";
        const string right = """{"a":true,"items":[{"a":1,"b":2},{"a":3}],"z":1}""";

        Assert.Equal(StudioManifestCanonicalizer.Canonicalize(left), StudioManifestCanonicalizer.Canonicalize(right));
        Assert.Equal(
            StudioManifestCanonicalizer.ComputeSha256(StudioManifestCanonicalizer.Canonicalize(left)),
            StudioManifestCanonicalizer.ComputeSha256(StudioManifestCanonicalizer.Canonicalize(right)));
    }

    [Fact]
    public void Website_section_validates_v1_composition_but_preserves_legacy_content()
    {
        var pageId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var sectionId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var legacy = WebsiteSection.Create(sectionId, pageId, "content", "studio.content", 1, 0,
            """{"blocks":[{"legacy":true}]}""");
        Assert.Contains("\"legacy\"", legacy.ContentJson, StringComparison.Ordinal);

        var invalid = Assert.Throws<StudioDomainException>(() =>
            WebsiteSection.Create(sectionId, pageId, "content", "studio.content", 1, 0,
                """{"compositionSchemaVersion":2,"blocks":[]}"""));
        Assert.Equal("composition-schema-unsupported", invalid.Code);
    }

    [Fact]
    public void Prepared_revision_snapshot_embeds_manifest_and_checksum()
    {
        var snapshot = StudioRevisionSnapshot.Create(
            """{"sections":[{"id":"section-1"}]}""",
            """{"manifestSchemaVersion":1,"generatedAtUtc":"2026-12-24T00:00:00Z","sections":[],"dependencies":[]}""");
        using var document = System.Text.Json.JsonDocument.Parse(snapshot.Json);
        var root = document.RootElement;
        Assert.Equal(1, root.GetProperty("revisionSnapshotSchemaVersion").GetInt32());
        Assert.Equal(snapshot.ManifestChecksum,
            root.GetProperty("renderManifest").GetProperty("manifestChecksum").GetString());
        Assert.Equal(
            StudioManifestCanonicalizer.ComputeManifestChecksum(root.GetProperty("renderManifest").GetRawText()),
            snapshot.ManifestChecksum);
    }

    [Fact]
    public void Manifest_canonicalizer_rejects_duplicate_object_keys()
    {
        var error = Assert.Throws<StudioDomainException>(() =>
            StudioManifestCanonicalizer.Canonicalize("""{"manifestSchemaVersion":1,"manifestSchemaVersion":1}"""));
        Assert.Equal("manifest-property-duplicate", error.Code);
    }

    [Fact]
    public void Manifest_checksum_excludes_generated_timestamp_and_checksum_field()
    {
        const string first = """{"manifestSchemaVersion":1,"generatedAtUtc":"2026-12-24T00:00:00Z","sections":[],"manifestChecksum":"old"}""";
        const string second = """{"manifestSchemaVersion":1,"generatedAtUtc":"2026-12-25T00:00:00Z","sections":[],"manifestChecksum":"different"}""";

        Assert.Equal(
            StudioManifestCanonicalizer.ComputeManifestChecksum(first),
            StudioManifestCanonicalizer.ComputeManifestChecksum(second));
    }

    [Fact]
    public void Published_render_document_verifies_immutable_manifest_checksum()
    {
        var revision = StudioRevisionSnapshot.Create(
            """{"pageId":"page-1","sections":[]}""",
            """{"manifestSchemaVersion":1,"generatedAtUtc":"2026-12-24T00:00:00Z","sections":[],"dependencies":[]}""");

        var renderDocument = StudioPublishedRenderDocument.Parse(revision.Json);

        Assert.Equal(revision.ManifestChecksum, renderDocument.ManifestChecksum);
        Assert.Empty(renderDocument.RenderManifest["dependencies"]!.AsArray());
    }

    [Fact]
    public void Published_render_document_rejects_manifest_tampering()
    {
        var revision = StudioRevisionSnapshot.Create(
            """{"pageId":"page-1","sections":[]}""",
            """{"manifestSchemaVersion":1,"generatedAtUtc":"2026-12-24T00:00:00Z","sections":[],"dependencies":[]}""");
        var envelope = System.Text.Json.Nodes.JsonNode.Parse(revision.Json)!.AsObject();
        envelope["renderManifest"]!["dependencies"]!.AsArray().Add(
            new System.Text.Json.Nodes.JsonObject { ["assetId"] = Guid.NewGuid().ToString("D") });

        var error = Assert.Throws<StudioDomainException>(() =>
            StudioPublishedRenderDocument.Parse(envelope.ToJsonString()));

        Assert.Equal("published-manifest-checksum-mismatch", error.Code);
    }

    [Fact]
    public void Published_render_document_rejects_unsupported_snapshot_schema()
    {
        var error = Assert.Throws<StudioDomainException>(() =>
            StudioPublishedRenderDocument.Parse("""{"revisionSnapshotSchemaVersion":2,"content":{},"renderManifest":{}}"""));

        Assert.Equal("published-snapshot-schema-unsupported", error.Code);
    }

    [Fact]
    public void Published_render_document_rejects_missing_manifest_arrays()
    {
        var revision = StudioRevisionSnapshot.Create(
            """{"pageId":"page-1","sections":[]}""",
            """{"manifestSchemaVersion":1,"generatedAtUtc":"2026-12-24T00:00:00Z","sections":[],"dependencies":[]}""");
        var envelope = System.Text.Json.Nodes.JsonNode.Parse(revision.Json)!.AsObject();
        envelope["renderManifest"]!["dependencies"] = null;
        var manifest = envelope["renderManifest"]!.AsObject();
        manifest.Remove("manifestChecksum");
        manifest["manifestChecksum"] = StudioManifestCanonicalizer.ComputeManifestChecksum(manifest.ToJsonString());

        var error = Assert.Throws<StudioDomainException>(() =>
            StudioPublishedRenderDocument.Parse(envelope.ToJsonString()));

        Assert.Equal("published-manifest-shape-invalid", error.Code);
    }

}
