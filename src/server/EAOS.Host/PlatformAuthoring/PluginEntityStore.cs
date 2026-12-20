using System.Text.Json;

namespace EAOS.Host.PlatformAuthoring;

/// <summary>
/// Plugin-owned entity documents. One file per plugin id.
/// Application drafts do not store a second copy of these entities.
/// </summary>
public sealed class PluginEntityStore
{
    private const string DocumentKind = "eaos.platform.plugin.entities";
    private const int CurrentDocumentSchema = 1;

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
            return Read(path, pluginId).Entities;
        }
    }

    public void Save(string pluginId, IReadOnlyList<AuthoringEntityDocument> entities)
    {
        ArgumentNullException.ThrowIfNull(entities);
        lock (_gate)
        {
            var path = PathFor(pluginId);
            ValidateOwnership(pluginId, entities, nameof(entities));
            var document = new PluginEntityDocument
            {
                PluginId = pluginId,
                Entities = entities.ToList()
            };
            var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, JsonSerializer.Serialize(document, Json));
                File.Move(temporary, path, overwrite: true);
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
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
        if (string.IsNullOrWhiteSpace(pluginId) ||
            pluginId is "." or ".." ||
            pluginId.IndexOfAny(['\\', '/', ':']) >= 0 ||
            pluginId.Any(char.IsControl))
            throw new ArgumentException("Plugin id must be a non-empty identity and cannot be a path.", nameof(pluginId));
        return Path.Combine(_directory, pluginId + ".json");
    }

    private static PluginEntityDocument Read(string path, string expectedPluginId)
    {
        PluginEntityDocument? document;
        try
        {
            document = JsonSerializer.Deserialize<PluginEntityDocument>(File.ReadAllText(path), Json);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("Plugin entity file contains invalid JSON.", exception);
        }

        if (document is null || document.DocumentKind != DocumentKind)
            throw new InvalidDataException("Plugin entity file is not a platform entity document.");
        if (document.DocumentSchema != CurrentDocumentSchema)
            throw new InvalidDataException($"Plugin entity document schema '{document.DocumentSchema}' is not supported.");
        if (!string.Equals(document.PluginId, expectedPluginId, StringComparison.Ordinal))
            throw new InvalidDataException("Plugin entity document identity does not match the requested plugin.");

        document.Entities ??= [];
        ValidateOwnership(expectedPluginId, document.Entities, path);
        foreach (var entity in document.Entities)
            entity.Fields ??= [];
        return document;
    }

    private static void ValidateOwnership(
        string pluginId,
        IReadOnlyList<AuthoringEntityDocument> entities,
        string parameterName)
    {
        for (var index = 0; index < entities.Count; index++)
        {
            var entity = entities[index];
            if (entity is null)
                throw new InvalidDataException($"Plugin entity document contains a null entity at index {index}.");
            if (!string.Equals(entity.PluginId, pluginId, StringComparison.Ordinal))
                throw new InvalidDataException($"Entity '{entity.EntityId}' does not belong to plugin '{pluginId}'.");
        }
    }
}

public sealed class PluginEntityDocument
{
    public string DocumentKind { get; set; } = "eaos.platform.plugin.entities";
    public int DocumentSchema { get; set; } = 1;
    public string PluginId { get; set; } = "";
    public List<AuthoringEntityDocument> Entities { get; set; } = [];
}
