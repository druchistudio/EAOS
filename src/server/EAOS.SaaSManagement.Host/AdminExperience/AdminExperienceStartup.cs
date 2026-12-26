using EAOS.SaaSManagement.AdminExperience;

namespace EAOS.SaaSManagement.Host.AdminExperience;

public sealed class AdminExperienceHostOptions
{
    public const string SectionName = "AdminExperience";

    /// <summary>Platform owner that owns the catalogue. Defaults to the development identity owner or `platform`.</summary>
    public string OwnerId { get; set; } = "";

    /// <summary>
    /// Publishes the four registered layout templates into the catalogue when they are missing. Never overwrites.
    /// It runs only in the Development environment. The setting is ignored elsewhere.
    /// </summary>
    public bool SeedSystemTemplates { get; set; }

    /// <summary>Development only. Adds real, published Block assets to the SMP catalogue for the Studio visual library.</summary>
    public bool SeedStudioBlocks { get; set; }

    /// <summary>
    /// The person who submits a version cannot publish it. When this is not set, separation of duties is on everywhere except Development.
    /// Outside Development it cannot be turned off.
    /// </summary>
    public bool? RequireSeparationOfDuties { get; set; }

    /// <summary>Development only. Actor id to role names. Ignored when development identity is not in use.</summary>
    public Dictionary<string, string[]> Actors { get; set; } = new(StringComparer.Ordinal);

    /// <summary>Production identity. The EAOS Host verifies SMP operator sessions.</summary>
    public SmpIdentityOptions SmpIdentity { get; set; } = new();

    /// <summary>Optional override of the SMP role (claim) to Admin Experience role map. The default maps ADMIN to Administrator and USER to Consumer.</summary>
    public Dictionary<string, string[]> OperatorRoleMap { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public static bool ResolveSeparationOfDuties(bool isDevelopmentEnvironment, bool? configured) => !isDevelopmentEnvironment || configured == true;

    public static bool ResolveSeeding(bool isDevelopmentEnvironment, bool configured) => isDevelopmentEnvironment && configured;
}

/// <summary>Adds the registered layout templates to the catalogue at start-up. A failure is logged and never stops the host.</summary>
public sealed class AdminExperienceSeeder(IServiceScopeFactory scopes, AdminExperienceHostOptions options, bool databaseConfigured, ILogger<AdminExperienceSeeder> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if ((!options.SeedSystemTemplates && !options.SeedStudioBlocks) || !databaseConfigured || string.IsNullOrWhiteSpace(options.OwnerId)) return;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<AdminExperienceCatalogueService>();
            if (options.SeedSystemTemplates)
            {
                var templates = await service.SeedSystemTemplatesAsync(options.OwnerId, cancellationToken);
                logger.LogInformation("Admin Experience catalogue: {Added} registered layout template(s) added for owner {OwnerId}.", templates, options.OwnerId);
            }
            if (options.SeedStudioBlocks)
            {
                var blocks = await service.SeedStudioBlocksAsync(options.OwnerId, cancellationToken);
                logger.LogInformation("Admin Experience catalogue: {Added} published Studio Block asset(s) added for owner {OwnerId}.", blocks, options.OwnerId);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Admin Experience catalogue seed was skipped. Apply the AdminExperienceCatalogue migration, then restart.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
