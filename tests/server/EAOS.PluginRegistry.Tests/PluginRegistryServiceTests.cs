using System.Security.Cryptography;
using System.Text;
using EAOS.PluginPackaging;
using EAOS.PluginRegistry;

namespace EAOS.PluginRegistry.Tests;

public sealed class PluginRegistryServiceTests
{
    [Fact]
    public void Accepts_signed_package_persists_immutable_release_and_downloads_after_publish()
    {
        using var fixture = new Fixture();
        var release = fixture.Service.SubmitPackage(fixture.PackageBytes, "registry-admin");
        Assert.Equal(PluginReleaseStatus.Draft, release.Status);
        Assert.Equal("product-catalogue", release.PluginId);
        Assert.Equal(release.PackageSha256, fixture.Store.GetReleaseByDigest(release.PackageSha256)!.PackageSha256);
        var published = fixture.Service.PublishRelease(release.ReleaseId, "registry-admin");
        Assert.Equal(PluginReleaseStatus.Published, published.Status);
        Assert.Equal(fixture.PackageBytes, fixture.Service.DownloadRelease(release.ReleaseId));
        Assert.Contains(fixture.Service.GetAudit(release.ReleaseId.ToString("D")), x => x.Action == PluginRegistryAuditAction.ReleasePublished);
    }

    [Fact]
    public void Rejects_key_not_authorized_for_manifest_plugin()
    {
        using var fixture = new Fixture(authorizedPlugin: "another-plugin");
        Assert.Throws<PluginRegistryException>(() => fixture.Service.SubmitPackage(fixture.PackageBytes, "registry-admin"));
        Assert.Empty(fixture.Store.ListReleases());
    }

    [Fact]
    public void Rejects_duplicate_package_digest_and_duplicate_plugin_version()
    {
        using var fixture = new Fixture();
        fixture.Service.SubmitPackage(fixture.PackageBytes, "registry-admin");
        Assert.Throws<PluginRegistryException>(() => fixture.Service.SubmitPackage(fixture.PackageBytes, "registry-admin"));
        Assert.Single(fixture.Store.ListReleases());
    }

    [Fact]
    public void Revoked_key_cannot_sign_new_release()
    {
        using var fixture = new Fixture();
        fixture.Service.RevokePublisherKey("druchi", "key-1", PluginPackageSignatures.EcdsaP256Sha256, "security-admin", "Compromised");
        Assert.Throws<PluginRegistryException>(() => fixture.Service.SubmitPackage(fixture.PackageBytes, "registry-admin"));
        Assert.Empty(fixture.Store.ListReleases());
    }

    [Fact]
    public void Revoked_release_cannot_be_downloaded_and_status_cannot_be_reversed()
    {
        using var fixture = new Fixture();
        var release = fixture.Service.SubmitPackage(fixture.PackageBytes, "registry-admin");
        fixture.Service.PublishRelease(release.ReleaseId, "registry-admin");
        fixture.Service.RevokeRelease(release.ReleaseId, "security-admin", "Publisher breach");
        Assert.Throws<PluginRegistryException>(() => fixture.Service.DownloadRelease(release.ReleaseId));
        Assert.Throws<PluginRegistryException>(() => fixture.Service.PublishRelease(release.ReleaseId, "registry-admin"));
    }

    [Fact]
    public void Rejects_package_after_publisher_key_revocation()
    {
        using var fixture = new Fixture();
        fixture.Service.RevokePublisherKey("druchi", "key-1", PluginPackageSignatures.EcdsaP256Sha256, "security-admin", "rotate");
        Assert.Throws<PluginRegistryException>(() => fixture.Service.SubmitPackage(fixture.PackageBytes, "registry-admin"));
    }


    [Fact]
    public void Suspended_publisher_cannot_submit_new_packages()
    {
        using var fixture = new Fixture();
        fixture.Service.SuspendPublisher("druchi", "security-admin", "Trust review");
        Assert.Throws<PluginRegistryException>(() => fixture.Service.SubmitPackage(fixture.PackageBytes, "registry-admin"));
        Assert.Empty(fixture.Store.ListReleases());
    }

    private sealed class Fixture : IDisposable
    {
        private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "EAOS.RegistryTests." + Guid.NewGuid().ToString("N"));
        public InMemoryPluginRegistryStore Store { get; } = new();
        public PluginRegistryService Service { get; }
        public byte[] PackageBytes { get; }

        public Fixture(string authorizedPlugin = "product-catalogue")
        {
            Directory.CreateDirectory(_directory);
            Service = new PluginRegistryService(Store);
            Service.RegisterPublisher("druchi", "DruChi", "bootstrap");
            Service.EnrollPublisherKey("druchi", "key-1", PluginPackageSignatures.EcdsaP256Sha256,
                _key.ExportSubjectPublicKeyInfoPem(), [authorizedPlugin], "security-admin");
            var root = Path.Combine(_directory, "source");
            var artifact = Path.Combine(root, "artifacts", "metadata", "category.json");
            Directory.CreateDirectory(Path.GetDirectoryName(artifact)!);
            File.WriteAllText(artifact, """{"entity":"category"}""");
            var manifest = Path.Combine(_directory, "manifest.json");
            File.WriteAllText(manifest, """
            {
              "packageFormatVersion":"1.0",
              "plugin":{"id":"product-catalogue","code":"product-catalogue","name":"Product Catalogue","description":"Category plugin",
                "publisherId":"druchi","version":"1.0.0","supportedApplications":[{"applicationId":"commerce","versionRange":"^1.0.0"}],
                "contractCompatibility":"^1.0.0","metadataSchemaCompatibility":"^1.0.0"},
              "dependencies":[],"declaredCapabilities":[],"requiredCapabilities":[],"databaseRequirements":[],
              "artifacts":[{"id":"category-metadata","kind":"metadata-document","target":"metadata",
                "path":"artifacts/metadata/category.json","mediaType":"application/json","sizeBytes":1,
                "sha256":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"}]
            }
            """);
            var package = Path.Combine(_directory, "product-catalogue.eaospkg");
            PluginPackageBuilder.Build(manifest, root, package, "key-1", PluginPackageSignatures.EcdsaP256Sha256,
                _key.ExportPkcs8PrivateKeyPem());
            PackageBytes = File.ReadAllBytes(package);
        }

        public void Dispose()
        {
            _key.Dispose();
            if (Directory.Exists(_directory)) Directory.Delete(_directory, recursive: true);
        }
    }
}
