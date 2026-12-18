using EAOS.Plugins.GST;

namespace EAOS.Plugins.GST.Tests;

public class GstRegistrationTests
{
    [Fact]
    public void Gstin_checksum_and_state_are_enforced()
    {
        var gstin = GstinNumber.Parse(GstFixtures.GstinFor("29"));
        Assert.Equal("29", gstin.StateCode);
        Assert.Throws<GstValidationException>(() => GstinNumber.Parse(gstin.Value[..14] + (gstin.Value[14] == 'A' ? "B" : "A")));
        Assert.Throws<GstValidationException>(() => GstRegistration.Create("tenant-a", "firm-a", gstin.Value, "27", "regular", GstFixtures.From, null, null, "owner"));
        Assert.Throws<GstValidationException>(() => GstPanToken.Normalize("ABCDE1234F"));
    }

    [Fact]
    public void Tenant_isolation_preserves_string_ids_and_blocks_cross_tenant_mapping()
    {
        var book = new GstRegistrationBook(new GstAuditTrail());
        var registration = GstRegistration.Create("tenant-a", "firm-a", GstFixtures.GstinFor("29"), "29", "regular", GstFixtures.From, null, null, "owner");
        Assert.IsType<string>(registration.TenantId);
        book.Save(registration);
        Assert.Null(book.Find("tenant-b", registration.Id));
        Assert.Throws<GstTenantIsolationException>(() => book.Update("tenant-b", registration));
        Assert.Throws<GstTenantIsolationException>(() => book.Map("tenant-b", registration.Id, "commerce", "instance-b", GstFixtures.From, null, "owner"));
        var mapping = book.Map("tenant-a", registration.Id, "commerce", "instance-a", GstFixtures.From, null, "owner");
        Assert.Equal("tenant-a", mapping.TenantId);
        Assert.Equal("instance-a", mapping.ApplicationInstanceId);
        Assert.Empty(book.Mappings("tenant-b"));
    }

    [Fact]
    public void Overlapping_gstin_ranges_are_rejected_and_automation_switches_are_independent()
    {
        var book = new GstRegistrationBook(new GstAuditTrail());
        var first = GstRegistration.Create("tenant-a", "firm-a", GstFixtures.GstinFor("29"), "29", "regular", GstFixtures.From, GstFixtures.To, null, "owner");
        book.Save(first);
        var overlap = GstRegistration.Create("tenant-a", "firm-a", first.Gstin, "29", "regular", new DateOnly(2026, 5, 1), null, null, "owner");
        Assert.Throws<GstValidationException>(() => book.Save(overlap));
        var settings = GstAutomationSettings.Create("tenant-a", first.Id, "owner");
        Assert.False(settings.AutoGenerateEinvoice);
        Assert.False(settings.AutoGenerateEwayBill);
        var enabled = settings.EnableEinvoice("owner");
        Assert.True(enabled.AutoGenerateEinvoice);
        Assert.False(enabled.AutoGenerateEwayBill);
    }
}

