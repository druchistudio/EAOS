using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace EAOS.DruChi.Studio.Domain;

/// <summary>
/// Canonical JSON and SHA-256 rules shared by revision preparation and verification.
/// Object keys are ordinally sorted; array order is preserved because arrays carry
/// explicitly normalized composition order.
/// </summary>
public static class StudioManifestCanonicalizer
{
    public static string Canonicalize(JsonElement value)
    {
        var node = JsonNode.Parse(value.GetRawText())
            ?? throw new StudioDomainException("manifest-json-invalid", "Manifest must be a JSON value.");
        return CanonicalizeNode(node);
    }

    public static string Canonicalize(string json)
    {
        JsonNode node;
        try
        {
            node = JsonNode.Parse(json) ?? throw new JsonException();
        }
        catch (JsonException)
        {
            throw new StudioDomainException("manifest-json-invalid", "Manifest must contain valid JSON.");
        }
        return CanonicalizeNode(node);
    }

    public static string ComputeSha256(string canonicalJson)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalJson))).ToLowerInvariant();

    public static string ComputeManifestChecksum(string manifestJson)
    {
        var root = JsonNode.Parse(manifestJson) as JsonObject
            ?? throw new StudioDomainException("manifest-object-required", "Manifest must be a JSON object.");
        root.Remove("generatedAtUtc");
        root.Remove("manifestChecksum");
        return ComputeSha256(CanonicalizeNode(root));
    }

    private static string CanonicalizeNode(JsonNode? node)
    {
        if (node is null) return "null";
        if (node is JsonObject obj)
        {
            var properties = obj.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => JsonSerializer.Serialize(pair.Key) + ":" + CanonicalizeNode(pair.Value));
            return "{" + string.Join(",", properties) + "}";
        }
        if (node is JsonArray array)
            return "[" + string.Join(",", array.Select(CanonicalizeNode)) + "]";
        return node.ToJsonString(new JsonSerializerOptions { WriteIndented = false });
    }
}
