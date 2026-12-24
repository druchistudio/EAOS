using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace EAOS.DruChi.Studio.Domain;

/// <summary>
/// Verified, immutable render input read from a published revision snapshot.
/// This parser deliberately performs no catalogue lookups: every dependency
/// required by rendering must already be embedded in the revision manifest.
/// </summary>
public sealed record StudioPublishedRenderDocument(
    JsonObject Content,
    JsonObject RenderManifest,
    string ManifestChecksum)
{
    public static StudioPublishedRenderDocument Parse(string revisionSnapshotJson)
    {
        JsonObject envelope;
        try
        {
            envelope = JsonNode.Parse(StudioManifestCanonicalizer.Canonicalize(revisionSnapshotJson)) as JsonObject
                ?? throw new JsonException();
        }
        catch (JsonException)
        {
            throw new StudioDomainException("published-snapshot-invalid", "Published revision snapshot must be a valid JSON object.");
        }

        if (envelope["revisionSnapshotSchemaVersion"]?.GetValue<int?>() != 1)
            throw new StudioDomainException("published-snapshot-schema-unsupported", "Only published revision snapshot schema version 1 is supported.");

        var content = envelope["content"] as JsonObject
            ?? throw new StudioDomainException("published-snapshot-content-invalid", "Published revision content must be a JSON object.");
        var manifest = envelope["renderManifest"] as JsonObject
            ?? throw new StudioDomainException("published-snapshot-manifest-invalid", "Published revision render manifest must be a JSON object.");

        if (manifest["manifestSchemaVersion"]?.GetValue<int?>() != 1)
            throw new StudioDomainException("published-manifest-schema-unsupported", "Only render manifest schema version 1 is supported.");

        var storedChecksum = manifest["manifestChecksum"]?.GetValue<string>();
        if (string.IsNullOrWhiteSpace(storedChecksum)
            || storedChecksum.Length != 64
            || storedChecksum.Any(character => !Uri.IsHexDigit(character))
            || !string.Equals(storedChecksum, storedChecksum.ToLowerInvariant(), StringComparison.Ordinal))
            throw new StudioDomainException("published-manifest-checksum-invalid", "Published render manifest checksum is missing or malformed.");

        var actualChecksum = StudioManifestCanonicalizer.ComputeManifestChecksum(manifest.ToJsonString());
        if (!CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.ASCII.GetBytes(storedChecksum),
                System.Text.Encoding.ASCII.GetBytes(actualChecksum)))
            throw new StudioDomainException("published-manifest-checksum-mismatch", "Published render manifest checksum does not match its immutable content.");

        if (manifest["sections"] is not JsonArray || manifest["dependencies"] is not JsonArray)
            throw new StudioDomainException("published-manifest-shape-invalid", "Published render manifest must contain sections and dependencies arrays.");

        return new StudioPublishedRenderDocument(
            (JsonObject)content.DeepClone(),
            (JsonObject)manifest.DeepClone(),
            storedChecksum);
    }
}
