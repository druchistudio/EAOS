using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using EAOS.PluginPackaging;
using NSec.Cryptography;

namespace EAOS.PluginPackaging.Tests;

public sealed class PluginPackageRoundTripTests
{
    [Fact]
    public void Build_and_validate_signed_package_with_ECDSA_P256()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var privatePem = key.ExportPkcs8PrivateKeyPem();
        var publicPem = key.ExportSubjectPublicKeyInfoPem();
        using var temp = new TemporaryDirectory();
        var artifactRoot = Path.Combine(temp.Path, "source");
        var artifact = Path.Combine(artifactRoot, "artifacts", "metadata", "category.json");
        Directory.CreateDirectory(Path.GetDirectoryName(artifact)!);
        File.WriteAllText(artifact, """{"entity":"category","fields":["id","name","code"]}""", Encoding.UTF8);

        var manifestPath = Path.Combine(temp.Path, "manifest.json");
        File.WriteAllText(manifestPath, Manifest(), Encoding.UTF8);
        var packagePath = Path.Combine(temp.Path, "category.eaospkg");

        var digest = PluginPackageBuilder.Build(manifestPath, artifactRoot, packagePath, "publisher-key-1",
            PluginPackageSignatures.EcdsaP256Sha256, privatePem);

        var keys = new InMemoryPluginPublisherKeyResolver();
        keys.Add("druchi", "publisher-key-1", PluginPackageSignatures.EcdsaP256Sha256, publicPem);
        var result = PluginPackageValidator.Validate(packagePath, keys);

