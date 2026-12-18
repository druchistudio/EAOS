namespace EAOS.Plugins.GST;

public sealed record GstTaxRateComponent : GstRecord
{
    public required string RuleId { get; init; }

    public required string ComponentType { get; init; }

    public decimal RatePercent { get; init; }

    public required string CalculationBasis { get; init; }

    public DateOnly EffectiveFrom { get; init; }

    public DateOnly? EffectiveTo { get; init; }
}

public sealed record GstTaxBoundary : GstRecord
{
    public required string ConditionId { get; init; }

    public decimal LowerAmount { get; init; }

    public decimal? UpperAmount { get; init; }

    public required string CurrencyCode { get; init; }

    public required string ComparisonOperator { get; init; }

    public bool LowerInclusive { get; init; }

    public bool UpperInclusive { get; init; }

    public required string ValueBasis { get; init; }

    public required string ValueTiming { get; init; }

    public int RoundingScale { get; init; }

    public static GstTaxBoundary Create(
        string tenantId,
        string conditionId,
        GstComparisonOperator comparison,
        GstValueBasis basis,
        GstValueTiming timing,
        decimal lower,
        decimal? upper,
        bool lowerInclusive,
        bool upperInclusive,
        string currencyCode,
        int roundingScale)
    {
        if (!Enum.IsDefined(comparison))
            throw new GstValidationException("A threshold requires a comparison operator.");
        if (!Enum.IsDefined(basis))
            throw new GstValidationException("A threshold requires a value basis.");
        if (!Enum.IsDefined(timing))
            throw new GstValidationException("A threshold requires a value timing.");
        if (string.IsNullOrWhiteSpace(currencyCode))
            throw new GstValidationException("A threshold requires a currency.");
        if (comparison == GstComparisonOperator.Between && upper is null)
            throw new GstValidationException("A range threshold requires an upper amount.");
        if (roundingScale is < 0 or > 6)
            throw new GstValidationException("Threshold rounding scale is not valid.");
        return new GstTaxBoundary
        {
            Id = GstIds.New(),
            TenantId = GstText.Required(tenantId, "Tenant id"),
            ConditionId = GstText.Required(conditionId, "Condition id"),
            LowerAmount = lower,
            UpperAmount = upper,
            CurrencyCode = currencyCode.Trim().ToUpperInvariant(),
            ComparisonOperator = comparison.ToString(),
            LowerInclusive = lowerInclusive,
            UpperInclusive = upperInclusive,
            ValueBasis = basis.ToString(),
            ValueTiming = timing.ToString(),
            RoundingScale = roundingScale,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = "rule",
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedBy = "rule"
        };
    }
}

public sealed record GstTaxCondition : GstRecord
{
    public required string RuleId { get; init; }

    public string? AttributeKey { get; init; }

    public string? ComparisonOperator { get; init; }

    public string? ComparisonValue { get; init; }

    public string? ValueBasis { get; init; }

    public string? ValueTiming { get; init; }

    public int EvaluationOrder { get; init; }

    public GstTaxBoundary? Boundary { get; init; }
}

public sealed record GstRateChangeClause
{
    public GstEvidenceKind Evidence { get; init; }

    public GstDatePosition Position { get; init; }

    public GstRatePeriod Period { get; init; }
}

public sealed record GstRateChangeMatrix
{
    public DateOnly ChangeEffectiveDate { get; init; }

    public bool Verified { get; init; }

    public IReadOnlyList<GstEvidenceKind> RequiredEvidence { get; init; } = [];

    public IReadOnlyList<GstRateChangeClause> Clauses { get; init; } = [];
}

public sealed record GstTaxRule : GstRecord
{
    public required string RuleSetId { get; init; }

    public int Priority { get; init; }

    public required string TaxTreatment { get; init; }

    public required string SupplyScope { get; init; }

    public string? HsnSacCode { get; init; }

    public string? SupplyCategory { get; init; }

    public string? RecipientType { get; init; }

    public string? RatePeriod { get; init; }

    public DateOnly EffectiveFrom { get; init; }

    public DateOnly? EffectiveTo { get; init; }

    public required string SourceReference { get; init; }

    public IReadOnlyList<GstTaxCondition> Conditions { get; init; } = [];

    public IReadOnlyList<GstTaxRateComponent> Components { get; init; } = [];

    public bool IsEffectiveOn(DateOnly day) => day >= EffectiveFrom && (EffectiveTo is null || day <= EffectiveTo.Value);
}

public sealed record GstTaxRuleSet : GstRecord
{
    public required string GstRegistrationId { get; init; }

    public required string Jurisdiction { get; init; }

    public int VersionNumber { get; init; }

    public DateOnly EffectiveFrom { get; init; }

    public DateOnly? EffectiveTo { get; init; }

    public string? NotificationId { get; init; }

    public required string PublicationState { get; init; }

    public required string VerificationState { get; init; }

    public required string SourceReference { get; init; }

    public GstRateChangeMatrix? RateChange { get; init; }

    public IReadOnlyList<GstTaxRule> Rules { get; init; } = [];

    public bool IsEffectiveOn(DateOnly day) => day >= EffectiveFrom && (EffectiveTo is null || day <= EffectiveTo.Value);

