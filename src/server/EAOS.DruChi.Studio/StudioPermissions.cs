using EAOS.PluginPlatform.Contributions;

namespace EAOS.DruChi.Studio;

/// <summary>Studio-owned permissions contributed to the existing EAOS authorization catalogue.</summary>
public sealed class StudioPermissions : IPluginPermissionContribution
{
    public const string Plugin = "druchi-studio";
    public string PluginId => Plugin;

    public IReadOnlyList<PluginPermissionDescriptor> Permissions { get; } =
    [
        new("druchi-studio.website.read", "View website settings", "website", "read"),
        new("druchi-studio.website.create", "Create websites", "website", "create"),
        new("druchi-studio.page.read", "View website pages", "page", "read"),
        new("druchi-studio.page.create", "Create website pages", "page", "create"),
        new("druchi-studio.page.update", "Update website pages", "page", "update"),
        new("druchi-studio.page.archive", "Archive website pages", "page", "archive"),
        new("druchi-studio.section.read", "View page sections", "section", "read"),
        new("druchi-studio.section.create", "Create or update page sections", "section", "create"),
        new("druchi-studio.revision.read", "View content revisions", "revision", "read"),
        new("druchi-studio.revision.create", "Create content revisions", "revision", "create"),
        new("druchi-studio.revision.review", "Review and approve content revisions", "revision", "review"),
        new("druchi-studio.revision.publish", "Publish approved content revisions", "revision", "publish")
    ];
}

public static class StudioPlugin
{
    public static void RegisterContributions() =>
        PluginContributionRegistry.Register(new StudioPermissions());
}
