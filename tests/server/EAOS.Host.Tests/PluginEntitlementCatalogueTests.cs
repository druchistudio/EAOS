using System.Collections;
using System.Reflection;
using EAOS.Host.PlatformFoundation;
using EAOS.PluginPlatform.Contributions;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.Tests;

[Trait("Category", "SqlIntegration")]
public sealed class PluginEntitlementCatalogueTests
{
    [Fact]
    public void Valid_entitlement_ids_are_persisted_for_registered_plugins()
    {
        var pluginId = "entitlement-fixture-" + Guid.NewGuid().ToString("N");
        const string entitlementId = "entitlement-fixture-use";
        try
        {
            PluginContributionRegistry.Register(new FixtureCatalogueSource(pluginId, entitlementId));
            CatalogueDatabase.EnsureLoaded();

            Assert.Equal(entitlementId, ReadEntitlementId(pluginId));
            Assert.Equal("gst-use", ReadEntitlementId("gst"));
            Assert.Contains(PluginContributionRegistry.CatalogueContributions(), contribution => contribution.Descriptor.Id == "gst" && contribution.Descriptor.EntitlementId == "gst-use");
        }
        finally
        {
            RemoveCatalogueContribution(pluginId);
        }
    }

    [Fact]
    public void Missing_entitlement_id_is_rejected_before_sql_insertion()
    {
        var pluginId = "entitlement-missing-" + Guid.NewGuid().ToString("N");
        var exception = Assert.Throws<ArgumentException>(() => PluginContributionRegistry.Register(new FixtureCatalogueSource(pluginId, "")));
        Assert.Contains("entitlement id", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(PluginContributionRegistry.CatalogueContributions(), item => item.Descriptor.Id == pluginId);

        CatalogueDatabase.EnsureLoaded();
        Assert.False(PluginRowExists(pluginId));
    }

    private static string? ReadEntitlementId(string pluginId)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__SaaSManagementDB");
        Assert.False(string.IsNullOrWhiteSpace(connectionString));
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        Assert.NotEqual("SaaSManagementDB", connection.Database);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EntitlementId FROM [control].[Plugin] WHERE Id = @id";
        command.Parameters.Add(new SqlParameter("@id", pluginId));
        return command.ExecuteScalar() as string;
    }

    private static bool PluginRowExists(string pluginId)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__SaaSManagementDB");
        Assert.False(string.IsNullOrWhiteSpace(connectionString));
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        Assert.NotEqual("SaaSManagementDB", connection.Database);
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM [control].[Plugin] WHERE Id = @id";
        command.Parameters.Add(new SqlParameter("@id", pluginId));
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    private static void RemoveCatalogueContribution(string pluginId)
    {
        var gate = typeof(PluginContributionRegistry).GetField("Gate", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        lock (gate)
        {
            var sources = (IDictionary)typeof(PluginContributionRegistry).GetField("CatalogueSources", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
            sources.Remove(pluginId);
        }
    }

    private sealed class FixtureCatalogueSource(string pluginId, string entitlementId) : IPluginCatalogueContribution
    {
        public PluginCatalogueDescriptor Descriptor { get; } = new()
        {
            Id = pluginId,
            Name = pluginId,
            MigrationId = "initial",
            Applications = ["commerce"],
            EntitlementId = entitlementId
        };
    }
}
