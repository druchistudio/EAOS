namespace EAOS.Plugins.GST;

public sealed record GstSourceLineSnapshot
{
    public required string SourceLineId { get; init; }

    public decimal Quantity { get; init; }

    public decimal UnitValue { get; init; }

    public decimal LineValue { get; init; }

    public decimal Discount { get; init; }

    public string? HsnSacCode { get; init; }

    public string? AccountingNatureLabel { get; init; }
}

public sealed record GstSourceChargeSnapshot
{
    public required string ChargeType { get; init; }

    public decimal Amount { get; init; }

    public required string CurrencyCode { get; init; }

    public GstChargedBy ChargedBy { get; init; }

    public bool OnSupplierInvoice { get; init; }
}

public sealed record GstMovementSnapshot
{
    public GstMovementDirection Direction { get; init; }

    public string? OriginReference { get; init; }

    public string? DestinationReference { get; init; }

    public decimal? Distance { get; init; }
}

public sealed record GstSourceDocumentSnapshot
{
    public required string TenantId { get; init; }

    public required string ApplicationId { get; init; }

    public required string ApplicationInstanceId { get; init; }

    public required string SourceDocumentType { get; init; }

    public required string SourceDocumentId { get; init; }

    public long SourceDocumentVersion { get; init; }

    public DateOnly DocumentDate { get; init; }

    public required string CurrencyCode { get; init; }

    public required string SupplierRegistrationReference { get; init; }

    public string? RecipientRegistrationNumber { get; init; }

    public string? RecipientType { get; init; }

    public string? PlaceOfSupplyStateCode { get; init; }

    public IReadOnlyList<GstSourceLineSnapshot> Lines { get; init; } = [];

    public IReadOnlyList<GstSourceChargeSnapshot> Charges { get; init; } = [];

    public GstMovementSnapshot? Movement { get; init; }

    public IReadOnlyList<GstTimeOfSupplyEvidenceInput> TimeOfSupplyEvidence { get; init; } = [];
}

public sealed record GstComponentTotal
{
    public required string ComponentType { get; init; }

    public decimal Amount { get; init; }
}

/// <summary>
/// Tax facts offered to Accounts. This record has no ledger account, journal, or chart of accounts.
/// </summary>
public sealed record GstAccountsPostingFacts
{
    public required string TenantId { get; init; }

    public string? ApplicationInstanceId { get; init; }

    public required string SourceDocumentType { get; init; }

    public required string SourceDocumentId { get; init; }

    public long SourceDocumentVersion { get; init; }

    public required string GstRegistrationId { get; init; }

    public DateOnly PostingDate { get; init; }

    public required string CurrencyCode { get; init; }

    public IReadOnlyList<GstComponentTotal> OutputTax { get; init; } = [];

    public IReadOnlyList<GstComponentTotal> InputTax { get; init; } = [];

    public decimal RcmLiability { get; init; }

    public decimal EligibleItc { get; init; }

    public decimal RoundingAdjustment { get; init; }

    public required string TaxSnapshotId { get; init; }

    public required string IdempotencyKey { get; init; }

    public static GstAccountsPostingFacts FromSnapshot(GstTaxDocumentSnapshot snapshot, DateOnly postingDate, bool inputTax)
    {
        var totals = snapshot.Components
            .GroupBy(item => item.ComponentType, StringComparer.Ordinal)
            .Select(group => new GstComponentTotal { ComponentType = group.Key, Amount = group.Sum(item => item.Amount) })
            .ToArray();
        return new GstAccountsPostingFacts
        {
            TenantId = snapshot.TenantId,
            ApplicationInstanceId = snapshot.ApplicationInstanceId,
            SourceDocumentType = snapshot.SourceDocumentType,
            SourceDocumentId = snapshot.SourceDocumentId,
            SourceDocumentVersion = snapshot.SourceDocumentVersion,
            GstRegistrationId = snapshot.GstRegistrationId ?? "",
            PostingDate = postingDate,
            CurrencyCode = snapshot.CurrencyCode,
            OutputTax = inputTax || snapshot.IsReverseCharge ? [] : totals,
            InputTax = inputTax ? totals : [],
            RcmLiability = snapshot.IsReverseCharge ? snapshot.Components.Sum(item => item.Amount) : 0m,
            EligibleItc = 0m,
            RoundingAdjustment = snapshot.RoundingDelta,
            TaxSnapshotId = snapshot.Id,
            IdempotencyKey = GstIdempotency.Create(snapshot.TenantId, snapshot.GstRegistrationId ?? "registration", "accounts-posting", snapshot.SourceDocumentType, snapshot.SourceDocumentId, snapshot.SourceDocumentVersion)
        };
    }
}

public sealed record GstIntegrationEvent
{
    public required string Name { get; init; }

    public required string SchemaVersion { get; init; }

    public required string TenantId { get; init; }

    public string? ApplicationInstanceId { get; init; }

    public required string SourceDocumentType { get; init; }

    public required string SourceDocumentId { get; init; }

    public long SourceDocumentVersion { get; init; }

    public required string CorrelationId { get; init; }
}

