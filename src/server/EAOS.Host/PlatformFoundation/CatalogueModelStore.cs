using System.Data;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

internal sealed class CatalogueModelException : Exception
{
    public CatalogueModelException(int status, string code, string message) : base(message)
    {
        Status = status;
        Code = code;
    }

    public int Status { get; }
    public string Code { get; }
}

internal sealed record CataloguePluginView(
    string PluginId,
    string Name,
    string Description,
    string Publisher,
    string Version,
    IReadOnlyList<string> Applications,
    string? OwnershipNote);

internal sealed record CatalogueFieldView(
    string DeclarationId,
    string FieldId,
    string DisplayLabel,
    string DataType,
    string Component,
    bool Required,
    bool Nullable,
    bool Financial,
    int? Precision,
    int? Scale,
    bool ReadOnly,
    string? Description);

internal sealed record CatalogueModelView(
    string DefinitionId,
    string EntityId,
    string Name,
    string Description,
    string PluginId,
    string Namespace,
    string SchemaVersion,
    string DefinitionVersion,
    string Completeness,
    string Persistence,
    string? RecordKind,
    IReadOnlyList<CatalogueFieldView> Fields);

internal sealed record CatalogueFieldInput(
    string FieldId,
    string DisplayLabel,
    string DataType,
    bool Required,
    int? Precision,
    int? Scale,
    bool ReadOnly);

internal sealed record CatalogueModelInput(
    string EntityId,
    string Name,
    string Description,
    IReadOnlyList<CatalogueFieldInput> Fields);

internal static class CatalogueModelStore
{
    private static readonly Regex RouteKeyPattern = new("^[a-z0-9][a-z0-9-]{1,40}$", RegexOptions.Compiled);
    private static readonly Regex FieldIdPattern = new("^[A-Za-z][A-Za-z0-9]{0,127}$", RegexOptions.Compiled);

    public static IReadOnlyList<CataloguePluginView> ListPlugins(string connectionString)
    {
        using var connection = Open(connectionString);
        var applications = ApplicationsByPlugin(connection, null);
        var notes = NotesByPlugin(connection);
        var plugins = new List<CataloguePluginView>();
        foreach (var reader in Read(connection, null, """
            SELECT Id, Name, Description, Publisher, Version
            FROM [control].[Plugin]
            ORDER BY Name, Id
            """))
        {
            var id = reader.GetString(0);
            if (!RegisteredPluginCatalogue.IsRegistered(id))
                continue;
            plugins.Add(new CataloguePluginView(
                id,
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                applications.TryGetValue(id, out var codes) ? codes : [],
                notes.TryGetValue(id, out var note) ? note : null));
        }

        return plugins;
    }

    public static IReadOnlyList<CatalogueModelView> ListModels(string connectionString, string pluginId)
    {
        using var connection = Open(connectionString);
        return ListModels(connection, null, RequirePlugin(connection, null, pluginId));
    }

    public static CatalogueModelView Open(string connectionString, string pluginId, string entityId)
    {
        var model = ListModels(connectionString, pluginId).SingleOrDefault(item => item.EntityId == entityId);
        if (model is null)
            throw new CatalogueModelException(404, "MODEL_NOT_FOUND", "No model with this id is saved for the plugin.");
        return model;
    }

    public static IReadOnlyList<CatalogueModelView> Save(string connectionString, string pluginId, CatalogueModelInput input)
    {
        var plugin = pluginId.Trim();
        var entityId = RequireOwnedEntityId(plugin, input.EntityId);
        var name = RequireName(input.Name);
        var description = RequireDescription(input.Description);
        var fields = RequireFields(input.Fields);
        var snapshot = CatalogueDatabase.Read(connectionString);
        if (snapshot.Plugins.All(item => item.Id != plugin))
            throw new CatalogueModelException(404, "PLUGIN_NOT_FOUND", "No catalogue plugin is saved for this plugin id.");

        using var connection = Open(connectionString);
        using var transaction = connection.BeginTransaction();
        var metadata = ReadMetadata(connection, transaction, plugin);
        if (!metadata.Readable)
            throw new CatalogueModelException(409, "MODEL_METADATA_UNREADABLE", "Stored plugin metadata could not be read, so it was left unchanged.");

        var current = metadata.Contribution?.Entities.SingleOrDefault(item => item.Id == entityId);
        var entity = current is null
            ? CreateEntity(plugin, entityId, name, description, fields)
            : MergeEntity(current, name, description, fields);
        var updated = ReplaceEntity(metadata.Contribution, plugin, snapshot, entity);
        Validate(snapshot, plugin, updated);
        WriteEntity(connection, transaction, entity);
        WriteDocument(connection, transaction, plugin, metadata.Note, updated, metadata.Contribution is not null);
        transaction.Commit();
        return ListModels(connectionString, plugin);
    }