        Assert.Equal("product-catalogue", result.Manifest.Plugin.Id);
        Assert.Equal("1.0.0", result.Manifest.Plugin.Version);
        Assert.Single(result.ArtifactPaths);
        Assert.Equal(digest, result.PackageSha256);
    }

    [Fact]
    public void Rejects_untrusted_publisher_key()
    {
        using var signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var temp = new TemporaryDirectory();
        var (manifest, root) = CreateInput(temp.Path);
        var package = Path.Combine(temp.Path, "test.eaospkg");
        PluginPackageBuilder.Build(manifest, root, package, "key-1", PluginPackageSignatures.EcdsaP256Sha256, signer.ExportPkcs8PrivateKeyPem());

        var resolver = new InMemoryPluginPublisherKeyResolver();
        resolver.Add("druchi", "key-1", PluginPackageSignatures.EcdsaP256Sha256, other.ExportSubjectPublicKeyInfoPem());
        Assert.Throws<PluginPackageException>(() => PluginPackageValidator.Validate(package, resolver));
    }

    [Fact]
    public void Rejects_archive_with_undeclared_payload()
    {
        using var signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var temp = new TemporaryDirectory();
        var (manifest, root) = CreateInput(temp.Path);
        var package = Path.Combine(temp.Path, "test.eaospkg");
        PluginPackageBuilder.Build(manifest, root, package, "key-1", PluginPackageSignatures.EcdsaP256Sha256, signer.ExportPkcs8PrivateKeyPem());

        var rewritten = Path.Combine(temp.Path, "rewritten.eaospkg");
        using (var input = ZipFile.OpenRead(package))
        using (var output = ZipFile.Open(rewritten, ZipArchiveMode.Create))
        {
            foreach (var entry in input.Entries)
            {
                var copy = output.CreateEntry(entry.FullName);
                using var source = entry.Open();
                using var target = copy.Open();
                source.CopyTo(target);
            }
            using var extra = output.CreateEntry("artifacts/resources/undeclared.txt").Open();
            extra.Write("untrusted"u8);
        }

        var resolver = new InMemoryPluginPublisherKeyResolver();
        resolver.Add("druchi", "key-1", PluginPackageSignatures.EcdsaP256Sha256, signer.ExportSubjectPublicKeyInfoPem());
        Assert.Throws<PluginPackageException>(() => PluginPackageValidator.Validate(rewritten, resolver));
    }

    [Fact]
    public void Rejects_path_traversal()
    {
        Assert.Throws<PluginPackageException>(() =>
            PluginPackageManifestValidator.ValidateArchivePath("artifacts/metadata/../../outside.json"));
    }

    [Fact]
    public void Rejects_manifest_with_unknown_properties()
    {
        var json = Manifest().Replace("\"artifacts\":", "\"unexpected\": true, \"artifacts\":", StringComparison.Ordinal);
        Assert.Throws<PluginPackageException>(() => PluginPackageManifestValidator.ParseAndValidate(Encoding.UTF8.GetBytes(json)));
    }

    [Fact]
    public void Rejects_modified_manifest_after_signature_creation()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var bytes = Encoding.UTF8.GetBytes(Manifest());
        var signature = PluginPackageSignatures.Sign(bytes, "key-1", PluginPackageSignatures.EcdsaP256Sha256, key.ExportPkcs8PrivateKeyPem());
        var changed = bytes.Concat(Encoding.UTF8.GetBytes(" ")).ToArray();
        Assert.False(PluginPackageSignatures.Verify(changed, signature, key.ExportSubjectPublicKeyInfoPem()));
    }

    [Fact]
    public void Rejects_missing_required_manifest_property()
    {
        var json = Manifest().Replace("\"dependencies\": [],", "", StringComparison.Ordinal);
        Assert.Throws<PluginPackageException>(() =>
            PluginPackageManifestValidator.ParseAndValidate(Encoding.UTF8.GetBytes(json)));
    }

    [Fact]
    public void Rejects_artifact_bytes_changed_after_signing()
    {
        using var signer = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var temp = new TemporaryDirectory();
        var (manifest, root) = CreateInput(temp.Path);
        var package = Path.Combine(temp.Path, "signed.eaospkg");
        PluginPackageBuilder.Build(manifest, root, package, "key-1",
            PluginPackageSignatures.EcdsaP256Sha256, signer.ExportPkcs8PrivateKeyPem());

        var tampered = Path.Combine(temp.Path, "tampered.eaospkg");
        using (var input = ZipFile.OpenRead(package))
        using (var output = ZipFile.Open(tampered, ZipArchiveMode.Create))
        {
            foreach (var entry in input.Entries)
            {
                var copy = output.CreateEntry(entry.FullName);
                using var source = entry.Open();
                using var target = copy.Open();
                if (entry.FullName == "artifacts/metadata/category.json")
                {
                    using var buffer = new MemoryStream();
                    source.CopyTo(buffer);
                    var bytes = buffer.ToArray();
                    bytes[0] = (byte)'[';
                    target.Write(bytes);
                }
                else
                {
                    source.CopyTo(target);
                }
            }
        }

        var resolver = new InMemoryPluginPublisherKeyResolver();
        resolver.Add("druchi", "key-1", PluginPackageSignatures.EcdsaP256Sha256, signer.ExportSubjectPublicKeyInfoPem());
        Assert.Throws<PluginPackageException>(() => PluginPackageValidator.Validate(tampered, resolver));
    }

    [Fact]
    public void Ed25519_signature_round_trips_using_PKIX_PEM_keys()
    {
        var creation = new KeyCreationParameters
        {
            ExportPolicy = KeyExportPolicies.AllowPlaintextExport
        };
        using var key = Key.Create(SignatureAlgorithm.Ed25519, creation);
        var privatePem = Encoding.UTF8.GetString(key.Export(KeyBlobFormat.PkixPrivateKeyText));
        var publicPem = Encoding.UTF8.GetString(key.PublicKey.Export(KeyBlobFormat.PkixPublicKeyText));
        var manifestBytes = Encoding.UTF8.GetBytes(Manifest());

        var signature = PluginPackageSignatures.Sign(manifestBytes, "ed25519-key-1",
            PluginPackageSignatures.Ed25519, privatePem);

        Assert.True(PluginPackageSignatures.Verify(manifestBytes, signature, publicPem));
    }

    [Fact]
    public void RsaPss_signature_round_trips_with_minimum_supported_key_size()
    {
        using var key = RSA.Create(3072);
        var privatePem = key.ExportPkcs8PrivateKeyPem();
        var publicPem = key.ExportSubjectPublicKeyInfoPem();
        var manifestBytes = Encoding.UTF8.GetBytes(Manifest());

        var signature = PluginPackageSignatures.Sign(manifestBytes, "rsa-key-1",
            PluginPackageSignatures.RsaPssSha256, privatePem);

        Assert.True(PluginPackageSignatures.Verify(manifestBytes, signature, publicPem));
    }

    private static (string ManifestPath, string ArtifactRoot) CreateInput(string root)
    {
        var artifactRoot = Path.Combine(root, "source");
        var artifact = Path.Combine(artifactRoot, "artifacts", "metadata", "category.json");
        Directory.CreateDirectory(Path.GetDirectoryName(artifact)!);
        File.WriteAllText(artifact, """{"entity":"category"}""", Encoding.UTF8);
        var manifestPath = Path.Combine(root, "manifest.json");
        File.WriteAllText(manifestPath, Manifest(), Encoding.UTF8);
        return (manifestPath, artifactRoot);
    }

    private static string Manifest() => """
    {
      "packageFormatVersion": "1.0",
      "plugin": {
        "id": "product-catalogue",
        "code": "product-catalogue",
        "name": "Product Catalogue",
        "description": "Product catalogue metadata plugin.",
        "publisherId": "druchi",
        "version": "1.0.0",
        "supportedApplications": [
          { "applicationId": "commerce", "versionRange": "^1.0.0" }
        ],
        "contractCompatibility": "^1.0.0",
        "metadataSchemaCompatibility": "^1.0.0"
      },
      "dependencies": [],
      "declaredCapabilities": [],
      "requiredCapabilities": [],
      "databaseRequirements": [],
      "artifacts": [
        {
          "id": "category-metadata",
          "kind": "metadata-document",
          "target": "metadata",
          "path": "artifacts/metadata/category.json",
          "mediaType": "application/json",
          "sizeBytes": 1,
          "sha256": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
        }
      ]
    }
    """;

    private sealed class TemporaryDirectory : IDisposable
    {
        public TemporaryDirectory()
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "EAOS.PackageTests." + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }
        public void Dispose()
        {
            if (Directory.Exists(Path))
                Directory.Delete(Path, recursive: true);
        }
    }
}
