namespace EAOS.Plugins.GST;

public sealed record GstComplianceDocument : GstRecord
{
    public required string GstRegistrationId { get; init; }

    public required string SourceSystem { get; init; }

    public required string SourceApplication { get; init; }

    public required string SourceDocumentType { get; init; }

    public required string SourceDocumentId { get; init; }

    public long SourceDocumentVersion { get; init; }

    public required string ProcessingState { get; init; }

    public required string CorrelationId { get; init; }
}

public sealed record GstEInvoiceRecord : GstRecord
{
    public required string ComplianceDocumentId { get; init; }

    public string? Irn { get; init; }

    public string? AcknowledgementNumber { get; init; }

    public string? SignedInvoiceReference { get; init; }

    public string? ProviderResponseReference { get; init; }

    public required string Status { get; init; }
}

public sealed record GstEWayBillRecord : GstRecord
{
    public required string ComplianceDocumentId { get; init; }

    public string? EwayBillNumber { get; init; }

    public DateTimeOffset? ValidUntil { get; init; }

    public string? VehicleNumber { get; init; }

    public string? TransporterReference { get; init; }

    public required string Status { get; init; }
}

public sealed record GstComplianceBatchItem : GstRecord
{
    public required string BatchId { get; init; }

    public required string SourceDocumentId { get; init; }

    public long SourceDocumentVersion { get; init; }

    public required string Outcome { get; init; }

    public string? Detail { get; init; }
}

public sealed record GstComplianceBatch : GstRecord
{
    public required string GstRegistrationId { get; init; }

    public required string Operation { get; init; }

    public required string State { get; init; }

    public required string IdempotencyKey { get; init; }

    public required string CorrelationId { get; init; }

    public DateOnly? FromDate { get; init; }

    public DateOnly? ToDate { get; init; }

    public string? SeriesCode { get; init; }

    public string? StartNumber { get; init; }

    public string? EndNumber { get; init; }

    public string? ExplicitDocumentNumbers { get; init; }

    public bool UserConfirmed { get; init; }

    public IReadOnlyList<GstComplianceBatchItem> Items { get; init; } = [];
}

public sealed record GstProviderAttempt : GstRecord
{
    public required string JobId { get; init; }

    public int AttemptNumber { get; init; }

    public required string Outcome { get; init; }

    public string? ResponseReference { get; init; }
}

public sealed record GstProviderJob : GstRecord
{
    public string? BatchItemId { get; init; }

    public required string GstRegistrationId { get; init; }

    public required string Operation { get; init; }

    public required string State { get; init; }

    public required string IdempotencyKey { get; init; }

    public required string CorrelationId { get; init; }

    public string? ResponseReference { get; init; }

    public string? Irn { get; init; }

    public string? EwayBillNumber { get; init; }

    public bool ReconciliationQueried { get; init; }

    public IReadOnlyList<GstProviderAttempt> Attempts { get; init; } = [];

    public GstProviderJobState StateKind => Enum.Parse<GstProviderJobState>(State);
}

public sealed record GstProviderCallback : GstRecord
{
    public required string JobId { get; init; }

    public required string VerificationState { get; init; }

    public string? ResponseReference { get; init; }
}

public sealed record GstStatutoryCancellation : GstRecord
{
    public required string ComplianceDocumentId { get; init; }

    public required string Status { get; init; }

    public required string Reason { get; init; }
}

public sealed record GstComplianceAudit : GstRecord
{
    public string? GstRegistrationId { get; init; }

    public required string Action { get; init; }

    public required string Actor { get; init; }

    public string? SourceReference { get; init; }

    public required string CorrelationId { get; init; }

    public required string Detail { get; init; }
}

public sealed record GstInputTaxCreditEntry : GstRecord
{
    public required string GstRegistrationId { get; init; }

    public required string SourceDocumentId { get; init; }

    public required string ComponentType { get; init; }

    public decimal Amount { get; init; }

    public required string Status { get; init; }
}

