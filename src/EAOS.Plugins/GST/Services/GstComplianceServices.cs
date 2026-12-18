namespace EAOS.Plugins.GST;

public sealed class GstAuditTrail
{
    private readonly List<GstComplianceAudit> _entries = [];

    public IReadOnlyList<GstComplianceAudit> Entries => _entries;

    public void Append(GstComplianceAudit entry)
    {
        if (_entries.Any(item => item.Id == entry.Id))
            throw new GstValidationException("An audit entry cannot be replaced.");
        _entries.Add(entry);
    }
}

public sealed class GstRegistrationBook
{
    private readonly Dictionary<string, GstRegistration> _registrations = new(StringComparer.Ordinal);
    private readonly List<GstApplicationRegistration> _mappings = [];
    private readonly GstAuditTrail _audit;

    public GstRegistrationBook(GstAuditTrail audit) => _audit = audit;

    public void Save(GstRegistration registration)
    {
        foreach (var existing in _registrations.Values)
        {
            if (string.Equals(existing.TenantId, registration.TenantId, StringComparison.Ordinal)
                && string.Equals(existing.Gstin, registration.Gstin, StringComparison.Ordinal)
                && !string.Equals(existing.Id, registration.Id, StringComparison.Ordinal)
                && existing.EffectiveFrom <= (registration.EffectiveTo ?? DateOnly.MaxValue)
                && registration.EffectiveFrom <= (existing.EffectiveTo ?? DateOnly.MaxValue))
                throw new GstValidationException("GSTIN effective ranges overlap for this tenant.");
        }

        _registrations[Key(registration.TenantId, registration.Id)] = registration;
        _audit.Append(GstAudit.Entry(registration.TenantId, registration.Id, "registration-saved", registration.UpdatedBy, registration.Id, GstIds.New(), "Registration saved."));
    }

    public GstRegistration? Find(string tenantId, string id) =>
        _registrations.TryGetValue(Key(tenantId, id), out var registration) ? registration : null;

    public GstRegistration Update(string tenantId, GstRegistration registration)
    {
        if (!string.Equals(registration.TenantId, tenantId, StringComparison.Ordinal))
            throw new GstTenantIsolationException("Tenant does not match the registration.");
        var current = Find(tenantId, registration.Id) ?? throw new GstTenantIsolationException("Registration is not in this tenant.");
        if (registration.Version != current.Version)
            throw new GstValidationException("The registration version is stale.");
        var saved = registration with { Version = current.Version + 1, UpdatedAtUtc = DateTimeOffset.UtcNow };
        _registrations[Key(tenantId, saved.Id)] = saved;
        return saved;
    }

    public GstApplicationRegistration Map(string tenantId, string registrationId, string applicationId, string applicationInstanceId, DateOnly effectiveFrom, DateOnly? effectiveTo, string actor)
    {
        var registration = Find(tenantId, registrationId) ?? throw new GstTenantIsolationException("Registration is not in this tenant.");
        if (!string.Equals(registration.TenantId, tenantId, StringComparison.Ordinal))
            throw new GstTenantIsolationException("A registration mapping cannot cross tenants.");
        var now = DateTimeOffset.UtcNow;
        var mapping = new GstApplicationRegistration
        {
            Id = GstIds.New(),
            TenantId = tenantId,
            ApplicationInstanceId = GstText.Required(applicationInstanceId, "Application instance id"),
            GstRegistrationId = registration.Id,
            ApplicationId = GstText.Required(applicationId, "Application id"),
            EffectiveFrom = effectiveFrom,
            EffectiveTo = effectiveTo,
            Enabled = true,
            CreatedAtUtc = now,
            CreatedBy = actor,
            UpdatedAtUtc = now,
            UpdatedBy = actor
        };
        _mappings.Add(mapping);
        return mapping;
    }

    public IReadOnlyList<GstApplicationRegistration> Mappings(string tenantId) =>
        _mappings.Where(item => string.Equals(item.TenantId, tenantId, StringComparison.Ordinal)).ToArray();

