using EAOS.DruChi.Studio.Persistence;

namespace EAOS.Host.PlatformFoundation;

internal sealed record StudioTenantDatabaseScope(
    string ConnectionString,
    string TenantId,
    string ApplicationInstanceId,
    string ApplicationCode);

internal sealed record StudioPublicTenantScope(string ConnectionString, string TenantId, string ApplicationInstanceId, string Hostname);

public sealed partial class OnboardingService
{
    /// <summary>
    /// Resolves a ready instance to its registered tenant database only after
    /// applying the existing actor authorization policy. No client-supplied
    /// database name or connection string is accepted.
    /// </summary>
    internal StudioTenantDatabaseScope ResolveStudioTenantDatabase(
        string? instanceId, string? applicationCode, AccessActor? actor, bool write)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, write ? "write" : "read");
        return new StudioTenantDatabaseScope(
            _sql.TenantConnectionString(DatabaseName(instance)),
            instance.TenantId,
            instance.Id,
            instance.ApplicationCode);
    }
    /// <summary>
    /// Resolves a public Studio request through the canonical verified-host resolver.
    /// Product roots and non-Studio instances are rejected; database identity is never
    /// accepted from the request.
    /// </summary>
    internal StudioPublicTenantScope ResolvePublicStudioTenant(string? requestHost, string? forwardedHost, string? remoteIp)
    {
        var resolved = ResolveRequest(requestHost, forwardedHost, remoteIp);
        if (!string.Equals(resolved.Kind, "instance", StringComparison.Ordinal)
            || !string.Equals(resolved.ApplicationCode, "studio", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(resolved.TenantId)
            || string.IsNullOrWhiteSpace(resolved.InstanceId)
            || string.IsNullOrWhiteSpace(resolved.DatabaseName))
            throw new OnboardingException(404, "studio-site-not-found", "No public Studio website is assigned to this host.");

        return new StudioPublicTenantScope(
            _sql.TenantConnectionString(resolved.DatabaseName),
            resolved.TenantId,
            resolved.InstanceId,
            resolved.Hostname);
    }

    /// <summary>
    /// Applies pending Studio tenant migrations to every ready application instance
    /// before the Host begins accepting requests. Only registered database names
    /// from the platform store are used.
    /// </summary>
    public (int DatabasesChecked, int MigrationsApplied, int MissingDatabases) ApplyStudioTenantMigrationsAtStartup()
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var checkedDatabases = 0;
            var migrationsApplied = 0;
            var missingDatabases = 0;

            foreach (var instance in state.Instances.Where(item =>
                         string.Equals(item.Status, "ready", StringComparison.OrdinalIgnoreCase)
                         && string.Equals(item.ProvisioningState, "Completed", StringComparison.OrdinalIgnoreCase)
                         && !string.IsNullOrWhiteSpace(item.DatabaseName)))
            {
                var databaseName = DatabaseName(instance);
                if (!_sql.Exists(databaseName))
                {
                    missingDatabases++;
                    continue;
                }

                using var connection = _sql.OpenTenant(databaseName);
                migrationsApplied += StudioTenantMigrationRunner.ApplyPending(connection);
                checkedDatabases++;
            }

            return (checkedDatabases, migrationsApplied, missingDatabases);
        }
    }
    /// <summary>
    /// Ensures platform Identity storage and its versioned migration history exist in every
    /// ready Commerce or Academy tenant database before the host accepts requests.
    /// </summary>
    public (int DatabasesChecked, int MissingDatabases) ApplyTenantIdentityMigrationsAtStartup()
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var checkedDatabases = 0;
            var missingDatabases = 0;

            foreach (var instance in state.Instances.Where(item =>
                         string.Equals(item.Status, "ready", StringComparison.OrdinalIgnoreCase)
                         && string.Equals(item.ProvisioningState, "Completed", StringComparison.OrdinalIgnoreCase)
                         && (string.Equals(item.ApplicationCode, "commerce", StringComparison.OrdinalIgnoreCase)
                             || string.Equals(item.ApplicationCode, "academy", StringComparison.OrdinalIgnoreCase))
                         && !string.IsNullOrWhiteSpace(item.DatabaseName)))
            {
                var databaseName = DatabaseName(instance);
                if (!_sql.Exists(databaseName))
                {
                    missingDatabases++;
                    continue;
                }

                _sql.EnsureTenantIdentity(databaseName, instance.TenantId, instance.Id);
                checkedDatabases++;
            }

            return (checkedDatabases, missingDatabases);
        }
    }
}
