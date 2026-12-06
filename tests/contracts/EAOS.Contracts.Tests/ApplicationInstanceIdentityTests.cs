using System.Reflection;
using EAOS.Contracts.Identity;

namespace EAOS.Contracts.Tests;

public class ApplicationInstanceIdentityTests
{
    [Fact]
    public void Accepts_one_tenant_application_and_firm()
    {
        var instance = North();
        Assert.Equal("dev-commerce-north", instance.Id.Value);
        Assert.Equal("dev-tenant", instance.TenantId.Value);
        Assert.Equal("commerce", instance.ApplicationId.Value);
        Assert.Equal("dev-firm-north", instance.FirmId.Value);
        Assert.Equal("north-trading", instance.InstanceCode.Value);
        Assert.Equal("1.0.0", instance.CompositionVersion.ToString());
        Assert.Equal("2.1.0", instance.MetadataVersion.ToString());
        Assert.Equal("3.0.1", instance.ConfigurationVersion.ToString());
        Assert.Equal(typeof(CompositionVersion), instance.CompositionVersion.GetType());
        Assert.Equal(typeof(InstanceMetadataVersion), instance.MetadataVersion.GetType());
        Assert.Equal(typeof(ConfigurationVersion), instance.ConfigurationVersion.GetType());
    }

    [Fact]
    public void Rejects_missing_tenant_application_or_firm()
    {
        var instance = North();
        Assert.Throws<ArgumentException>(() => ApplicationInstanceIdentity.Create(
            instance.Id, default, instance.ApplicationId, instance.FirmId, instance.InstanceCode,
            instance.InstanceStatus, instance.CompositionVersion, instance.MetadataVersion, instance.ConfigurationVersion));
        Assert.Throws<ArgumentException>(() => ApplicationInstanceIdentity.Create(
            instance.Id, instance.TenantId, default, instance.FirmId, instance.InstanceCode,
            instance.InstanceStatus, instance.CompositionVersion, instance.MetadataVersion, instance.ConfigurationVersion));
        Assert.Throws<ArgumentException>(() => ApplicationInstanceIdentity.Create(
            instance.Id, instance.TenantId, instance.ApplicationId, default, instance.InstanceCode,
            instance.InstanceStatus, instance.CompositionVersion, instance.MetadataVersion, instance.ConfigurationVersion));
        Assert.Throws<ArgumentException>(() => TenantId.Parse(""));
        Assert.Throws<ArgumentException>(() => FirmId.Parse("Firm"));
        Assert.Throws<ArgumentException>(() => CompositionVersion.Parse("latest"));
        Assert.Throws<ArgumentException>(() => InstanceMetadataVersion.Parse("1.2"));
        Assert.Throws<ArgumentException>(() => ConfigurationVersion.Parse("1"));
    }