    public GstTaxRuleSet Activate(string actor)
    {
        if (!string.Equals(VerificationState, nameof(GstVerificationState.Verified), StringComparison.Ordinal))
            throw new GstValidationException("An unverified statutory rule set stays inactive.");
        if (string.IsNullOrWhiteSpace(SourceReference))
            throw new GstValidationException("An active rule set requires a source reference.");
        GstTaxRuleIntegrity.EnsureReady(Rules);
        return this with
        {
            PublicationState = nameof(GstPublicationState.Active),
            UpdatedBy = GstText.Required(actor, "Actor"),
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            Version = Version + 1
        };
    }
}

public static class GstTaxRuleIntegrity
{
    public static void EnsureReady(IReadOnlyList<GstTaxRule> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        if (rules.Count == 0)
            throw new GstValidationException("A rule set requires at least one rule.");
        foreach (var rule in rules)
            EnsureRule(rule);
        EnsureNoOverlap(rules);
    }

    public static void EnsureRule(GstTaxRule rule)
    {
        if (rule.Priority < 1)
            throw new GstValidationException("Rule priority must be 1 or greater.");
        if (!Enum.TryParse<GstTaxTreatment>(rule.TaxTreatment, out var treatment) || !Enum.IsDefined(treatment))
            throw new GstValidationException("Tax treatment is not valid.");
        if (!Enum.TryParse<GstSupplyScope>(rule.SupplyScope, out var scope) || !Enum.IsDefined(scope))
            throw new GstValidationException("Supply scope is not valid.");
        if (string.IsNullOrWhiteSpace(rule.SourceReference))
            throw new GstValidationException("A tax rule requires a source reference.");
        if (rule.EffectiveTo is not null && rule.EffectiveTo.Value < rule.EffectiveFrom)
            throw new GstValidationException("Rule effective to is before effective from.");
        foreach (var condition in rule.Conditions)
            EnsureCondition(condition);
        var zeroRated = treatment is GstTaxTreatment.Exempt or GstTaxTreatment.NilRated or GstTaxTreatment.ZeroRated or GstTaxTreatment.NonGst;
        if (zeroRated && rule.Components.Count > 0)
            throw new GstValidationException("Exempt, nil, zero-rated, and non-GST rules cannot carry a rate component.");
        if (treatment is GstTaxTreatment.Standard or GstTaxTreatment.ReverseCharge)
        {
            if (rule.Components.Count == 0)
                throw new GstValidationException("A standard or reverse-charge rule requires explicit rate components.");
        }

        foreach (var component in rule.Components)
        {
            if (!Enum.TryParse<GstTaxComponentType>(component.ComponentType, out var componentType) || !Enum.IsDefined(componentType))
                throw new GstValidationException("Tax component type is not valid.");
            if (!Enum.TryParse<GstCalculationBasis>(component.CalculationBasis, out var basis) || !Enum.IsDefined(basis))
                throw new GstValidationException("Tax calculation basis is not valid.");
            if (component.RatePercent < 0)
                throw new GstValidationException("A tax rate cannot be negative.");
        }
    }

    public static void EnsureCondition(GstTaxCondition condition)
    {
        var hasAttribute = !string.IsNullOrWhiteSpace(condition.AttributeKey);
        if (condition.Boundary is null && !hasAttribute)
            throw new GstValidationException("A condition requires a comparison operator and a basis or attribute.");
        if (hasAttribute)
        {
            if (!string.Equals(condition.ComparisonOperator, nameof(GstComparisonOperator.Eq), StringComparison.Ordinal))
                throw new GstValidationException("An attribute condition requires an equality operator.");
            if (string.IsNullOrWhiteSpace(condition.ComparisonValue))
                throw new GstValidationException("An attribute condition requires a comparison value.");
        }

        if (condition.Boundary is not null)
            EnsureBoundary(condition.Boundary);
    }

    public static void EnsureBoundary(GstTaxBoundary boundary)
    {
        if (!Enum.TryParse<GstComparisonOperator>(boundary.ComparisonOperator, out var comparison) || !Enum.IsDefined(comparison))
            throw new GstValidationException("A threshold requires a comparison operator.");
        if (!Enum.TryParse<GstValueBasis>(boundary.ValueBasis, out var basis) || !Enum.IsDefined(basis))
            throw new GstValidationException("A threshold requires a value basis.");
        if (!Enum.TryParse<GstValueTiming>(boundary.ValueTiming, out var timing) || !Enum.IsDefined(timing))
            throw new GstValidationException("A threshold requires a value timing.");
        if (string.IsNullOrWhiteSpace(boundary.CurrencyCode))
            throw new GstValidationException("A threshold requires a currency.");
        if (comparison == GstComparisonOperator.Between && boundary.UpperAmount is null)
            throw new GstValidationException("A range threshold requires an upper amount.");
    }

    public static void EnsureNoOverlap(IReadOnlyList<GstTaxRule> rules)
    {
        for (var left = 0; left < rules.Count; left++)
        {
            for (var right = left + 1; right < rules.Count; right++)
            {
                if (rules[left].Priority == rules[right].Priority && CouldBothMatch(rules[left], rules[right]))
                    throw new GstValidationException("Overlapping rules share a priority. Assign a deterministic priority.");
            }
        }
    }

