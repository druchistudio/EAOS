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
    public void Repository_round_trips_form_and_list_payload_references()
    {
        var repository = new FilePluginMetadataRepository(_directory);
        var entity = Definition("catalogue", "product");
        entity.Entity!.Fields =
        [
            new FieldPayload
            {
                DeclarationId = MetadataDefinitionId.Parse("product-field-name"),
                Id = FieldId.Parse("name"),
                DisplayLabel = "Name",
                DataType = MetadataFieldType.Text,
                Required = true,
                Nullable = false
            }
        ];
        var entityReference = Reference("definition-product", MetadataCategory.Entity);
        var fieldReference = Reference("product-field-name", MetadataCategory.Field);
        var form = DefinitionRecord("catalogue", "product-form", MetadataCategory.Form);
        form.Form = new FormPayload
        {
            Entity = entityReference,
            Sections = [new FormSectionDeclaration { Id = "general", Label = "General", Fields = [fieldReference] }]
        };
        var list = DefinitionRecord("catalogue", "product-list", MetadataCategory.ListTable);
        list.ListTable = new ListTablePayload
        {
            Entity = entityReference,
            Columns = [new ListColumnDeclaration { Field = fieldReference, Order = 0, Sortable = true }],
            DefaultSortField = fieldReference
        };

        repository.Save("catalogue", [entity, form, list]);

        var savedForm = Assert.Single(repository.List("catalogue").Where(item => item.Category == MetadataCategory.Form));
        var savedList = Assert.Single(repository.List("catalogue").Where(item => item.Category == MetadataCategory.ListTable));
        Assert.Equal("product-field-name", savedForm.Form!.Sections![0].Fields![0].DeclarationId.Value);
        Assert.Equal("product-field-name", savedList.ListTable!.Columns![0].Field!.DeclarationId.Value);
    }

    [Fact]
    public void Repository_round_trips_relationship_payload_entity_and_field_references()
    {
        var repository = new FilePluginMetadataRepository(_directory);
        var source = Definition("catalogue", "product");
        source.Entity!.Fields =
        [
            new FieldPayload
            {
                DeclarationId = MetadataDefinitionId.Parse("product-field-name"),
                Id = FieldId.Parse("name"),
                DisplayLabel = "Name",
                DataType = MetadataFieldType.Text
            }
        ];
        var target = Definition("catalogue", "category");
        target.Entity!.Fields =
        [
            new FieldPayload
            {
                DeclarationId = MetadataDefinitionId.Parse("category-field-code"),
                Id = FieldId.Parse("code"),
                DisplayLabel = "Code",
                DataType = MetadataFieldType.Text
            }
        ];
        var relationship = DefinitionRecord("catalogue", "product-category-link", MetadataCategory.Relationship);
        relationship.Relationship = new RelationshipPayload
        {
            DeclarationId = MetadataDefinitionId.Parse("product-category-link"),
            Id = RelationshipId.Parse("product-category"),
            SourceEntity = Reference("definition-product", MetadataCategory.Entity),
            SourceField = Reference("product-field-name", MetadataCategory.Field),
            TargetEntity = Reference("definition-category", MetadataCategory.Entity),
            TargetField = Reference("category-field-code", MetadataCategory.Field),
            Cardinality = RelationshipCardinality.OneToMany,
            Ownership = RelationshipOwnership.SourceOwnsTarget,
            ParentChild = true,
            OnDelete = RelationshipReferentialAction.Restrict,
            OnUpdate = RelationshipReferentialAction.Cascade
        };

        repository.Save("catalogue", [source, target, relationship]);

        var saved = Assert.Single(repository.List("catalogue").Where(item => item.Category == MetadataCategory.Relationship));
        Assert.Equal("definition-product", saved.Relationship!.SourceEntity!.DeclarationId.Value);
        Assert.Equal("definition-category", saved.Relationship.TargetEntity!.DeclarationId.Value);
        Assert.Equal("product-field-name", saved.Relationship.SourceField!.DeclarationId.Value);
        Assert.Equal("category-field-code", saved.Relationship.TargetField!.DeclarationId.Value);
    }

    [Fact]
    public void Repository_rejects_relationship_field_references_from_the_wrong_entity()
    {
        var repository = new FilePluginMetadataRepository(_directory);
        var source = Definition("catalogue", "product");
        source.Entity!.Fields =
        [
            new FieldPayload
            {
                DeclarationId = MetadataDefinitionId.Parse("product-field-name"),
                Id = FieldId.Parse("name"),
                DisplayLabel = "Name",
                DataType = MetadataFieldType.Text
            }
        ];
        var target = Definition("catalogue", "category");
        target.Entity!.Fields =
        [
            new FieldPayload
            {
                DeclarationId = MetadataDefinitionId.Parse("category-field-code"),
                Id = FieldId.Parse("code"),
                DisplayLabel = "Code",
                DataType = MetadataFieldType.Text
            }
        ];
        var relationship = DefinitionRecord("catalogue", "product-category-link", MetadataCategory.Relationship);
        relationship.Relationship = new RelationshipPayload
        {
            DeclarationId = MetadataDefinitionId.Parse("product-category-link"),
            Id = RelationshipId.Parse("product-category"),
            SourceEntity = Reference("definition-product", MetadataCategory.Entity),
            SourceField = Reference("category-field-code", MetadataCategory.Field),
            TargetEntity = Reference("definition-category", MetadataCategory.Entity),
            TargetField = Reference("category-field-code", MetadataCategory.Field),
            Cardinality = RelationshipCardinality.OneToMany,
            Ownership = RelationshipOwnership.SourceOwnsTarget,
            ParentChild = true,
            OnDelete = RelationshipReferentialAction.Restrict,
            OnUpdate = RelationshipReferentialAction.Cascade
        };

        Assert.Throws<InvalidDataException>(() => repository.Save("catalogue", [source, target, relationship]));
    }

    private static MetadataReference Reference(string id, MetadataCategory category) => new()
    {
        DeclarationId = MetadataDefinitionId.Parse(id),
        ExpectedCategory = category,
        Owner = DefinitionOwner.ForPlugin(PluginId.Parse("catalogue")),
        Namespace = PluginMetadataNamespace.Derive(PluginId.Parse("catalogue")),
        RequiresPayload = true
    };

    private static MetadataDefinitionRecord DefinitionRecord(string pluginId, string id, MetadataCategory category)
    {
        var plugin = PluginId.Parse(pluginId);
        return new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse(id),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = PluginMetadataNamespace.Derive(plugin),
            OwningPlugin = plugin,
            SchemaVersion = MetadataSchemaVersion.Parse("1.0.0"),
            DefinitionVersion = MetadataDefinitionVersion.Parse("1.0.0"),
            Category = category
        };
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