public static class GstIntegrationEvents
{
    public const string SchemaVersion = "1.0.0";

    public static readonly string[] Names =
    [
        "GstTaxDeterminationCompleted",
        "GstTaxSnapshotCreated",
        "GstComplianceJobQueued",
        "GstEInvoiceGenerated",
        "GstEWayBillGenerated",
        "GstComplianceFailed",
        "GstInputTaxCreditAssessed",
        "GstReturnWorkpaperPrepared",
        "GstReconciliationCompleted"
    ];

    public static GstIntegrationEvent Create(
        string name,
        string tenantId,
        string? applicationInstanceId,
        string sourceDocumentType,
        string sourceDocumentId,
        long sourceDocumentVersion,
        string correlationId)
    {
        if (!Names.Contains(name, StringComparer.Ordinal))
            throw new GstValidationException("The GST integration event is not one of the supported names.");
        return new GstIntegrationEvent
        {
            Name = name,
            SchemaVersion = SchemaVersion,
            TenantId = GstText.Required(tenantId, "Tenant id"),
            ApplicationInstanceId = applicationInstanceId,
            SourceDocumentType = GstText.Required(sourceDocumentType, "Source document type"),
            SourceDocumentId = GstText.Required(sourceDocumentId, "Source document id"),
            SourceDocumentVersion = sourceDocumentVersion,
            CorrelationId = GstText.Required(correlationId, "Correlation id")
        };
    }
}

public sealed record EInvoiceProviderRequest
{
    public required string TenantId { get; init; }

    public required string GstRegistrationId { get; init; }

    public required string IdempotencyKey { get; init; }

    public required string DocumentReference { get; init; }
}

public sealed record EInvoiceResult
{
    public required string Irn { get; init; }

    public required string AcknowledgementNumber { get; init; }

    public required string SignedInvoiceReference { get; init; }
}

public sealed record EWayBillProviderRequest
{
    public required string TenantId { get; init; }

    public required string GstRegistrationId { get; init; }

    public required string IdempotencyKey { get; init; }

    public required string DocumentReference { get; init; }

    public GstTransportDetails? Transport { get; init; }
}

public sealed record EWayBillResult
{
    public required string EwayBillNumber { get; init; }

    public DateTimeOffset? ValidUntil { get; init; }
}

public sealed record ReturnSubmissionRequest
{
    public required string TenantId { get; init; }

    public required string GstRegistrationId { get; init; }

    public required string IdempotencyKey { get; init; }

    public required string WorkpaperId { get; init; }
}

public sealed record ReturnSubmissionResult
{
    public required string AcknowledgementReference { get; init; }
}

public sealed record ProviderStatusRequest
{
    public required string TenantId { get; init; }

    public required string GstRegistrationId { get; init; }

    public required string IdempotencyKey { get; init; }
}

public sealed record ProviderDocumentStatus
{
    public bool Found { get; init; }

    public bool Authoritative { get; init; }

    public string? Irn { get; init; }

    public string? EwayBillNumber { get; init; }

    public string? ResponseReference { get; init; }
}

public sealed record GstProviderResult<T>
{
    public bool Authoritative { get; init; }

    public bool Succeeded { get; init; }

    public T? Value { get; init; }

    public string? ResponseReference { get; init; }

    public string? Error { get; init; }
}

/// <summary>
/// Server-side provider contract. Implementations must run inside EAOS. No method accepts a client credential.
/// </summary>
public interface IGstServiceProvider
{
    Task<GstProviderResult<EInvoiceResult>> GenerateEInvoiceAsync(EInvoiceProviderRequest request, CancellationToken cancellationToken);

    Task<GstProviderResult<EWayBillResult>> GenerateEWayBillAsync(EWayBillProviderRequest request, CancellationToken cancellationToken);

    Task<GstProviderResult<ReturnSubmissionResult>> SubmitReturnAsync(ReturnSubmissionRequest request, CancellationToken cancellationToken);

    Task<GstProviderResult<ProviderDocumentStatus>> GetDocumentStatusAsync(ProviderStatusRequest request, CancellationToken cancellationToken);
}

public sealed class GstUnconfiguredServiceProvider : IGstServiceProvider
{
    public Task<GstProviderResult<EInvoiceResult>> GenerateEInvoiceAsync(EInvoiceProviderRequest request, CancellationToken cancellationToken) =>
        throw new GstProviderExecutionException("No EAOS server provider adapter is configured.");

    public Task<GstProviderResult<EWayBillResult>> GenerateEWayBillAsync(EWayBillProviderRequest request, CancellationToken cancellationToken) =>
        throw new GstProviderExecutionException("No EAOS server provider adapter is configured.");

    public Task<GstProviderResult<ReturnSubmissionResult>> SubmitReturnAsync(ReturnSubmissionRequest request, CancellationToken cancellationToken) =>
        throw new GstProviderExecutionException("No EAOS server provider adapter is configured.");

    public Task<GstProviderResult<ProviderDocumentStatus>> GetDocumentStatusAsync(ProviderStatusRequest request, CancellationToken cancellationToken) =>
        throw new GstProviderExecutionException("No EAOS server provider adapter is configured.");
}
