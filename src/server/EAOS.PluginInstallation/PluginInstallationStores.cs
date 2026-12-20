using System.Security.Cryptography;

namespace EAOS.PluginInstallation;

public sealed class InMemoryPluginInstallationStore : IPluginInstallationStore
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, PluginInstallationRecord> _records = [];
    private readonly Dictionary<(string Instance, string Plugin), Guid> _byInstancePlugin = [];
    private readonly List<PluginInstallationEvent> _events = [];

    public PluginInstallationRecord? Get(Guid installationId)
    {
        lock (_gate) return _records.GetValueOrDefault(installationId);
    }

    public PluginInstallationRecord? Find(string applicationInstanceId, string pluginId)
    {
        lock (_gate)
            return _byInstancePlugin.TryGetValue((applicationInstanceId, pluginId), out var id) ? _records[id] : null;
    }

    public PluginInstallationRecord Create(PluginInstallationRecord installation)
    {
        lock (_gate)
        {
            if (_records.ContainsKey(installation.InstallationId))
                throw new PluginInstallationException("installation-conflict", "Installation ID already exists.");
            if (_byInstancePlugin.ContainsKey((installation.ApplicationInstanceId, installation.PluginId)))
                throw new PluginInstallationException("installation-conflict", "Plugin already has an installation record for this application instance.");
            _records.Add(installation.InstallationId, installation);
            _byInstancePlugin.Add((installation.ApplicationInstanceId, installation.PluginId), installation.InstallationId);
            return installation;
        }
    }

    public PluginInstallationRecord Transition(Guid installationId, PluginInstallationStatus expected,
        PluginInstallationStatus next, string actor, string reason, string? failureCode = null, string? failureDetail = null)
    {
        lock (_gate)
        {
            if (!_records.TryGetValue(installationId, out var current))
                throw new PluginInstallationException("installation-not-found", "Plugin installation was not found.");
            if (current.Status != expected || !Allowed(expected, next))
                throw new PluginInstallationException("invalid-installation-transition", $"Installation transition {current.Status} -> {next} is not permitted.");
            var updated = current with { Status = next, UpdatedAt = DateTimeOffset.UtcNow, Actor = actor, FailureCode = failureCode, FailureDetail = failureDetail };
            _records[installationId] = updated;
            _events.Add(new PluginInstallationEvent(Guid.NewGuid(), installationId, expected, next, actor, reason, updated.UpdatedAt));
            return updated;
        }
    }

    public IReadOnlyList<PluginInstallationRecord> List(string? applicationInstanceId = null)
    {
        lock (_gate)
            return _records.Values
                .Where(x => string.IsNullOrWhiteSpace(applicationInstanceId) || x.ApplicationInstanceId == applicationInstanceId)
                .OrderByDescending(x => x.UpdatedAt).ToArray();
    }

    public IReadOnlyList<PluginInstallationEvent> GetEvents(Guid installationId)
    {
        lock (_gate) return _events.Where(x => x.InstallationId == installationId).ToArray();
    }

    internal static bool Allowed(PluginInstallationStatus from, PluginInstallationStatus to) =>
        (from, to) is
            (PluginInstallationStatus.Staged, PluginInstallationStatus.Installed) or
            (PluginInstallationStatus.Staged, PluginInstallationStatus.Failed) or
            (PluginInstallationStatus.Installed, PluginInstallationStatus.Active) or
            (PluginInstallationStatus.Installed, PluginInstallationStatus.Failed) or
            (PluginInstallationStatus.Active, PluginInstallationStatus.Deactivated) or
            (PluginInstallationStatus.Active, PluginInstallationStatus.Revoked) or
            (PluginInstallationStatus.Deactivated, PluginInstallationStatus.Active) or
            (PluginInstallationStatus.Deactivated, PluginInstallationStatus.Revoked) or
            (PluginInstallationStatus.Failed, PluginInstallationStatus.Staged);
}

public sealed class FilePluginInstallationArtifactStore(string rootDirectory) : IPluginInstallationArtifactStore
{
    private readonly string _root = Path.GetFullPath(rootDirectory);

    public async Task<string> StorePackageAsync(string sha256, ReadOnlyMemory<byte> packageBytes, CancellationToken cancellationToken)
    {
        var actual = Convert.ToHexStringLower(SHA256.HashData(packageBytes.Span));
        if (!string.Equals(actual, sha256, StringComparison.Ordinal))
            throw new PluginInstallationException("artifact-digest-mismatch", "Package bytes do not match the content-addressed digest.");
        Directory.CreateDirectory(_root);
        var destination = Path.Combine(_root, actual + ".eaospkg");
        if (File.Exists(destination))
        {
            await VerifyExisting(destination, actual, cancellationToken);
            return destination;
        }

        var temporary = Path.Combine(_root, "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            await File.WriteAllBytesAsync(temporary, packageBytes.ToArray(), cancellationToken);
            try { File.Move(temporary, destination, overwrite: false); }
            catch (IOException) when (File.Exists(destination)) { await VerifyExisting(destination, actual, cancellationToken); }
            return destination;
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    public async Task<Stream> OpenPackageAsync(string sha256, CancellationToken cancellationToken)
    {
        var digest = RequireDigest(sha256);
        var path = Path.Combine(_root, digest + ".eaospkg");
        if (!File.Exists(path)) throw new FileNotFoundException("Staged plugin package was not found.", path);
        await VerifyExisting(path, digest, cancellationToken);
        return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
    }

    private static string RequireDigest(string digest)
    {
        if (digest.Length != 64 || digest.Any(x => !Uri.IsHexDigit(x)))
            throw new PluginInstallationException("invalid-digest", "Package digest must be a SHA-256 hex value.");
        return digest.ToLowerInvariant();
    }

    private static async Task VerifyExisting(string path, string expected, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken);
        if (!string.Equals(Convert.ToHexStringLower(hash), expected, StringComparison.Ordinal))
            throw new PluginInstallationException("artifact-corrupt", "Content-addressed package store contains bytes with an unexpected digest.");
    }
}