    public static IReadOnlyList<CatalogueModelView> Delete(string connectionString, string pluginId, string entityId)
    {
        var plugin = pluginId.Trim();
        var id = entityId.Trim();
        var snapshot = CatalogueDatabase.Read(connectionString);
        if (snapshot.Plugins.All(item => item.Id != plugin))
            throw new CatalogueModelException(404, "PLUGIN_NOT_FOUND", "No catalogue plugin is saved for this plugin id.");

        using var connection = Open(connectionString);
        using var transaction = connection.BeginTransaction();
        var metadata = ReadMetadata(connection, transaction, plugin);
        if (!metadata.Readable || metadata.Contribution is null || metadata.Contribution.Entities.All(item => item.Id != id))
            throw new CatalogueModelException(404, "MODEL_NOT_FOUND", "No model with this id is saved for the plugin.");

        var remaining = metadata.Contribution.Entities.Where(item => item.Id != id).ToArray();
        var updated = new RuntimeContribution
        {
            PluginId = metadata.Contribution.PluginId,
            Applications = metadata.Contribution.Applications,
            OwnershipNote = metadata.Contribution.OwnershipNote,
            Menus = metadata.Contribution.Menus,
            Entities = remaining
        };
        Validate(snapshot, plugin, updated);
        Execute(connection, transaction, """
            DELETE FROM [control].[PluginField] WHERE PluginId = @plugin AND EntityId = @entity
            """,
            Text("@plugin", plugin, 64), Text("@entity", id, 128));
        Execute(connection, transaction, """
            DELETE FROM [control].[PluginModel] WHERE PluginId = @plugin AND EntityId = @entity
            """,
            Text("@plugin", plugin, 64), Text("@entity", id, 128));
        WriteDocument(connection, transaction, plugin, metadata.Note, updated, true);
        transaction.Commit();
        return ListModels(connectionString, plugin);
    }

    private static void Validate(CatalogueSnapshot snapshot, string pluginId, RuntimeContribution updated)
    {
        var contributions = snapshot.Contributions.Where(item => item.PluginId != pluginId).ToList();
        contributions.Add(updated);
        try
        {
            RuntimeMetadataCatalogue.Validate(contributions, snapshot);
        }
        catch (MetadataRegistrationException exception)
        {
            throw new CatalogueModelException(400, "MODEL_INVALID", exception.Message);
        }
    }

    private static RuntimeContribution ReplaceEntity(RuntimeContribution? current, string pluginId, CatalogueSnapshot snapshot, RuntimeEntity entity)
    {
        if (current is null)
        {
            var applications = snapshot.PluginApplications
                .Where(item => item.PluginId == pluginId)
                .Select(item => item.ApplicationCode)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(item => item, StringComparer.Ordinal)
                .ToArray();
            if (applications.Length == 0)
                throw new CatalogueModelException(400, "MODEL_APPLICATION_REQUIRED", "The plugin is not associated with an application.");
            return new RuntimeContribution
            {
                PluginId = pluginId,
                Applications = applications,
                Entities = [entity]
            };
        }

        var entities = current.Entities.Where(item => item.Id != entity.Id).ToList();
        entities.Add(entity);
        return new RuntimeContribution
        {
            PluginId = current.PluginId,
            Applications = current.Applications,
            OwnershipNote = current.OwnershipNote,
            Menus = current.Menus,
            Entities = entities
        };
    }

