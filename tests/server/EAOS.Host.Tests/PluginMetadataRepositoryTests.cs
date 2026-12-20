using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;
using EAOS.Metadata;

namespace EAOS.Host.Tests;

public sealed class PluginMetadataRepositoryTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-metadata-repository-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void Repository_round_trips_canonical_metadata_definition_records()
    {
        var repository = new FilePluginMetadataRepository(_directory);
        var definition = Definition("catalogue", "product");

        repository.Save("catalogue", [definition]);

        var saved = Assert.Single(repository.List("catalogue"));
        Assert.Equal("definition-product", saved.Id.Value);
        Assert.Equal("plugin:catalogue", saved.Owner.Identity);
        Assert.Equal("catalogue", saved.Namespace.Value);
        Assert.Equal("product", saved.Entity!.Id.Value);
        Assert.Equal("1.0.0", saved.SchemaVersion.ToString());
        Assert.Equal("1.0.0", saved.DefinitionVersion.ToString());
    }

    [Fact]
    public void Empty_canonical_document_is_still_authoritative_after_the_last_definition_is_deleted()
    {
        var repository = new FilePluginMetadataRepository(_directory);
        repository.Save("catalogue", []);

        Assert.True(repository.Exists("catalogue"));
        Assert.Empty(repository.List("catalogue"));
    }

    [Fact]
    public void Repository_notifies_runtime_consumers_after_a_canonical_write()
    {
        var repository = new FilePluginMetadataRepository(_directory);
        var changes = 0;
        repository.Changed += () => changes++;

        repository.Save("catalogue", [Definition("catalogue", "product")]);

        Assert.Equal(1, changes);
    }

    [Fact]
    public void Repository_rejects_a_definition_owned_by_another_plugin()
    {
        var repository = new FilePluginMetadataRepository(_directory);
        Assert.Throws<InvalidDataException>(() => repository.Save("catalogue", [Definition("gst", "invoice")]));
    }

    [Fact]
    public void Repository_rejects_a_category_without_its_matching_payload()
    {
        var repository = new FilePluginMetadataRepository(_directory);
        var definition = Definition("catalogue", "product");
        definition.Category = MetadataCategory.Form;
        definition.Entity = null;

        Assert.Throws<InvalidDataException>(() => repository.Save("catalogue", [definition]));
    }

    [Fact]
    public void Repository_rejects_a_definition_with_a_non_derived_namespace()
    {
        var repository = new FilePluginMetadataRepository(_directory);
        var definition = Definition("catalogue", "product");
        definition.Namespace = MetadataNamespace.Parse("other");
        Assert.Throws<InvalidDataException>(() => repository.Save("catalogue", [definition]));
    }

    [Fact]
    public void Repository_rejects_a_file_claiming_another_plugin_identity()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(
            Path.Combine(_directory, "catalogue.json"),
            "{\"documentKind\":\"eaos.metadata.plugin-definitions\",\"documentSchema\":1,\"pluginId\":\"gst\",\"definitions\":[]}");
        var repository = new FilePluginMetadataRepository(_directory);
        Assert.Throws<InvalidDataException>(() => repository.List("catalogue"));
    }

    private static MetadataDefinitionRecord Definition(string pluginId, string entityId)
    {
        var plugin = PluginId.Parse(pluginId);
        var schema = MetadataSchemaVersion.Parse("1.0.0");
        var version = MetadataDefinitionVersion.Parse("1.0.0");
        return new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("definition-" + entityId),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = PluginMetadataNamespace.Derive(plugin),
            OwningPlugin = plugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.Entity,
            Entity = new EntityPayload
            {
                Id = EntityId.Parse(entityId),
                OwningPlugin = plugin,
                SchemaVersion = schema,
                DefinitionVersion = version,
                Fields = []
            }
        };
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}
