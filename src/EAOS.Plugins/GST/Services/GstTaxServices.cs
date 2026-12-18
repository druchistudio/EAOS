namespace EAOS.Plugins.GST;

public static class GstValues
{
    public static decimal Qualifying(GstValueBasis basis, GstValueTiming timing, GstValueFacts facts, int scale, GstRoundingPolicy policy)
    {
        var raw = basis switch
        {
            GstValueBasis.PerUnit or GstValueBasis.PerItem or GstValueBasis.PerRoomNight => facts.UnitValue,
            GstValueBasis.PerLine or GstValueBasis.PerServiceOccurrence => facts.LineValue,
            GstValueBasis.PerConsignment or GstValueBasis.DocumentTotal => facts.DocumentValue,
            _ => throw new GstValidationException("Value basis is not supported.")
        };
        var perUnit = basis is GstValueBasis.PerUnit or GstValueBasis.PerItem or GstValueBasis.PerRoomNight;
        if (perUnit && facts.Quantity == 0 && timing is GstValueTiming.AfterDiscount or GstValueTiming.AfterChargeAllocation)
            throw new GstValidationException("Quantity is required to time a per-unit threshold.");
        var discount = perUnit ? facts.Discount / (facts.Quantity == 0 ? 1 : facts.Quantity) : facts.Discount;
        var charge = perUnit ? facts.ChargeAllocated / (facts.Quantity == 0 ? 1 : facts.Quantity) : facts.ChargeAllocated;
        var timed = timing switch
        {
            GstValueTiming.BeforeDiscount or GstValueTiming.BeforeChargeAllocation => raw,
            GstValueTiming.AfterDiscount => raw - discount,
            GstValueTiming.AfterChargeAllocation => raw + charge,
            _ => throw new GstValidationException("Value timing is not supported.")
        };
        return GstMoney.Round(timed, scale, policy);
    }
}

public static class GstTimeOfSupply
{
    public static (DateOnly Date, GstRatePeriod? Period, string? Review) Resolve(GstTaxDeterminationRequest request, GstRateChangeMatrix? matrix)
    {
        if (matrix is null)
            return (request.TransactionDate, null, null);
        if (!matrix.Verified)
            return (request.TransactionDate, null, "The rate-change matrix is not verified.");
        var missing = matrix.RequiredEvidence.Where(kind => request.TimeOfSupplyEvidence.All(item => item.Kind != kind)).ToArray();
        if (missing.Length > 0)
            return (request.TransactionDate, null, "Missing time-of-supply evidence: " + string.Join(", ", missing) + ".");
        foreach (var clause in matrix.Clauses)
        {
            var evidence = request.TimeOfSupplyEvidence.FirstOrDefault(item => item.Kind == clause.Evidence);
            if (evidence is null)
                continue;
            var matches = clause.Position switch
            {
                GstDatePosition.Before => evidence.OccurredOn < matrix.ChangeEffectiveDate,
                GstDatePosition.On => evidence.OccurredOn == matrix.ChangeEffectiveDate,
                GstDatePosition.After => evidence.OccurredOn > matrix.ChangeEffectiveDate,
                _ => false
            };
            if (matches)
                return (evidence.OccurredOn, clause.Period, null);
        }

        return (request.TransactionDate, null, "The rate-change matrix did not resolve a rate period.");
    }
}

public static class GstTaxDetermination
{
    public static GstTaxDeterminationResult Evaluate(GstTaxDeterminationRequest request, IReadOnlyList<GstTaxRuleSet> ruleSets)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(ruleSets);
        var correlation = GstIds.New();
        if (string.IsNullOrWhiteSpace(request.TenantId))
            return Finish(request, correlation, GstDeterminationOutcome.Invalid, "Tenant is required.", [], []);
        if (string.IsNullOrWhiteSpace(request.GstRegistrationId) || string.IsNullOrWhiteSpace(request.SourceDocumentId))
            return Finish(request, correlation, GstDeterminationOutcome.Invalid, "Registration and source document are required.", [], []);
        if (request.InternallyConsumed && !request.SeparatelySupplied)
        {
            return Finish(request, correlation, GstDeterminationOutcome.NotASupply,
                "Internal consumption is not an outward supply. The accounting label is not a tax rate.",
                ["Accounting label '" + (request.AccountingNatureLabel ?? "") + "' was ignored."], []);
        }

