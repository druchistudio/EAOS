using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace EAOS.PluginPackaging;

public static class PluginPackageBuilder
{
    public const long MaximumSourceArtifactBytes = 128L * 1024 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string Build(
        string manifestPath,
        string artifactRoot,
        string outputPackagePath,
        string keyId,
        string signatureAlgorithm,
        string privateKeyPem)
    {
        if (!File.Exists(manifestPath))
            throw new FileNotFoundException("Plugin package manifest was not found.", manifestPath);
        if (!Directory.Exists(artifactRoot))
            throw new DirectoryNotFoundException($"Artifact root '{artifactRoot}' was not found.");

        var manifestInfo = new FileInfo(manifestPath);
        if (manifestInfo.Length is < 1 or > 1024 * 1024)
            throw new PluginPackageException("Source manifest must be between 1 byte and 1 MiB.");
        var sourceBytes = File.ReadAllBytes(manifestPath);
        JsonObject root;
        try { root = JsonNode.Parse(sourceBytes)?.AsObject() ?? throw new PluginPackageException("Manifest root must be an object."); }
        catch (System.Text.Json.JsonException ex) { throw new PluginPackageException("Manifest JSON is invalid.", ex); }

        var artifactNodes = root["artifacts"]?.AsArray() ?? throw new PluginPackageException("Manifest artifacts array is required.");
        if (artifactNodes.Count is < 1 or > PluginPackageValidator.MaximumEntries - 2)
            throw new PluginPackageException("A package must declare between 1 and 510 artifacts.");
        var rootFullPath = Path.GetFullPath(artifactRoot);
        var prepared = new List<(string ArchivePath, byte[] Bytes)>();
        long totalArtifactBytes = 0;
        foreach (var node in artifactNodes)
        {
            var artifact = node?.AsObject() ?? throw new PluginPackageException("Artifact descriptor must be an object.");
            var archivePath = artifact["path"]?.GetValue<string>() ?? "";
            PluginPackageManifestValidator.ValidateArchivePath(archivePath);
            var sourcePath = Path.GetFullPath(Path.Combine(rootFullPath, archivePath.Replace('/', Path.DirectorySeparatorChar)));
            var relative = Path.GetRelativePath(rootFullPath, sourcePath);
            if (relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) || Path.IsPathRooted(relative))
                throw new PluginPackageException($"Artifact '{archivePath}' escapes the supplied artifact root.");
            if (!File.Exists(sourcePath))
                throw new FileNotFoundException($"Declared package artifact '{archivePath}' was not found.", sourcePath);
            if ((File.GetAttributes(sourcePath) & FileAttributes.ReparsePoint) != 0)
                throw new PluginPackageException($"Artifact '{archivePath}' cannot be a symbolic link or reparse point.");
            var info = new FileInfo(sourcePath);
            if (info.Length is < 1 or > MaximumSourceArtifactBytes)
                throw new PluginPackageException($"Artifact '{archivePath}' must be between 1 byte and {MaximumSourceArtifactBytes} bytes.");
            totalArtifactBytes = checked(totalArtifactBytes + info.Length);
            if (totalArtifactBytes > PluginPackageValidator.MaximumExpandedBytes)
                throw new PluginPackageException("Declared artifacts exceed the maximum expanded package size.");
            var bytes = File.ReadAllBytes(sourcePath);
            artifact["sizeBytes"] = bytes.LongLength;
            artifact["sha256"] = Convert.ToHexStringLower(SHA256.HashData(bytes));
            prepared.Add((archivePath, bytes));
        }

        var manifestBytes = JsonSerializer.SerializeToUtf8Bytes(root, JsonOptions);
        PluginPackageManifestValidator.ParseAndValidate(manifestBytes);
        var signature = PluginPackageSignatures.Sign(manifestBytes, keyId, signatureAlgorithm, privateKeyPem);
        var signatureBytes = JsonSerializer.SerializeToUtf8Bytes(signature, JsonOptions);

        var outputFullPath = Path.GetFullPath(outputPackagePath);
        if (!string.Equals(Path.GetExtension(outputFullPath), ".eaospkg", StringComparison.OrdinalIgnoreCase))
            throw new PluginPackageException("Plugin package output must use the .eaospkg extension.");
        Directory.CreateDirectory(Path.GetDirectoryName(outputFullPath)!);
        var tempPath = outputFullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: false))
            {
                WriteEntry(archive, "plugin.manifest.json", manifestBytes);
                WriteEntry(archive, "signature.json", signatureBytes);
                foreach (var artifact in prepared.OrderBy(x => x.ArchivePath, StringComparer.Ordinal))
                    WriteEntry(archive, artifact.ArchivePath, artifact.Bytes);
            }
            if (new FileInfo(tempPath).Length > PluginPackageValidator.MaximumPackageBytes)
                throw new PluginPackageException("Built package exceeds the maximum compressed package size.");
            File.Move(tempPath, outputFullPath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
                File.Delete(tempPath);
        }

        return Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(outputFullPath)));
    }

    private static void WriteEntry(ZipArchive archive, string path, byte[] bytes)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        entry.LastWriteTime = new DateTimeOffset(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);
        using var output = entry.Open();
        output.Write(bytes);
    }
}
