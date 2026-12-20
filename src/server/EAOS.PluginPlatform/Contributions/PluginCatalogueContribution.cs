namespace EAOS.PluginPlatform.Contributions;

/// <summary>
/// Catalogue identity a plugin contributes. The host persists these rows.
/// It does not own plugin names, features, dependencies, or migration identifiers.
/// A plugin is not mandatory because it appears here. Application Plugin Setup remains the requirement source.
/// </summary>
public interface IPluginCatalogueContribution
{
    PluginCatalogueDescriptor Descriptor { get; }
}

public sealed class PluginCatalogueDescriptor
{
    public string Id { get; init; } = "";

    public string Name { get; init; } = "";

    public string Description { get; init; } = "";

    public IReadOnlyList<string> FeatureLabels { get; init; } = [];

    public IReadOnlyList<string> Applications { get; init; } = [];

    public decimal? Price { get; init; }

    public int? IncludedFromLevel { get; init; }

    public IReadOnlyList<string> Dependencies { get; init; } = [];

    public string? RequiredConfigurationId { get; init; }

    public string EntitlementId { get; init; } = "";

    public string MigrationId { get; init; } = "";

    public string Version { get; init; } = "1.0.0";

    public string Publisher { get; init; } = "druchi";

    public IReadOnlyList<PluginFeatureDescriptor> Features { get; init; } = [];

    public IReadOnlyList<string> RecordKinds { get; init; } = [];
}

public sealed record PluginFeatureDescriptor(
    string Id,
    string Name,
    string ApplicationCode,
    string PluginId,
    int? MinimumLevel,
    string Scope);