        var missing = new List<string>();
        if (string.IsNullOrWhiteSpace(request.PlaceOfSupplyStateCode))
            missing.Add("place of supply");
        if (string.IsNullOrWhiteSpace(request.SupplierStateCode))
            missing.Add("supplier state");
        if (string.IsNullOrWhiteSpace(request.HsnSacCode))
            missing.Add("HSN/SAC");
        if (string.IsNullOrWhiteSpace(request.CurrencyCode))
            missing.Add("currency");
        if (missing.Count > 0)
            return Finish(request, correlation, GstDeterminationOutcome.ReviewRequired, "Legally material facts are missing.", [], missing);

        var trace = new List<string>();
        if (!string.IsNullOrWhiteSpace(request.AccountingNatureLabel))
            trace.Add("Accounting label '" + request.AccountingNatureLabel + "' is not a tax rate.");

        var candidates = ruleSets.Where(set =>
            string.Equals(set.TenantId, request.TenantId, StringComparison.Ordinal)
            && string.Equals(set.GstRegistrationId, request.GstRegistrationId, StringComparison.Ordinal)
            && string.Equals(set.PublicationState, nameof(GstPublicationState.Active), StringComparison.Ordinal)
            && string.Equals(set.VerificationState, nameof(GstVerificationState.Verified), StringComparison.Ordinal)
            && set.IsEffectiveOn(request.TransactionDate)).ToArray();
        if (candidates.Length == 0)
            return Finish(request, correlation, GstDeterminationOutcome.ReviewRequired, "No active verified rule set covers this registration and date.", trace, []);

        var jurisdiction = candidates.Where(set => JurisdictionMatches(set, request)).ToArray();
        var specific = jurisdiction.Where(set => !string.Equals(set.Jurisdiction, "IN", StringComparison.Ordinal)).ToArray();
        var selectedSets = specific.Length > 0 ? specific : jurisdiction;
        if (selectedSets.Length == 0)
            return Finish(request, correlation, GstDeterminationOutcome.ReviewRequired, "No rule set matches the jurisdiction.", trace, []);
        if (selectedSets.Select(set => set.Id).Distinct(StringComparer.Ordinal).Count() > 1)
            return Finish(request, correlation, GstDeterminationOutcome.Ambiguous, "More than one rule set matches this date and jurisdiction.", trace, []);

        var ruleSet = selectedSets.OrderBy(set => set.VersionNumber).First();
        var supply = GstTimeOfSupply.Resolve(request, ruleSet.RateChange);
        if (supply.Review is not null)
            return Finish(request, correlation, GstDeterminationOutcome.ReviewRequired, supply.Review, trace, [supply.Review]);

        var intra = string.Equals(request.SupplierStateCode, request.PlaceOfSupplyStateCode, StringComparison.Ordinal);
        var scope = intra ? GstSupplyScope.IntraState : GstSupplyScope.InterState;
        trace.Add(scope + " supply on " + supply.Date.ToString("yyyy-MM-dd") + ".");
        var matches = new List<(GstTaxRule Rule, decimal? Qualifying)>();
        foreach (var rule in ruleSet.Rules.Where(rule => rule.IsEffectiveOn(supply.Date)))
        {
            if (!RuleMatches(rule, request, scope, supply.Period, out var qualifying, out var failure))
            {
                if (failure is not null)
                    trace.Add(failure);
                continue;
            }

            matches.Add((rule, qualifying));
        }

        if (matches.Count == 0)
            return Finish(request, correlation, GstDeterminationOutcome.ReviewRequired, "No tax rule matches the supply context.", trace, []);
        var best = matches.Min(item => item.Rule.Priority);
        var winners = matches.Where(item => item.Rule.Priority == best).ToArray();
        if (winners.Length > 1)
            return Finish(request, correlation, GstDeterminationOutcome.Ambiguous, "More than one rule matches at priority " + best + ".", trace, []);

        var winner = winners[0].Rule;
        if (!Enum.TryParse<GstTaxTreatment>(winner.TaxTreatment, out var treatment))
            return Finish(request, correlation, GstDeterminationOutcome.ReviewRequired, "The matching rule has no tax treatment.", trace, []);
        var assertedRcm = request.ReverseChargeIndicated;
        var ruleRcm = treatment == GstTaxTreatment.ReverseCharge;
        if (assertedRcm is not null && assertedRcm.Value != ruleRcm)
            return Finish(request, correlation, GstDeterminationOutcome.ReviewRequired, "Reverse charge facts contradict the selected rule.", trace, ["reverse charge"]);

