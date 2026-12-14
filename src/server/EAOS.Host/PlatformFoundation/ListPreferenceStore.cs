using System.Text.Json;

namespace EAOS.Host.PlatformFoundation;

public sealed class ListSortPreference
{
    public string Id { get; set; } = "";
    public string Direction { get; set; } = "asc";
}

public sealed class ListViewPreference
{
    public int SchemaVersion { get; set; } = 1;
    public List<string> VisibleColumns { get; set; } = [];
    public List<string> ColumnOrder { get; set; } = [];
    public Dictionary<string, int> ColumnWidths { get; set; } = new(StringComparer.Ordinal);
    public List<ListSortPreference> Sorts { get; set; } = [];
    public List<string> Grouping { get; set; } = [];
    public int PageSize { get; set; } = 25;
}

/// <summary>
/// User list preferences scoped by user, application instance, and entity.
/// This file is not a tenant database and does not change entity metadata.
/// </summary>
public sealed class ListPreferenceStore
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };
    private readonly object _gate = new();
    private readonly string _path;

    public ListPreferenceStore(string path) => _path = path;

    public ListViewPreference? Read(string userId, string instanceId, string entityId)
    {
        lock (_gate)
        {
            return Load().Entries.FirstOrDefault(item => Same(item, userId, instanceId, entityId))?.Preference;
        }
    }

    public void Write(string userId, string instanceId, string entityId, ListViewPreference preference)
    {
        lock (_gate)
        {
            var file = Load();
            file.Entries.RemoveAll(item => Same(item, userId, instanceId, entityId));
            file.Entries.Add(new ListPreferenceEntry
            {
                UserId = userId,
                InstanceId = instanceId,
                EntityId = entityId,
                Preference = preference
            });
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(file, Json));
        }
    }

    public static void Validate(RuntimeEntity entity, ListViewPreference preference)
    {
        if (preference.SchemaVersion != 1)
            throw new RuntimeValidationException("invalid-preference", "List preference schema version 1 is the supported version.");
        var available = entity.List.AvailableColumns.Count == 0
            ? entity.List.Columns
            : entity.List.AvailableColumns;
        foreach (var column in preference.VisibleColumns.Concat(preference.ColumnOrder).Concat(preference.ColumnWidths.Keys))
        {
            if (!available.Contains(column, StringComparer.Ordinal))
                throw new RuntimeValidationException("invalid-preference", $"'{column}' is not an available column.");
        }

        foreach (var sort in preference.Sorts)
        {
            if (sort.Direction is not ("asc" or "desc"))
                throw new RuntimeValidationException("invalid-preference", $"'{sort.Id}' has an invalid sort direction.");
            if (entity.Fields.All(field => field.Id != sort.Id || !field.Sortable))
                throw new RuntimeValidationException("invalid-preference", $"'{sort.Id}' cannot be sorted.");
        }

        foreach (var group in preference.Grouping)
        {
            if (!RuntimeListEngine.CanGroup(entity, group))
                throw new RuntimeValidationException("invalid-preference", $"'{group}' cannot group this list.");
        }

        if (preference.PageSize is < 1 or > 100)
            throw new RuntimeValidationException("invalid-preference", "Page size must be from 1 to 100.");
        foreach (var width in preference.ColumnWidths.Values)
        {
            if (width is < 48 or > 800)
                throw new RuntimeValidationException("invalid-preference", "Column width is outside the supported range.");
        }
    }

    private ListPreferenceFile Load()
    {
        if (!File.Exists(_path))
            return new ListPreferenceFile();
        var file = JsonSerializer.Deserialize<ListPreferenceFile>(File.ReadAllText(_path), Json);
        return file ?? new ListPreferenceFile();
    }

    private static bool Same(ListPreferenceEntry entry, string userId, string instanceId, string entityId) =>
        string.Equals(entry.UserId, userId, StringComparison.Ordinal)
        && string.Equals(entry.InstanceId, instanceId, StringComparison.Ordinal)
        && string.Equals(entry.EntityId, entityId, StringComparison.Ordinal);

    private sealed class ListPreferenceFile
    {
        public List<ListPreferenceEntry> Entries { get; set; } = [];
    }

    private sealed class ListPreferenceEntry
    {
        public string UserId { get; set; } = "";
        public string InstanceId { get; set; } = "";
        public string EntityId { get; set; } = "";
        public ListViewPreference Preference { get; set; } = new();
    }
}
