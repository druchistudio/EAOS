namespace EAOS.Plugins.GST;

public sealed record GstValueFacts
{
    public decimal UnitValue { get; init; }

    public decimal LineValue { get; init; }

    public decimal DocumentValue { get; init; }

    public decimal Quantity { get; init; }

    public decimal Discount { get; init; }

    public decimal ChargeAllocated { get; init; }
}

public sealed record GstTimeOfSupplyEvidenceInput
{
    public GstEvidenceKind Kind { get; init; }

    public DateOnly OccurredOn { get; init; }

    public string? Reference { get; init; }
}

public sealed record GstTaxDeterminationRequest
{
    public required string TenantId { get; init; }

    public string? ApplicationId { get; init; }

    public string? ApplicationInstanceId { get; init; }

    public required string GstRegistrationId { get; init; }

    public required string SupplierStateCode { get; init; }

    public required string SourceDocumentType { get; init; }

    public required string SourceDocumentId { get; init; }

    public long SourceDocumentVersion { get; init; }

    public DateOnly TransactionDate { get; init; }

    public required string CurrencyCode { get; init; }

    public string? HsnSacCode { get; init; }

    public GstSupplyCategory SupplyCategory { get; init; }

    public string? PlaceOfSupplyStateCode { get; init; }

    public GstRecipientType RecipientType { get; init; }

    public bool? ReverseChargeIndicated { get; init; }

    public bool InternallyConsumed { get; init; }

    public bool SeparatelySupplied { get; init; }

    public string? AccountingNatureLabel { get; init; }

    public GstValueFacts Values { get; init; } = new();

    public IReadOnlyDictionary<string, string> Attributes { get; init; } = new Dictionary<string, string>();

    public IReadOnlyList<GstTimeOfSupplyEvidenceInput> TimeOfSupplyEvidence { get; init; } = [];
}

public sealed record GstTaxDeterminationResult : GstRecord
{
    public string? GstRegistrationId { get; init; }

    public string? SourceDocumentType { get; init; }

    public string? SourceDocumentId { get; init; }

    public long SourceDocumentVersion { get; init; }

    public required string Outcome { get; init; }

    public string? RuleId { get; init; }

    public int? RuleSetVersion { get; init; }

    public string? TaxTreatment { get; init; }

    public required string Explanation { get; init; }

    public required string CorrelationId { get; init; }

    public string? SourceReference { get; init; }

    public string? HsnSacCode { get; init; }

    public string? SupplyScope { get; init; }

    public DateOnly? EffectiveDate { get; init; }

    public decimal? QualifyingValue { get; init; }

    public IReadOnlyList<string> Trace { get; init; } = [];

    public IReadOnlyList<string> MissingFacts { get; init; } = [];

    public IReadOnlyList<GstTaxRateComponent> Components { get; init; } = [];

    public GstDeterminationOutcome OutcomeKind => Enum.Parse<GstDeterminationOutcome>(Outcome);
}

public sealed record GstComponentAmount
{
    public required string ComponentType { get; init; }

    public decimal RatePercent { get; init; }

    public decimal Amount { get; init; }
}

public sealed record GstTaxLineSnapshot : GstRecord
{
    public required string DocumentSnapshotId { get; init; }

    public required string SourceLineId { get; init; }

    public string? HsnSacCode { get; init; }

    public decimal TaxableValue { get; init; }

    public decimal GrossAmount { get; init; }

    public decimal TaxAmount { get; init; }

    public IReadOnlyList<GstComponentAmount> Components { get; init; } = [];
}

public sealed record GstTaxDocumentSnapshot : GstRecord
{
    public string? GstRegistrationId { get; init; }

    public string? ComplianceDocumentId { get; init; }

    public required string SourceDocumentType { get; init; }

    public required string SourceDocumentId { get; init; }

    public long SourceDocumentVersion { get; init; }

    public string? RuleId { get; init; }

    public int? RuleSetVersion { get; init; }

    public string? SourceReference { get; init; }

    public string? HsnSacCode { get; init; }

    public decimal TaxableValue { get; init; }

    public decimal GrossAmount { get; init; }

    public decimal RoundingDelta { get; init; }

    public required string EngineVersion { get; init; }

    public required string CurrencyCode { get; init; }

    public required string DeterminationOutcome { get; init; }

    public bool IsReverseCharge { get; init; }

    public IReadOnlyList<GstTaxLineSnapshot> Lines { get; init; } = [];

    public IReadOnlyList<GstComponentAmount> Components { get; init; } = [];
}

public sealed record GstTaxCalculationLine
{
    public required string SourceLineId { get; init; }

    public decimal Quantity { get; init; }

    public decimal UnitValue { get; init; }

    public decimal Discount { get; init; }

    public GstPricingMode Pricing { get; init; }

    public GstValueTiming DiscountTiming { get; init; }

    public decimal IncludedCharge { get; init; }

    public required GstTaxDeterminationResult Determination { get; init; }
}