        trace.Add("Selected rule " + winner.Id + " at priority " + winner.Priority + ".");
        return new GstTaxDeterminationResult
        {
            Id = GstIds.New(),
            TenantId = request.TenantId,
            ApplicationInstanceId = request.ApplicationInstanceId,
            GstRegistrationId = request.GstRegistrationId,
            SourceDocumentType = request.SourceDocumentType,
            SourceDocumentId = request.SourceDocumentId,
            SourceDocumentVersion = request.SourceDocumentVersion,
            Outcome = nameof(GstDeterminationOutcome.Determined),
            RuleId = winner.Id,
            RuleSetVersion = ruleSet.VersionNumber,
            TaxTreatment = winner.TaxTreatment,
            Explanation = string.Join(" ", trace),
            CorrelationId = correlation,
            SourceReference = winner.SourceReference,
            HsnSacCode = request.HsnSacCode,
            SupplyScope = scope.ToString(),
            EffectiveDate = supply.Date,
            QualifyingValue = winners[0].Qualifying,
            Trace = trace,
            MissingFacts = [],
            Components = winner.Components.Select(component => component with { }).ToArray(),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = "gst-determination",
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedBy = "gst-determination"
        };
    }

    private static bool JurisdictionMatches(GstTaxRuleSet set, GstTaxDeterminationRequest request) =>
        string.Equals(set.Jurisdiction, "IN", StringComparison.Ordinal)
        || string.Equals(set.Jurisdiction, request.PlaceOfSupplyStateCode, StringComparison.Ordinal)
        || string.Equals(set.Jurisdiction, request.SupplierStateCode, StringComparison.Ordinal);

    private static bool RuleMatches(GstTaxRule rule, GstTaxDeterminationRequest request, GstSupplyScope scope, GstRatePeriod? period, out decimal? qualifying, out string? failure)
    {
        qualifying = null;
        failure = null;
        if (rule.HsnSacCode is not null && !string.Equals(rule.HsnSacCode, request.HsnSacCode, StringComparison.Ordinal))
            return false;
        if (rule.SupplyCategory is not null && !string.Equals(rule.SupplyCategory, request.SupplyCategory.ToString(), StringComparison.Ordinal))
            return false;
        if (!string.Equals(rule.SupplyScope, nameof(GstSupplyScope.Any), StringComparison.Ordinal) && !string.Equals(rule.SupplyScope, scope.ToString(), StringComparison.Ordinal))
            return false;
        if (rule.RecipientType is not null && !string.Equals(rule.RecipientType, request.RecipientType.ToString(), StringComparison.Ordinal))
            return false;
        if (rule.RatePeriod is not null && (period is null || !string.Equals(rule.RatePeriod, period.Value.ToString(), StringComparison.Ordinal)))
            return false;
        foreach (var condition in rule.Conditions.OrderBy(item => item.EvaluationOrder))
        {
            if (condition.Boundary is not null)
            {
                if (!string.Equals(condition.Boundary.CurrencyCode, request.CurrencyCode, StringComparison.OrdinalIgnoreCase))
                    return false;
                var basis = Enum.Parse<GstValueBasis>(condition.Boundary.ValueBasis);
                var timing = Enum.Parse<GstValueTiming>(condition.Boundary.ValueTiming);
                qualifying = GstValues.Qualifying(basis, timing, request.Values, condition.Boundary.RoundingScale, GstRoundingPolicy.AwayFromZero);
                if (!GstBoundaryComparer.Matches(condition.Boundary, qualifying.Value))
                    return false;
            }

            if (!string.IsNullOrWhiteSpace(condition.AttributeKey))
            {
                if (!request.Attributes.TryGetValue(condition.AttributeKey, out var actual) || !string.Equals(actual, condition.ComparisonValue, StringComparison.Ordinal))
                    return false;
            }
        }

        return true;
    }

    private static GstTaxDeterminationResult Finish(GstTaxDeterminationRequest request, string correlation, GstDeterminationOutcome outcome, string explanation, List<string> trace, IReadOnlyList<string> missing) =>
        new()
        {
            Id = GstIds.New(),
            TenantId = string.IsNullOrWhiteSpace(request.TenantId) ? "missing" : request.TenantId,
            ApplicationInstanceId = request.ApplicationInstanceId,
            GstRegistrationId = request.GstRegistrationId,
            SourceDocumentType = request.SourceDocumentType,
            SourceDocumentId = request.SourceDocumentId,
            SourceDocumentVersion = request.SourceDocumentVersion,
            Outcome = outcome.ToString(),
            Explanation = explanation,
            CorrelationId = correlation,
            Trace = trace,
            MissingFacts = missing,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = "gst-determination",
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedBy = "gst-determination"
        };
}

