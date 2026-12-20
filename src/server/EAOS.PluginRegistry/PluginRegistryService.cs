using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using EAOS.PluginPackaging;

namespace EAOS.PluginRegistry;

public sealed class PluginRegistryService(IPluginRegistryStore store, TimeProvider? clock = null)
{
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private const int MaximumPackageBytes = 256 * 1024 * 1024;

    public PublisherRecord RegisterPublisher(string publisherId, string displayName, string actor)
    {
        Require(publisherId, nameof(publisherId), 64);
        Require(displayName, nameof(displayName), 200);
        Require(actor, nameof(actor), 128);
        return store.CreatePublisher(new PublisherRecord(publisherId, displayName, PublisherStatus.Active, _clock.GetUtcNow()), actor);
    }

    public PublisherKeyRecord EnrollPublisherKey(string publisherId, string keyId, string algorithm,
        string publicKeyPem, IEnumerable<string> authorizedPluginIds, string actor,
        DateTimeOffset? notBefore = null, DateTimeOffset? expiresAt = null)
    {
        Require(publisherId, nameof(publisherId), 64);
        Require(keyId, nameof(keyId), 128);
        Require(algorithm, nameof(algorithm), 40);
        Require(publicKeyPem, nameof(publicKeyPem), 16_384);
        Require(actor, nameof(actor), 128);
        var plugins = authorizedPluginIds?.ToHashSet(StringComparer.Ordinal)
            ?? throw new ArgumentNullException(nameof(authorizedPluginIds));
        if (plugins.Count == 0 || plugins.Any(x => string.IsNullOrWhiteSpace(x) || x.Length > 64))
            throw new PluginRegistryException("A publisher key must be explicitly authorized for at least one plugin ID.");
        if (algorithm is not (PluginPackageSignatures.Ed25519 or PluginPackageSignatures.EcdsaP256Sha256 or PluginPackageSignatures.RsaPssSha256))
            throw new PluginRegistryException("Unsupported publisher key algorithm.");
        if (expiresAt is not null && notBefore is not null && expiresAt <= notBefore)
            throw new PluginRegistryException("Key expiry must be later than its activation time.");
        ValidatePublicKey(algorithm, publicKeyPem);
        if (store.GetPublisher(publisherId) is not { Status: PublisherStatus.Active })
            throw new PluginRegistryException("Publisher must exist and be active before enrolling a key.");
        var key = new PublisherKeyRecord(publisherId, keyId, algorithm, publicKeyPem, plugins,
            PublisherKeyStatus.Active, _clock.GetUtcNow(), notBefore, expiresAt);
        return store.EnrollKey(key, actor);
    }

    public PublisherRecord SuspendPublisher(string publisherId, string actor, string reason) =>
        store.SetPublisherStatus(publisherId, PublisherStatus.Suspended, actor, Require(reason, nameof(reason), 1000));

    public PublisherRecord ReactivatePublisher(string publisherId, string actor, string reason) =>
        store.SetPublisherStatus(publisherId, PublisherStatus.Active, actor, Require(reason, nameof(reason), 1000));

    public void RevokePublisherKey(string publisherId, string keyId, string algorithm, string actor, string reason) =>
        store.RevokeKey(publisherId, keyId, algorithm, actor, Require(reason, nameof(reason), 1000));

