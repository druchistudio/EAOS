using System.Text.Json;
using System.Text.Json.Serialization;
using EAOS.Contracts.Identity;
using ApplicationId = EAOS.Contracts.Identity.ApplicationId;
using EAOS.Contracts.Plugins;

namespace EAOS.PluginPackaging;

public static class PluginPackageManifestValidator
{
    public const string SupportedPackageFormatVersion = "1.0";
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    public static PluginPackageManifestDocument ParseAndValidate(ReadOnlySpan<byte> json)
    {
        PluginPackageManifestDocument manifest;
        var jsonPayload = json.Length >= 3 && json[0] == 0xEF && json[1] == 0xBB && json[2] == 0xBF
            ? json[3..]
            : json;
        try
        {
            using var document = JsonDocument.Parse(jsonPayload.ToArray());
            var root = document.RootElement;
            PluginPackageJsonValidation.EnsureNoDuplicateProperties(root, "plugin manifest");
            PluginPackageJsonValidation.RequireObjectProperties(root, "Plugin manifest",
                "packageFormatVersion", "plugin", "dependencies", "declaredCapabilities",
                "requiredCapabilities", "databaseRequirements", "artifacts");
            foreach (var name in new[] { "dependencies", "declaredCapabilities", "requiredCapabilities", "databaseRequirements", "artifacts" })
                PluginPackageJsonValidation.RequireArray(root.GetProperty(name), $"Manifest {name}");
            var pluginElement = root.GetProperty("plugin");
            PluginPackageJsonValidation.RequireObjectProperties(pluginElement, "Plugin identity",
                "id", "code", "name", "description", "publisherId", "version",
                "supportedApplications", "contractCompatibility", "metadataSchemaCompatibility");
            var applications = pluginElement.GetProperty("supportedApplications");
            PluginPackageJsonValidation.RequireArray(applications, "Supported applications");
            foreach (var application in applications.EnumerateArray())
                PluginPackageJsonValidation.RequireObjectProperties(application, "Supported application", "applicationId", "versionRange");
            foreach (var dependency in root.GetProperty("dependencies").EnumerateArray())
                PluginPackageJsonValidation.RequireObjectProperties(dependency, "Plugin dependency", "pluginId", "versionRange");
            foreach (var artifact in root.GetProperty("artifacts").EnumerateArray())
                PluginPackageJsonValidation.RequireObjectProperties(artifact, "Package artifact",
                    "id", "kind", "target", "path", "mediaType", "sizeBytes", "sha256");

            manifest = JsonSerializer.Deserialize<PluginPackageManifestDocument>(jsonPayload, JsonOptions)
                ?? throw new PluginPackageException("Package manifest is empty.");
        }
        catch (JsonException ex)
        {
            throw new PluginPackageException("Package manifest JSON is invalid or contains unsupported properties.", ex);
        }

        Validate(manifest);
        return manifest;
    }