public sealed record GstItcEligibilityAssessment : GstRecord
{
    public required string EntryId { get; init; }

    public required string Outcome { get; init; }

    public string? RuleReference { get; init; }

    public string? EvidenceReference { get; init; }

    public string Explanation { get; init; } = "";
}

public sealed record GstItcEligibilityRule
{
    public bool Verified { get; init; }

    public required string SourceReference { get; init; }

    public bool Blocked { get; init; }

    public bool DepreciationBlocksItc { get; init; }
}

public sealed record GstItcAssessmentRequest
{
    public required string TenantId { get; init; }

    public required string GstRegistrationId { get; init; }

    public required string SourceDocumentId { get; init; }

    public string? AccountingNatureLabel { get; init; }

    public bool CapitalGoods { get; init; }

    public bool CapitalizedService { get; init; }

    public bool DepreciationClaimed { get; init; }

    public GstItcEligibilityRule? Rule { get; init; }
}

public sealed record GstCapitalItcAssessment : GstRecord
{
    public required string GstRegistrationId { get; init; }

    public required string SourceDocumentId { get; init; }

    public required string Outcome { get; init; }

    public string? FormulaReference { get; init; }
}

public sealed record GstCapitalDisposalFormula
{
    public bool Verified { get; init; }

    public required string SourceReference { get; init; }

    public GstCapitalDisposalMethod Method { get; init; }

    public decimal? ReductionPointsPerQuarter { get; init; }
}

public sealed record GstCapitalDisposalRequest
{
    public decimal OriginalItc { get; init; }

    public decimal TaxOnTransactionValue { get; init; }

    public int QuartersOrPart { get; init; }

    public GstCapitalDisposalFormula? Formula { get; init; }
}

public sealed record GstCapitalDisposalResult
{
    public GstItcOutcome Outcome { get; init; }

    public decimal? TaxPayable { get; init; }

    public decimal? ReducedItc { get; init; }

    public required string Explanation { get; init; }
}

public sealed record GstReverseChargeEntry : GstRecord
{
    public required string GstRegistrationId { get; init; }

    public required string SourceDocumentId { get; init; }

    public decimal LiabilityAmount { get; init; }

    public required string ItcState { get; init; }
}

public sealed record GstTaxPeriod : GstRecord
{
    public required string GstRegistrationId { get; init; }

    public DateOnly PeriodStart { get; init; }

    public DateOnly PeriodEnd { get; init; }

    public required string ReturnType { get; init; }

    public required string Status { get; init; }
}

public sealed record GstReturnWorkpaper : GstRecord
{
    public required string TaxPeriodId { get; init; }

    public required string Status { get; init; }

    public DateTimeOffset PreparedAtUtc { get; init; }
}

public sealed record GstReturnLine : GstRecord
{
    public required string WorkpaperId { get; init; }

    public required string SectionCode { get; init; }

    public decimal TaxableValue { get; init; }

    public decimal TaxAmount { get; init; }
}

public sealed record GstReturnSubmission : GstRecord
{
    public required string WorkpaperId { get; init; }

    public required string Status { get; init; }

    public string? AcknowledgementReference { get; init; }
}

public sealed record GstExternalStatementImport : GstRecord
{
    public required string GstRegistrationId { get; init; }

    public required string ContentHash { get; init; }

    public required string SourceReference { get; init; }

    public string? PeriodId { get; init; }
}

public sealed record GstReconciliationRun : GstRecord
{
    public required string GstRegistrationId { get; init; }

    public required string Status { get; init; }

    public required string CorrelationId { get; init; }
}

public sealed record GstReconciliationItem : GstRecord
{
    public required string RunId { get; init; }

    public required string MatchState { get; init; }

    public required string SourceReference { get; init; }

    public string? ExternalReference { get; init; }
}

public sealed record GstReconciliationAdjustment : GstRecord
{
    public required string ItemId { get; init; }

    public required string Proposal { get; init; }

    public required string Status { get; init; }

    public required string Reason { get; init; }
}
