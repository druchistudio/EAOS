using System.Text.Json;

namespace EAOS.Host.PlatformAuthoring;

/// <summary>
/// Plugin-owned entity documents. One file per plugin id.
/// Application drafts do not store a second copy of these entities.
/// </summary>
public sealed class PluginEntityStore
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly object _gate = new();
    private readonly string _directory;

    public PluginEntityStore(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
            throw new ArgumentException("Plugin entity directory is required.", nameof(directory));
        _directory = Path.GetFullPath(directory);
        Directory.CreateDirectory(_directory);
    }

    public string DirectoryPath => _directory;

    public IReadOnlyList<AuthoringEntityDocument> List(string pluginId)
    {
        lock (_gate)
        {
            var path = PathFor(pluginId);
            if (!File.Exists(path))
                return [];
            return Read(path).Entities;
        }
    }

    public void Save(string pluginId, IReadOnlyList<AuthoringEntityDocument> entities)
    {
        lock (_gate)
        {
            var path = PathFor(pluginId);
            var document = new PluginEntityDocument
            {
                PluginId = pluginId,
                Entities = entities.ToList()
            };
            var temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(document, Json));
            File.Move(temporary, path, overwrite: true);
        }
    }

    public void Delete(string pluginId)
    {
        lock (_gate)
        {
            var path = PathFor(pluginId);
            if (File.Exists(path))
                File.Delete(path);
        }
    }

    private string PathFor(string pluginId)
    {
        if (string.IsNullOrWhiteSpace(pluginId) || pluginId.IndexOfAny(['\\', '/', ':']) >= 0)
            throw new ArgumentException("Plugin id cannot be a path.", nameof(pluginId));
        return Path.Combine(_directory, pluginId + ".json");
    }

    private static PluginEntityDocument Read(string path)
    {
        var document = JsonSerializer.Deserialize<PluginEntityDocument>(File.ReadAllText(path), Json);
        if (document is null || document.DocumentKind != "eaos.platform.plugin.entities")
            throw new InvalidDataException("Plugin entity file is not a platform entity document.");
        document.Entities ??= [];
        foreach (var entity in document.Entities)
            entity.Fields ??= [];
        return document;
    }
}

public sealed class PluginEntityDocument
{
    public string DocumentKind { get; set; } = "eaos.platform.plugin.entities";
    public int DocumentSchema { get; set; } = 1;
    public string PluginId { get; set; } = "";
    public List<AuthoringEntityDocument> Entities { get; set; } = [];
}