public static class GstTaxCalculation
{
    public const string EngineVersion = "1.0.0";

    public static GstTaxCalculationResult Calculate(GstTaxCalculationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!Enum.IsDefined(request.RoundingPolicy) || !Enum.IsDefined(request.RoundingScope))
            throw new GstValidationException("Rounding scope and policy are required.");
        if (request.Lines.Count == 0)
            throw new GstValidationException("A calculation requires at least one line.");
        var lines = new List<GstTaxLineSnapshot>();
        var exactTax = 0m;
        foreach (var line in request.Lines)
        {
            if (line.Determination.OutcomeKind != GstDeterminationOutcome.Determined)
                throw new GstValidationException("Calculation runs only after a valid determination.");
            if (!string.Equals(line.Determination.TenantId, request.TenantId, StringComparison.Ordinal))
                throw new GstTenantIsolationException("The determination belongs to a different tenant.");
            var built = BuildLine(request, line);
            lines.Add(built.Line);
            exactTax += built.ExactTax;
        }

        var taxable = lines.Sum(line => line.TaxableValue);
        var roundedTax = request.RoundingScope == GstRoundingScope.PerDocument
            ? GstMoney.Round(exactTax, request.Scale, request.RoundingPolicy)
            : lines.Sum(line => line.TaxAmount);
        if (request.RoundingScope == GstRoundingScope.PerDocument && lines.Count > 0)
        {
            var assigned = lines.Take(lines.Count - 1).Sum(line => line.TaxAmount);
            var last = lines[^1];
            lines[^1] = last with { TaxAmount = roundedTax - assigned, GrossAmount = last.TaxableValue + (roundedTax - assigned) };
        }