    public PluginReleaseRecord SubmitPackage(ReadOnlyMemory<byte> packageBytes, string actor)
    {
        if (packageBytes.Length is < 1 or > MaximumPackageBytes)
            throw new PluginRegistryException("Package size is outside the accepted range.");
        Require(actor, nameof(actor), 128);
        var temp = Path.Combine(Path.GetTempPath(), "eaos-registry-" + Guid.NewGuid().ToString("N") + ".eaospkg");
        try
        {
            File.WriteAllBytes(temp, packageBytes.ToArray());
            string pluginId;
            using (var archive = ZipFile.OpenRead(temp))
            {
                var manifestEntry = archive.GetEntry("plugin.manifest.json")
                    ?? throw new PluginRegistryException("Package manifest is missing.");
                if (manifestEntry.Length is < 1 or > 1024 * 1024)
                    throw new PluginRegistryException("Package manifest exceeds the registry inspection limit.");
                using var input = manifestEntry.Open();
                using var buffer = new MemoryStream();
                input.CopyTo(buffer);
                pluginId = PluginPackageManifestValidator.ParseAndValidate(buffer.ToArray()).Plugin.Id;
            }
            var result = PluginPackageValidator.Validate(temp, new StorePublisherKeyResolver(store, _clock, pluginId));
            var publisher = store.GetPublisher(result.Manifest.Plugin.PublisherId);
            if (publisher is not { Status: PublisherStatus.Active })
                throw new PluginRegistryException("Publisher is not active.");
            var release = new PluginReleaseRecord(Guid.NewGuid(), result.Manifest.Plugin.Id, result.Manifest.Plugin.Code,
                result.Manifest.Plugin.Name, result.Manifest.Plugin.PublisherId, result.Manifest.Plugin.Version,
                result.PackageSha256, result.ManifestSha256, result.PublisherKeyId, result.SignatureAlgorithm,
                PluginReleaseStatus.Draft, packageBytes.ToArray(), _clock.GetUtcNow());
            return store.AddRelease(release, actor);
        }
        catch (PluginPackageException ex) { throw new PluginRegistryException("Package rejected: " + ex.Message); }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    public PluginReleaseRecord PublishRelease(Guid releaseId, string actor, string reason = "Publisher release approved") =>
        store.ChangeReleaseStatus(releaseId, PluginReleaseStatus.Published, actor, reason);

    public PluginReleaseRecord DeprecateRelease(Guid releaseId, string actor, string reason) =>
        store.ChangeReleaseStatus(releaseId, PluginReleaseStatus.Deprecated, actor, Require(reason, nameof(reason), 1000));

    public PluginReleaseRecord RevokeRelease(Guid releaseId, string actor, string reason) =>
        store.ChangeReleaseStatus(releaseId, PluginReleaseStatus.Revoked, actor, Require(reason, nameof(reason), 1000));

    public IReadOnlyList<PluginReleaseSummary> ListReleases(string? pluginId = null) => store.ListReleases(pluginId);

    public byte[] DownloadRelease(Guid releaseId)
    {
        var release = store.GetRelease(releaseId) ?? throw new PluginRegistryException("Release was not found.");
        if (release.Status is not (PluginReleaseStatus.Published or PluginReleaseStatus.Deprecated))
            throw new PluginRegistryException("Only published or deprecated releases are downloadable.");
        return release.PackageBytes.ToArray();
    }

    public IReadOnlyList<PluginRegistryAuditRecord> GetAudit(string? subjectId = null) => store.GetAudit(subjectId);

    private static string Require(string value, string name, int max)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > max)
            throw new PluginRegistryException($"{name} is required and must not exceed {max} characters.");
        return value.Trim();
    }

    private static void ValidatePublicKey(string algorithm, string pem)
    {
        try
        {
            if (algorithm == PluginPackageSignatures.Ed25519)
            {
                _ = NSec.Cryptography.PublicKey.Import(NSec.Cryptography.SignatureAlgorithm.Ed25519,
                    System.Text.Encoding.UTF8.GetBytes(pem), NSec.Cryptography.KeyBlobFormat.PkixPublicKeyText);
            }
            else if (algorithm == PluginPackageSignatures.EcdsaP256Sha256)
            {
                using var key = ECDsa.Create(); key.ImportFromPem(pem);
                if (key.KeySize != 256) throw new PluginRegistryException("ECDSA publisher keys must use P-256.");
            }
            else
            {
                using var key = RSA.Create(); key.ImportFromPem(pem);
                if (key.KeySize < 3072) throw new PluginRegistryException("RSA publisher keys must be at least 3072 bits.");
            }
        }
        catch (PluginRegistryException) { throw; }
        catch (Exception ex) when (ex is CryptographicException or ArgumentException or FormatException)
        { throw new PluginRegistryException("Publisher public key is invalid for the declared algorithm."); }
    }

    private sealed class StorePublisherKeyResolver(IPluginRegistryStore store, TimeProvider clock, string pluginId) : IPluginPublisherKeyResolver
    {
        public bool TryResolve(string publisherId, string keyId, string algorithm, out string publicKeyPem)
        {
            publicKeyPem = "";
            if (store.GetPublisher(publisherId) is not { Status: PublisherStatus.Active }) return false;
            var key = store.GetKey(publisherId, keyId, algorithm);
            if (key is not { Status: PublisherKeyStatus.Active }) return false;
            var now = clock.GetUtcNow();
            if (key.NotBefore is not null && now < key.NotBefore || key.ExpiresAt is not null && now >= key.ExpiresAt) return false;
            if (!key.AuthorizedPluginIds.Contains("*") && !key.AuthorizedPluginIds.Contains(pluginId)) return false;
            publicKeyPem = key.PublicKeyPem;
            return true;
        }

    }
}
