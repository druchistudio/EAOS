using System.Text.Json;

namespace EAOS.Host.PlatformAuthoring;

/// <summary>
/// Development draft store for platform authoring.
/// One JSON document per application id. This is not SaaSManagementDB, not an
/// instance database, and not a published package store.
/// </summary>
public sealed class AuthoringDraftStore
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly object _gate = new();
    private readonly string _directory;

    public AuthoringDraftStore(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
            throw new ArgumentException("Authoring draft directory is required.", nameof(directory));
        _directory = Path.GetFullPath(directory);
        Directory.CreateDirectory(_directory);
    }

    public string DirectoryPath => _directory;

    public IReadOnlyList<AuthoringDraftDocument> List()
    {
        lock (_gate)
        {
            var drafts = new List<AuthoringDraftDocument>();
            foreach (var path in Directory.EnumerateFiles(_directory, "*.json"))
                drafts.Add(ReadFile(path));
            drafts.Sort(static (left, right) => string.CompareOrdinal(left.ApplicationId, right.ApplicationId));
            return drafts;
        }
    }

    public AuthoringDraftDocument? Find(string applicationId)
    {
        lock (_gate)
        {
            var path = PathFor(applicationId);
            return File.Exists(path) ? ReadFile(path) : null;
        }
    }

    public void Save(AuthoringDraftDocument draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        lock (_gate)
        {
            var path = PathFor(draft.ApplicationId);
            var temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(draft, Json));
            File.Move(temporary, path, overwrite: true);
        }
    }

    public bool Delete(string applicationId)
    {
        lock (_gate)
        {
            var path = Path.GetFullPath(PathFor(applicationId));
            var root = _directory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Application id cannot be a path.", nameof(applicationId));
            if (!File.Exists(path))
                return false;
            File.Delete(path);
            return true;
        }
    }

    private string PathFor(string applicationId)
    {
        if (applicationId.IndexOfAny(['\\', '/', ':']) >= 0)
            throw new ArgumentException("Application id cannot be a path.", nameof(applicationId));
        return Path.Combine(_directory, applicationId + ".json");
    }

    private static AuthoringDraftDocument ReadFile(string path)
    {
        var draft = JsonSerializer.Deserialize<AuthoringDraftDocument>(File.ReadAllText(path), Json);
        if (draft is null || draft.DocumentKind != "eaos.platform.authoring.draft")
            throw new InvalidDataException("Authoring draft file is not a platform authoring document.");
        draft.Plugins ??= [];
        draft.Entities ??= [];
        draft.LegacyPlugins ??= [];
        foreach (var entity in draft.Entities)
            entity.Fields ??= [];
        CaptureLegacyPlugins(path, draft);
        return draft;
    }

    private static void CaptureLegacyPlugins(string path, AuthoringDraftDocument draft)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        if (!document.RootElement.TryGetProperty("plugins", out var plugins) || plugins.ValueKind != JsonValueKind.Array)
            return;
        foreach (var plugin in plugins.EnumerateArray())
        {
            if (!plugin.TryGetProperty("publisherId", out var publisher) || publisher.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(publisher.GetString()))
                continue;
            var captured = JsonSerializer.Deserialize<LegacyPluginCapture>(plugin.GetRawText(), Json);
            if (captured is not null)
                draft.LegacyPlugins.Add(captured);
        }
    }
}
