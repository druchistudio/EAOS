using System.Text.Json.Serialization;

namespace EAOS.PluginPackaging;

public sealed class PluginPackageManifestDocument
{
    [JsonPropertyName("packageFormatVersion")] public string PackageFormatVersion { get; set; } = "";
    [JsonPropertyName("plugin")] public PluginPackageIdentityDocument Plugin { get; set; } = new();
    [JsonPropertyName("dependencies")] public List<PluginPackageDependencyDocument> Dependencies { get; set; } = [];
    [JsonPropertyName("declaredCapabilities")] public List<string> DeclaredCapabilities { get; set; } = [];
    [JsonPropertyName("requiredCapabilities")] public List<string> RequiredCapabilities { get; set; } = [];
    [JsonPropertyName("databaseRequirements")] public List<string> DatabaseRequirements { get; set; } = [];
    [JsonPropertyName("artifacts")] public List<PluginPackageArtifactDocument> Artifacts { get; set; } = [];
}

public sealed class PluginPackageIdentityDocument
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("code")] public string Code { get; set; } = "";
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("description")] public string Description { get; set; } = "";
    [JsonPropertyName("publisherId")] public string PublisherId { get; set; } = "";
    [JsonPropertyName("version")] public string Version { get; set; } = "";
    [JsonPropertyName("supportedApplications")] public List<PluginPackageApplicationDocument> SupportedApplications { get; set; } = [];
    [JsonPropertyName("contractCompatibility")] public string ContractCompatibility { get; set; } = "";
    [JsonPropertyName("metadataSchemaCompatibility")] public string MetadataSchemaCompatibility { get; set; } = "";
}

public sealed class PluginPackageApplicationDocument
{
    [JsonPropertyName("applicationId")] public string ApplicationId { get; set; } = "";
    [JsonPropertyName("versionRange")] public string VersionRange { get; set; } = "";
}

public sealed class PluginPackageDependencyDocument
{
    [JsonPropertyName("pluginId")] public string PluginId { get; set; } = "";
    [JsonPropertyName("versionRange")] public string VersionRange { get; set; } = "";
}

public sealed class PluginPackageArtifactDocument
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    [JsonPropertyName("kind")] public string Kind { get; set; } = "";
    [JsonPropertyName("target")] public string Target { get; set; } = "";
    [JsonPropertyName("path")] public string Path { get; set; } = "";
    [JsonPropertyName("mediaType")] public string MediaType { get; set; } = "";
    [JsonPropertyName("sizeBytes")] public long SizeBytes { get; set; }
    [JsonPropertyName("sha256")] public string Sha256 { get; set; } = "";
    [JsonPropertyName("entryPoint")] public string? EntryPoint { get; set; }
}

public sealed class PluginPackageSignatureDocument
{
    [JsonPropertyName("formatVersion")] public string FormatVersion { get; set; } = "1.0";
    [JsonPropertyName("algorithm")] public string Algorithm { get; set; } = "";
    [JsonPropertyName("keyId")] public string KeyId { get; set; } = "";
    [JsonPropertyName("signedManifestSha256")] public string SignedManifestSha256 { get; set; } = "";
    [JsonPropertyName("signature")] public string Signature { get; set; } = "";
}

public sealed record PluginPackageValidationResult(
    PluginPackageManifestDocument Manifest,
    string PackageSha256,
    string ManifestSha256,
    string PublisherKeyId,
    string SignatureAlgorithm,
    IReadOnlyList<string> ArtifactPaths);

public sealed class PluginPackageException : Exception
{
    public PluginPackageException(string message) : base(message) { }
    public PluginPackageException(string message, Exception innerException) : base(message, innerException) { }
}

public interface IPluginPublisherKeyResolver
{
    bool TryResolve(string publisherId, string keyId, string algorithm, out string publicKeyPem);
}

public sealed class InMemoryPluginPublisherKeyResolver : IPluginPublisherKeyResolver
{
    private readonly Dictionary<(string PublisherId, string KeyId, string Algorithm), string> _keys = new();

    public void Add(string publisherId, string keyId, string algorithm, string publicKeyPem)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(publisherId);
        ArgumentException.ThrowIfNullOrWhiteSpace(keyId);
        ArgumentException.ThrowIfNullOrWhiteSpace(publicKeyPem);
        var key = (publisherId, keyId, algorithm);
        if (!_keys.TryAdd(key, publicKeyPem))
            throw new ArgumentException("A publisher key with this identity is already registered.");
    }

    public bool TryResolve(string publisherId, string keyId, string algorithm, out string publicKeyPem) =>
        _keys.TryGetValue((publisherId, keyId, algorithm), out publicKeyPem!);
}
