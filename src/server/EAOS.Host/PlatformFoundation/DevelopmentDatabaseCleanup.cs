namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Drops only the 11 development databases named by EAOS-IMPLEMENTATION-009 section 2.2.
/// Matching is exact. There is no prefix, wildcard, or pattern deletion.
/// </summary>
internal static class DevelopmentDatabaseCleanup
{
    public static readonly string[] AuthorizedNames =
    [
        "EAOS_academy_tenant869359a8_academy9d37b041",
        "EAOS_academy_tenante88f2865_academyaa1e554c",
        "EAOS_commerce_tenant577feefb_commerce01f9ac84",
        "EAOS_commerce_tenantb7834f88_commerceb02a9969",
        "EAOSIT26262e9a_commerce_tenant6ac916a5_commerce1bc4a4e7",
        "EAOSIT660ce5f3_academy_tenant7fc1de77_academya7b57296",
        "EAOSIT660ce5f3_commerce_tenant767d6f42_commerce17728516",
        "EAOSIT91a7e7db_commerce_tenantca031c22_commerced9895beb",
        "EAOSIT9cd9eed8_commerce_tenantown00001_commerceown00001",
        "EAOSIT9db55820_commerce_tenant0a6da9f8_commerced08229a6",
        "EAOSRTba859edf_commerce_tenantc5a69106_commercea59a539c"
    ];

    private static readonly HashSet<string> Authorized = new(AuthorizedNames, StringComparer.Ordinal);

    public static bool IsAuthorized(string? databaseName) =>
        databaseName is not null && Authorized.Contains(databaseName);

    public static void RejectUnauthorized(string? databaseName)
    {
        if (string.Equals(databaseName, "SaaSManagementDB", StringComparison.OrdinalIgnoreCase))
            throw new OnboardingException(403, "database-not-authorized", "SaaSManagementDB is not a disposable tenant database.");
        if (!IsAuthorized(databaseName))
            throw new OnboardingException(403, "database-not-authorized", "This database is not on the authorized development cleanup list.");
    }
}