        var components = lines.SelectMany(line => line.Components)
            .GroupBy(item => item.ComponentType, StringComparer.Ordinal)
            .Select(group => new GstComponentAmount
            {
                ComponentType = group.Key,
                RatePercent = group.First().RatePercent,
                Amount = request.RoundingScope == GstRoundingScope.PerDocument
                    ? GstMoney.Round(group.Sum(item => item.Amount), request.Scale, request.RoundingPolicy)
                    : group.Sum(item => item.Amount)
            })
            .ToArray();
        var reverse = lines.All(line => request.Lines.First(item => item.SourceLineId == line.SourceLineId).Determination.TaxTreatment == nameof(GstTaxTreatment.ReverseCharge));
        return new GstTaxCalculationResult
        {
            EngineVersion = EngineVersion,
            TaxableValue = taxable,
            TaxAmount = roundedTax,
            GrossAmount = lines.Sum(line => line.GrossAmount),
            RoundingDelta = roundedTax - exactTax,
            IsReverseCharge = reverse,
            DeterminationOutcome = nameof(GstDeterminationOutcome.Determined),
            Lines = lines,
            Components = components
        };
    }

    private static (GstTaxLineSnapshot Line, decimal ExactTax) BuildLine(GstTaxCalculationRequest request, GstTaxCalculationLine line)
    {
        var treatment = Enum.Parse<GstTaxTreatment>(line.Determination.TaxTreatment!);
        var extended = line.Quantity * line.UnitValue;
        var baseAmount = line.DiscountTiming == GstValueTiming.AfterDiscount ? extended - line.Discount : extended;
        baseAmount += line.IncludedCharge;
        var components = line.Determination.Components;
        var zero = treatment is GstTaxTreatment.Exempt or GstTaxTreatment.NilRated or GstTaxTreatment.ZeroRated or GstTaxTreatment.NonGst
            || (treatment is GstTaxTreatment.Export or GstTaxTreatment.Sez && components.Count == 0);
        if (!zero && components.Any(component => !string.Equals(component.CalculationBasis, nameof(GstCalculationBasis.TaxableValue), StringComparison.Ordinal)))
            throw new GstValidationException("Only a taxable-value calculation basis is implemented.");
        decimal taxable;
        decimal exact;
        IReadOnlyList<GstComponentAmount> amounts;
        if (zero)
        {
            taxable = GstMoney.Round(line.Pricing == GstPricingMode.Inclusive ? baseAmount : baseAmount, request.Scale, request.RoundingPolicy);
            exact = 0m;
            amounts = [];
        }
        else if (line.Pricing == GstPricingMode.Inclusive)
        {
            var rate = components.Sum(component => component.RatePercent);
            var gross = baseAmount;
            exact = rate == 0 ? 0 : gross - (gross / (1 + (rate / 100m)));
            var roundedTax = request.RoundingScope == GstRoundingScope.PerLine
                ? GstMoney.Round(exact, request.Scale, request.RoundingPolicy)
                : exact;
            taxable = GstMoney.Round(gross - roundedTax, request.Scale, request.RoundingPolicy);
            amounts = Split(components, taxable, roundedTax, request);
        }
        else
        {
            taxable = GstMoney.Round(baseAmount, request.Scale, request.RoundingPolicy);
            exact = taxable * components.Sum(component => component.RatePercent) / 100m;
            var roundedTax = request.RoundingScope == GstRoundingScope.PerLine
                ? GstMoney.Round(exact, request.Scale, request.RoundingPolicy)
                : exact;
            amounts = Split(components, taxable, roundedTax, request);
        }

        var tax = amounts.Sum(item => item.Amount);
        var grossAmount = line.Pricing == GstPricingMode.Inclusive
            ? GstMoney.Round(baseAmount, request.Scale, request.RoundingPolicy)
            : taxable + tax - (line.DiscountTiming == GstValueTiming.BeforeDiscount ? GstMoney.Round(line.Discount, request.Scale, request.RoundingPolicy) : 0m);
        return (new GstTaxLineSnapshot
        {
            Id = GstIds.New(),
            TenantId = request.TenantId,
            DocumentSnapshotId = "pending",
            SourceLineId = line.SourceLineId,
            HsnSacCode = line.Determination.HsnSacCode,
            TaxableValue = taxable,
            GrossAmount = grossAmount,
            TaxAmount = tax,
            Components = amounts,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = "gst-calculation",
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedBy = "gst-calculation"
        }, exact);
    }

    private static IReadOnlyList<GstComponentAmount> Split(IReadOnlyList<GstTaxRateComponent> components, decimal taxable, decimal roundedTax, GstTaxCalculationRequest request)
    {
        if (components.Count == 0)
            return [];
        var amounts = new List<GstComponentAmount>();
        decimal assigned = 0;
        for (var index = 0; index < components.Count; index++)
        {
            var amount = index == components.Count - 1
                ? roundedTax - assigned
                : GstMoney.Round(taxable * components[index].RatePercent / 100m, request.Scale, request.RoundingPolicy);
            assigned += amount;
            amounts.Add(new GstComponentAmount
            {
                ComponentType = components[index].ComponentType,
                RatePercent = components[index].RatePercent,
                Amount = amount
            });
        }

        return amounts;
    }
}

public static class GstSnapshots
{
    public static GstTaxDocumentSnapshot Create(GstTaxCalculationRequest request, GstTaxCalculationResult result, string? complianceDocumentId)
    {
        var id = GstIds.New();
        var lines = result.Lines.Select(line => line with { DocumentSnapshotId = id }).ToArray();
        var now = DateTimeOffset.UtcNow;
        return new GstTaxDocumentSnapshot
        {
            Id = id,
            TenantId = request.TenantId,
            GstRegistrationId = request.GstRegistrationId,
            ComplianceDocumentId = complianceDocumentId,
            SourceDocumentType = request.SourceDocumentType,
            SourceDocumentId = request.SourceDocumentId,
            SourceDocumentVersion = request.SourceDocumentVersion,
            RuleId = request.Lines[0].Determination.RuleId,
            RuleSetVersion = request.Lines[0].Determination.RuleSetVersion,
            SourceReference = request.Lines[0].Determination.SourceReference,
            HsnSacCode = request.Lines[0].Determination.HsnSacCode,
            TaxableValue = result.TaxableValue,
            GrossAmount = result.GrossAmount,
            RoundingDelta = result.RoundingDelta,
            EngineVersion = result.EngineVersion,
            CurrencyCode = request.CurrencyCode,
            DeterminationOutcome = result.DeterminationOutcome,
            IsReverseCharge = result.IsReverseCharge,
            Lines = lines,
            Components = result.Components.Select(item => new GstComponentAmount { ComponentType = item.ComponentType, RatePercent = item.RatePercent, Amount = item.Amount }).ToArray(),
            CreatedAtUtc = now,
            CreatedBy = "gst-snapshot",
            UpdatedAtUtc = now,
            UpdatedBy = "gst-snapshot"
        };
    }
}

