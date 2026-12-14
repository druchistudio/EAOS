using System.Net;
using EAOS.Host.PlatformFoundation;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EAOS.Host.Tests;

public sealed class CatalogueModelStoreTests : IDisposable
{
    private readonly string _database = IntegrationTestDatabases.NewPrefix() + "Models";
    private readonly string _connection;

    public CatalogueModelStoreTests()
    {
        CatalogueDatabase.LoadDedicated(_database);
        _connection = CatalogueDatabase.DedicatedConnection(_database);
    }

    [Fact]
    public void Models_belong_to_their_plugins_and_applications()
    {
        var plugins = CatalogueModelStore.ListPlugins(_connection);
        Assert.Equal(["commerce"], plugins.Single(plugin => plugin.PluginId == "product-catalogue").Applications);
        Assert.Equal(["academy"], plugins.Single(plugin => plugin.PluginId == "academic-structure").Applications);
        Assert.Equal(["academy", "commerce"], plugins.Single(plugin => plugin.PluginId == "accounts").Applications);
        Assert.Equal(["academy", "commerce"], plugins.Single(plugin => plugin.PluginId == "warehouse-management").Applications);

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var plugin in plugins)
        {
            var models = CatalogueModelStore.ListModels(_connection, plugin.PluginId);
            foreach (var model in models)
            {
                Assert.Equal(plugin.PluginId, model.PluginId);
                Assert.StartsWith(plugin.PluginId + ".", model.EntityId);
                Assert.True(seen.Add(model.EntityId));
                Assert.NotEmpty(model.Fields);
            }
        }

        var product = CatalogueModelStore.Open(_connection, "product-catalogue", "product-catalogue.product");
        var sku = product.Fields.Single(field => field.FieldId == "sku");
        Assert.Equal("SKU", sku.DisplayLabel);
        Assert.Equal("text", sku.Component);
        Assert.Equal("Text", sku.DataType);
        Assert.False(string.IsNullOrWhiteSpace(product.Description));
        Assert.False(string.IsNullOrWhiteSpace(plugins.Single(plugin => plugin.PluginId == "product-catalogue").OwnershipNote));
        Assert.DoesNotContain(CatalogueModelStore.ListModels(_connection, "academic-structure"), model => model.EntityId == product.EntityId);
    }

    [Fact]
    public void A_saved_model_is_read_again_from_the_database_without_rebuilding_it()
    {
        var before = CatalogueModelStore.Open(_connection, "product-catalogue", "product-catalogue.product");
        var siblingCount = CatalogueModelStore.ListModels(_connection, "product-catalogue").Count;
        var input = new CatalogueModelInput(
            before.EntityId,
            "Product database check",
            before.Description,
            before.Fields.Select(field => new CatalogueFieldInput(
                field.FieldId,
                field.FieldId == "sku" ? "Stock keeping unit" : field.DisplayLabel,
                field.DataType,
                field.Required,
                field.Precision,
                field.Scale,
                field.ReadOnly)).ToArray());

        var saved = CatalogueModelStore.Save(_connection, "product-catalogue", input);
        Assert.Equal(siblingCount, saved.Count);
        var again = CatalogueModelStore.Open(_connection, "product-catalogue", "product-catalogue.product");
        Assert.Equal("Product database check", again.Name);
        Assert.Equal("Stock keeping unit", again.Fields.Single(field => field.FieldId == "sku").DisplayLabel);
        Assert.Equal(before.Fields.Count, again.Fields.Count);

        var reloaded = CatalogueDatabase.Read(_connection);
        var stored = reloaded.Contributions.Single(item => item.PluginId == "product-catalogue").Entities.Single(item => item.Id == before.EntityId);
        Assert.Equal("Product database check", stored.Name);
        Assert.Equal("Stock keeping unit", stored.Fields.Single(field => field.Id == "sku").Label);
        Assert.Contains(reloaded.Contributions.Single(item => item.PluginId == "product-catalogue").Menus, menu => menu.EntityId == before.EntityId);
    }

    [Fact]
    public void A_new_model_can_be_removed_and_a_foreign_model_id_is_rejected()
    {
        var before = CatalogueModelStore.ListModels(_connection, "product-catalogue").Count;
        Assert.Throws<CatalogueModelException>(() => CatalogueModelStore.Save(_connection, "product-catalogue", new CatalogueModelInput(
            "product",
            "Loose product",
            "",
            [new CatalogueFieldInput("name", "Name", "Text", true, null, null, false)])));
        Assert.Equal(before, CatalogueModelStore.ListModels(_connection, "product-catalogue").Count);

        CatalogueModelStore.Save(_connection, "product-catalogue", new CatalogueModelInput(
            "product-catalogue.shelf-note",
            "Shelf note",
            "A note stored with the catalogue plugin.",
            [new CatalogueFieldInput("note", "Note", "Text", false, null, null, false)]));
        var created = CatalogueModelStore.Open(_connection, "product-catalogue", "product-catalogue.shelf-note");
        Assert.Equal("note", created.Fields.Single().FieldId);

        CatalogueModelStore.Delete(_connection, "product-catalogue", "product-catalogue.shelf-note");
        Assert.Equal(before, CatalogueModelStore.ListModels(_connection, "product-catalogue").Count);
        Assert.Throws<CatalogueModelException>(() => CatalogueModelStore.Delete(_connection, "product-catalogue", "product-catalogue.product"));
        Assert.NotNull(CatalogueModelStore.Open(_connection, "product-catalogue", "product-catalogue.product"));
    }

    [Fact]
    public async Task Catalogue_model_routes_reject_a_request_without_an_smp_administrator()
    {
        await using var factory = new WebApplicationFactory<Program>();
        var client = factory.CreateClient();
        var response = await client.GetAsync("/api/v1/platform/catalogue/plugins");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    public void Dispose() => CatalogueDatabase.DropControlDatabase(_database);
}