    private static string Key(string tenantId, string id) => tenantId + "|" + id;
}

public static class GstProviderExecutionPolicy
{
    public static void RequireServer(GstExecutionHost host)
    {
        if (host != GstExecutionHost.EaosServer)
            throw new GstProviderExecutionException("Provider calls execute only on the EAOS server.");
    }
}

public static class GstProviderJobs
{
    private static readonly HashSet<(GstProviderJobState From, GstProviderJobState To)> Transitions =
    [
        (GstProviderJobState.Queued, GstProviderJobState.Validating),
        (GstProviderJobState.Queued, GstProviderJobState.Cancelled),
        (GstProviderJobState.Validating, GstProviderJobState.ReadyToSubmit),
        (GstProviderJobState.Validating, GstProviderJobState.ValidationFailed),
        (GstProviderJobState.Validating, GstProviderJobState.Cancelled),
        (GstProviderJobState.ReadyToSubmit, GstProviderJobState.Submitting),
        (GstProviderJobState.ReadyToSubmit, GstProviderJobState.Cancelled),
        (GstProviderJobState.Submitting, GstProviderJobState.Succeeded),
        (GstProviderJobState.Submitting, GstProviderJobState.ProviderRejected),
        (GstProviderJobState.Submitting, GstProviderJobState.RetryScheduled),
        (GstProviderJobState.Submitting, GstProviderJobState.OutcomeUnknown),
        (GstProviderJobState.RetryScheduled, GstProviderJobState.Submitting),
        (GstProviderJobState.RetryScheduled, GstProviderJobState.Cancelled),
        (GstProviderJobState.OutcomeUnknown, GstProviderJobState.RequiresManualReview),
        (GstProviderJobState.OutcomeUnknown, GstProviderJobState.Succeeded),
        (GstProviderJobState.OutcomeUnknown, GstProviderJobState.ReadyToSubmit),
        (GstProviderJobState.ValidationFailed, GstProviderJobState.RequiresManualReview),
        (GstProviderJobState.ProviderRejected, GstProviderJobState.RequiresManualReview),
        (GstProviderJobState.ProviderRejected, GstProviderJobState.ReadyToSubmit)
    ];

    public static GstProviderJob Transition(GstProviderJob job, GstProviderJobState next, string outcome, string? responseReference)
    {
        if (!Transitions.Contains((job.StateKind, next)))
            throw new GstValidationException("Provider job cannot move from " + job.State + " to " + next + ".");
        if (next == GstProviderJobState.Succeeded && string.IsNullOrWhiteSpace(responseReference))
            throw new GstValidationException("Statutory success requires an authoritative provider reference.");
        var attempt = new GstProviderAttempt
        {
            Id = GstIds.New(),
            TenantId = job.TenantId,
            JobId = job.Id,
            AttemptNumber = job.Attempts.Count + 1,
            Outcome = outcome,
            ResponseReference = responseReference,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = "gst-provider",
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedBy = "gst-provider"
        };
        return job with
        {
            State = next.ToString(),
            ResponseReference = responseReference ?? job.ResponseReference,
            Attempts = job.Attempts.Append(attempt).ToArray(),
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            Version = job.Version + 1
        };
    }

    public static GstProviderJob FailUnknown(GstProviderJob job) =>
        Transition(job, GstProviderJobState.OutcomeUnknown, "timeout", null);

    public static GstProviderJob ApplyQuery(GstProviderJob job, ProviderDocumentStatus status)
    {
        if (job.StateKind != GstProviderJobState.OutcomeUnknown)
            throw new GstValidationException("Only an unknown outcome is reconciled by a provider query.");
        if (!status.Authoritative)
            return job with { UpdatedAtUtc = DateTimeOffset.UtcNow };
        if (status.Found)
            return Transition(job, GstProviderJobState.Succeeded, "queried-success", status.ResponseReference) with
            {
                ReconciliationQueried = true,
                Irn = status.Irn,
                EwayBillNumber = status.EwayBillNumber
            };
        return Transition(job, GstProviderJobState.ReadyToSubmit, "queried-absent", status.ResponseReference) with { ReconciliationQueried = true };
    }
}

