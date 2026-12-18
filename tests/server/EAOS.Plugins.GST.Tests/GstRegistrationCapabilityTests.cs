using EAOS.Plugins.GST;

namespace EAOS.Plugins.GST.Tests;

public class GstRegistrationCapabilityTests
{
    [Fact]
    public void Capability_flags_are_independent_and_default_false()
    {
        var registration = Registration();
        Assert.False(registration.EnableEinvoice);
        Assert.False(registration.EnableEwayBill);
        var invoiceOnly = registration.WithCapabilities(true, false, "owner");
        var billOnly = registration.WithCapabilities(false, true, "owner");
        var both = registration.WithCapabilities(true, true, "owner");
        Assert.True(invoiceOnly.EnableEinvoice);
        Assert.False(invoiceOnly.EnableEwayBill);
        Assert.False(billOnly.EnableEinvoice);
        Assert.True(billOnly.EnableEwayBill);
        Assert.True(both.EnableEinvoice);
        Assert.True(both.EnableEwayBill);
        Assert.Equal(registration.Gstin, both.Gstin);
        Assert.Equal(registration.StateCode, both.StateCode);
    }

    [Fact]
    public void Capability_check_uses_the_supplied_registration()
    {
        var active = Registration().WithCapabilities(true, false, "owner");
        active.RequireCapability("e-invoice");
        Assert.Throws<GstValidationException>(() => active.RequireCapability("e-way-bill"));
        var inactive = active with { Status = "Cancelled" };
        Assert.Throws<GstValidationException>(() => inactive.RequireCapability("e-invoice"));
        Assert.Throws<GstValidationException>(() => GstRegistrationCapabilities.Require(null, "e-invoice"));
        var other = Registration("27");
        Assert.Throws<GstValidationException>(() => other.RequireCapability("e-invoice"));
        Assert.NotEqual(active.Id, other.Id);
    }

    [Fact]
    public void Metadata_registration_includes_capability_flags_and_keeps_internal_configuration()
    {
        var registration = GstMetadataCatalogue.Create().Definitions.Single(definition => definition.Entity?.Id.Value == "gst-registration").Entity!;
        Assert.Contains(registration.Fields!, field => field.Id.Value == "enable-einvoice" && field.DataType == EAOS.Contracts.Metadata.MetadataFieldType.Boolean);
        Assert.Contains(registration.Fields!, field => field.Id.Value == "enable-eway-bill" && field.DataType == EAOS.Contracts.Metadata.MetadataFieldType.Boolean);
        Assert.Contains(GstMetadataCatalogue.Models.Keys, id => id == "gst-configuration");
        Assert.Empty(GstMetadataCatalogue.AlignmentGaps());
    }

    [Fact]
    public void Migration_copies_a_unique_configuration_and_preserves_unmatched_rows()
    {
        var linked = new GstCapabilityRecord("reg-1", "gst-registration", "REG-1", null, null, null);
        var other = new GstCapabilityRecord("reg-2", "gst-registration", "REG-2", null, null, null);
        var match = new GstCapabilityRecord("cfg-1", "gst-configuration", "REG-1", null, true, false);
        var orphan = new GstCapabilityRecord("cfg-2", "gst-configuration", "CFG-2", null, false, true);
        var ambiguousLeft = new GstCapabilityRecord("reg-3", "gst-registration", "REG-SHARED", null, null, null);
        var ambiguousRight = new GstCapabilityRecord("reg-4", "gst-registration", "REG-SHARED", null, null, null);
        var ambiguousConfig = new GstCapabilityRecord("cfg-3", "gst-configuration", "REG-SHARED", null, true, true);
        var report = GstRegistrationCapabilityMigration.Relocate([linked, other, match, orphan, ambiguousLeft, ambiguousRight, ambiguousConfig]);
        var copied = report.Registrations.Single(record => record.Id == "reg-1");
        var untouched = report.Registrations.Single(record => record.Id == "reg-2");
        var shared = report.Registrations.Where(record => record.RegistrationCode == "REG-SHARED").ToArray();
        Assert.True(copied.EnableEinvoice);
        Assert.False(copied.EnableEwayBill);
        Assert.False(untouched.EnableEinvoice);
        Assert.False(untouched.EnableEwayBill);
        Assert.All(shared, record => Assert.False(record.EnableEinvoice));
        Assert.Equal(3, report.PreservedConfigurations.Count);
        Assert.Contains(report.PreservedConfigurations, record => record.Id == "cfg-2" && record.EnableEwayBill == true);
        var script = GstRegistrationCapabilityMigration.Script();
        var values = GstRegistrationCapabilityMigration.ValuesOnlyScript();
        Assert.Contains("EnableEinvoice", script, StringComparison.Ordinal);
        Assert.Contains("EnableEwayBill", script, StringComparison.Ordinal);
        Assert.DoesNotContain("DROP TABLE", script, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("gst-configuration", script, StringComparison.Ordinal);
        Assert.DoesNotContain("N'\r", script, StringComparison.Ordinal);
        Assert.DoesNotContain("N'\n", script, StringComparison.Ordinal);
        Assert.Contains("$.enableEinvoice", values, StringComparison.Ordinal);
        Assert.Equal("20261214222000_GstRegistrationCapabilityValues", GstRegistrationCapabilityMigration.ValuesId);
        Assert.Throws<ArgumentException>(() => GstRegistrationCapabilityMigration.Script("gst"));
    }

    private static GstRegistration Registration(string state = "29") =>
        GstRegistration.Create("tenant-a", "firm-a", GstFixtures.GstinFor(state), state, "regular", GstFixtures.From, null, null, "owner");
}
