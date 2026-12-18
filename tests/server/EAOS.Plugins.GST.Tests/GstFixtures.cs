using EAOS.Plugins.GST;

namespace EAOS.Plugins.GST.Tests;

internal static class GstFixtures
{
    public static readonly DateOnly From = new(2026, 4, 1);
    public static readonly DateOnly To = new(2026, 9, 30);

    public static string GstinFor(string stateCode)
    {
        var body = stateCode + "ABCDE1234F1Z";
        return body + GstinNumber.CheckCharacter(body);
    }

    public static GstTaxRateComponent Component(string tenantId, string ruleId, GstTaxComponentType type, decimal rate) => new()
    {
        Id = GstIds.New(),
        TenantId = tenantId,
        RuleId = ruleId,
        ComponentType = type.ToString(),
        RatePercent = rate,
        CalculationBasis = nameof(GstCalculationBasis.TaxableValue),
        EffectiveFrom = From,
        CreatedAtUtc = DateTimeOffset.UtcNow,
        CreatedBy = "tester",
        UpdatedAtUtc = DateTimeOffset.UtcNow,
        UpdatedBy = "tester"
    };

    public static GstTaxBoundary Boundary(string tenantId, GstComparisonOperator comparison, decimal lower, decimal? upper = null, bool lowerInclusive = true, bool upperInclusive = true, GstValueBasis basis = GstValueBasis.PerUnit, GstValueTiming timing = GstValueTiming.BeforeDiscount) =>
        GstTaxBoundary.Create(tenantId, GstIds.New(), comparison, basis, timing, lower, upper, lowerInclusive, upperInclusive, "INR", 2);

    public static GstTaxCondition Condition(string tenantId, string ruleId, GstTaxBoundary? boundary, int order = 1) => new()
    {
        Id = GstIds.New(),
        TenantId = tenantId,
        RuleId = ruleId,
        EvaluationOrder = order,
        Boundary = boundary,
        ValueBasis = boundary?.ValueBasis,
        ValueTiming = boundary?.ValueTiming,
        ComparisonOperator = boundary?.ComparisonOperator,
        CreatedAtUtc = DateTimeOffset.UtcNow,
        CreatedBy = "tester",
        UpdatedAtUtc = DateTimeOffset.UtcNow,
        UpdatedBy = "tester"
    };

    public static GstTaxRule Rule(string tenantId, string setId, int priority, GstTaxTreatment treatment, GstSupplyScope scope, string? hsn, params GstTaxRateComponent[] components)
    {
        var id = GstIds.New();
        return new GstTaxRule
        {
            Id = id,
            TenantId = tenantId,
            RuleSetId = setId,
            Priority = priority,
            TaxTreatment = treatment.ToString(),
            SupplyScope = scope.ToString(),
            HsnSacCode = hsn,
            EffectiveFrom = From,
            EffectiveTo = To,
            SourceReference = "fixture-source",
            Components = components.Select(component => component with { RuleId = id }).ToArray(),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = "tester",
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedBy = "tester"
        };
    }

    public static GstTaxRule WithConditions(GstTaxRule rule, params GstTaxCondition[] conditions) =>
        rule with { Conditions = conditions.Select(condition => condition with { RuleId = rule.Id }).ToArray() };

    public static GstTaxRule WithPeriod(GstTaxRule rule, GstRatePeriod period) => rule with { RatePeriod = period.ToString() };

    public static GstTaxRuleSet Activate(string tenantId, string registrationId, params GstTaxRule[] rules)
    {
        var id = GstIds.New();
        var set = new GstTaxRuleSet
        {
            Id = id,
            TenantId = tenantId,
            GstRegistrationId = registrationId,
            Jurisdiction = "29",
            VersionNumber = 1,
            EffectiveFrom = From,
            EffectiveTo = To,
            PublicationState = nameof(GstPublicationState.Draft),
            VerificationState = nameof(GstVerificationState.Verified),
            SourceReference = "fixture-source",
            Rules = rules.Select(rule => rule with { RuleSetId = id }).ToArray(),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = "tester",
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedBy = "tester"
        };
        return set.Activate("tester");
    }

    public static GstTaxDeterminationRequest Request(string tenantId, string registrationId, DateOnly date, string place, decimal unit, string hsn = "610910", GstValueBasis _ = GstValueBasis.PerUnit, decimal discount = 0, decimal quantity = 1, bool? reverseCharge = null, bool consumed = false, bool supplied = true, string? label = null, GstValueFacts? values = null) =>
        new()
        {
            TenantId = tenantId,
            GstRegistrationId = registrationId,
            SupplierStateCode = "29",
            SourceDocumentType = "sales-invoice",
            SourceDocumentId = "invoice-1",
            SourceDocumentVersion = 3,
            TransactionDate = date,
            CurrencyCode = "INR",
            HsnSacCode = hsn,
            SupplyCategory = GstSupplyCategory.Goods,
            PlaceOfSupplyStateCode = place,
            RecipientType = GstRecipientType.Regular,
            ReverseChargeIndicated = reverseCharge,
            InternallyConsumed = consumed,
            SeparatelySupplied = supplied,
            AccountingNatureLabel = label,
            Values = values ?? new GstValueFacts { UnitValue = unit, LineValue = unit * quantity, DocumentValue = unit * quantity, Quantity = quantity, Discount = discount }
        };

    public static GstTaxCalculationRequest Calculation(GstTaxDeterminationResult determination, decimal unit, decimal discount = 0, GstPricingMode pricing = GstPricingMode.Exclusive, GstRoundingScope scope = GstRoundingScope.PerLine, int copies = 1, decimal quantity = 1)
    {
        var lines = Enumerable.Range(1, copies).Select(index => new GstTaxCalculationLine
        {
            SourceLineId = "line-" + index,
            Quantity = quantity,
            UnitValue = unit,
            Discount = discount,
            Pricing = pricing,
            DiscountTiming = GstValueTiming.AfterDiscount,
            Determination = determination with { SourceDocumentId = "invoice-1" }
        }).ToArray();
        return new GstTaxCalculationRequest
        {
            TenantId = determination.TenantId,
            GstRegistrationId = determination.GstRegistrationId ?? "",
            SourceDocumentType = "sales-invoice",
            SourceDocumentId = "invoice-1",
            SourceDocumentVersion = 3,
            RoundingScope = scope,
            Scale = 2,
            RoundingPolicy = GstRoundingPolicy.AwayFromZero,
            CurrencyCode = "INR",
            Lines = lines
        };
    }
}