    private static RuntimeEntity MergeEntity(RuntimeEntity current, string name, string description, IReadOnlyList<CatalogueFieldInput> fields)
    {
        var existing = current.Fields.ToDictionary(item => item.Id, StringComparer.Ordinal);
        var merged = new List<RuntimeField>();
        foreach (var field in fields)
        {
            merged.Add(existing.TryGetValue(field.FieldId, out var match)
                ? CopyField(match, field)
                : CreateField(field));
        }

        foreach (var field in current.Fields)
        {
            if (merged.Any(item => item.Id == field.Id))
                continue;
            if (FieldIsReferenced(current, field.Id))
                throw new CatalogueModelException(400, "MODEL_FIELD_IN_USE", $"Field '{field.Id}' is used by the model's list, form, or conditions and was not removed.");
        }

        return CopyEntity(current, name, description, merged);
    }

    private static RuntimeEntity CreateEntity(string pluginId, string entityId, string name, string description, IReadOnlyList<CatalogueFieldInput> fields)
    {
        var created = fields.Select(CreateField).ToArray();
        return new RuntimeEntity
        {
            Id = entityId,
            PluginId = pluginId,
            Name = name,
            Description = description,
            RouteKeys = [entityId[(pluginId.Length + 1)..]],
            Completeness = "operational",
            Persistence = "service",
            Fields = created,
            List = new RuntimeList
            {
                Columns = created.Select(item => item.Id).ToArray(),
                PrimaryField = created[0].Id,
                AllowCreate = true,
                AllowView = true,
                AllowEdit = true
            }
        };
    }

    private static RuntimeField CreateField(CatalogueFieldInput field)
    {
        var component = ComponentFor(field.DataType);
        if (component is null || component is "select" or "lookup")
            throw new CatalogueModelException(400, "MODEL_FIELD_TYPE", $"Field '{field.FieldId}' uses a data type that cannot be stored as a new catalogue field.");
        return new RuntimeField
        {
            Id = field.FieldId,
            Label = field.DisplayLabel,
            Component = component,
            Required = field.Required,
            ReadOnly = field.ReadOnly,
            Precision = component == "decimal" ? field.Precision ?? 18 : null,
            Scale = component == "decimal" ? field.Scale ?? 2 : null,
            CreateMode = "editable",
            EditMode = field.ReadOnly ? "readonly" : "editable",
            ViewMode = "readonly"
        };
    }

    private static RuntimeField CopyField(RuntimeField field, CatalogueFieldInput input) => new()
    {
        Id = field.Id,
        Label = input.DisplayLabel,
        Description = field.Description,
        Component = field.Component,
        Required = input.Required,
        ReadOnly = input.ReadOnly,
        MaxLength = field.MaxLength,
        Precision = field.Component == "decimal" && input.Precision is >= 1 and <= 38 ? input.Precision : field.Precision,
        Scale = field.Component == "decimal" && input.Scale is >= 0 and <= 6 ? input.Scale : field.Scale,
        Minimum = field.Minimum,
        Maximum = field.Maximum,
        DefaultValue = field.DefaultValue,
        LookupEntityId = field.LookupEntityId,
        Options = field.Options,
        Searchable = field.Searchable,
        Sortable = field.Sortable,
        Filterable = field.Filterable,
        Responsive = field.Responsive,
        VisibleWhen = field.VisibleWhen,
        EnabledWhen = field.EnabledWhen,
        CreateMode = field.CreateMode,
        EditMode = input.ReadOnly ? "readonly" : field.EditMode,
        ViewMode = field.ViewMode,
        Permission = field.Permission
    };

    private static RuntimeEntity CopyEntity(RuntimeEntity current, string name, string description, IReadOnlyList<RuntimeField> fields) => new()
    {
        Id = current.Id,
        PluginId = current.PluginId,
        Name = name,
        Description = description,
        Notice = current.Notice,
        RouteKeys = current.RouteKeys,
        Completeness = current.Completeness,
        Persistence = current.Persistence,
        RecordKind = current.RecordKind,
        SaveCommand = current.SaveCommand,
        Offline = current.Offline,
        Permission = current.Permission,
        CreatePermission = current.CreatePermission,
        UpdatePermission = current.UpdatePermission,
        Entitlement = current.Entitlement,
        RouteDefaults = current.RouteDefaults,
        Fields = fields,
        List = current.List,
        Sections = current.Sections,
        Details = current.Details,
        Actions = current.Actions
    };

