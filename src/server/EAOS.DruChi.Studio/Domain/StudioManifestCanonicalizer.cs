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
    public const int MaximumManifestUtf8Bytes = 2 * 1024 * 1024;
    public const int MaximumJsonDepth = 48;

    public static string Canonicalize(JsonElement value)
    {
        RejectDuplicateProperties(value, "$");
        var node = JsonNode.Parse(value.GetRawText())
            ?? throw new StudioDomainException("manifest-json-invalid", "Manifest must be a JSON value.");
        return CanonicalizeNode(node);
    }

    public static string Canonicalize(string json)
    {
        if (string.IsNullOrWhiteSpace(json)
            || Encoding.UTF8.GetByteCount(json) > MaximumManifestUtf8Bytes)
            throw new StudioDomainException("manifest-size-limit", "Manifest is empty or exceeds the 2 MB limit.");

        JsonNode node;
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = MaximumJsonDepth });
            RejectDuplicateProperties(document.RootElement, "$");
            node = JsonNode.Parse(json) ?? throw new JsonException();
        }
        catch (JsonException)
        {
            throw new StudioDomainException("manifest-json-invalid", "Manifest must contain valid bounded JSON.");
        }
        return CanonicalizeNode(node);
    }

    public static string ComputeSha256(string canonicalJson)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonicalJson))).ToLowerInvariant();

    public static string ComputeManifestChecksum(string manifestJson)
    {
        var root = JsonNode.Parse(Canonicalize(manifestJson)) as JsonObject
            ?? throw new StudioDomainException("manifest-object-required", "Manifest must be a JSON object.");
        root.Remove("generatedAtUtc");
        root.Remove("manifestChecksum");
        return ComputeSha256(CanonicalizeNode(root));
    }

    private static void RejectDuplicateProperties(JsonElement element, string path)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name))
                    throw new StudioDomainException("manifest-property-duplicate", $"{path}.{property.Name} is duplicated.");
                RejectDuplicateProperties(property.Value, $"{path}.{property.Name}");
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            var index = 0;
            foreach (var child in element.EnumerateArray())
                RejectDuplicateProperties(child, $"{path}[{index++}]");
        }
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