public sealed class GstProviderExecution
{
    private readonly Dictionary<string, GstProviderJob> _completed = new(StringComparer.Ordinal);
    private readonly GstAuditTrail _audit;

    public GstProviderExecution(GstAuditTrail audit) => _audit = audit;

    public async Task<GstProviderJob> SubmitEInvoiceAsync(GstProviderJob job, EInvoiceProviderRequest request, IGstServiceProvider provider, GstExecutionHost host, CancellationToken cancellationToken)
    {
        GstProviderExecutionPolicy.RequireServer(host);
        if (_completed.TryGetValue(job.IdempotencyKey, out var existing))
            return existing;
        var ready = job;
        if (ready.StateKind == GstProviderJobState.Queued)
            ready = GstProviderJobs.Transition(ready, GstProviderJobState.Validating, "validate", null);
        if (ready.StateKind == GstProviderJobState.Validating)
            ready = GstProviderJobs.Transition(ready, GstProviderJobState.ReadyToSubmit, "ready", null);
        if (ready.StateKind == GstProviderJobState.OutcomeUnknown)
            throw new GstValidationException("Query the provider before resubmitting an unknown outcome.");
        if (ready.StateKind != GstProviderJobState.ReadyToSubmit)
            throw new GstValidationException("The provider job is not ready to submit.");
        var submitting = GstProviderJobs.Transition(ready, GstProviderJobState.Submitting, "submit", null);
        try
        {
            var result = await provider.GenerateEInvoiceAsync(request, cancellationToken);
            if (!result.Authoritative || !result.Succeeded || result.Value is null || string.IsNullOrWhiteSpace(result.Value.Irn))
            {
                var rejected = GstProviderJobs.Transition(submitting, GstProviderJobState.ProviderRejected, result.Error ?? "rejected", result.ResponseReference);
                return rejected;
            }

            var succeeded = GstProviderJobs.Transition(submitting, GstProviderJobState.Succeeded, "succeeded", result.ResponseReference ?? result.Value.Irn) with
            {
                Irn = result.Value.Irn
            };
            _completed[job.IdempotencyKey] = succeeded;
            _audit.Append(GstAudit.Entry(job.TenantId, job.GstRegistrationId, "einvoice-generated", "gst-provider", request.DocumentReference, job.CorrelationId, "IRN stored after an authoritative response."));
            return succeeded;
        }
        catch (GstProviderTimeoutException)
        {
            return GstProviderJobs.FailUnknown(submitting);
        }
    }
}

public static class GstComplianceBatches
{
    public static GstComplianceBatch Run(GstComplianceBatch batch, GstExecutionHost host, Func<GstComplianceBatchItem, GstComplianceBatchItem> itemAction, GstAuditTrail audit)
    {
        GstProviderExecutionPolicy.RequireServer(host);
        if (!batch.UserConfirmed)
            throw new GstValidationException("A compliance batch requires confirmation before submission.");
        var results = new List<GstComplianceBatchItem>();
        foreach (var item in batch.Items)
        {
            try
            {
                results.Add(itemAction(item));
            }
            catch (GstProviderExecutionException)
            {
                throw;
            }
            catch (Exception exception)
            {
                results.Add(item with { Outcome = "Failed", Detail = exception.Message });
            }
        }

        audit.Append(GstAudit.Entry(batch.TenantId, batch.GstRegistrationId, "batch-confirmed", batch.UpdatedBy, batch.IdempotencyKey, batch.CorrelationId, "Batch processed " + results.Count + " items."));
        return batch with { Items = results, State = "Completed", UpdatedAtUtc = DateTimeOffset.UtcNow, Version = batch.Version + 1 };
    }
}
