namespace EAOS.Contracts.Metadata;

/// <summary>Closed relationship cardinality. Zero is not a member.</summary>
public enum RelationshipCardinality
{
    OneToOne = 1,
    OneToMany = 2,
    ManyToOne = 3,
    ManyToMany = 4,
}

/// <summary>Closed relationship ownership. Zero is not a member.</summary>
public enum RelationshipOwnership
{
    SourceOwnsTarget = 1,
    TargetOwnsSource = 2,
    None = 3,
}

/// <summary>Closed delete and update action. These declarations are not executed.</summary>
public enum RelationshipReferentialAction
{
    Restrict = 1,
    Cascade = 2,
    SetNull = 3,
    NoAction = 4,
}

/// <summary>
/// Relationship payload. Lookup and projection eligibility do not create those payloads.
/// Parent/child is valid only for non-None ownership with OneToMany or ManyToOne.
/// </summary>
public sealed class RelationshipPayload
{
    public MetadataDefinitionId DeclarationId { get; set; }

    public RelationshipId Id { get; set; }

    public MetadataReference? SourceEntity { get; set; }

    public MetadataReference? SourceField { get; set; }

    public MetadataReference? TargetEntity { get; set; }

    public MetadataReference? TargetField { get; set; }

    public RelationshipCardinality Cardinality { get; set; }

    public RelationshipOwnership Ownership { get; set; }

    public bool ParentChild { get; set; }

    public RelationshipReferentialAction OnDelete { get; set; }

    public RelationshipReferentialAction OnUpdate { get; set; }

    public bool LookupEligible { get; set; }

    public bool ProjectionEligible { get; set; }
}
