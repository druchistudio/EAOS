using System.Text.Json;

namespace EAOS.Host.PlatformAuthoring;

/// <summary>
/// Independent plugin catalogue. One JSON file per plugin id.
/// Application drafts and compositions are not stored here.
/// </summary>
public sealed class PluginCatalogueStore
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly object _gate = new();
    private readonly string _directory;

    public PluginCatalogueStore(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
            throw new ArgumentException("Plugin catalogue directory is required.", nameof(directory));
        _directory = Path.GetFullPath(directory);
        Directory.CreateDirectory(_directory);
    }

    public string DirectoryPath => _directory;

    public IReadOnlyList<PluginCatalogueDocument> List()
    {
        lock (_gate)
        {
            var plugins = new List<PluginCatalogueDocument>();
            if (!Directory.Exists(_directory))
                return plugins;
            foreach (var path in Directory.EnumerateFiles(_directory, "*.json"))
                plugins.Add(ReadFile(path));
            plugins.Sort(static (left, right) => string.CompareOrdinal(left.PluginId, right.PluginId));
            return plugins;
        }
    }

    public PluginCatalogueDocument? Find(string pluginId)
    {
        lock (_gate)
        {
            var path = PathFor(pluginId);
            return File.Exists(path) ? ReadFile(path) : null;
        }
    }

    public bool TryCreate(PluginCatalogueDocument plugin)
    {
        ArgumentNullException.ThrowIfNull(plugin);
        lock (_gate)
        {
            var path = PathFor(plugin.PluginId);
            if (File.Exists(path))
                return false;
            Write(path, plugin);
            return true;
        }
    }

    public void Replace(PluginCatalogueDocument plugin)
    {
        ArgumentNullException.ThrowIfNull(plugin);
        lock (_gate)
        {
            var path = PathFor(plugin.PluginId);
            if (!File.Exists(path))
                throw new FileNotFoundException("Plugin catalogue record was not found.", path);
            Write(path, plugin);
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

    private static void Write(string path, PluginCatalogueDocument plugin)
    {
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(plugin, Json));
        File.Move(temporary, path, overwrite: true);
    }

    private string PathFor(string pluginId)
    {
        if (string.IsNullOrWhiteSpace(pluginId) || pluginId.IndexOfAny(['\\', '/', ':']) >= 0)
            throw new ArgumentException("Plugin id cannot be a path.", nameof(pluginId));
        return Path.Combine(_directory, pluginId + ".json");
    }

    private static PluginCatalogueDocument ReadFile(string path)
    {
        var plugin = JsonSerializer.Deserialize<PluginCatalogueDocument>(File.ReadAllText(path), Json);
        if (plugin is null || plugin.DocumentKind != "eaos.platform.plugin.catalogue")
            throw new InvalidDataException("Plugin catalogue file is not a platform plugin document.");
        plugin.SupportedApplications ??= [];
        plugin.Dependencies ??= [];
        plugin.DeclaredCapabilities ??= [];
        plugin.RequiredCapabilities ??= [];
        plugin.DatabaseRequirements ??= [];
        return plugin;
    }
}
