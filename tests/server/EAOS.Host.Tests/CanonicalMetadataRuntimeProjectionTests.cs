using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;
using EAOS.Host.PlatformFoundation;
using EAOS.PluginPlatform.Contributions;

namespace EAOS.Host.Tests;

public sealed class CanonicalMetadataRuntimeProjectionTests
{
    [Fact]
    public void Canonical_entity_and_field_metadata_overrides_matching_runtime_field_attributes()
    {
        var plugin = PluginId.Parse("gst");
        var schema = MetadataSchemaVersion.Parse("1.0.0");
        var version = MetadataDefinitionVersion.Parse("1.0.0");
        var definition = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("gst-registration"),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = PluginMetadataNamespace.Derive(plugin),
            OwningPlugin = plugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.Entity,
            Entity = new EntityPayload
            {
                Id = EntityId.Parse("gst-registration"),
                Name = "GST Registration",
                Description = "Canonical description",
                OwningPlugin = plugin,
                SchemaVersion = schema,
                DefinitionVersion = version,
                Fields =
                [
                    new FieldPayload
                    {
                        DeclarationId = MetadataDefinitionId.Parse("gst-registration-field-gstin"),
                        Id = FieldId.Parse("gstin"),
                        DisplayLabel = "GST Identification Number",
                        DataType = MetadataFieldType.Text,
                        Required = true,
                        Nullable = false,
                        ReadOnly = true
                    }
                ]
            }
        };
        var runtime = new RuntimeEntity
        {
            Id = "gst.registration",
            MetadataEntityId = "gst-registration",
            PluginId = "gst",
            Name = "Old name",
            Description = "Old description",
            Fields =
            [
                new RuntimeField { Id = "gstin", Label = "GSTIN", Required = false, ReadOnly = false, Component = "text" },
                new RuntimeField { Id = "stateCode", Label = "State code", Required = false, Component = "text" }
            ]
        };

        var projected = RuntimeMetadataProjector.Apply(runtime, [definition]);

