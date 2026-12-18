using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;
using EAOS.Contracts.Plugins;
using EAOS.PluginPlatform.Registration;
using EAOS.Plugins.GST;

namespace EAOS.Plugins.GST.Tests;

public class GstPluginDiscoveryTests
{
    [Fact]
    public void Registry_discovers_gst_without_application_or_accounts_dependencies()
    {
        var registry = new FirstPartyPluginRegistry();
        var manifest = GstPlugin.Register(registry);

        Assert.Equal("gst", manifest.Identity.Id.Value);
        Assert.Equal("gst", manifest.Identity.PluginCode.Value);
        Assert.Equal("1.0.0", manifest.Identity.Version.Value.ToString());
        Assert.Empty(manifest.Dependencies);
        Assert.DoesNotContain(manifest.DeclaredCapabilities, capability => capability.Value.Contains("accounts", StringComparison.Ordinal));
        Assert.Empty(manifest.RequiredCapabilities);
        Assert.Equal(GstSchemaMigration.Id, Assert.Single(manifest.DatabaseRequirements).Value);
        Assert.Contains(manifest.Identity.SupportedApplications, item => item.ApplicationId.Value == "commerce");
        Assert.Contains(manifest.Identity.SupportedApplications, item => item.ApplicationId.Value == "academy");
        Assert.Equal("tenant-a", TenantId.Parse("tenant-a").Value);
    }

    [Fact]
    public void Plugin_assembly_does_not_reference_host_core_or_accounts()
    {
        var names = typeof(GstPlugin).Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name).ToArray();
        Assert.Contains("EAOS.Contracts", names);
        Assert.Contains("EAOS.PluginPlatform", names);
        Assert.DoesNotContain("EAOS.Host", names);
        Assert.DoesNotContain("EAOS.Core", names);
        Assert.DoesNotContain("EAOS.Metadata", names);
        Assert.DoesNotContain(names, name => name is not null && name.Contains("Accounts", StringComparison.Ordinal));
    }

    [Fact]
    public void Metadata_validates_and_matches_models()
    {
        var result = MetadataSchemaValidator.Validate(GstMetadataCatalogue.Create());
        Assert.True(result.IsValid, string.Join(Environment.NewLine, result.Diagnostics.Select(item => item.Path + ": " + item.Message)));
        Assert.Empty(GstMetadataCatalogue.AlignmentGaps());
        var entities = result.NormalizedSet!.Definitions.Where(item => item.Category == MetadataCategory.Entity).Select(item => item.Entity!.Id.Value).ToArray();
        Assert.Equal(entities.Length, entities.Distinct(StringComparer.Ordinal).Count());
        Assert.DoesNotContain(result.NormalizedSet.Definitions, item => item.Category is MetadataCategory.Report or MetadataCategory.CustomFunction or MetadataCategory.Workflow);
        var fieldIds = result.NormalizedSet.Definitions.SelectMany(item => item.Entity?.Fields ?? []).Select(field => field.Id.Value).ToArray();
        Assert.DoesNotContain(fieldIds, id => id.Contains("credential", StringComparison.Ordinal) || id.Contains("secret", StringComparison.Ordinal) || id.Contains("password", StringComparison.Ordinal) || id.Contains("certificate", StringComparison.Ordinal) || id == "pan");
        Assert.Contains(fieldIds, id => id == "tenant-id");
        Assert.Contains(fieldIds, id => id == "application-instance-id");
    }

    [Fact]
    public void Accounts_contract_has_no_ledger_types()
    {
        var names = typeof(GstAccountsPostingFacts).Assembly.GetTypes().Select(type => type.Name).ToArray();
        Assert.DoesNotContain(names, name => name.Contains("Journal", StringComparison.Ordinal) || name.Contains("Ledger", StringComparison.Ordinal) || name.Contains("ChartOfAccounts", StringComparison.Ordinal));
        var properties = typeof(GstAccountsPostingFacts).GetProperties().Select(property => property.Name);
        Assert.DoesNotContain(properties, name => name.Contains("Account", StringComparison.Ordinal));
    }
}

public class GstMigrationTests
{
    [Fact]
    public void Script_is_deterministic_idempotent_and_gst_owned()
    {
        var version = DatabaseMigrationVersion.Parse(GstSchemaMigration.Id);
        Assert.Equal(GstSchemaMigration.Id, version.Value);
        var first = GstSchemaMigration.Script();
        var second = GstSchemaMigration.Script();
        Assert.Equal(first, second);
        Assert.Contains("CREATE SCHEMA [p_gst]", first, StringComparison.Ordinal);
        Assert.Contains("IF OBJECT_ID", first, StringComparison.Ordinal);
        Assert.Contains("[p_gst].[GstRegistration]", first, StringComparison.Ordinal);
        Assert.Contains("TenantId nvarchar(64)", first, StringComparison.Ordinal);
        Assert.DoesNotContain("INSERT", first, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("[p_accounts]", first, StringComparison.Ordinal);
        Assert.DoesNotContain("[p_sales]", first, StringComparison.Ordinal);
        Assert.DoesNotContain("[p_purchase]", first, StringComparison.Ordinal);
        Assert.DoesNotContain("Password=", first, StringComparison.OrdinalIgnoreCase);
        Assert.Throws<ArgumentException>(() => GstSchemaMigration.Script("gst"));
    }
}
