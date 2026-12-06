using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;

namespace EAOS.Contracts.Tests;

public class MetadataRelationshipTests
{
    [Fact]
    public void Accepts_parent_child_and_rejects_contradictions_and_set_null()
    {
        var valid = SetWithRelationship(parentChild: true, nullable: true, onDelete: RelationshipReferentialAction.Cascade);
        Assert.True(MetadataSchemaValidator.Validate(valid).IsValid);

        var contradiction = SetWithRelationship(parentChild: true, ownership: RelationshipOwnership.None, cardinality: RelationshipCardinality.OneToOne);
        Assert.Contains(MetadataSchemaValidator.Validate(contradiction).Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidRelationship);

        var setNull = SetWithRelationship(parentChild: false, nullable: false, onDelete: RelationshipReferentialAction.SetNull);
        Assert.Contains(MetadataSchemaValidator.Validate(setNull).Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidRelationship);
    }

    [Fact]
    public void Rejects_a_deferred_endpoint_and_a_cross_plugin_target()
    {
        var lookup = new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse("target-entity"),
            Owner = DefinitionOwner.ForPlugin(MetadataSamples.Plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = MetadataSamples.Namespace,
            OwningPlugin = MetadataSamples.Plugin,
            SchemaVersion = MetadataSamples.Schema,
            DefinitionVersion = MetadataSamples.DefinitionVersion,
            Category = MetadataCategory.Lookup,
        };
        var relationship = Relationship();
        var entity = MetadataSamples.Invoice();
        entity.Relationships = [relationship];
        var deferred = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", entity), lookup));
        Assert.Contains(deferred.Diagnostics, item => item.Code == MetadataDiagnosticCode.MissingMember);

        var foreign = MetadataSamples.Reference("target-entity", MetadataCategory.Entity, MetadataSamples.OtherPlugin, MetadataSamples.OtherNamespace, payload: true);
        relationship.TargetEntity = foreign;
        var cross = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(
            MetadataSamples.EntityRecord("invoice-definition", entity),
            Target("target-entity", MetadataSamples.OtherPlugin)));
        Assert.Contains(cross.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidReference);
    }

    [Fact]
    public void Duplicate_relationship_identifiers_are_scoped_to_the_owning_entity()
    {
        var entity = MetadataSamples.Invoice();
        entity.Relationships = [Relationship(), Relationship(declaration: "line-again")];
        var duplicate = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", entity), Target("target-entity")));
        Assert.Contains(duplicate.Diagnostics, item => item.Code == MetadataDiagnosticCode.DuplicateRelationship);

        var other = MetadataSamples.Invoice(MetadataSamples.AmountField(declaration: "payment-amount"));
        other.Id = EntityId.Parse("payment");
        other.Relationships = [Relationship(id: "lines", declaration: "payment-lines")];
        var distinct = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(
            MetadataSamples.EntityRecord("invoice-definition", WithOneRelationship()),
            MetadataSamples.EntityRecord("payment-definition", other),
            Target("target-entity")));
        Assert.DoesNotContain(distinct.Diagnostics, item => item.Code == MetadataDiagnosticCode.DuplicateRelationship);
    }

    [Fact]
    public void Calculated_read_only_and_financial_float_are_invalid_combinations()
    {
        var field = MetadataSamples.AmountField();
        field.ReadOnly = true;
        var calculated = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice(field))));
        Assert.Contains(calculated.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidCombination);

        field.ReadOnly = false;
        field.Financial = true;
        field.DataType = MetadataFieldType.Float;
        field.Numeric = NumericFieldDeclaration.Create(MetadataFieldType.Float);
        var financial = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice(field))));
        Assert.Contains(financial.Diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidCombination);
    }

    private static MetadataDefinitionSet SetWithRelationship(
        bool parentChild,
        bool nullable = true,
        RelationshipOwnership ownership = RelationshipOwnership.SourceOwnsTarget,
        RelationshipCardinality cardinality = RelationshipCardinality.OneToMany,
        RelationshipReferentialAction onDelete = RelationshipReferentialAction.Restrict) 
    {
        var field = MetadataSamples.AmountField();
        field.Nullable = nullable;
        var entity = MetadataSamples.Invoice(field);
        entity.Relationships = [Relationship(parentChild, ownership, cardinality, onDelete)];
        return MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", entity), Target("target-entity"));
    }

    private static EntityPayload WithOneRelationship()
    {
        var entity = MetadataSamples.Invoice();
        entity.Relationships = [Relationship()];
        return entity;
    }

    private static RelationshipPayload Relationship(
        bool parentChild = true,
        RelationshipOwnership ownership = RelationshipOwnership.SourceOwnsTarget,
        RelationshipCardinality cardinality = RelationshipCardinality.OneToMany,
        RelationshipReferentialAction onDelete = RelationshipReferentialAction.Restrict,
        string id = "lines",
        string declaration = "line-relationship") => new()
    {
        DeclarationId = MetadataDefinitionId.Parse(declaration),
        Id = RelationshipId.Parse(id),
        SourceEntity = MetadataSamples.Reference("invoice-definition", MetadataCategory.Entity, payload: true),
        SourceField = MetadataSamples.Reference("amount-field", MetadataCategory.Field, payload: true),
        TargetEntity = MetadataSamples.Reference("target-entity", MetadataCategory.Entity, payload: true),
        TargetField = MetadataSamples.Reference("target-field", MetadataCategory.Field, payload: true),
        Cardinality = cardinality,
        Ownership = ownership,
        ParentChild = parentChild,
        OnDelete = onDelete,
        OnUpdate = RelationshipReferentialAction.NoAction,
        LookupEligible = true,
        ProjectionEligible = true,
    };

    private static MetadataDefinitionRecord Target(string id, PluginId? plugin = null)
    {
        var owner = plugin ?? MetadataSamples.Plugin;
        var field = MetadataSamples.AmountField("target", "target-field");
        var entity = MetadataSamples.Invoice(field);
        entity.Id = EntityId.Parse("target");
        entity.OwningPlugin = owner;
        return MetadataSamples.EntityRecord(id, entity, PluginMetadataNamespace.Derive(owner), owner);
    }
}
