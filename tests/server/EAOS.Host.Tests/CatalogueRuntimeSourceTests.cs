using EAOS.Host.PlatformFoundation;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.Tests;

public sealed class CatalogueRuntimeSourceTests : IDisposable
{
    private readonly string _database = IntegrationTestDatabases.NewPrefix() + "Catalogue";

    [Fact]
    public void A_database_change_to_plan_composition_and_metadata_changes_the_loaded_catalogue()
    {
        var before = CatalogueDatabase.LoadDedicated(_database);
        Assert.Contains("credit-collections", before.PlanPlugins["commerce-gold"]);
        var credit = before.Plugins.Single(plugin => plugin.Id == "credit-collections");
        Assert.True(PlatformCatalogue.IncludedByLevel(credit, "commerce", 2));
        var note = before.Contributions.Single(contribution => contribution.PluginId == "product-catalogue").OwnershipNote;
        Assert.False(string.IsNullOrWhiteSpace(note));

        CatalogueDatabase.ExecuteDedicated(
            _database,
            "DELETE FROM [control].[PlatformPlanPlugin] WHERE PlanId = N'commerce-gold' AND PluginId = N'credit-collections'");
        CatalogueDatabase.ExecuteDedicated(
            _database,
            "UPDATE [control].[PluginMetadata] SET Document = REPLACE(Document, @note, @replacement) WHERE PluginId = N'product-catalogue'",
            new SqlParameter("@note", note),
            new SqlParameter("@replacement", "Database owned catalogue note"));

        var after = CatalogueDatabase.LoadDedicated(_database);
        Assert.DoesNotContain("credit-collections", after.PlanPlugins["commerce-gold"]);
        Assert.Contains("sales", after.PlanPlugins["commerce-gold"]);
        Assert.Equal("Database owned catalogue note", after.Contributions.Single(contribution => contribution.PluginId == "product-catalogue").OwnershipNote);
        Assert.True(PlatformCatalogue.IsIncluded(PlatformCatalogue.FindPlugin("credit-collections")!, "commerce", 2));
        Assert.NotEqual("Database owned catalogue note", RuntimeMetadataCatalogue.Contributions.Single(contribution => contribution.PluginId == "product-catalogue").OwnershipNote);
    }

    public void Dispose() => CatalogueDatabase.DropControlDatabase(_database);
}
