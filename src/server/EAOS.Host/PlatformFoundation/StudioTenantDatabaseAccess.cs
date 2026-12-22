using EAOS.DruChi.Studio.Persistence;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Host-owned adapter that opens Studio's tenant persistence against the database
/// selected by trusted EAOS instance state and actor authorization.
/// </summary>
public sealed class StudioTenantDatabaseAccess(OnboardingService onboarding)
{
    private readonly StudioTenantStore _store = new();

    public SqlConnection OpenRead(string instanceId, string applicationCode, AccessActor actor) =>
        Open(instanceId, applicationCode, actor, write: false);

    public SqlConnection OpenWrite(string instanceId, string applicationCode, AccessActor actor) =>
        Open(instanceId, applicationCode, actor, write: true);

    public void EnsureSchema(string instanceId, string applicationCode, AccessActor actor)
    {
        using var connection = OpenWrite(instanceId, applicationCode, actor);
        _store.EnsureSchema(connection);
    }

    public StudioTenantStore Store => _store;

    private SqlConnection Open(string instanceId, string applicationCode, AccessActor actor, bool write)
    {
        ArgumentNullException.ThrowIfNull(actor);
        var connection = new SqlConnection(
            onboarding.StudioTenantConnectionString(instanceId, applicationCode, actor, write));
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}
