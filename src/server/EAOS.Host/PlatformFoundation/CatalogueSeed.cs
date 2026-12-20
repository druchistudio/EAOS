namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Initial application and plan catalogue inserted when control.Plugin is empty.
/// Plugin, feature, and migration definitions come from plugin contributions.
/// Requests do not read this type. After the insert, SaaSManagementDB is the catalogue.
/// Development baseline is Commerce only. Mandatory plugins are not implied by this seed.
/// </summary>
internal static class CatalogueSeed
{
    public static readonly ApplicationSeed[] Applications =
    [
        new(PlatformCatalogue.Commerce, "DruChi Commerce", "Retail and distribution, composed from its own plugins and plans.", null, true, "active")
    ];

    public static readonly PlanSeed[] Plans =
    [
        new("commerce-silver", PlatformCatalogue.Commerce, "Silver", "Commerce plan composition for a new store.", 1, 49.00m,
            ["Commerce plan composition", "Basic stock and selling"]),
        new("commerce-gold", PlatformCatalogue.Commerce, "Gold", "Commerce plan composition above Silver.", 2, 99.00m,
            ["Everything in Silver", "Additional commerce plan composition"]),
        new("commerce-diamond", PlatformCatalogue.Commerce, "Diamond", "Commerce plan composition above Gold.", 3, 149.00m,
            ["Everything in Gold", "Additional commerce plan composition"]),
        new("commerce-platinum", PlatformCatalogue.Commerce, "Platinum", "Diamond composition. No additional plugins are approved for this tier.", 4, null,
            ["Everything in Diamond"])
    ];
}