public sealed record GstTaxCalculationRequest
{
    public required string TenantId { get; init; }

    public required string GstRegistrationId { get; init; }

    public required string SourceDocumentType { get; init; }

    public required string SourceDocumentId { get; init; }

    public long SourceDocumentVersion { get; init; }

    public GstDocumentKind DocumentKind { get; init; }

    public GstRoundingScope RoundingScope { get; init; }

    public int Scale { get; init; }

    public GstRoundingPolicy RoundingPolicy { get; init; }

    public required string CurrencyCode { get; init; }

    public IReadOnlyList<GstTaxCalculationLine> Lines { get; init; } = [];
}

public sealed record GstTaxCalculationResult
{
    public required string EngineVersion { get; init; }

    public decimal TaxableValue { get; init; }

    public decimal TaxAmount { get; init; }

    public decimal GrossAmount { get; init; }

    public decimal RoundingDelta { get; init; }

    public bool IsReverseCharge { get; init; }

    public required string DeterminationOutcome { get; init; }

    public IReadOnlyList<GstTaxLineSnapshot> Lines { get; init; } = [];

    public IReadOnlyList<GstComponentAmount> Components { get; init; } = [];
}

public sealed record GstChargeLine
{
    public required string ChargeType { get; init; }

    public required string Description { get; init; }

    public decimal Amount { get; init; }

    public required string CurrencyCode { get; init; }

    public GstChargedBy ChargedBy { get; init; }

    public bool OnSupplierInvoice { get; init; }

    public bool LinkedToPrincipalSupply { get; init; }

    public GstAllocationMethod AllocationMethod { get; init; }

    public string? HsnSacCode { get; init; }

    public string? EvidenceReference { get; init; }

    public bool PureAgentConditionsMet { get; init; }

    public IReadOnlyList<string> AffectedSourceLineIds { get; init; } = [];
}

public sealed record GstChargeRule
{
    public bool Verified { get; init; }

    public required string SourceReference { get; init; }

    public GstChargeTreatment Treatment { get; init; }
}

public sealed record GstChargeDecision
{
    public required string ChargeType { get; init; }

    public GstChargeTreatment Treatment { get; init; }

    public required string Explanation { get; init; }
}

public sealed record GstChargeAllocation : GstRecord
{
    public required string DocumentSnapshotId { get; init; }

    public required string ChargeType { get; init; }

    public decimal Amount { get; init; }

    public required string AllocationMethod { get; init; }

    public required string Treatment { get; init; }

    public IReadOnlyList<GstChargeLineShare> Shares { get; init; } = [];
}

public sealed record GstChargeLineShare
{
    public required string SourceLineId { get; init; }

    public decimal Amount { get; init; }
}

public sealed record GstRouteDistance : GstRecord
{
    public required string OriginAddressReference { get; init; }

    public required string DestinationAddressReference { get; init; }

    public decimal Distance { get; init; }

    public required string Source { get; init; }

    public DateOnly? VerifiedOn { get; init; }

    public bool IsActive { get; init; }
}

public sealed record GstDistanceOverride
{
    public required string RouteId { get; init; }

    public decimal Distance { get; init; }

    public required string Actor { get; init; }

    public required string Reason { get; init; }

    public DateTimeOffset RecordedAtUtc { get; init; }
}

public sealed record GstTransportDetails
{
    public GstBusinessAddressSnapshot? DispatchFrom { get; init; }

    public GstBusinessAddressSnapshot? ShipTo { get; init; }

    public string? TransporterName { get; init; }

    public string? TransporterReference { get; init; }

    public string? TransporterGstin { get; init; }

    public GstTransportMode? Mode { get; init; }

    public string? VehicleNumber { get; init; }

    public string? TransportDocumentType { get; init; }

    public string? TransportDocumentNumber { get; init; }

    public DateOnly? TransportDocumentDate { get; init; }

    public decimal? ActualDistance { get; init; }

    public DateTimeOffset? DispatchAtUtc { get; init; }

    public GstMovementDirection Direction { get; init; }

    public string? Reason { get; init; }
}

public static class GstMovement
{
    public static GstMovementDirection ForReturn(GstReturnFlow flow) => flow switch
    {
        GstReturnFlow.SalesReturn => GstMovementDirection.Inward,
        GstReturnFlow.PurchaseReturn => GstMovementDirection.Outward,
        _ => throw new GstValidationException("Return flow is not valid.")
    };
}

public static class GstRoutes
{
    public static GstRouteDistance? Resolve(IEnumerable<GstRouteDistance> routes, string originReference, string destinationReference)
    {
        ArgumentNullException.ThrowIfNull(routes);
        return routes.FirstOrDefault(route =>
            route.IsActive
            && string.Equals(route.OriginAddressReference, originReference, StringComparison.Ordinal)
            && string.Equals(route.DestinationAddressReference, destinationReference, StringComparison.Ordinal));
    }
}