    [Fact]
    public void Identity_cannot_be_repurposed()
    {
        var instance = North();
        var changed = instance
            .WithInstanceStatus(ApplicationInstanceStatus.Inactive)
            .WithCompositionVersion(CompositionVersion.Parse("1.1.0"))
            .WithMetadataVersion(InstanceMetadataVersion.Parse("2.2.0"))
            .WithConfigurationVersion(ConfigurationVersion.Parse("3.1.0"));

        Assert.Equal(instance.Id, changed.Id);
        Assert.Equal(instance.TenantId, changed.TenantId);
        Assert.Equal(instance.ApplicationId, changed.ApplicationId);
        Assert.Equal(instance.FirmId, changed.FirmId);
        Assert.Equal(ApplicationInstanceStatus.Inactive, changed.InstanceStatus);
        Assert.NotNull(typeof(ApplicationInstanceIdentity).GetProperty(nameof(ApplicationInstanceIdentity.Id)));
        Assert.NotNull(typeof(ApplicationInstanceIdentity).GetProperty(nameof(ApplicationInstanceIdentity.InstanceCode)));
        Assert.NotNull(typeof(ApplicationInstanceIdentity).GetProperty(nameof(ApplicationInstanceIdentity.InstanceStatus)));
        Assert.NotNull(typeof(ApplicationInstanceIdentity).GetProperty(nameof(ApplicationInstanceIdentity.ApplicationId)));
        Assert.Null(typeof(ApplicationInstanceIdentity).GetProperty("Code"));
        Assert.Null(typeof(ApplicationInstanceIdentity).GetProperty("Status"));
        Assert.Null(typeof(ApplicationInstanceIdentity).GetProperty("ApplicationInstanceId"));
        Assert.Null(typeof(ApplicationInstanceIdentity).GetProperty("ApplicationCode"));
        Assert.Equal("1.1.0", changed.CompositionVersion.ToString());

        Assert.Null(typeof(ApplicationInstanceIdentity).GetMethod("<Clone>$", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic));
        foreach (var property in typeof(ApplicationInstanceIdentity).GetProperties())
            Assert.Null(property.SetMethod);
        foreach (var method in typeof(ApplicationInstanceIdentity).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            if (!method.Name.StartsWith("With", StringComparison.Ordinal))
                continue;
            Assert.DoesNotContain("Tenant", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Firm", method.Name, StringComparison.Ordinal);
            Assert.DoesNotContain("Application", method.Name, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Firm_uniqueness_is_a_set_check_not_a_database_guarantee()
    {
        var north = North();
        var south = ApplicationInstanceIdentity.Create(
            ApplicationInstanceId.Parse("dev-commerce-south"),
            north.TenantId,
            north.ApplicationId,
            FirmId.Parse("dev-firm-south"),
            InstanceCode.Parse("south-trading"),
            ApplicationInstanceStatus.Active,
            north.CompositionVersion,
            north.MetadataVersion,
            north.ConfigurationVersion);
        ApplicationInstanceIdentityRules.EnsureDistinctDeclarations([north, south]);

        var reusedFirm = ApplicationInstanceIdentity.Create(
            ApplicationInstanceId.Parse("dev-commerce-east"),
            north.TenantId,
            north.ApplicationId,
            north.FirmId,
            InstanceCode.Parse("east-trading"),
            ApplicationInstanceStatus.Active,
            north.CompositionVersion,
            north.MetadataVersion,
            north.ConfigurationVersion);
        Assert.Equal(north.FirmId, reusedFirm.FirmId);
        Assert.Throws<ArgumentException>(() => ApplicationInstanceIdentityRules.EnsureDistinctDeclarations([north, reusedFirm]));
    }

    [Fact]
    public void Contract_exposes_no_connection_string_credential_or_browser_authority()
    {
        foreach (var type in new[] { typeof(ApplicationInstanceIdentity), typeof(ApplicationDefinition), typeof(PluginIdentity) })
        {
            foreach (var property in type.GetProperties())
                AssertSafeName(property.Name);
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                AssertSafeName(method.Name);
        }

        Assert.Null(typeof(ApplicationInstanceIdentity).GetProperty("ConnectionString"));
        Assert.Null(typeof(ApplicationInstanceIdentity).GetProperty("Database"));
    }

    private static void AssertSafeName(string name)
    {
        Assert.DoesNotContain("connection", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("password", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("credential", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("catalog", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("datasource", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("browser", name, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("request", name, StringComparison.OrdinalIgnoreCase);
    }

    private static ApplicationInstanceIdentity North() => ApplicationInstanceIdentity.Create(
        ApplicationInstanceId.Parse("dev-commerce-north"),
        TenantId.Parse("dev-tenant"),
        ApplicationId.Parse("commerce"),
        FirmId.Parse("dev-firm-north"),
        InstanceCode.Parse("north-trading"),
        ApplicationInstanceStatus.Active,
        CompositionVersion.Parse("1.0.0"),
        InstanceMetadataVersion.Parse("2.1.0"),
        ConfigurationVersion.Parse("3.0.1"));
}
