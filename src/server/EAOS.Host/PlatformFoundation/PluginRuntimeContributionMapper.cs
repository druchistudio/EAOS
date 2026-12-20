using System.Text.Json;
using EAOS.PluginPlatform.Contributions;

namespace EAOS.Host.PlatformFoundation;

internal static class PluginRuntimeContributionMapper
{
    public static RuntimeContribution Map(PluginRuntimeContribution contribution)
    {
        ArgumentNullException.ThrowIfNull(contribution);
        var json = JsonSerializer.Serialize(contribution);
        return JsonSerializer.Deserialize<RuntimeContribution>(json, CatalogueDatabase.SerializerOptions)
            ?? throw new InvalidOperationException($"Plugin '{contribution.PluginId}' runtime contribution could not be mapped.");
    }
}