public class GstTaxRuleTests
{
    [Fact]
    public void Effective_dates_include_boundaries_and_exclude_the_outside()
    {
        var set = StandardSet();
        Assert.Equal(nameof(GstDeterminationOutcome.ReviewRequired), GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", new DateOnly(2026, 3, 31), "29", 100), [set]).Outcome);
        Assert.Equal(nameof(GstDeterminationOutcome.Determined), GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.From, "29", 100), [set]).Outcome);
        Assert.Equal(nameof(GstDeterminationOutcome.Determined), GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.To, "29", 100), [set]).Outcome);
        Assert.Equal(nameof(GstDeterminationOutcome.ReviewRequired), GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", new DateOnly(2026, 10, 1), "29", 100), [set]).Outcome);
    }

    [Fact]
    public void Same_priority_overlap_is_rejected_and_a_lower_priority_number_wins()
    {
        var intra = GstFixtures.Rule("tenant-a", "set", 1, GstTaxTreatment.Standard, GstSupplyScope.IntraState, "610910", GstFixtures.Component("tenant-a", "rule", GstTaxComponentType.Cgst, 9));
        var copy = intra with { Id = GstIds.New() };
        Assert.Throws<GstValidationException>(() => GstFixtures.Activate("tenant-a", "reg-a", intra, copy));
        var exempt = GstFixtures.Rule("tenant-a", "set", 1, GstTaxTreatment.Exempt, GstSupplyScope.IntraState, "610910");
        var standard = GstFixtures.Rule("tenant-a", "set", 2, GstTaxTreatment.Standard, GstSupplyScope.IntraState, "610910", GstFixtures.Component("tenant-a", "rule", GstTaxComponentType.Cgst, 9), GstFixtures.Component("tenant-a", "rule", GstTaxComponentType.Sgst, 9));
        var set = GstFixtures.Activate("tenant-a", "reg-a", exempt, standard);
        var result = GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.From, "29", 100), [set]);
        Assert.Equal(nameof(GstTaxTreatment.Exempt), result.TaxTreatment);
    }

    [Fact]
    public void Threshold_operators_are_explicit()
    {
        var boundary = GstFixtures.Boundary("tenant-a", GstComparisonOperator.Lt, 2500);
        Assert.False(GstBoundaryComparer.Matches(boundary, 2500));
        Assert.True(GstBoundaryComparer.Matches(boundary with { ComparisonOperator = nameof(GstComparisonOperator.Lte) }, 2500));
        Assert.False(GstBoundaryComparer.Matches(boundary with { ComparisonOperator = nameof(GstComparisonOperator.Gt) }, 2500));
        Assert.True(GstBoundaryComparer.Matches(boundary with { ComparisonOperator = nameof(GstComparisonOperator.Gte) }, 2500));
        Assert.True(GstBoundaryComparer.Matches(boundary with { ComparisonOperator = nameof(GstComparisonOperator.Eq) }, 2500));
        Assert.False(GstBoundaryComparer.Matches(GstFixtures.Boundary("tenant-a", GstComparisonOperator.Between, 0, 2500, true, false), 2500));
        Assert.True(GstBoundaryComparer.Matches(GstFixtures.Boundary("tenant-a", GstComparisonOperator.Between, 0, 2500, true, true), 2500));
        Assert.Throws<GstValidationException>(() => GstTaxBoundary.Create("tenant-a", "condition-1", (GstComparisonOperator)0, GstValueBasis.PerUnit, GstValueTiming.BeforeDiscount, 1, null, true, true, "INR", 2));
        Assert.Throws<GstValidationException>(() => GstTaxBoundary.Create("tenant-a", "condition-1", GstComparisonOperator.Lt, (GstValueBasis)0, GstValueTiming.BeforeDiscount, 1, null, true, true, "INR", 2));
    }

    [Fact]
    public void Supply_scope_selects_components_and_unverified_rules_stay_inactive()
    {
        var intra = GstFixtures.Rule("tenant-a", "set", 1, GstTaxTreatment.Standard, GstSupplyScope.IntraState, "610910", GstFixtures.Component("tenant-a", "rule", GstTaxComponentType.Cgst, 9), GstFixtures.Component("tenant-a", "rule", GstTaxComponentType.Sgst, 9));
        var inter = GstFixtures.Rule("tenant-a", "set", 1, GstTaxTreatment.Standard, GstSupplyScope.InterState, "610910", GstFixtures.Component("tenant-a", "rule", GstTaxComponentType.Igst, 18));
        var set = GstFixtures.Activate("tenant-a", "reg-a", intra, inter);
        var inside = GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.From, "29", 100), [set]);
        var outside = GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.From, "27", 100), [set]);
        Assert.Equal([nameof(GstTaxComponentType.Cgst), nameof(GstTaxComponentType.Sgst)], inside.Components.Select(item => item.ComponentType).ToArray());
        Assert.Equal(nameof(GstTaxComponentType.Igst), Assert.Single(outside.Components).ComponentType);
        var forced = set with { VerificationState = nameof(GstVerificationState.Unverified) };
        Assert.Equal(nameof(GstDeterminationOutcome.ReviewRequired), GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.From, "29", 100), [forced]).Outcome);
        Assert.Equal(nameof(GstDeterminationOutcome.ReviewRequired), GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.From, "", 100), [set]).Outcome);
        var otherTenant = set with { TenantId = "tenant-b" };
        Assert.Equal(nameof(GstDeterminationOutcome.ReviewRequired), GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.From, "29", 100), [otherTenant]).Outcome);
    }

    [Fact]
    public void Value_band_and_per_unit_basis_select_the_matching_rule()
    {
        var low = GstFixtures.WithConditions(
            GstFixtures.Rule("tenant-a", "set", 1, GstTaxTreatment.Standard, GstSupplyScope.IntraState, "610910", GstFixtures.Component("tenant-a", "rule", GstTaxComponentType.Cgst, 2)),
            GstFixtures.Condition("tenant-a", "rule", GstFixtures.Boundary("tenant-a", GstComparisonOperator.Lte, 2500)));
        var high = GstFixtures.WithConditions(
            GstFixtures.Rule("tenant-a", "set", 1, GstTaxTreatment.Standard, GstSupplyScope.IntraState, "610910", GstFixtures.Component("tenant-a", "rule", GstTaxComponentType.Cgst, 6)),
            GstFixtures.Condition("tenant-a", "rule", GstFixtures.Boundary("tenant-a", GstComparisonOperator.Gt, 2500)));
        var set = GstFixtures.Activate("tenant-a", "reg-a", low, high);
        var result = GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.From, "29", 2500), [set]);
        Assert.Equal(2m, Assert.Single(result.Components).RatePercent);
        Assert.Equal(2500m, result.QualifyingValue);
    }

    [Fact]
    public void Rate_change_uses_supplied_matrix_and_missing_evidence_is_a_review()
    {
        var before = GstFixtures.WithPeriod(GstFixtures.Rule("tenant-a", "set", 1, GstTaxTreatment.Standard, GstSupplyScope.Any, "610910", GstFixtures.Component("tenant-a", "rule", GstTaxComponentType.Igst, 5)), GstRatePeriod.BeforeChange);
        var after = GstFixtures.WithPeriod(GstFixtures.Rule("tenant-a", "set", 1, GstTaxTreatment.Standard, GstSupplyScope.Any, "610910", GstFixtures.Component("tenant-a", "rule", GstTaxComponentType.Igst, 12)), GstRatePeriod.AfterChange);
        var matrix = new GstRateChangeMatrix
        {
            ChangeEffectiveDate = new DateOnly(2026, 6, 1),
            Verified = true,
            RequiredEvidence = [GstEvidenceKind.Dispatch],
            Clauses = [new GstRateChangeClause { Evidence = GstEvidenceKind.Dispatch, Position = GstDatePosition.Before, Period = GstRatePeriod.BeforeChange }]
        };
        var set = GstFixtures.Activate("tenant-a", "reg-a", before, after) with { RateChange = matrix };
        var missing = GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", new DateOnly(2026, 6, 15), "27", 100), [set]);
        Assert.Equal(nameof(GstDeterminationOutcome.ReviewRequired), missing.Outcome);
        var request = GstFixtures.Request("tenant-a", "reg-a", new DateOnly(2026, 6, 15), "27", 100) with
        {
            TimeOfSupplyEvidence = [new GstTimeOfSupplyEvidenceInput { Kind = GstEvidenceKind.Dispatch, OccurredOn = new DateOnly(2026, 5, 1) }]
        };
        Assert.Equal(5m, Assert.Single(GstTaxDetermination.Evaluate(request, [set]).Components).RatePercent);
        var opposite = matrix with
        {
            Clauses = [new GstRateChangeClause { Evidence = GstEvidenceKind.Dispatch, Position = GstDatePosition.Before, Period = GstRatePeriod.AfterChange }]
        };
        Assert.Equal(12m, Assert.Single(GstTaxDetermination.Evaluate(request, [set with { RateChange = opposite }]).Components).RatePercent);
    }

    [Fact]
    public void Reverse_charge_contradiction_and_internal_consumption_do_not_guess()
    {
        var standard = StandardSet();
        var contradicted = GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.From, "29", 100, reverseCharge: true), [standard]);
        Assert.Equal(nameof(GstDeterminationOutcome.ReviewRequired), contradicted.Outcome);
        var consumed = GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.From, "29", 100, consumed: true, supplied: false, label: "stationery"), [standard]);
        Assert.Equal(nameof(GstDeterminationOutcome.NotASupply), consumed.Outcome);
        Assert.Contains("not a tax rate", consumed.Explanation, StringComparison.Ordinal);
        var supplied = GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.From, "29", 100, label: "stationery"), [standard]);
        Assert.Equal(nameof(GstDeterminationOutcome.Determined), supplied.Outcome);
        Assert.Contains("not a tax rate", supplied.Explanation, StringComparison.Ordinal);
    }

    private static GstTaxRuleSet StandardSet()
    {
        var rule = GstFixtures.Rule("tenant-a", "set", 1, GstTaxTreatment.Standard, GstSupplyScope.IntraState, "610910", GstFixtures.Component("tenant-a", "rule", GstTaxComponentType.Cgst, 9), GstFixtures.Component("tenant-a", "rule", GstTaxComponentType.Sgst, 9));
        return GstFixtures.Activate("tenant-a", "reg-a", rule);
    }
}