    private static bool FieldIsReferenced(RuntimeEntity entity, string fieldId)
    {
        if (entity.List.Columns.Contains(fieldId) || entity.List.AvailableColumns.Contains(fieldId) || entity.List.PrimaryField == fieldId
            || entity.List.MobileSecondary.Contains(fieldId) || entity.List.MobileStatus.Contains(fieldId) || entity.List.MobileValue == fieldId
            || entity.List.Groupable.Contains(fieldId) || entity.List.CloneOmit.Contains(fieldId))
            return true;
        if (entity.Sections.Any(section => section.FieldIds.Contains(fieldId)))
            return true;
        if (entity.Details.Any(detail => detail.Columns.Contains(fieldId)))
            return true;
        return entity.Fields.Any(field =>
            field.Id != fieldId
            && (field.VisibleWhen?.Contains(fieldId, StringComparison.Ordinal) == true
                || field.EnabledWhen?.Contains(fieldId, StringComparison.Ordinal) == true));
    }

    private static void WriteEntity(SqlConnection connection, SqlTransaction transaction, RuntimeEntity entity)
    {
        var exists = Scalar(connection, transaction, """
            SELECT COUNT(*) FROM [control].[PluginModel] WHERE PluginId = @plugin AND EntityId = @entity
            """,
            Text("@plugin", entity.PluginId, 64), Text("@entity", entity.Id, 128)) > 0;
        if (exists)
        {
            Execute(connection, transaction, """
                UPDATE [control].[PluginModel]
                SET Name = @name, RecordKind = @kind, Persistence = @persistence, Completeness = @completeness
                WHERE PluginId = @plugin AND EntityId = @entity
                """,
                Text("@plugin", entity.PluginId, 64), Text("@entity", entity.Id, 128), Text("@name", entity.Name, 200),
                Text("@kind", entity.RecordKind, 64), Text("@persistence", entity.Persistence, 32), Text("@completeness", entity.Completeness, 32));
            Execute(connection, transaction, """
                DELETE FROM [control].[PluginField] WHERE PluginId = @plugin AND EntityId = @entity
                """,
                Text("@plugin", entity.PluginId, 64), Text("@entity", entity.Id, 128));
        }
        else
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[PluginModel] (PluginId, EntityId, Name, RecordKind, Persistence, Completeness)
                VALUES (@plugin, @entity, @name, @kind, @persistence, @completeness)
                """,
                Text("@plugin", entity.PluginId, 64), Text("@entity", entity.Id, 128), Text("@name", entity.Name, 200),
                Text("@kind", entity.RecordKind, 64), Text("@persistence", entity.Persistence, 32), Text("@completeness", entity.Completeness, 32));
        }

        var position = 0;
        foreach (var field in entity.Fields)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[PluginField] (PluginId, EntityId, FieldId, Position, Label, Component, Required)
                VALUES (@plugin, @entity, @field, @position, @label, @component, @required)
                """,
                Text("@plugin", entity.PluginId, 64), Text("@entity", entity.Id, 128), Text("@field", field.Id, 128),
                Int("@position", position), Text("@label", field.Label, 200), Text("@component", field.Component, 32), Bool("@required", field.Required));
            position++;
        }
    }

    private static void WriteDocument(SqlConnection connection, SqlTransaction transaction, string pluginId, string? note, RuntimeContribution contribution, bool exists)
    {
        var document = JsonSerializer.Serialize(contribution, CatalogueDatabase.SerializerOptions);
        if (exists)
        {
            Execute(connection, transaction, """
                UPDATE [control].[PluginMetadata] SET Document = @document WHERE PluginId = @plugin
                """,
                Text("@plugin", pluginId, 64), Text("@document", document, -1));
            return;
        }

        Execute(connection, transaction, """
            INSERT INTO [control].[PluginMetadata] (PluginId, OwnershipNote, Document) VALUES (@plugin, @note, @document)
            """,
            Text("@plugin", pluginId, 64), Text("@note", note, 2000), Text("@document", document, -1));
    }

    private static IReadOnlyList<CatalogueModelView> ListModels(SqlConnection connection, SqlTransaction? transaction, string pluginId)
    {
        var metadata = ReadMetadata(connection, transaction, pluginId);
        var documentFields = new Dictionary<string, RuntimeField>(StringComparer.Ordinal);
        var descriptions = new Dictionary<string, string>(StringComparer.Ordinal);
        if (metadata.Contribution is not null)
        {
            foreach (var entity in metadata.Contribution.Entities)
            {
                descriptions[entity.Id] = entity.Description;
                foreach (var field in entity.Fields)
                    documentFields[entity.Id + "." + field.Id] = field;
            }
        }

        var fields = new Dictionary<string, List<CatalogueFieldView>>(StringComparer.Ordinal);
        foreach (var reader in Read(connection, transaction, """
            SELECT EntityId, FieldId, Label, Component, Required
            FROM [control].[PluginField]
            WHERE PluginId = @plugin
            ORDER BY EntityId, Position, FieldId
            """,
            Text("@plugin", pluginId, 64)))
        {
            var entityId = reader.GetString(0);
            var fieldId = reader.GetString(1);
            documentFields.TryGetValue(entityId + "." + fieldId, out var documentField);
            var component = reader.GetString(3);
            if (!fields.TryGetValue(entityId, out var list))
            {
                list = [];
                fields[entityId] = list;
            }

            list.Add(new CatalogueFieldView(
                fieldId,
                fieldId,
                reader.GetString(2),
                DataTypeFor(component),
                component,
                reader.GetBoolean(4),
                !reader.GetBoolean(4),
                component == "decimal",
                documentField?.Precision,
                documentField?.Scale,
                documentField?.ReadOnly ?? false,
                documentField?.Description));
        }

        var models = new List<CatalogueModelView>();
        foreach (var reader in Read(connection, transaction, """
            SELECT EntityId, Name, RecordKind, Persistence, Completeness
            FROM [control].[PluginModel]
            WHERE PluginId = @plugin
            ORDER BY EntityId
            """,
            Text("@plugin", pluginId, 64)))
        {
            var entityId = reader.GetString(0);
            models.Add(new CatalogueModelView(
                entityId,
                entityId,
                reader.GetString(1),
                descriptions.TryGetValue(entityId, out var description) ? description : "",
                pluginId,
                pluginId,
                "1",
                "1",
                reader.GetString(4),
                reader.GetString(3),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                fields.TryGetValue(entityId, out var modelFields) ? modelFields : []));
        }

        return models;
    }

    private static string RequirePlugin(SqlConnection connection, SqlTransaction? transaction, string pluginId)
    {
        var id = pluginId.Trim();
        if (id.Length is 0 or > 64)
            throw new CatalogueModelException(404, "PLUGIN_NOT_FOUND", "No catalogue plugin is saved for this plugin id.");
        var count = Scalar(connection, transaction, "SELECT COUNT(*) FROM [control].[Plugin] WHERE Id = @plugin", Text("@plugin", id, 64));
        if (count == 0 || !RegisteredPluginCatalogue.IsRegistered(id))
            throw new CatalogueModelException(404, "PLUGIN_NOT_FOUND", "No catalogue plugin is saved for this plugin id.");
        return id;
    }

    private static string RequireOwnedEntityId(string pluginId, string? entityId)
    {
        var id = entityId?.Trim() ?? "";
        var prefix = pluginId + ".";
        if (id.Length is 0 or > 128 || !id.StartsWith(prefix, StringComparison.Ordinal) || !RouteKeyPattern.IsMatch(id[prefix.Length..]))
            throw new CatalogueModelException(400, "MODEL_OWNERSHIP", $"Model id must belong to plugin '{pluginId}'.");
        return id;
    }

    private static string RequireName(string? name)
    {
        var text = name?.Trim() ?? "";
        if (text.Length is 0 or > 200 || text.Any(char.IsControl))
            throw new CatalogueModelException(400, "MODEL_NAME", "Model name is required and must be 200 characters or fewer.");
        return text;
    }

    private static string RequireDescription(string? description)
    {
        var text = description?.Trim() ?? "";
        if (text.Length > 2000 || text.Any(char.IsControl))
            throw new CatalogueModelException(400, "MODEL_DESCRIPTION", "Model description must be 2000 characters or fewer.");
        return text;
    }

    private static IReadOnlyList<CatalogueFieldInput> RequireFields(IReadOnlyList<CatalogueFieldInput>? fields)
    {
        if (fields is null || fields.Count == 0)
            throw new CatalogueModelException(400, "MODEL_FIELD_REQUIRED", "A model needs at least one field.");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var clean = new List<CatalogueFieldInput>();
        foreach (var field in fields)
        {
            var id = field.FieldId?.Trim() ?? "";
            var label = string.IsNullOrWhiteSpace(field.DisplayLabel) ? id : field.DisplayLabel.Trim();
            if (!FieldIdPattern.IsMatch(id) || !seen.Add(id) || label.Length is 0 or > 200 || label.Any(char.IsControl))
                throw new CatalogueModelException(400, "MODEL_FIELD", "Each field needs a unique name and a label of 200 characters or fewer.");
            clean.Add(field with { FieldId = id, DisplayLabel = label, DataType = field.DataType?.Trim() ?? "" });
        }

        return clean;
    }

    private static string? ComponentFor(string dataType) => dataType switch
    {
        "Text" or "text" or "multiline" or "barcode" => "text",
        "Integer" or "number" => "number",
        "Decimal" or "decimal" => "decimal",
        "Boolean" or "boolean" => "boolean",
        "Date" or "date" => "date",
        "Identifier" => "text",
        _ => null
    };

    private static string DataTypeFor(string component) => component switch
    {
        "number" => "Integer",
        "decimal" => "Decimal",
        "boolean" => "Boolean",
        "date" => "Date",
        "lookup" => "Identifier",
        _ => "Text"
    };

    private static (RuntimeContribution? Contribution, string? Note, bool Readable) ReadMetadata(SqlConnection connection, SqlTransaction? transaction, string pluginId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT OwnershipNote, Document FROM [control].[PluginMetadata] WHERE PluginId = @plugin";
        command.Parameters.Add(Text("@plugin", pluginId, 64));
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return (null, null, true);
        var note = reader.IsDBNull(0) ? null : reader.GetString(0);
        try
        {
            var contribution = JsonSerializer.Deserialize<RuntimeContribution>(reader.GetString(1), CatalogueDatabase.SerializerOptions);
            return (contribution, note, contribution is not null);
        }
        catch (JsonException)
        {
            return (null, note, false);
        }
    }

    private static Dictionary<string, IReadOnlyList<string>> ApplicationsByPlugin(SqlConnection connection, SqlTransaction? transaction)
    {
        var map = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var reader in Read(connection, transaction, """
            SELECT PluginId, ApplicationCode FROM [control].[PluginApplication] ORDER BY PluginId, ApplicationCode
            """))
        {
            var id = reader.GetString(0);
            if (!map.TryGetValue(id, out var codes))
            {
                codes = [];
                map[id] = codes;
            }

            codes.Add(reader.GetString(1));
        }

        return map.ToDictionary(item => item.Key, item => (IReadOnlyList<string>)item.Value, StringComparer.Ordinal);
    }

    private static Dictionary<string, string?> NotesByPlugin(SqlConnection connection)
    {
        var notes = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var reader in Read(connection, null, "SELECT PluginId, OwnershipNote FROM [control].[PluginMetadata]"))
            notes[reader.GetString(0)] = reader.IsDBNull(1) ? null : reader.GetString(1);
        return notes;
    }

    private static SqlConnection Open(string connectionString)
    {
        var connection = new SqlConnection(connectionString);
        connection.Open();
        return connection;
    }

    private static int Scalar(SqlConnection connection, SqlTransaction? transaction, string sql, params SqlParameter[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var parameter in parameters)
            command.Parameters.Add(parameter);
        return (int)command.ExecuteScalar()!;
    }

    private static void Execute(SqlConnection connection, SqlTransaction? transaction, string sql, params SqlParameter[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandTimeout = 60;
        command.CommandText = sql;
        foreach (var parameter in parameters)
            command.Parameters.Add(parameter);
        command.ExecuteNonQuery();
    }

    private static IEnumerable<SqlDataReader> Read(SqlConnection connection, SqlTransaction? transaction, string sql, params SqlParameter[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var parameter in parameters)
            command.Parameters.Add(parameter);
        using var reader = command.ExecuteReader();
        while (reader.Read())
            yield return reader;
    }

    private static SqlParameter Text(string name, string? value, int size)
    {
        var parameter = new SqlParameter(name, SqlDbType.NVarChar, size);
        parameter.Value = string.IsNullOrEmpty(value) ? DBNull.Value : value;
        return parameter;
    }

    private static SqlParameter Int(string name, int value) => new(name, SqlDbType.Int) { Value = value };

    private static SqlParameter Bool(string name, bool value) => new(name, SqlDbType.Bit) { Value = value };
}