public sealed class GstSnapshotStore
{
    private readonly Dictionary<string, GstTaxDocumentSnapshot> _items = new(StringComparer.Ordinal);

    public void Save(GstTaxDocumentSnapshot snapshot)
    {
        var key = Key(snapshot);
        if (_items.ContainsKey(key))
            throw new GstValidationException("A tax snapshot cannot be rewritten.");
        _items[key] = snapshot;
    }

    public GstTaxDocumentSnapshot? Find(string tenantId, string registrationId, string sourceType, string sourceId, long sourceVersion)
    {
        var key = tenantId + "|" + registrationId + "|" + sourceType + "|" + sourceId + "|" + sourceVersion;
        return _items.TryGetValue(key, out var snapshot) && string.Equals(snapshot.TenantId, tenantId, StringComparison.Ordinal) ? snapshot : null;
    }

    private static string Key(GstTaxDocumentSnapshot snapshot) =>
        snapshot.TenantId + "|" + snapshot.GstRegistrationId + "|" + snapshot.SourceDocumentType + "|" + snapshot.SourceDocumentId + "|" + snapshot.SourceDocumentVersion;
}

public static class GstCharges
{
    public static GstChargeDecision Decide(GstChargeLine charge, GstChargeRule? rule)
    {
        if (rule is null || !rule.Verified || string.IsNullOrWhiteSpace(rule.SourceReference))
            return new GstChargeDecision { ChargeType = charge.ChargeType, Treatment = GstChargeTreatment.Unresolved, Explanation = "No verified charge rule applies. The charge is not assumed taxable." };
        if (rule.Treatment == GstChargeTreatment.ExcludedPureAgent)
        {
            if (charge.ChargedBy == GstChargedBy.ThirdParty && !charge.OnSupplierInvoice && charge.PureAgentConditionsMet)
                return new GstChargeDecision { ChargeType = charge.ChargeType, Treatment = GstChargeTreatment.ExcludedPureAgent, Explanation = "Pure-agent conditions supplied by the verified rule are met." };
            return new GstChargeDecision { ChargeType = charge.ChargeType, Treatment = GstChargeTreatment.Unresolved, Explanation = "Pure-agent treatment is not assumed without the configured conditions." };
        }

        if (charge.ChargedBy == GstChargedBy.Recipient && !charge.OnSupplierInvoice)
            return new GstChargeDecision { ChargeType = charge.ChargeType, Treatment = GstChargeTreatment.RecipientCost, Explanation = "A recipient-side cost is not added to the supplier invoice." };
        return new GstChargeDecision { ChargeType = charge.ChargeType, Treatment = rule.Treatment, Explanation = "Charge treatment comes from the verified rule." };
    }

