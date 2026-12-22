using EAOS.DruChi.Studio;
using EAOS.Plugins.GST;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Explicit first-party plugin registration. This type wires contribution sources.
/// It does not own plugin business metadata, features, dependencies, or migration identifiers.
/// </summary>
internal static class HostPluginRegistration
{
    public static void RegisterContributions()
    {
        GstPlugin.RegisterContributions();
        StudioPlugin.RegisterContributions();
    }
}
