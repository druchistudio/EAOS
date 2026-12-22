using System.Data.Common;

namespace EAOS.DruChi.Studio.Persistence;

/// <summary>
/// Compatibility facade for the Studio tenant migration runner. Schema changes
/// are versioned migrations; this class no longer owns inline schema DDL.
/// </summary>
public static class StudioTenantSchema
{
    public const int CurrentVersion = 1;

    public static bool IsCurrent(DbConnection connection) =>
        StudioTenantMigrationRunner.IsCurrent(connection);

    public static void EnsureCreated(DbConnection connection) =>
        StudioTenantMigrationRunner.ApplyPending(connection);
}
