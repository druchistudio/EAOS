using System.Text.Json;
using EAOS.Host.PlatformAuthoring;

namespace EAOS.Host.Tests;

public sealed class PluginEntityStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-plugin-entities-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void Save_and_list_preserve_entities_for_their_plugin()
    {
        var store = new PluginEntityStore(_directory);
        store.Save("catalogue", [Entity("catalogue", "product")]);

        var entity = Assert.Single(store.List("catalogue"));

        Assert.Equal("catalogue", entity.PluginId);
        Assert.Equal("product", entity.EntityId);
    }

    [Fact]
    public void Save_rejects_an_entity_owned_by_another_plugin()
    {
        var store = new PluginEntityStore(_directory);

        Assert.Throws<InvalidDataException>(() =>
            store.Save("catalogue", [Entity("gst", "invoice")]));
    }

    [Fact]
    public void List_rejects_a_document_whose_identity_does_not_match_its_file()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(
            Path.Combine(_directory, "catalogue.json"),
            JsonSerializer.Serialize(new PluginEntityDocument
            {
                PluginId = "gst",
                Entities = [Entity("gst", "invoice")]
            }));

        var store = new PluginEntityStore(_directory);

        Assert.Throws<InvalidDataException>(() => store.List("catalogue"));
    }

    [Fact]
    public void List_rejects_a_document_containing_an_entity_owned_by_another_plugin()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(
            Path.Combine(_directory, "catalogue.json"),
            JsonSerializer.Serialize(new PluginEntityDocument
            {
                PluginId = "catalogue",
                Entities = [Entity("gst", "invoice")]
            }));

        var store = new PluginEntityStore(_directory);

        Assert.Throws<InvalidDataException>(() => store.List("catalogue"));
    }

    [Fact]
    public void Save_rejects_plugin_ids_that_can_escape_the_store_directory()
    {
        var store = new PluginEntityStore(_directory);

        Assert.Throws<ArgumentException>(() => store.Save("../outside", []));
        Assert.Throws<ArgumentException>(() => store.Save("folder/plugin", []));
    }

    private static AuthoringEntityDocument Entity(string pluginId, string entityId) => new()
    {
        DefinitionId = "definition-" + entityId,
        EntityId = entityId,
        PluginId = pluginId,
        Namespace = pluginId,
        SchemaVersion = "1.0.0",
        DefinitionVersion = "1.0.0",
        Fields = []
    };

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}
