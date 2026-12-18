namespace EAOS.Host.Tests;

public class GstRuntimeMetadataTests
{
    [Fact]
    public void Public_runtime_metadata_exposes_registration_capabilities_without_a_configuration_entity()
    {
        var gst = EAOS.Host.PlatformFoundation.RuntimePluginMetadata.Create().Single(item => item.PluginId == "gst");
        var registration = Assert.Single(gst.Entities);
        Assert.Equal("gst.registration", registration.Id);
        Assert.Equal("gst.read", registration.Permission);
        Assert.Equal("gst.create", registration.CreatePermission);
        Assert.Equal("gst.update", registration.UpdatePermission);
        Assert.Contains(registration.Fields, field => field.Id == "enableEinvoice" && field.Component == "boolean");
        Assert.Contains(registration.Fields, field => field.Id == "enableEwayBill" && field.Component == "boolean");
        Assert.DoesNotContain(gst.Entities, entity => entity.Id == "gst.configuration");
        Assert.DoesNotContain(gst.Menus, menu => menu.EntityId == "gst.configuration");
        Assert.Empty(registration.Actions);
    }
}