        Assert.Equal("GST Registration", projected.Name);
        Assert.Equal("Canonical description", projected.Description);
        Assert.Equal("GST Identification Number", projected.Fields[0].Label);
        Assert.True(projected.Fields[0].Required);
        Assert.True(projected.Fields[0].ReadOnly);
        Assert.Equal("stateCode", projected.Fields[1].Id);
        Assert.Same(runtime.Fields[1], projected.Fields[1]);
    }


    [Fact]
    public void Canonical_form_and_list_definitions_drive_runtime_sections_and_columns()
    {
        var plugin = PluginId.Parse("gst");
        var schema = MetadataSchemaVersion.Parse("1.0.0");
        var version = MetadataDefinitionVersion.Parse("1.0.0");
        var entityDefinition = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("gst-registration"),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = PluginMetadataNamespace.Derive(plugin),
            OwningPlugin = plugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.Entity,
            Entity = new EntityPayload
            {
                Id = EntityId.Parse("gst-registration"),
                Name = "GST Registration",
                OwningPlugin = plugin,
                SchemaVersion = schema,
                DefinitionVersion = version,
                Fields =
                [
                    new FieldPayload
                    {
                        DeclarationId = MetadataDefinitionId.Parse("gst-registration-field-gstin"),
                        Id = FieldId.Parse("gstin"),
                        DisplayLabel = "GSTIN",
                        DataType = MetadataFieldType.Text,
                        Required = true,
                        Nullable = false
                    }
                ]
            }
        };
        var entityReference = Reference("gst-registration", MetadataCategory.Entity, plugin);
        var fieldReference = Reference("gst-registration-field-gstin", MetadataCategory.Field, plugin);
        var formDefinition = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("gst-registration-form"),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = PluginMetadataNamespace.Derive(plugin),
            OwningPlugin = plugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.Form,
            Form = new FormPayload
            {
                Entity = entityReference,
                Sections =
                [
                    new FormSectionDeclaration
                    {
                        Id = "registration",
                        Label = "Registration",
                        Order = 0,
                        Fields = [fieldReference],
                        ActionIds = []
                    }
                ]
            }
        };
        var listDefinition = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("gst-registration-list"),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = PluginMetadataNamespace.Derive(plugin),
            OwningPlugin = plugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.ListTable,
            ListTable = new ListTablePayload
            {
                Entity = entityReference,
                Columns = [new ListColumnDeclaration { Field = fieldReference, Order = 0, Sortable = true }],
                AvailableColumns = [fieldReference],
                DefaultSortField = fieldReference,
                DefaultDirection = "desc",
                PrimaryField = fieldReference,
                PageSize = 50,
                Search = true,
                Filter = true
            }
        };
        var runtime = new RuntimeEntity
        {
            Id = "gst.registration",
            MetadataEntityId = "gst-registration",
            PluginId = "gst",
            Fields = [new RuntimeField { Id = "legacy", Label = "Legacy", Component = "text" }]
        };

        var canonicalOnly = RuntimeMetadataProjector.CreateCanonicalEntities(
            [entityDefinition, formDefinition, listDefinition],
            new HashSet<string>(["gst"], StringComparer.Ordinal),
            [],
            [ (PluginId: "gst", Permission: new PluginPermissionDescriptor("gst.read", "Read GST registrations", "gst", "read")) ],
            _ => true);
        var registered = Assert.Single(canonicalOnly);
        Assert.Equal(new[] { "gstin" }, registered.List.Columns);
        Assert.Equal(new[] { "gstin" }, Assert.Single(registered.Sections).FieldIds);

        var projected = RuntimeMetadataProjector.Apply(runtime, [entityDefinition, formDefinition, listDefinition]);

        Assert.Equal(new[] { "gstin", "legacy" }, projected.Fields.Select(item => item.Id));
        Assert.Equal(new[] { "gstin" }, Assert.Single(projected.Sections).FieldIds);
        Assert.Equal(new[] { "gstin" }, projected.List.Columns);
        Assert.Equal("gstin", projected.List.DefaultSort);
        Assert.Equal("desc", projected.List.DefaultDirection);
        Assert.Equal(50, projected.List.PageSize);
    }

    [Fact]
    public void Explicit_metadata_entity_binding_supports_distinct_runtime_and_canonical_entity_ids()
    {
        var plugin = PluginId.Parse("gst");
        var schema = MetadataSchemaVersion.Parse("1.0.0");
        var version = MetadataDefinitionVersion.Parse("1.0.0");
        var definition = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("gst-registration"),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = PluginMetadataNamespace.Derive(plugin),
            OwningPlugin = plugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.Entity,
            Entity = new EntityPayload
            {
                Id = EntityId.Parse("gst-registration"),
                Name = "GST Registration",
                OwningPlugin = plugin,
                SchemaVersion = schema,
                DefinitionVersion = version,
                Fields =
                [
                    new FieldPayload
                    {
                        DeclarationId = MetadataDefinitionId.Parse("gst-registration-field-gstin"),
                        Id = FieldId.Parse("gstin"),
                        DisplayLabel = "GST Identification Number",
                        DataType = MetadataFieldType.Text,
                        Required = true,
                        Nullable = false
                    }
                ]
            }
        };
        var runtime = new RuntimeEntity
        {
            Id = "gst.registration",
            MetadataEntityId = "gst-registration",
            PluginId = "gst",
            Name = "Runtime name"
        };

        var projected = RuntimeMetadataProjector.Apply(runtime, [definition]);

        Assert.Equal("gst.registration", projected.Id);
        Assert.Equal("GST Registration", projected.Name);
        Assert.Contains(projected.Fields, item => item.Id == "gstin" && item.Required);
    }

    [Fact]
    public void Canonical_entity_registers_without_duplicate_runtime_declaration_when_plugin_handler_and_permissions_exist()
    {
        var plugin = PluginId.Parse("sample");
        var schema = MetadataSchemaVersion.Parse("1.0.0");
        var version = MetadataDefinitionVersion.Parse("1.0.0");
        var definition = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("sample-customer"),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = PluginMetadataNamespace.Derive(plugin),
            OwningPlugin = plugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.Entity,
            Entity = new EntityPayload
            {
                Id = EntityId.Parse("sample-customer"),
                Name = "Customer",
                OwningPlugin = plugin,
                SchemaVersion = schema,
                DefinitionVersion = version,
                Fields =
                [
                    new FieldPayload
                    {
                        DeclarationId = MetadataDefinitionId.Parse("sample-customer-field-code"),
                        Id = FieldId.Parse("code"),
                        DisplayLabel = "Code",
                        DataType = MetadataFieldType.Text,
                        Required = true,
                        Nullable = false
                    },
                    new FieldPayload
                    {
                        DeclarationId = MetadataDefinitionId.Parse("sample-customer-field-name"),
                        Id = FieldId.Parse("name"),
                        DisplayLabel = "Customer Name",
                        DataType = MetadataFieldType.Text,
                        Required = true,
                        Nullable = false
                    }
                ]
            }
        };
        var permissionDescriptors = new[]
        {
            (PluginId: "sample", Permission: new PluginPermissionDescriptor("sample.read", "Read customers", "sample", "read")),
            (PluginId: "sample", Permission: new PluginPermissionDescriptor("sample.create", "Create customers", "sample", "create")),
            (PluginId: "sample", Permission: new PluginPermissionDescriptor("sample.update", "Update customers", "sample", "update"))
        };

        var entities = RuntimeMetadataProjector.CreateCanonicalEntities(
            [definition],
            new HashSet<string>(["sample"], StringComparer.Ordinal),
            [],
            permissionDescriptors,
            entityId => entityId == "sample-customer");

        var entity = Assert.Single(entities);
        Assert.Equal("sample-customer", entity.Id);
        Assert.Equal("sample-customer", Assert.Single(entity.RouteKeys));
        Assert.Equal("sample.read", entity.Permission);
        Assert.Equal("sample.create", entity.CreatePermission);
        Assert.Equal("sample.update", entity.UpdatePermission);
        Assert.Equal(new[] { "code", "name" }, entity.List.Columns);
        Assert.Single(entity.Sections);
        Assert.Equal(new[] { "code", "name" }, entity.Sections[0].FieldIds);

        var foreignPermissions = RuntimeMetadataProjector.CreateCanonicalEntities(
            [definition],
            new HashSet<string>(["sample"], StringComparer.Ordinal),
            [],
            [("attacker", new PluginPermissionDescriptor("attacker.sample.read", "Foreign permission", "sample", "read"))],
            _ => true);
        Assert.Empty(foreignPermissions);
    }

    [Fact]
    public void Canonical_entity_is_not_registered_without_an_executable_plugin_handler()
    {
        var plugin = PluginId.Parse("sample");
        var schema = MetadataSchemaVersion.Parse("1.0.0");
        var version = MetadataDefinitionVersion.Parse("1.0.0");
        var definition = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("sample-customer"),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = PluginMetadataNamespace.Derive(plugin),
            OwningPlugin = plugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.Entity,
            Entity = new EntityPayload
            {
                Id = EntityId.Parse("sample-customer"),
                Name = "Customer",
                OwningPlugin = plugin,
                SchemaVersion = schema,
                DefinitionVersion = version
            }
        };
        var permissionDescriptors = new[]
        {
            (PluginId: "sample", Permission: new PluginPermissionDescriptor("sample.read", "Read customers", "sample", "read"))
        };

        var entities = RuntimeMetadataProjector.CreateCanonicalEntities(
            [definition],
            new HashSet<string>(["sample"], StringComparer.Ordinal),
            [],
            permissionDescriptors,
            _ => false);

        Assert.Empty(entities);
    }

    [Fact]
    public void Canonical_relationships_are_exposed_on_their_source_runtime_entity()
    {
        var plugin = PluginId.Parse("sample");
        var schema = MetadataSchemaVersion.Parse("1.0.0");
        var version = MetadataDefinitionVersion.Parse("1.0.0");
        var ns = PluginMetadataNamespace.Derive(plugin);
        var sourceFieldDeclaration = MetadataDefinitionId.Parse("sample-order-field-customer");
        var targetFieldDeclaration = MetadataDefinitionId.Parse("sample-customer-field-code");
        var source = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("sample-order"),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = ns,
            OwningPlugin = plugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.Entity,
            Entity = new EntityPayload
            {
                Id = EntityId.Parse("sample-order"),
                Name = "Order",
                OwningPlugin = plugin,
                SchemaVersion = schema,
                DefinitionVersion = version,
                Fields =
                [
                    new FieldPayload
                    {
                        DeclarationId = sourceFieldDeclaration,
                        Id = FieldId.Parse("customer-id"),
                        DataType = MetadataFieldType.Identifier
                    }
                ]
            }
        };
        var target = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("sample-customer"),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = ns,
            OwningPlugin = plugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.Entity,
            Entity = new EntityPayload
            {
                Id = EntityId.Parse("sample-customer"),
                Name = "Customer",
                OwningPlugin = plugin,
                SchemaVersion = schema,
                DefinitionVersion = version,
                Fields =
                [
                    new FieldPayload
                    {
                        DeclarationId = targetFieldDeclaration,
                        Id = FieldId.Parse("code"),
                        DataType = MetadataFieldType.Text
                    }
                ]
            }
        };
        var relationship = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("sample-order-customer"),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = ns,
            OwningPlugin = plugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.Relationship,
            Relationship = new RelationshipPayload
            {
                DeclarationId = MetadataDefinitionId.Parse("sample-order-customer"),
                Id = RelationshipId.Parse("customer"),
                SourceEntity = Reference("sample-order", MetadataCategory.Entity, plugin),
                SourceField = Reference(sourceFieldDeclaration.Value, MetadataCategory.Field, plugin),
                TargetEntity = Reference("sample-customer", MetadataCategory.Entity, plugin),
                TargetField = Reference(targetFieldDeclaration.Value, MetadataCategory.Field, plugin),
                Cardinality = RelationshipCardinality.ManyToOne,
                Ownership = RelationshipOwnership.SourceOwnsTarget,
                ParentChild = false,
                OnDelete = RelationshipReferentialAction.Restrict,
                OnUpdate = RelationshipReferentialAction.NoAction,
                LookupEligible = true,
                ProjectionEligible = true
            }
        };
        var permissions = new[] { (PluginId: "sample", Permission: new PluginPermissionDescriptor("sample.read", "Read", "sample", "read")) };

        var entities = RuntimeMetadataProjector.CreateCanonicalEntities(
            [source, target, relationship],
            new HashSet<string>(["sample"], StringComparer.Ordinal),
            [],
            permissions,
            _ => true);

        var sourceEntity = Assert.Single(entities.Where(item => item.Id == "sample-order"));
        var projectedRelationship = Assert.Single(sourceEntity.Relationships);
        Assert.Equal("customer", projectedRelationship.Id);
        Assert.Equal("customer-id", projectedRelationship.SourceFieldId);
        Assert.Equal("sample-customer", projectedRelationship.TargetMetadataEntityId);
        Assert.Equal("code", projectedRelationship.TargetFieldId);
        Assert.Equal(nameof(RelationshipCardinality.ManyToOne), projectedRelationship.Cardinality);
        Assert.Equal(nameof(RelationshipReferentialAction.Restrict), projectedRelationship.OnDelete);
        Assert.True(projectedRelationship.LookupEligible);
        Assert.True(projectedRelationship.ProjectionEligible);
    }


    private static MetadataReference Reference(string id, MetadataCategory category, PluginId plugin) => new()
    {
        DeclarationId = MetadataDefinitionId.Parse(id),
        ExpectedCategory = category,
        Owner = DefinitionOwner.ForPlugin(plugin),
        Namespace = PluginMetadataNamespace.Derive(plugin),
        RequiresPayload = true
    };

    [Fact]
    public void Canonical_metadata_for_another_plugin_does_not_overlay_runtime_entity()
    {
        var runtime = new RuntimeEntity { Id = "gst.registration", MetadataEntityId = "gst-registration", PluginId = "gst", Name = "Original" };
        var otherPlugin = PluginId.Parse("academy");
        var schema = MetadataSchemaVersion.Parse("1.0.0");
        var version = MetadataDefinitionVersion.Parse("1.0.0");
        var definition = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("registration"),
            Owner = DefinitionOwner.ForPlugin(otherPlugin),
            Scope = MetadataScope.PluginBase,
            Namespace = PluginMetadataNamespace.Derive(otherPlugin),
            OwningPlugin = otherPlugin,
            SchemaVersion = schema,
            DefinitionVersion = version,
            Category = MetadataCategory.Entity,
            Entity = new EntityPayload
            {
                Id = EntityId.Parse("gst-registration"),
                Name = "Must not apply",
                OwningPlugin = otherPlugin,
                SchemaVersion = schema,
                DefinitionVersion = version
            }
        };

        var projected = RuntimeMetadataProjector.Apply(runtime, [definition]);

        Assert.Same(runtime, projected);
        Assert.Equal("Original", projected.Name);
    }
}