    public static void Validate(PluginPackageManifestDocument manifest)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        try
        {
            if (manifest.PackageFormatVersion != SupportedPackageFormatVersion)
                throw new PluginPackageException($"Unsupported package format version '{manifest.PackageFormatVersion}'.");
            var plugin = manifest.Plugin ?? throw new PluginPackageException("Plugin identity is required.");
            var identity = PluginIdentity.Create(
                PluginId.Parse(plugin.Id),
                PluginCode.Parse(plugin.Code),
                plugin.Name,
                plugin.Description,
                PublisherId.Parse(plugin.PublisherId),
                PluginVersion.Parse(plugin.Version),
                (plugin.SupportedApplications ?? []).Select(x => new SupportedApplicationDeclaration(
                    ApplicationId.Parse(x.ApplicationId),
                    SemanticVersionRange.Parse(x.VersionRange))).ToArray(),
                new EaosContractCompatibility(SemanticVersionRange.Parse(plugin.ContractCompatibility)),
                new MetadataSchemaCompatibility(SemanticVersionRange.Parse(plugin.MetadataSchemaCompatibility)));

            var dependencies = (manifest.Dependencies ?? []).Select(x =>
                new PluginDependencyDeclaration(PluginId.Parse(x.PluginId), SemanticVersionRange.Parse(x.VersionRange))).ToArray();
            var declared = (manifest.DeclaredCapabilities ?? []).Select(CapabilityId.Parse).ToArray();
            var required = (manifest.RequiredCapabilities ?? []).Select(CapabilityId.Parse).ToArray();
            var migrations = (manifest.DatabaseRequirements ?? []).Select(DatabaseMigrationVersion.Parse).ToArray();
            var contractManifest = PluginManifest.Create(identity, dependencies, declared, required, migrations);
            PluginManifestRules.EnsureDistinctDeclarations([contractManifest]);

            if (manifest.Artifacts is null || manifest.Artifacts.Count is < 1 or > PluginPackageValidator.MaximumEntries - 2)
                throw new PluginPackageException("A package must declare between 1 and 510 artifacts.");

            var artifactIds = new HashSet<string>(StringComparer.Ordinal);
            var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var artifact in manifest.Artifacts)
            {
                if (artifact is null)
                    throw new PluginPackageException("Artifact descriptor cannot be null.");
                RequireStableIdentifier(artifact.Id, "Artifact id");
                if (!artifactIds.Add(artifact.Id))
                    throw new PluginPackageException($"Duplicate artifact id '{artifact.Id}'.");
                ValidateArchivePath(artifact.Path);
                if (!paths.Add(artifact.Path))
                    throw new PluginPackageException($"Duplicate or case-colliding artifact path '{artifact.Path}'.");
                if (artifact.SizeBytes is < 1 or > PluginPackageValidator.MaximumArtifactBytes)
                    throw new PluginPackageException($"Artifact '{artifact.Id}' has an invalid size.");
                if (artifact.Sha256 is null || artifact.Sha256.Length != 64
                    || artifact.Sha256.Any(c => !Uri.IsHexDigit(c))
                    || artifact.Sha256 != artifact.Sha256.ToLowerInvariant())
                    throw new PluginPackageException($"Artifact '{artifact.Id}' has an invalid SHA-256 digest.");
                if (string.IsNullOrWhiteSpace(artifact.MediaType) || artifact.MediaType.Length > 128
                    || !System.Text.RegularExpressions.Regex.IsMatch(artifact.MediaType,
                        @"^[A-Za-z0-9!#$&^_.+-]+/[A-Za-z0-9!#$&^_.+-]+$",
                        System.Text.RegularExpressions.RegexOptions.CultureInvariant))
                    throw new PluginPackageException($"Artifact '{artifact.Id}' has an invalid media type.");
                ValidateArtifactTarget(artifact);
                if (artifact.EntryPoint is not null && (artifact.EntryPoint.Length is < 1 or > 256
                    || !System.Text.RegularExpressions.Regex.IsMatch(artifact.EntryPoint,
                        @"^[A-Za-z0-9._:+-]+$",
                        System.Text.RegularExpressions.RegexOptions.CultureInvariant)))
                    throw new PluginPackageException($"Artifact '{artifact.Id}' has an invalid entry point.");
            }
        }
        catch (PluginPackageException) { throw; }
        catch (Exception ex) when (ex is ArgumentException or FormatException or NullReferenceException)
        {
            throw new PluginPackageException("Package manifest violates EAOS plugin identity, version, dependency, or compatibility contracts.", ex);
        }
    }

    public static void ValidateArchivePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Length > 512 || path.Contains('\\'))
            throw new PluginPackageException("Artifact path must be a relative POSIX archive path.");
        if (path.StartsWith("/", StringComparison.Ordinal) || path.Contains(':') || path.Any(char.IsControl))
            throw new PluginPackageException($"Unsafe archive path '{path}'.");
        var segments = path.Split('/');
        if (segments.Any(s => s.Length == 0 || s is "." or ".."))
            throw new PluginPackageException($"Unsafe archive path '{path}'.");
        if (!path.StartsWith("artifacts/", StringComparison.Ordinal))
            throw new PluginPackageException("Artifact paths must be under artifacts/.");
        if (!System.Text.RegularExpressions.Regex.IsMatch(path,
            @"^artifacts/(server|client|metadata|migrations|resources)/[A-Za-z0-9._/-]+$",
            System.Text.RegularExpressions.RegexOptions.CultureInvariant))
            throw new PluginPackageException($"Artifact path '{path}' is outside the package path policy.");
    }

    private static void RequireStableIdentifier(string? value, string concept)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length is < 3 or > 64
            || !System.Text.RegularExpressions.Regex.IsMatch(value, "^[a-z0-9][a-z0-9-]{2,63}$", System.Text.RegularExpressions.RegexOptions.CultureInvariant))
            throw new PluginPackageException($"{concept} must be a stable lowercase identifier.");
    }

    private static void ValidateArtifactTarget(PluginPackageArtifactDocument artifact)
    {
        var valid = artifact.Kind switch
        {
            "server-assembly" => artifact.Target == "server" && artifact.Path.StartsWith("artifacts/server/", StringComparison.Ordinal),
            "client-module" => (artifact.Target is "web" or "desktop" or "mobile") && artifact.Path.StartsWith("artifacts/client/", StringComparison.Ordinal),
            "metadata-document" => artifact.Target == "metadata" && artifact.Path.StartsWith("artifacts/metadata/", StringComparison.Ordinal),
            "database-migration" => artifact.Target == "migration" && artifact.Path.StartsWith("artifacts/migrations/", StringComparison.Ordinal),
            "resource" => artifact.Target == "resource" && artifact.Path.StartsWith("artifacts/resources/", StringComparison.Ordinal),
            _ => false
        };
        if (!valid)
            throw new PluginPackageException($"Artifact '{artifact.Id}' has an unsupported kind, target, or path combination.");
    }
}
