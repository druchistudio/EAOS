using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace EAOS.PluginPackaging;

public static class PluginPackageValidator
{
    public const int MaximumEntries = 512;
    public const long MaximumPackageBytes = 256L * 1024 * 1024;
    public const long MaximumExpandedBytes = 512L * 1024 * 1024;
    public const long MaximumArtifactBytes = 128L * 1024 * 1024;
    public const double MaximumCompressionRatio = 1000d;

    private static readonly JsonSerializerOptions SignatureJsonOptions = new()
    {
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static PluginPackageValidationResult Validate(
        string packagePath,
        IPluginPublisherKeyResolver trustedKeys)
    {
        ArgumentNullException.ThrowIfNull(trustedKeys);
        if (!File.Exists(packagePath))
            throw new FileNotFoundException("Plugin package was not found.", packagePath);
        if (!string.Equals(Path.GetExtension(packagePath), ".eaospkg", StringComparison.OrdinalIgnoreCase))
            throw new PluginPackageException("Plugin package must use the .eaospkg extension.");
        var packageInfo = new FileInfo(packagePath);
        if (packageInfo.Length is < 1 or > MaximumPackageBytes)
            throw new PluginPackageException($"Package must be between 1 byte and {MaximumPackageBytes} bytes.");

        var packageBytes = File.ReadAllBytes(packagePath);
        using var stream = new MemoryStream(packageBytes, writable: false);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false);
        if (archive.Entries.Count is < 2 or > MaximumEntries)
            throw new PluginPackageException($"Package entry count must be between 2 and {MaximumEntries}.");

        var entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
        var caseInsensitiveNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long expandedBytes = 0;
        foreach (var entry in archive.Entries)
        {
            ValidateArchiveEntryName(entry.FullName);
            if (entry.FullName.EndsWith("/", StringComparison.Ordinal))
                throw new PluginPackageException("Directory entries are not permitted in plugin packages.");
            if (!entries.TryAdd(entry.FullName, entry) || !caseInsensitiveNames.Add(entry.FullName))
                throw new PluginPackageException($"Duplicate or case-colliding archive entry '{entry.FullName}'.");
            var unixType = (entry.ExternalAttributes >> 16) & 0xF000;
            if (unixType != 0 && unixType != 0x8000)
                throw new PluginPackageException($"Non-regular archive entry '{entry.FullName}' is not permitted.");
            if (entry.Length < 0 || entry.Length > MaximumArtifactBytes)
                throw new PluginPackageException($"Archive entry '{entry.FullName}' exceeds the per-entry size limit.");
            expandedBytes = checked(expandedBytes + entry.Length);
            if (expandedBytes > MaximumExpandedBytes)
                throw new PluginPackageException("Package exceeds the maximum expanded size.");
            if (entry.Length > 0 && (entry.CompressedLength == 0 || (double)entry.Length / entry.CompressedLength > MaximumCompressionRatio))
                throw new PluginPackageException($"Archive entry '{entry.FullName}' has an unsafe compression ratio.");
        }

        if (!entries.TryGetValue("plugin.manifest.json", out var manifestEntry)
            || !entries.TryGetValue("signature.json", out var signatureEntry))
            throw new PluginPackageException("Package must contain plugin.manifest.json and signature.json at its root.");

        var manifestBytes = ReadBounded(manifestEntry, MaximumArtifactBytes);
        var signatureBytes = ReadBounded(signatureEntry, 64 * 1024);
        var manifest = PluginPackageManifestValidator.ParseAndValidate(manifestBytes);
        PluginPackageSignatureDocument signature;
        try
        {
            using var signatureDocument = JsonDocument.Parse(signatureBytes);
            PluginPackageJsonValidation.EnsureNoDuplicateProperties(signatureDocument.RootElement, "signature envelope");
            PluginPackageJsonValidation.RequireObjectProperties(signatureDocument.RootElement, "Signature envelope",
                "formatVersion", "algorithm", "keyId", "signedManifestSha256", "signature");
            signature = JsonSerializer.Deserialize<PluginPackageSignatureDocument>(signatureBytes, SignatureJsonOptions)
                ?? throw new PluginPackageException("Signature envelope is empty.");
        }
        catch (JsonException ex) { throw new PluginPackageException("Signature envelope JSON is invalid or contains unsupported properties.", ex); }

        if (!trustedKeys.TryResolve(manifest.Plugin.PublisherId, signature.KeyId, signature.Algorithm, out var publicKeyPem))
            throw new PluginPackageException("Publisher signing key is not trusted, active, or authorized for this plugin.");
        if (!PluginPackageSignatures.Verify(manifestBytes, signature, publicKeyPem))
            throw new PluginPackageException("Publisher signature verification failed.");

        var expected = new HashSet<string>(StringComparer.Ordinal)
        {
            "plugin.manifest.json",
            "signature.json"
        };
        foreach (var artifact in manifest.Artifacts)
        {
            if (!expected.Add(artifact.Path))
                throw new PluginPackageException($"Manifest declares duplicate artifact path '{artifact.Path}'.");
            if (!entries.TryGetValue(artifact.Path, out var entry))
                throw new PluginPackageException($"Declared artifact '{artifact.Path}' is missing from the archive.");
            if (entry.Length != artifact.SizeBytes)
                throw new PluginPackageException($"Artifact '{artifact.Path}' size does not match the manifest.");
            var bytes = ReadBounded(entry, MaximumArtifactBytes);
            var actualHash = SHA256.HashData(bytes);
            var expectedHash = Convert.FromHexString(artifact.Sha256);
            if (!CryptographicOperations.FixedTimeEquals(actualHash, expectedHash))
                throw new PluginPackageException($"Artifact '{artifact.Path}' SHA-256 does not match the manifest.");
        }

        if (entries.Keys.Any(path => !expected.Contains(path)))
            throw new PluginPackageException("Package contains payload files that are not declared by the manifest.");

        return new PluginPackageValidationResult(
            manifest,
            Convert.ToHexStringLower(SHA256.HashData(packageBytes)),
            Convert.ToHexStringLower(SHA256.HashData(manifestBytes)),
            signature.KeyId,
            signature.Algorithm,
            manifest.Artifacts.Select(x => x.Path).ToArray());
    }

    private static void ValidateArchiveEntryName(string path)
    {
        if (path is "plugin.manifest.json" or "signature.json")
            return;
        PluginPackageManifestValidator.ValidateArchivePath(path);
    }

    private static byte[] ReadBounded(ZipArchiveEntry entry, long maximum)
    {
        if (entry.Length > maximum)
            throw new PluginPackageException($"Archive entry '{entry.FullName}' exceeds its read limit.");
        using var input = entry.Open();
        using var output = new MemoryStream((int)entry.Length);
        var buffer = new byte[64 * 1024];
        int read;
        while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
        {
            if (output.Length + read > maximum || output.Length + read > entry.Length)
                throw new PluginPackageException($"Archive entry '{entry.FullName}' expands beyond its declared size.");
            output.Write(buffer, 0, read);
        }
        if (output.Length != entry.Length)
            throw new PluginPackageException($"Archive entry '{entry.FullName}' has an inconsistent expanded length.");
        return output.ToArray();
    }
}
