using System.Globalization;

namespace EAOS.Host.PlatformFoundation;

public sealed partial class OnboardingService
{
    public IReadOnlyList<PaymentMethodView> PaymentMethods()
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            EnsureMethods(state);
            _store.Save(state);
            return state.PaymentMethods.Where(method => method.Enabled).Select(MethodView).ToArray();
        }
    }

    public PaymentView Pay(string? checkoutId, PayRequest request) => SubmitPayment(checkoutId, request, null);

    public PaymentView SubmitPayment(string? checkoutId, PayRequest request, PaymentProof? proof)
    {
        ArgumentNullException.ThrowIfNull(request);
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            EnsureMethods(state);
            var checkout = FindCheckout(state, checkoutId);
            var current = state.Payments.SingleOrDefault(item => item.CheckoutId == checkout.Id && item.State != "Cancelled");
            if (current?.State == "Verified")
                return CustomerPayment(state, current);
            if (current?.State is "Submitted" or "UnderVerification")
                throw new OnboardingException(409, "payment-pending", "This payment is already waiting for verification.");

            var plan = RequirePlan(checkout.ApplicationCode, checkout.PlanId, state);
            var quote = BuildQuote(checkout, plan, checkout.SelectedPluginIds, checkout.ApprovedDependencyIds);
            if (!quote.Payable)
                throw new OnboardingException(409, "approval-required", "Approve every chargeable dependency before payment. A browser success flag is not payment.");
            _ = request.PaymentSucceeded;
            if (request.Amount is null)
                throw new OnboardingException(402, "payment-unverified", "Payment amount is required. A browser success flag is not payment verification.");
            if (decimal.Round(request.Amount.Value, 2) != request.Amount.Value || request.Amount.Value != quote.AmountDue)
                throw new OnboardingException(402, "payment-mismatch", $"Submitted amount does not match the server invoice of {quote.AmountDue:0.00} {Currency}.");
            if (!string.Equals(request.TenantId, checkout.TenantId, StringComparison.Ordinal))
                throw new OnboardingException(403, "invoice-forbidden", "This invoice belongs to a different tenant.");

            quote = RememberInvoice(state, checkout, quote);
            var invoice = state.Invoices.Single(item => item.Number == checkout.InvoiceNumber);
            if (invoice.Status != "open" || invoice.AmountDue != quote.AmountDue)
                throw new OnboardingException(409, "payment-mismatch", "The invoice amount changed. Review the charges again.");

            var method = state.PaymentMethods.SingleOrDefault(item => item.Id == request.MethodId && item.Enabled)
                ?? throw new OnboardingException(400, "invalid-payment-method", "Choose an available payment method.");
            var reference = string.IsNullOrWhiteSpace(request.Reference) ? null : request.Reference.Trim();
            if (method.RequiresReference && reference is null)
                throw new OnboardingException(400, "reference-required", "Enter the transaction reference for this payment method.");
            if (reference is { Length: > 80 })
                throw new OnboardingException(400, "reference-required", "Transaction reference must be 80 characters or fewer.");
            var paymentDate = RequirePaymentDate(request.PaymentDate);
            if (reference is not null && state.Payments.Any(item => item.Id != current?.Id && item.State != "Cancelled" && item.MethodId == method.Id && string.Equals(item.Reference, reference, StringComparison.OrdinalIgnoreCase)))
                throw new OnboardingException(409, "duplicate-reference", "This transaction reference has already been submitted.");
            var notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
            if (notes is { Length: > 500 })
                throw new OnboardingException(400, "invalid-payment", "Payment notes must be 500 characters or fewer.");
            var storedProof = StoreProof(method, proof);

            var payment = current ?? new StoredPayment
            {
                Id = NextId(state, "payment"),
                CheckoutId = checkout.Id,
                TenantId = checkout.TenantId,
                InvoiceNumber = invoice.Number
            };
            if (current is null)
                state.Payments.Add(payment);
            var previous = payment.State is "Rejected" or "ResubmissionRequired" ? payment.State : "PendingPayment";
            payment.MethodId = method.Id;
            payment.Reference = reference;
            payment.PaymentDate = paymentDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            payment.SubmittedAmount = quote.AmountDue;
            payment.ExpectedAmount = quote.AmountDue;
            payment.Notes = notes;
            payment.ProofId = storedProof?.Id ?? payment.ProofId;
            payment.ProofExtension = storedProof?.Extension ?? payment.ProofExtension;
            payment.ProofContentType = storedProof?.ContentType ?? payment.ProofContentType;
            payment.CustomerMessage = null;
            payment.SubmittedAtUtc = DateTimeOffset.UtcNow;
            payment.Submissions.Add(new StoredPaymentSubmission
            {
                MethodId = method.Id,
                Reference = reference,
                PaymentDate = payment.PaymentDate,
                Amount = quote.AmountDue,
                Notes = notes,
                ProofId = payment.ProofId,
                ProofExtension = payment.ProofExtension,
                SubmittedAtUtc = payment.SubmittedAtUtc
            });
            ChangeState(state, checkout, payment, previous, "Submitted", "customer:" + checkout.TenantId, "customer", "submit", "Payment submitted for verification.");
            ChangeState(state, checkout, payment, "Submitted", "UnderVerification", "customer:" + checkout.TenantId, "customer", "queue", "Payment is waiting for administrator verification.");
            _store.Save(state);
            return CustomerPayment(state, payment);
        }
    }

    public PaymentView CustomerPaymentStatus(string? checkoutId, string? tenantId)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var checkout = FindCheckout(state, checkoutId);
            if (!string.Equals(tenantId, checkout.TenantId, StringComparison.Ordinal))
                throw new OnboardingException(403, "invoice-forbidden", "This invoice belongs to a different tenant.");
            var payment = state.Payments.SingleOrDefault(item => item.CheckoutId == checkout.Id && item.State != "Cancelled")
                ?? throw new OnboardingException(404, "payment-not-found", "No payment has been submitted for this invoice.");
            return CustomerPayment(state, payment);
        }
    }

    public (byte[] Bytes, string ContentType) CustomerProof(string? checkoutId, string? tenantId)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var checkout = FindCheckout(state, checkoutId);
            if (!string.Equals(tenantId, checkout.TenantId, StringComparison.Ordinal))
                throw new OnboardingException(403, "invoice-forbidden", "This invoice belongs to a different tenant.");
            var payment = state.Payments.SingleOrDefault(item => item.CheckoutId == checkout.Id && item.ProofId is not null)
                ?? throw new OnboardingException(404, "proof-not-found", "Payment proof was not found.");
            if (_auditEnabled)
            {
                state.PaymentAudits.Add(new StoredPaymentAudit
                {
                    Id = NextId(state, "audit"),
                    PaymentId = payment.Id,
                    ActorId = "customer:" + checkout.TenantId,
                    ActorRole = "customer",
                    PreviousState = payment.State,
                    NewState = payment.State,
                    Action = "proof-access",
                    Reason = "Customer opened their payment proof.",
                    AtUtc = DateTimeOffset.UtcNow
                });
                _store.Save(state);
            }
            return (_store.ReadProof(payment.ProofId!, payment.ProofExtension!), payment.ProofContentType ?? "application/octet-stream");
        }
    }

    public PaymentView VerifyPayment(string? paymentId, string? actorId, string? note)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var payment = FindPayment(state, paymentId);
            if (payment.State == "Verified")
            {
                var checkout = FindCheckout(state, payment.CheckoutId);
                if (checkout.Paid)
                {
                    try { ProvisionHoldingLock(state, checkout); }
                    catch (OnboardingException) { }
                }

                return CustomerPayment(state, payment);
            }

            RequireAdministrator(actorId);
            var reason = RequireDecisionNote(note, "Record the verification note before approving this payment.");
            if (payment.State != "UnderVerification")
                throw new OnboardingException(409, "invalid-transition", "Only a payment waiting for verification can be approved.");
            var owned = FindCheckout(state, payment.CheckoutId);
            var plan = RequirePlan(owned.ApplicationCode, owned.PlanId, state);
            var quote = BuildQuote(owned, plan, owned.SelectedPluginIds, owned.ApprovedDependencyIds);
            var invoice = state.Invoices.SingleOrDefault(item => item.Number == payment.InvoiceNumber)
                ?? throw new OnboardingException(409, "payment-mismatch", "The invoice for this payment was not found.");
            if (!quote.Payable || quote.AmountDue != invoice.AmountDue || quote.AmountDue != payment.SubmittedAmount || payment.SubmittedAmount != payment.ExpectedAmount)
                throw new OnboardingException(409, "payment-mismatch", "The submitted amount does not match the server invoice.");

            invoice.Status = "paid";
            invoice.SettledPaymentId = payment.Id;
            invoice.SettledAmount = payment.SubmittedAmount;
            owned.Paid = true;
            owned.PaidAmount = payment.SubmittedAmount;
            owned.PaymentId = payment.Id;
            ChangeState(state, owned, payment, "UnderVerification", "Verified", actorId!, "administrator", "verify", reason);
            _store.Save(state);
            try
            {
                ProvisionHoldingLock(state, owned);
                payment.ProvisioningError = null;
                _store.Save(state);
            }
            catch (OnboardingException exception)
            {
                payment.ProvisioningError = exception.Message;
                _store.Save(state);
            }

            return CustomerPayment(state, payment);
        }
    }

    public PaymentView RejectPayment(string? paymentId, string? actorId, string? note) =>
        Decide(paymentId, actorId, note, "Rejected", "reject", "Explain to the customer why this payment was rejected.");

    public PaymentView RequestResubmission(string? paymentId, string? actorId, string? note) =>
        Decide(paymentId, actorId, note, "ResubmissionRequired", "resubmission", "Explain what the customer needs to correct.");

    public PaymentMethodView UpdatePaymentMethod(string? actorId, string? methodId, string? instructions, bool enabled)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            RequireAdministrator(actorId);
            var state = _store.Load();
            EnsureMethods(state);
            var method = state.PaymentMethods.SingleOrDefault(item => item.Id == methodId)
                ?? throw new OnboardingException(404, "payment-method-not-found", "Payment method was not found.");
            var text = (instructions ?? "").Trim();
            if (text.Length is < 10 or > 500)
                throw new OnboardingException(400, "invalid-payment-method", "Payment instructions must be 10 to 500 characters.");
            method.Instructions = text;
            method.Enabled = enabled;
            _store.Save(state);
            return MethodView(method);
        }
    }

    public IReadOnlyList<PaymentReviewItem> ReviewPayments(string? actorId, string? status, string? applicationCode, DateOnly? from, DateOnly? to, string? search)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            RequireAdministrator(actorId);
            var state = _store.Load();
            IEnumerable<StoredPayment> payments = state.Payments;
            if (!string.IsNullOrWhiteSpace(status) && !string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
                payments = payments.Where(item => string.Equals(item.State, status, StringComparison.Ordinal));
            if (!string.IsNullOrWhiteSpace(applicationCode))
            {
                var checkoutIds = state.Checkouts.Where(item => item.ApplicationCode == applicationCode).Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
                payments = payments.Where(item => checkoutIds.Contains(item.CheckoutId));
            }

            if (from is not null)
                payments = payments.Where(item => DateOnly.FromDateTime(item.SubmittedAtUtc.UtcDateTime) >= from.Value);
            if (to is not null)
                payments = payments.Where(item => DateOnly.FromDateTime(item.SubmittedAtUtc.UtcDateTime) <= to.Value);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                payments = payments.Where(item =>
                    item.Id.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || item.InvoiceNumber.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || (item.Reference?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)
                    || TenantName(state, item.TenantId).Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            return payments.OrderByDescending(item => item.SubmittedAtUtc).Select(item => ReviewItem(state, item)).ToArray();
        }
    }

    public PaymentReviewDetail ReviewPayment(string? actorId, string? paymentId)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            RequireAdministrator(actorId);
            var state = _store.Load();
            return ReviewDetail(state, FindPayment(state, paymentId));
        }
    }

    public (byte[] Bytes, string ContentType) AdministratorProof(string? actorId, string? paymentId)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            RequireAdministrator(actorId);
            var state = _store.Load();
            var payment = FindPayment(state, paymentId);
            if (payment.ProofId is null || payment.ProofExtension is null)
                throw new OnboardingException(404, "proof-not-found", "Payment proof was not found.");
            if (_auditEnabled)
            {
                state.PaymentAudits.Add(new StoredPaymentAudit
                {
                    Id = NextId(state, "audit"),
                    PaymentId = payment.Id,
                    ActorId = actorId!,
                    ActorRole = "administrator",
                    PreviousState = payment.State,
                    NewState = payment.State,
                    Action = "proof-access",
                    Reason = "Administrator opened the payment proof.",
                    AtUtc = DateTimeOffset.UtcNow
                });
                _store.Save(state);
            }
            return (_store.ReadProof(payment.ProofId, payment.ProofExtension), payment.ProofContentType ?? "application/octet-stream");
        }
    }

    private PaymentView Decide(string? paymentId, string? actorId, string? note, string next, string action, string missingNote)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            RequireAdministrator(actorId);
            var reason = RequireDecisionNote(note, missingNote);
            var state = _store.Load();
            var payment = FindPayment(state, paymentId);
            if (payment.State != "UnderVerification")
                throw new OnboardingException(409, "invalid-transition", "This payment can no longer be changed in that way.");
            var checkout = FindCheckout(state, payment.CheckoutId);
            payment.CustomerMessage = reason;
            ChangeState(state, checkout, payment, "UnderVerification", next, actorId!, "administrator", action, reason);
            _store.Save(state);
            return CustomerPayment(state, payment);
        }
    }

    private QuoteView RememberInvoice(FoundationState state, StoredCheckout checkout, QuoteView quote)
    {
        var invoice = state.Invoices.SingleOrDefault(item => item.CheckoutId == checkout.Id && item.Status == "open");
        if (invoice is null)
        {
            invoice = new StoredInvoice
            {
                Number = NextId(state, "inv"),
                CheckoutId = checkout.Id,
                TenantId = checkout.TenantId,
                Status = "open"
            };
            state.Invoices.Add(invoice);
        }

        invoice.AmountDue = quote.AmountDue;
        invoice.CurrencyCode = quote.CurrencyCode;
        invoice.Lines = quote.Lines.Select(line => new StoredInvoiceLine
        {
            Kind = line.Kind,
            PluginId = line.PluginId,
            Description = line.Description,
            Amount = line.Amount
        }).ToList();
        checkout.InvoiceNumber = invoice.Number;
        return quote with { InvoiceNumber = invoice.Number };
    }

    private void EnsureMethods(FoundationState state)
    {
        if (state.PaymentMethods.Count > 0)
            return;
        state.PaymentMethods.AddRange(
        [
            new StoredPaymentMethod { Id = "bank-transfer", Name = "Bank transfer / NEFT / RTGS / IMPS", RequiresReference = true, Instructions = "Transfer the invoice amount using the account details published by your administrator." },
            new StoredPaymentMethod { Id = "upi", Name = "UPI", RequiresReference = true, Instructions = "Pay the invoice amount to the UPI identity published by your administrator." },
            new StoredPaymentMethod { Id = "cash", Name = "Cash", RequiresReference = false, Instructions = "Pay the invoice amount at the office designated by your administrator and keep the receipt." },
            new StoredPaymentMethod { Id = "other", Name = "Other", RequiresReference = true, Instructions = "Use the offline method agreed with your administrator and include the reference they gave you." }
        ]);
    }

    private (string Id, string Extension, string ContentType)? StoreProof(StoredPaymentMethod method, PaymentProof? proof)
    {
        if (proof is null)
        {
            if (method.RequiresReference)
                throw new OnboardingException(400, "proof-required", "Attach payment proof for this payment method.");
            return null;
        }

        if (proof.Bytes.Length == 0 || proof.Bytes.Length > _payments.MaxProofBytes)
            throw new OnboardingException(400, "invalid-proof", "Payment proof must be a PNG, JPEG, WEBP, or PDF within the configured size limit.");
        var extension = proof.ContentType.ToLowerInvariant() switch
        {
            "image/png" => "png",
            "image/jpeg" => "jpg",
            "image/webp" => "webp",
            "application/pdf" => "pdf",
            _ => throw new OnboardingException(400, "invalid-proof", "Payment proof must be a PNG, JPEG, WEBP, or PDF file.")
        };
        var id = "proof-" + Guid.NewGuid().ToString("N")[..8];
        _store.SaveProof(id, extension, proof.Bytes);
        return (id, extension, proof.ContentType.ToLowerInvariant());
    }

    private void ChangeState(FoundationState state, StoredCheckout checkout, StoredPayment payment, string previous, string next, string actorId, string role, string action, string reason)
    {
        if (!CanTransit(previous, next))
            throw new OnboardingException(409, "invalid-transition", "This payment cannot move to that status.");
        if (_auditEnabled)
        {
            state.PaymentAudits.Add(new StoredPaymentAudit
            {
                Id = NextId(state, "audit"),
                PaymentId = payment.Id,
                ActorId = actorId,
                ActorRole = role,
                PreviousState = previous,
                NewState = next,
                Action = action,
                Reason = reason,
                AtUtc = DateTimeOffset.UtcNow
            });
        }
        payment.State = next;
        checkout.PaymentState = next;
    }

    private static bool CanTransit(string previous, string next) => (previous, next) switch
    {
        ("PendingPayment", "Submitted") => true,
        ("Rejected", "Submitted") => true,
        ("ResubmissionRequired", "Submitted") => true,
        ("Submitted", "UnderVerification") => true,
        ("UnderVerification", "Verified") => true,
        ("UnderVerification", "Rejected") => true,
        ("UnderVerification", "ResubmissionRequired") => true,
        ("PendingPayment", "Cancelled") => true,
        ("Submitted", "Cancelled") => true,
        ("UnderVerification", "Cancelled") => true,
        ("Rejected", "Cancelled") => true,
        ("ResubmissionRequired", "Cancelled") => true,
        _ => false
    };

    private void RequireAdministrator(string? actorId)
    {
        if (string.IsNullOrWhiteSpace(actorId) || !_payments.Administrators.Contains(actorId, StringComparer.Ordinal))
            throw new OnboardingException(403, "payment-forbidden", "Payment verification requires an authorized administrator.");
    }

    private static string RequireDecisionNote(string? note, string missing)
    {
        var reason = (note ?? "").Trim();
        if (reason.Length is < 3 or > 500)
            throw new OnboardingException(400, "verification-note-required", missing);
        return reason;
    }

    private static DateOnly RequirePaymentDate(string? value)
    {
        if (!DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            throw new OnboardingException(400, "invalid-payment-date", "Payment date must use YYYY-MM-DD.");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (date > today || date < today.AddYears(-1))
            throw new OnboardingException(400, "invalid-payment-date", "Payment date must be within the past year and cannot be in the future.");
        return date;
    }

    private static StoredPayment FindPayment(FoundationState state, string? paymentId) =>
        state.Payments.SingleOrDefault(item => item.Id == paymentId)
            ?? throw new OnboardingException(404, "payment-not-found", "Payment was not found.");

    private PaymentView CustomerPayment(FoundationState state, StoredPayment payment)
    {
        var checkout = FindCheckout(state, payment.CheckoutId);
        var method = state.PaymentMethods.SingleOrDefault(item => item.Id == payment.MethodId);
        var instance = state.Instances.SingleOrDefault(item => item.CheckoutId == checkout.Id && item.Status == "ready");
        return new PaymentView(
            payment.Id,
            payment.CheckoutId,
            payment.SubmittedAmount,
            Currency,
            PaymentStatusLabel(payment.State),
            payment.InvoiceNumber,
            payment.ExpectedAmount,
            method?.Name,
            payment.Reference,
            payment.CustomerMessage,
            instance?.Id,
            checkout.ApplicationCode,
            instance is not null);
    }

    private PaymentReviewItem ReviewItem(FoundationState state, StoredPayment payment)
    {
        var checkout = FindCheckout(state, payment.CheckoutId);
        var plan = PlatformCatalogue.FindPlan(checkout.PlanId);
        var method = state.PaymentMethods.SingleOrDefault(item => item.Id == payment.MethodId);
        return new PaymentReviewItem(
            payment.Id,
            payment.InvoiceNumber,
            payment.TenantId,
            TenantName(state, payment.TenantId),
            checkout.ApplicationCode,
            checkout.InstanceId,
            plan?.DisplayName ?? checkout.PlanId,
            method?.Name ?? payment.MethodId,
            payment.SubmittedAmount,
            payment.ExpectedAmount,
            Currency,
            payment.SubmittedAtUtc.ToString("O", CultureInfo.InvariantCulture),
            payment.State,
            PaymentStatusLabel(payment.State));
    }

    private PaymentReviewDetail ReviewDetail(FoundationState state, StoredPayment payment)
    {
        var checkout = FindCheckout(state, payment.CheckoutId);
        var plan = PlatformCatalogue.FindPlan(checkout.PlanId);
        var invoice = state.Invoices.SingleOrDefault(item => item.Number == payment.InvoiceNumber);
        var method = state.PaymentMethods.SingleOrDefault(item => item.Id == payment.MethodId);
        var instance = state.Instances.SingleOrDefault(item => item.CheckoutId == checkout.Id && item.Status == "ready");
        return new PaymentReviewDetail(
            payment.Id,
            payment.InvoiceNumber,
            TenantName(state, payment.TenantId),
            checkout.ApplicationCode,
            instance?.Id ?? checkout.InstanceId,
            plan?.DisplayName ?? checkout.PlanId,
            payment.State,
            PaymentStatusLabel(payment.State),
            payment.ExpectedAmount,
            payment.SubmittedAmount,
            Currency,
            method?.Name ?? payment.MethodId,
            payment.Reference,
            payment.PaymentDate,
            payment.Notes,
            payment.ProofId is not null,
            payment.CustomerMessage,
            instance is not null,
            invoice?.Lines.Select(line => new InvoiceLineView(line.Kind, line.PluginId, line.Description, line.Amount)).ToArray() ?? [],
            payment.Submissions.Select(item => new PaymentSubmissionView(
                state.PaymentMethods.SingleOrDefault(methodItem => methodItem.Id == item.MethodId)?.Name ?? item.MethodId,
                item.Reference,
                item.PaymentDate,
                item.Amount,
                item.Notes,
                item.ProofId is not null,
                item.SubmittedAtUtc.ToString("O", CultureInfo.InvariantCulture))).ToArray(),
            state.PaymentAudits.Where(item => item.PaymentId == payment.Id).Select(item => new PaymentAuditView(
                item.ActorId,
                item.ActorRole,
                item.PreviousState,
                item.NewState,
                item.Action,
                item.Reason,
                item.AtUtc.ToString("O", CultureInfo.InvariantCulture))).ToArray());
    }

    private static string TenantName(FoundationState state, string tenantId) =>
        state.Tenants.SingleOrDefault(item => item.Id == tenantId)?.OrganizationName ?? tenantId;

    private static PaymentMethodView MethodView(StoredPaymentMethod method) =>
        new(method.Id, method.Name, method.Instructions, method.RequiresReference);

    internal static string PaymentStatusLabel(string state) => state switch
    {
        "PendingPayment" => "Awaiting Payment",
        "Submitted" => "Payment Submitted",
        "UnderVerification" => "Verification in Progress",
        "Verified" => "Payment Verified",
        "Rejected" => "Payment Rejected",
        "ResubmissionRequired" => "Resubmission Required",
        "Cancelled" => "Cancelled",
        _ => "Awaiting Payment"
    };
}