    public static GstChargeAllocation Allocate(string tenantId, string snapshotId, GstChargeLine charge, GstChargeDecision decision, IReadOnlyList<(string LineId, decimal Weight)> weights, int scale, GstRoundingPolicy policy)
    {
        if (decision.Treatment is GstChargeTreatment.Unresolved or GstChargeTreatment.ExcludedPureAgent or GstChargeTreatment.RecipientCost or GstChargeTreatment.SeparateSupply)
        {
            return new GstChargeAllocation
            {
                Id = GstIds.New(),
                TenantId = tenantId,
                DocumentSnapshotId = snapshotId,
                ChargeType = charge.ChargeType,
                Amount = charge.Amount,
                AllocationMethod = charge.AllocationMethod.ToString(),
                Treatment = decision.Treatment.ToString(),
                Shares = [],
                CreatedAtUtc = DateTimeOffset.UtcNow,
                CreatedBy = "gst-charge",
                UpdatedAtUtc = DateTimeOffset.UtcNow,
                UpdatedBy = "gst-charge"
            };
        }

        if (charge.AllocationMethod == GstAllocationMethod.Manual && string.IsNullOrWhiteSpace(charge.EvidenceReference))
            throw new GstValidationException("Manual charge allocation requires evidence.");
        if (weights.Count == 0)
            throw new GstValidationException("Charge allocation requires affected lines.");
        var parts = new decimal[weights.Count];
        if (charge.AllocationMethod == GstAllocationMethod.Direct)
        {
            parts[0] = charge.Amount;
        }
        else
        {
            var total = weights.Sum(item => item.Weight);
            if (total == 0)
                throw new GstValidationException("Charge allocation weights must total more than zero.");
            decimal assigned = 0;
            for (var index = 0; index < weights.Count - 1; index++)
            {
                parts[index] = GstMoney.Round(charge.Amount * weights[index].Weight / total, scale, policy);
                assigned += parts[index];
            }

            parts[^1] = charge.Amount - assigned;
        }

        return new GstChargeAllocation
        {
            Id = GstIds.New(),
            TenantId = tenantId,
            DocumentSnapshotId = snapshotId,
            ChargeType = charge.ChargeType,
            Amount = charge.Amount,
            AllocationMethod = charge.AllocationMethod.ToString(),
            Treatment = decision.Treatment.ToString(),
            Shares = weights.Select((item, index) => new GstChargeLineShare { SourceLineId = item.LineId, Amount = parts[index] }).ToArray(),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = "gst-charge",
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedBy = "gst-charge"
        };
    }
}

public static class GstItc
{
    public static GstItcEligibilityAssessment Assess(GstItcAssessmentRequest request)
    {
        var outcome = GstItcOutcome.Unresolved;
        string explanation = "No verified ITC rule applies. The accounting label is not an eligibility decision.";
        if (request.Rule is { Verified: true })
        {
            if (request.Rule.Blocked)
            {
                outcome = GstItcOutcome.Blocked;
                explanation = "The verified rule blocks this credit.";
            }
            else if (request.CapitalGoods && request.DepreciationClaimed && request.Rule.DepreciationBlocksItc)
            {
                outcome = GstItcOutcome.Restricted;
                explanation = "The verified rule restricts credit when depreciation is claimed.";
            }
            else
            {
                outcome = GstItcOutcome.Eligible;
                explanation = request.CapitalizedService
                    ? "The verified input-service rule allows the credit. Capitalization alone is not the decision."
                    : "The verified rule allows the credit.";
            }
        }

        var now = DateTimeOffset.UtcNow;
        return new GstItcEligibilityAssessment
        {
            Id = GstIds.New(),
            TenantId = request.TenantId,
            EntryId = request.SourceDocumentId,
            Outcome = outcome.ToString(),
            RuleReference = request.Rule?.SourceReference,
            EvidenceReference = request.AccountingNatureLabel,
            Explanation = explanation,
            CreatedAtUtc = now,
            CreatedBy = "gst-itc",
            UpdatedAtUtc = now,
            UpdatedBy = "gst-itc"
        };
    }

    public static GstCapitalDisposalResult AssessDisposal(GstCapitalDisposalRequest request)
    {
        if (request.Formula is null || !request.Formula.Verified || request.Formula.ReductionPointsPerQuarter is null || request.Formula.Method != GstCapitalDisposalMethod.HigherOfTaxOnValueOrReducedItc)
            return new GstCapitalDisposalResult { Outcome = GstItcOutcome.Unresolved, Explanation = "Capital-disposal tax stays unresolved until a verified formula and reduction points are supplied." };
        if (request.QuartersOrPart < 0)
            throw new GstValidationException("Quarters cannot be negative.");
        var reduced = request.OriginalItc - (request.OriginalItc * request.Formula.ReductionPointsPerQuarter.Value / 100m * request.QuartersOrPart);
        if (reduced < 0)
            reduced = 0;
        var payable = request.TaxOnTransactionValue > reduced ? request.TaxOnTransactionValue : reduced;
        return new GstCapitalDisposalResult
        {
            Outcome = GstItcOutcome.Eligible,
            TaxPayable = payable,
            ReducedItc = reduced,
            Explanation = "Tax payable is the higher of the tax on transaction value and the reduced ITC from the supplied formula."
        };
    }
}
