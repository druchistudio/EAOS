using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;

namespace EAOS.Contracts.Tests;

public class MetadataIdentifierTests
{
    [Theory]
    [InlineData("invoice")]
    [InlineData("line-item")]
    [InlineData("a1b")]
    public void Accepts_stable_metadata_identifiers(string value)
    {
        Assert.Equal(value, MetadataDefinitionId.Parse(value).Value);
        Assert.Equal(value, EntityId.Parse(value).Value);
        Assert.Equal(value, FieldId.Parse(value).Value);
        Assert.Equal(value, RelationshipId.Parse(value).Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("Invoice")]
    [InlineData("-invoice")]
    [InlineData("line_item")]
    public void Rejects_invalid_metadata_identifiers(string value)
    {
        Assert.Throws<ArgumentException>(() => MetadataDefinitionId.Parse(value));
        Assert.Throws<ArgumentException>(() => EntityId.Parse(value));
        Assert.Throws<ArgumentException>(() => FieldId.Parse(value));
        Assert.Throws<ArgumentException>(() => RelationshipId.Parse(value));
    }

    [Fact]
    public void Default_identifiers_are_unassigned_and_types_are_distinct()
    {
        Assert.False(default(MetadataDefinitionId).IsAssigned);
        Assert.False(default(EntityId).IsAssigned);
        Assert.False(default(FieldId).IsAssigned);
        Assert.False(default(RelationshipId).IsAssigned);

        var entity = EntityId.Parse("invoice");
        var field = FieldId.Parse("invoice");
        var relationship = RelationshipId.Parse("invoice");
        var definition = MetadataDefinitionId.Parse("invoice");
        Assert.NotEqual(entity.GetType(), field.GetType());
        Assert.NotEqual(field.GetType(), relationship.GetType());
        Assert.NotEqual(relationship.GetType(), definition.GetType());
        Assert.NotEqual(typeof(PluginId), definition.GetType());
        Assert.Equal(entity, EntityId.Parse("invoice"));
        Assert.NotEqual(entity.ToString(), EntityId.Parse("payment").ToString());
    }

    [Fact]
    public void Plugin_namespace_is_the_trusted_plugin_id()
    {
        var catalogue = PluginId.Parse("sample-plugin-alpha");
        var sample-plugin-zeta = PluginId.Parse("sample-plugin-zeta");
        var catalogueNamespace = PluginMetadataNamespace.Derive(catalogue);
        var again = PluginMetadataNamespace.Derive(PluginId.Parse("sample-plugin-alpha"));

        Assert.Equal("sample-plugin-alpha", catalogueNamespace.Value);
        Assert.Equal(MetadataNamespace.Parse("sample-plugin-alpha"), catalogueNamespace);
        Assert.Equal(catalogueNamespace, again);
        Assert.NotEqual(catalogueNamespace, PluginMetadataNamespace.Derive(sample-plugin-zeta));
        Assert.Throws<ArgumentException>(() => PluginMetadataNamespace.Derive(default));
    }
}