    private static bool CouldBothMatch(GstTaxRule left, GstTaxRule right)
    {
        if (!DatesOverlap(left.EffectiveFrom, left.EffectiveTo, right.EffectiveFrom, right.EffectiveTo))
            return false;
        if (left.HsnSacCode is not null && right.HsnSacCode is not null && !string.Equals(left.HsnSacCode, right.HsnSacCode, StringComparison.Ordinal))
            return false;
        if (left.SupplyCategory is not null && right.SupplyCategory is not null && !string.Equals(left.SupplyCategory, right.SupplyCategory, StringComparison.Ordinal))
            return false;
        if (!string.Equals(left.SupplyScope, nameof(GstSupplyScope.Any), StringComparison.Ordinal)
            && !string.Equals(right.SupplyScope, nameof(GstSupplyScope.Any), StringComparison.Ordinal)
            && !string.Equals(left.SupplyScope, right.SupplyScope, StringComparison.Ordinal))
            return false;
        if (left.RatePeriod is not null && right.RatePeriod is not null && !string.Equals(left.RatePeriod, right.RatePeriod, StringComparison.Ordinal))
            return false;
        return BoundariesCouldOverlap(left, right);
    }

    private static bool BoundariesCouldOverlap(GstTaxRule left, GstTaxRule right)
    {
        var leftBoundaries = left.Conditions.Where(item => item.Boundary is not null).Select(item => item.Boundary!).ToArray();
        var rightBoundaries = right.Conditions.Where(item => item.Boundary is not null).Select(item => item.Boundary!).ToArray();
        if (leftBoundaries.Length == 0 || rightBoundaries.Length == 0)
            return true;
        foreach (var first in leftBoundaries)
        {
            foreach (var second in rightBoundaries)
            {
                if (!string.Equals(first.ValueBasis, second.ValueBasis, StringComparison.Ordinal) || !string.Equals(first.ValueTiming, second.ValueTiming, StringComparison.Ordinal))
                    return true;
                if (IntervalsOverlap(first, second))
                    return true;
            }
        }

        return false;
    }

    private static bool IntervalsOverlap(GstTaxBoundary left, GstTaxBoundary right)
    {
        var first = Interval(left);
        var second = Interval(right);
        return first.Lower < second.Upper && second.Lower < first.Upper
            || (first.Lower == second.Upper && first.LowerInclusive && second.UpperInclusive)
            || (second.Lower == first.Upper && second.LowerInclusive && first.UpperInclusive);
    }

    private static (decimal Lower, bool LowerInclusive, decimal Upper, bool UpperInclusive) Interval(GstTaxBoundary boundary)
    {
        var comparison = Enum.Parse<GstComparisonOperator>(boundary.ComparisonOperator);
        const decimal negative = decimal.MinValue / 2;
        const decimal positive = decimal.MaxValue / 2;
        return comparison switch
        {
            GstComparisonOperator.Lt => (negative, false, boundary.LowerAmount, false),
            GstComparisonOperator.Lte => (negative, false, boundary.LowerAmount, true),
            GstComparisonOperator.Gt => (boundary.LowerAmount, false, positive, false),
            GstComparisonOperator.Gte => (boundary.LowerAmount, true, positive, false),
            GstComparisonOperator.Eq => (boundary.LowerAmount, true, boundary.LowerAmount, true),
            GstComparisonOperator.Between => (boundary.LowerAmount, boundary.LowerInclusive, boundary.UpperAmount!.Value, boundary.UpperInclusive),
            _ => throw new GstValidationException("A threshold requires a comparison operator.")
        };
    }

    private static bool DatesOverlap(DateOnly leftFrom, DateOnly? leftTo, DateOnly rightFrom, DateOnly? rightTo)
    {
        var leftEnd = leftTo ?? DateOnly.MaxValue;
        var rightEnd = rightTo ?? DateOnly.MaxValue;
        return leftFrom <= rightEnd && rightFrom <= leftEnd;
    }
}

public static class GstBoundaryComparer
{
    public static bool Matches(GstTaxBoundary boundary, decimal value)
    {
        GstTaxRuleIntegrity.EnsureBoundary(boundary);
        var comparison = Enum.Parse<GstComparisonOperator>(boundary.ComparisonOperator);
        return comparison switch
        {
            GstComparisonOperator.Lt => value < boundary.LowerAmount,
            GstComparisonOperator.Lte => value <= boundary.LowerAmount,
            GstComparisonOperator.Gt => value > boundary.LowerAmount,
            GstComparisonOperator.Gte => value >= boundary.LowerAmount,
            GstComparisonOperator.Eq => value == boundary.LowerAmount,
            GstComparisonOperator.Between => (boundary.LowerInclusive ? value >= boundary.LowerAmount : value > boundary.LowerAmount)
                && (boundary.UpperInclusive ? value <= boundary.UpperAmount!.Value : value < boundary.UpperAmount!.Value),
            _ => false
        };
    }
}
