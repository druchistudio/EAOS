using Microsoft.Data.Sqlite;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// One SQLite database per application instance per device directory.
/// The file is refused when its stored binding does not match the authenticated instance.
/// Secrets and server connection strings are not stored here.
/// </summary>
internal sealed class LocalInstanceDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    private LocalInstanceDatabase(SqliteConnection connection)
    {
        _connection = connection;
    }

    public const int CurrentSchemaVersion = 1;

    public string InstanceId { get; private set; } = "";

    public int SchemaVersion { get; private set; }

    public static LocalInstanceDatabase Open(string directory, string instanceId, string tenantId, string applicationCode)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(instanceId, "^[a-z0-9][a-z0-9-]{2,63}$"))
            throw new OnboardingException(400, "invalid-instance", "The local database name must come from a validated instance id.");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(Path.GetFullPath(directory), instanceId + ".sqlite");
        var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ConnectionString);
        connection.Open();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                CREATE TABLE IF NOT EXISTS local_binding (
                    TenantId TEXT NOT NULL,
                    ApplicationCode TEXT NOT NULL,
                    InstanceId TEXT NOT NULL
                );
                CREATE TABLE IF NOT EXISTS sync_cursor (
                    Name TEXT NOT NULL PRIMARY KEY,
                    Cursor TEXT NOT NULL
                );
                CREATE TABLE IF NOT EXISTS pending_command (
                    CommandId TEXT NOT NULL PRIMARY KEY,
                    InstanceId TEXT NOT NULL,
                    UserId TEXT NOT NULL,
                    Payload TEXT NOT NULL,
                    Attempt INTEGER NOT NULL
                );
                CREATE TABLE IF NOT EXISTS conflict (
                    ConflictId TEXT NOT NULL PRIMARY KEY,
                    InstanceId TEXT NOT NULL,
                    Detail TEXT NOT NULL
                );
                CREATE TABLE IF NOT EXISTS local_meta (
                    Key TEXT NOT NULL PRIMARY KEY,
                    Value TEXT NOT NULL
                );
                """;
            command.ExecuteNonQuery();
        }

        var database = new LocalInstanceDatabase(connection);
        try
        {
            database.Bind(tenantId, applicationCode, instanceId);
            database.EnsureSchema();
            return database;
        }
        catch
        {
            database.Dispose();
            throw;
        }
    }

    public void Enqueue(string commandId, string userId, string payload)
    {
        if (Authentication() != "access")
            throw new OnboardingException(403, "password-change-required", "Protected offline work is blocked until this instance has a valid session.");
        using var command = _connection.CreateCommand();
        command.CommandText = """
            INSERT INTO pending_command (CommandId, InstanceId, UserId, Payload, Attempt)
            VALUES ($id, $instance, $user, $payload, 0)
            """;
        command.Parameters.AddWithValue("$id", commandId);
        command.Parameters.AddWithValue("$instance", InstanceId);
        command.Parameters.AddWithValue("$user", userId);
        command.Parameters.AddWithValue("$payload", payload);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<(string CommandId, string UserId, string Payload)> Pending()
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT CommandId, UserId, Payload FROM pending_command WHERE InstanceId = $instance ORDER BY CommandId";
        command.Parameters.AddWithValue("$instance", InstanceId);
        using var reader = command.ExecuteReader();
        var rows = new List<(string, string, string)>();
        while (reader.Read())
            rows.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2)));
        return rows;
    }

    public void SetCursor(string name, string cursor)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = """
            INSERT INTO sync_cursor (Name, Cursor) VALUES ($name, $cursor)
            ON CONFLICT(Name) DO UPDATE SET Cursor = excluded.Cursor
            """;
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$cursor", cursor);
        command.ExecuteNonQuery();
    }

    public string? Cursor(string name)
    {
        using var command = _connection.CreateCommand();
        command.CommandText = "SELECT Cursor FROM sync_cursor WHERE Name = $name";
        command.Parameters.AddWithValue("$name", name);
        var value = command.ExecuteScalar();
        return value is null or DBNull ? null : (string)value;
    }

    public void Dispose() => _connection.Dispose();

    private void Bind(string tenantId, string applicationCode, string instanceId)
    {
        using var read = _connection.CreateCommand();
        read.CommandText = "SELECT TenantId, ApplicationCode, InstanceId FROM local_binding";
        using var reader = read.ExecuteReader();
        if (reader.Read())
        {
            var storedTenant = reader.GetString(0);
            var storedApplication = reader.GetString(1);
            var storedInstance = reader.GetString(2);
            if (!string.Equals(storedTenant, tenantId, StringComparison.Ordinal)
                || !string.Equals(storedApplication, applicationCode, StringComparison.Ordinal)
                || !string.Equals(storedInstance, instanceId, StringComparison.Ordinal))
                throw new OnboardingException(409, "local-binding", "This local database belongs to a different application instance.");
            InstanceId = storedInstance;
            return;
        }

        reader.Dispose();
        using var insert = _connection.CreateCommand();
        insert.CommandText = "INSERT INTO local_binding (TenantId, ApplicationCode, InstanceId) VALUES ($tenant, $application, $instance)";
        insert.Parameters.AddWithValue("$tenant", tenantId);
        insert.Parameters.AddWithValue("$application", applicationCode);
        insert.Parameters.AddWithValue("$instance", instanceId);
        insert.ExecuteNonQuery();
        InstanceId = instanceId;
        SetAuthentication("anonymous");
    }

    public void SetAuthentication(string state)
    {
        if (state is not ("access" or "restricted" or "anonymous"))
            throw new OnboardingException(400, "invalid-authentication", "The local authentication state is not valid.");
        using var write = _connection.CreateCommand();
        write.CommandText = """
            INSERT INTO local_meta (Key, Value) VALUES ('authentication', $state)
            ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value
            """;
        write.Parameters.AddWithValue("$state", state);
        write.ExecuteNonQuery();
    }

    public string Authentication()
    {
        using var read = _connection.CreateCommand();
        read.CommandText = "SELECT Value FROM local_meta WHERE Key = 'authentication'";
        var value = read.ExecuteScalar();
        return value is string state ? state : "anonymous";
    }

    private void EnsureSchema()
    {
        using var read = _connection.CreateCommand();
        read.CommandText = "SELECT Value FROM local_meta WHERE Key = 'schema'";
        var value = read.ExecuteScalar();
        var stored = value is null or DBNull ? 0 : int.Parse((string)value, System.Globalization.CultureInfo.InvariantCulture);
        if (stored > CurrentSchemaVersion)
            throw new OnboardingException(409, "local-schema", "This local database uses a newer schema than this application.");
        if (stored < CurrentSchemaVersion)
        {
            using var write = _connection.CreateCommand();
            write.CommandText = """
                INSERT INTO local_meta (Key, Value) VALUES ('schema', $version)
                ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value
                """;
            write.Parameters.AddWithValue("$version", CurrentSchemaVersion.ToString(System.Globalization.CultureInfo.InvariantCulture));
            write.ExecuteNonQuery();
        }

        SchemaVersion = CurrentSchemaVersion;
    }
}

/// <summary>
/// Desktop windows do not share a process-global selected instance.
/// </summary>
internal sealed class DesktopWindowRegistry
{
    private readonly Dictionary<string, string> _windows = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _workers = new(StringComparer.Ordinal);

    public void Open(string windowId, string instanceId)
    {
        if (_windows.TryGetValue(windowId, out var existing) && !string.Equals(existing, instanceId, StringComparison.Ordinal))
            throw new OnboardingException(409, "window-bound", "This window is already bound to another application instance.");
        _windows[windowId] = instanceId;
        _workers[windowId] = "sync-" + windowId;
    }

    public string Worker(string windowId) =>
        _workers.TryGetValue(windowId, out var worker)
            ? worker
            : throw new OnboardingException(404, "window-missing", "This window is not bound to an application instance.");

    public void Require(string windowId, string instanceId)
    {
        if (!_windows.TryGetValue(windowId, out var bound) || !string.Equals(bound, instanceId, StringComparison.Ordinal))
            throw new OnboardingException(409, "window-bound", "This window cannot use another application instance.");
    }

    public string InstanceFor(string windowId) =>
        _windows.TryGetValue(windowId, out var instanceId)
            ? instanceId
            : throw new OnboardingException(404, "window-missing", "This window is not bound to an application instance.");

    public void Close(string windowId)
    {
        _windows.Remove(windowId);
        _workers.Remove(windowId);
    }
}
