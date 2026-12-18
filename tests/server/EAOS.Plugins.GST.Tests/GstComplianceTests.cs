using EAOS.Plugins.GST;

namespace EAOS.Plugins.GST.Tests;

public class GstComplianceTests
{
    [Fact]
    public async Task Provider_calls_require_the_server_and_do_not_duplicate_a_success()
    {
        var audit = new GstAuditTrail();
        var execution = new GstProviderExecution(audit);
        var provider = new CountingProvider();
        var job = Job();
        var request = Request(job);
        await Assert.ThrowsAsync<GstProviderExecutionException>(() => execution.SubmitEInvoiceAsync(job, request, provider, GstExecutionHost.Browser, CancellationToken.None));
        await Assert.ThrowsAsync<GstProviderExecutionException>(() => execution.SubmitEInvoiceAsync(job, request, provider, GstExecutionHost.Desktop, CancellationToken.None));
        await Assert.ThrowsAsync<GstProviderExecutionException>(() => execution.SubmitEInvoiceAsync(job, request, provider, GstExecutionHost.Mobile, CancellationToken.None));
        Assert.Equal(0, provider.Calls);
        var succeeded = await execution.SubmitEInvoiceAsync(job, request, provider, GstExecutionHost.EaosServer, CancellationToken.None);
        Assert.Equal(nameof(GstProviderJobState.Succeeded), succeeded.State);
        Assert.Equal("IRN1234567890123456789012345678901234567890123456789012345678901234", succeeded.Irn);
        Assert.Equal(1, provider.Calls);
        var duplicate = await execution.SubmitEInvoiceAsync(job, request, provider, GstExecutionHost.EaosServer, CancellationToken.None);
        Assert.Equal(succeeded.Irn, duplicate.Irn);
        Assert.Equal(1, provider.Calls);
        Assert.Contains(audit.Entries, entry => entry.Action == "einvoice-generated");
    }

    [Fact]
    public async Task Timeout_is_unknown_until_an_authoritative_query()
    {
        var execution = new GstProviderExecution(new GstAuditTrail());
        var provider = new CountingProvider { Timeout = true };
        var job = Job();
        var unknown = await execution.SubmitEInvoiceAsync(job, Request(job), provider, GstExecutionHost.EaosServer, CancellationToken.None);
        Assert.Equal(nameof(GstProviderJobState.OutcomeUnknown), unknown.State);
        Assert.Null(unknown.Irn);
        await Assert.ThrowsAsync<GstValidationException>(() => execution.SubmitEInvoiceAsync(unknown, Request(unknown), provider, GstExecutionHost.EaosServer, CancellationToken.None));
        var queried = GstProviderJobs.ApplyQuery(unknown, new ProviderDocumentStatus { Authoritative = true, Found = false, ResponseReference = "query-1" });
        Assert.Equal(nameof(GstProviderJobState.ReadyToSubmit), queried.State);
        provider.Timeout = false;
        var retried = await execution.SubmitEInvoiceAsync(queried, Request(queried), provider, GstExecutionHost.EaosServer, CancellationToken.None);
        Assert.Equal(nameof(GstProviderJobState.Succeeded), retried.State);
    }

    [Fact]
    public void Batch_continues_after_an_item_fails()
    {
        var batch = new GstComplianceBatch
        {
            Id = "batch-1",
            TenantId = "tenant-a",
            GstRegistrationId = "reg-a",
            Operation = nameof(GstProviderOperation.GenerateEInvoice),
            State = "Confirmed",
            IdempotencyKey = GstIdempotency.Create("tenant-a", "reg-a", "einvoice", "sales-invoice", "batch-1", 1),
            CorrelationId = "correlation-1",
            UserConfirmed = true,
            Items =
            [
                Item("batch-1", "one"),
                Item("batch-1", "two"),
                Item("batch-1", "three")
            ],
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = "owner",
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedBy = "owner"
        };
        var processed = GstComplianceBatches.Run(batch, GstExecutionHost.EaosServer, item =>
        {
            if (item.SourceDocumentId == "two")
                throw new InvalidOperationException("validation failed");
            return item with { Outcome = "Succeeded" };
        }, new GstAuditTrail());
        Assert.Equal(["Succeeded", "Failed", "Succeeded"], processed.Items.Select(item => item.Outcome).ToArray());
        Assert.Throws<GstProviderExecutionException>(() => GstComplianceBatches.Run(batch, GstExecutionHost.Mobile, item => item, new GstAuditTrail()));
    }

    [Fact]
    public void Integration_event_names_are_explicit_and_scoped()
    {
        var created = GstIntegrationEvents.Create("GstTaxSnapshotCreated", "tenant-a", "instance-a", "sales-invoice", "invoice-1", 3, "correlation-1");
        Assert.Equal("1.0.0", created.SchemaVersion);
        Assert.Equal("tenant-a", created.TenantId);
        Assert.Throws<GstValidationException>(() => GstIntegrationEvents.Create("GstGuessed", "tenant-a", null, "sales-invoice", "invoice-1", 3, "correlation-1"));
    }

    private static GstProviderJob Job() => new()
    {
        Id = GstIds.New(),
        TenantId = "tenant-a",
        GstRegistrationId = "reg-a",
        Operation = nameof(GstProviderOperation.GenerateEInvoice),
        State = nameof(GstProviderJobState.Queued),
        IdempotencyKey = GstIdempotency.Create("tenant-a", "reg-a", "einvoice", "sales-invoice", "invoice-1", 3),
        CorrelationId = "correlation-1",
        CreatedAtUtc = DateTimeOffset.UtcNow,
        CreatedBy = "owner",
        UpdatedAtUtc = DateTimeOffset.UtcNow,
        UpdatedBy = "owner"
    };

    private static EInvoiceProviderRequest Request(GstProviderJob job) => new()
    {
        TenantId = job.TenantId,
        GstRegistrationId = job.GstRegistrationId,
        IdempotencyKey = job.IdempotencyKey,
        DocumentReference = "invoice-1"
    };

    private static GstComplianceBatchItem Item(string batchId, string sourceId) => new()
    {
        Id = GstIds.New(),
        TenantId = "tenant-a",
        BatchId = batchId,
        SourceDocumentId = sourceId,
        SourceDocumentVersion = 1,
        Outcome = "Queued",
        CreatedAtUtc = DateTimeOffset.UtcNow,
        CreatedBy = "owner",
        UpdatedAtUtc = DateTimeOffset.UtcNow,
        UpdatedBy = "owner"
    };

    private sealed class CountingProvider : IGstServiceProvider
    {
        public int Calls { get; private set; }

        public bool Timeout { get; set; }

        public Task<GstProviderResult<EInvoiceResult>> GenerateEInvoiceAsync(EInvoiceProviderRequest request, CancellationToken cancellationToken)
        {
            Calls++;
            if (Timeout)
                throw new GstProviderTimeoutException("provider timed out");
            return Task.FromResult(new GstProviderResult<EInvoiceResult>
            {
                Authoritative = true,
                Succeeded = true,
                ResponseReference = "ack-1",
                Value = new EInvoiceResult { Irn = "IRN1234567890123456789012345678901234567890123456789012345678901234", AcknowledgementNumber = "ack-1", SignedInvoiceReference = "signed-1" }
            });
        }

        public Task<GstProviderResult<EWayBillResult>> GenerateEWayBillAsync(EWayBillProviderRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<GstProviderResult<ReturnSubmissionResult>> SubmitReturnAsync(ReturnSubmissionRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<GstProviderResult<ProviderDocumentStatus>> GetDocumentStatusAsync(ProviderStatusRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
