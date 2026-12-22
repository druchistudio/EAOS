using EAOS.DruChi.Studio;

namespace EAOS.DruChi.Studio.Tests;

public sealed class StudioPermissionTests
{
    [Fact]
    public void Studio_contributes_distinct_read_write_review_and_publish_permissions()
    {
        var contribution = new StudioPermissions();
        var permissions = contribution.Permissions;

        Assert.Equal("druchi-studio", contribution.PluginId);
        Assert.Equal(permissions.Count, permissions.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count());
        Assert.Contains(permissions, item => item.Id == "druchi-studio.website.read");
        Assert.Contains(permissions, item => item.Id == "druchi-studio.website.create");
        Assert.Contains(permissions, item => item.Id == "druchi-studio.page.update");
        Assert.Contains(permissions, item => item.Id == "druchi-studio.page.archive");
        Assert.Contains(permissions, item => item.Id == "druchi-studio.revision.review");
        Assert.Contains(permissions, item => item.Id == "druchi-studio.revision.publish");
    }
}
