using EAOS.Infrastructure.AdminExperience;
using EAOS.Infrastructure.AppConfiguration;
using EAOS.SaaSManagement.AdminExperience;
using Microsoft.EntityFrameworkCore;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Tenant Admin Experience. It reads the platform catalogue and keeps one tenant selection in the instance's own database.
/// It never writes to the catalogue, and it never changes what the Admin Shell renders unless the tenant's own administrator saves a choice.
/// </summary>
public sealed partial class OnboardingService
{
    /// <summary>
    /// Tenant customization changes the look of every user of the application, so it needs its own permission (owner decision D-02).
    /// The permission is in the existing permission catalogue and is assigned through the existing roles. It is not implied by
    /// `access.role.manage`, and no role receives it automatically except the development operator, which receives every catalogue permission.
    /// </summary>
    internal const string AdminExperienceCustomizePermission = "admin-experience.customize";

    private IAdminExperienceCatalogueSource? _adminExperienceCatalogue;
    private string _adminExperiencePlatformOwner = "platform";

    public void ConfigureAdminExperience(string? platformOwnerId)
    {
        if (!string.IsNullOrWhiteSpace(platformOwnerId)) _adminExperiencePlatformOwner = platformOwnerId.Trim();
        _adminExperienceCatalogue = null;
    }

    internal void UseAdminExperienceCatalogue(IAdminExperienceCatalogueSource source) => _adminExperienceCatalogue = source;

    public Task<AdminExperienceResult> AdminExperienceState(string? instanceId, string? applicationCode, AccessActor? actor, CancellationToken cancellationToken)
    {
        var (context, service) = AdminExperienceScope(instanceId, applicationCode, actor, write: false);
        return service.GetStateAsync(context, null, cancellationToken);
    }

    public Task<AdminExperienceResult> SaveAdminExperience(string? instanceId, string? applicationCode, string? expectedETag, TenantSelectionRequest request, AccessActor? actor, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (context, service) = AdminExperienceScope(instanceId, applicationCode, actor, write: true);
        return service.SaveAsync(context, expectedETag, request, cancellationToken);
    }

    public Task<AdminExperienceResult> RestoreAdminExperience(string? instanceId, string? applicationCode, string? expectedETag, AccessActor? actor, CancellationToken cancellationToken)
    {
        var (context, service) = AdminExperienceScope(instanceId, applicationCode, actor, write: true);
        return service.RestoreDefaultsAsync(context, expectedETag, cancellationToken);
    }

    public Task<AdminExperienceResult> PreviewAdminExperienceUpgrade(string? instanceId, string? applicationCode, TenantUpgradeRequest request, AccessActor? actor, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (context, service) = AdminExperienceScope(instanceId, applicationCode, actor, write: false);
        return service.PreviewUpgradeAsync(context, request, cancellationToken);
    }

    public Task<AdminExperienceResult> ApplyAdminExperienceUpgrade(string? instanceId, string? applicationCode, string? expectedETag, TenantUpgradeRequest request, AccessActor? actor, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var (context, service) = AdminExperienceScope(instanceId, applicationCode, actor, write: true);
        return service.ApplyUpgradeAsync(context, expectedETag, request, cancellationToken);
    }

    private (AdminTenantContext Context, TenantAdminExperienceService Service) AdminExperienceScope(string? instanceId, string? applicationCode, AccessActor? actor, bool write)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        // Membership is always required. Saving a choice also needs the tenant-administration permission.
        DemandInstance(instance, user, write ? "update" : "read", write ? AdminExperienceCustomizePermission : null);
        var context = new AdminTenantContext(instance.TenantId, instance.ApplicationCode, instance.Id, user.UserId);
        var store = new SqlTenantAdminExperienceStore(_sql, DatabaseName(instance), (action, detail) => Audit(user.UserId, instance.Id, "admin-experience." + action, detail));
        return (context, new TenantAdminExperienceService(_adminExperienceCatalogue ??= new SqlAdminExperienceCatalogueSource(_adminExperiencePlatformOwner), store, TimeProvider.System));
    }
}

/// <summary>Tenant selection persistence in the instance's own AppConfiguration table. One tenant database is never read through another's context.</summary>
internal sealed class SqlTenantAdminExperienceStore(TenantSqlDatabase sql, string databaseName, Action<string, string> audit) : ITenantAdminExperienceStore
{
    public Task<TenantAdminExperienceRecord?> ReadAsync(AdminTenantContext context, CancellationToken cancellationToken)
    {
        var row = sql.ReadAdminExperience(databaseName);
        return Task.FromResult(row is null ? null : new TenantAdminExperienceRecord(row.Value, row.ETag, row.UpdatedAtUtc, row.UpdatedBy));
    }

    public Task<TenantAdminExperienceRecord?> WriteAsync(AdminTenantContext context, string documentJson, string? expectedETag, CancellationToken cancellationToken)
    {
        var row = sql.WriteAdminExperience(databaseName, context.TenantId, context.ApplicationCode, context.ActorId, documentJson, expectedETag);
        return Task.FromResult(row is null ? null : new TenantAdminExperienceRecord(row.Value, row.ETag, row.UpdatedAtUtc, row.UpdatedBy));
    }

    public Task<bool> DeleteAsync(AdminTenantContext context, string expectedETag, CancellationToken cancellationToken)
        => Task.FromResult(sql.DeleteAdminExperience(databaseName, expectedETag));

    public Task AppendAuditAsync(AdminTenantContext context, string action, string detail, CancellationToken cancellationToken)
    {
        audit(action, detail);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Reads the governed catalogue straight from SaaSManagementDB, like the rest of the platform catalogue. The host is a read-only consumer.
/// When the catalogue cannot be read the source returns nothing, and the caller reports CATALOGUE_UNAVAILABLE so the client keeps its cached or fallback experience.
/// </summary>
internal sealed class SqlAdminExperienceCatalogueSource(string platformOwnerId) : IAdminExperienceCatalogueSource
{
    private static readonly AdminExperienceActor Consumer = new("eaos-host", "", new HashSet<string>(StringComparer.Ordinal) { AdminExperiencePermissions.CatalogueRead });

    public Task<AdminApplicationCatalogue?> GetApplicationAsync(string applicationCode, string tenantId, CancellationToken cancellationToken)
        => Run(service => service.GetApplicationCatalogueAsync(Consumer with { OwnerId = platformOwnerId }, applicationCode, tenantId, cancellationToken), result => result.Catalogue);

    public Task<AdminAssetVersionView?> GetVersionAsync(string applicationCode, string tenantId, string assetType, string assetKey, Guid versionId, CancellationToken cancellationToken)
        => Run(service => service.GetVersionViewAsync(Consumer with { OwnerId = platformOwnerId }, assetType, assetKey, versionId, applicationCode, tenantId, cancellationToken), result => result.View);

    private static async Task<T?> Run<TResult, T>(Func<AdminExperienceCatalogueService, Task<TResult>> call, Func<TResult, T?> select) where T : class
    {
        try
        {
            var options = new DbContextOptionsBuilder<SaaSManagementDbContext>().UseSqlServer(SaaSManagementConnection.Resolve()).Options;
            await using var database = new SaaSManagementDbContext(options);
            var service = new AdminExperienceCatalogueService(new EfAdminExperienceStore(database), TimeProvider.System, new AdminExperienceOptions(false));
            return select(await call(service));
        }
        catch (Exception exception) when (exception is Microsoft.Data.SqlClient.SqlException or InvalidOperationException or DbUpdateException)
        {
            return null;
        }
    }
}
