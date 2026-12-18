using EAOS.Plugins.GST;

namespace EAOS.Plugins.GST.Tests;

public class GstCalculationTests
{
    [Fact]
    public void Exclusive_inclusive_discount_and_rounding_are_reproducible()
    {
        var set = IntraSet();
        var determination = GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.From, "29", 100), [set]);
        var exclusive = GstTaxCalculation.Calculate(GstFixtures.Calculation(determination, 100, 10));
        Assert.Equal(90m, exclusive.TaxableValue);
        Assert.Equal(16.20m, exclusive.TaxAmount);
        Assert.Equal(106.20m, exclusive.GrossAmount);
        var inclusive = GstTaxCalculation.Calculate(GstFixtures.Calculation(determination, 118, pricing: GstPricingMode.Inclusive));
        Assert.Equal(100m, inclusive.TaxableValue);
        Assert.Equal(18m, inclusive.TaxAmount);
        Assert.Equal(118m, inclusive.GrossAmount);
        var again = GstTaxCalculation.Calculate(GstFixtures.Calculation(determination, 118, pricing: GstPricingMode.Inclusive));
        Assert.Equal(inclusive.TaxAmount, again.TaxAmount);
        var igst = GstFixtures.Activate("tenant-a", "reg-a", GstFixtures.Rule("tenant-a", "set", 1, GstTaxTreatment.Standard, GstSupplyScope.Any, "610910", GstFixtures.Component("tenant-a", "rule", GstTaxComponentType.Igst, 18)));
        var determined = GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.From, "27", 33.33m), [igst]);
        var rounded = GstTaxCalculation.Calculate(GstFixtures.Calculation(determined, 33.33m, scope: GstRoundingScope.PerDocument, copies: 2));
        Assert.Equal(12.00m, rounded.TaxAmount);
        Assert.Equal(0.0012m, rounded.RoundingDelta);
    }

    [Fact]
    public void Exempt_nil_and_zero_rated_calculate_no_tax()
    {
        foreach (var treatment in new[] { GstTaxTreatment.Exempt, GstTaxTreatment.NilRated, GstTaxTreatment.ZeroRated, GstTaxTreatment.NonGst })
        {
            var set = GstFixtures.Activate("tenant-a", "reg-a", GstFixtures.Rule("tenant-a", "set", 1, treatment, GstSupplyScope.Any, "610910"));
            var determination = GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.From, "27", 80), [set]);
            var result = GstTaxCalculation.Calculate(GstFixtures.Calculation(determination, 80));
            Assert.Equal(0m, result.TaxAmount);
            Assert.Equal(80m, result.TaxableValue);
        }
    }

    [Fact]
    public void Snapshot_keeps_the_original_rate_after_a_later_rule_change()
    {
        var set = IntraSet();
        var source = new GstSourceDocumentSnapshot
        {
            TenantId = "tenant-a",
            ApplicationId = "commerce",
            ApplicationInstanceId = "instance-a",
            SourceDocumentType = "sales-invoice",
            SourceDocumentId = "invoice-1",
            SourceDocumentVersion = 3,
            DocumentDate = GstFixtures.From,
            CurrencyCode = "INR",
            SupplierRegistrationReference = "reg-a",
            Lines = []
        };
        var before = source with { };
        var determination = GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.From, "29", 100), [set]);
        var calculation = GstTaxCalculation.Calculate(GstFixtures.Calculation(determination, 100));
        var snapshot = GstSnapshots.Create(GstFixtures.Calculation(determination, 100), calculation, null);
        var store = new GstSnapshotStore();
        store.Save(snapshot);
        var changed = set with { Rules = set.Rules.Select(rule => rule with { Components = rule.Components.Select(component => component with { RatePercent = 1m }).ToArray() }).ToArray() };
        var later = GstTaxDetermination.Evaluate(GstFixtures.Request("tenant-a", "reg-a", GstFixtures.From, "29", 100), [changed]);
        Assert.Equal(9m, snapshot.Components[0].RatePercent);
        Assert.Equal(1m, later.Components[0].RatePercent);
        Assert.Throws<GstValidationException>(() => store.Save(snapshot with { Id = GstIds.New(), TaxableValue = 1 }));
        Assert.Equal(snapshot.TaxableValue, store.Find("tenant-a", "reg-a", "sales-invoice", "invoice-1", 3)!.TaxableValue);
        Assert.Equal(before, source);
        var facts = GstAccountsPostingFacts.FromSnapshot(snapshot, GstFixtures.From, false);
        Assert.Equal(snapshot.Id, facts.TaxSnapshotId);
        Assert.Equal("tenant-a", facts.TenantId);
    }

    [Fact]
    public void Charges_are_not_taxable_without_a_verified_rule_and_allocation_balances()
    {
        var freight = new GstChargeLine { ChargeType = nameof(GstChargeKind.Freight), Description = "Freight", Amount = 100, CurrencyCode = "INR", ChargedBy = GstChargedBy.Supplier, OnSupplierInvoice = true, LinkedToPrincipalSupply = true, AllocationMethod = GstAllocationMethod.ProportionalTaxableValue };
        Assert.Equal(GstChargeTreatment.Unresolved, GstCharges.Decide(freight, null).Treatment);
        var included = GstCharges.Decide(freight, new GstChargeRule { Verified = true, SourceReference = "fixture-source", Treatment = GstChargeTreatment.IncludedInPrincipalValue });
        var allocation = GstCharges.Allocate("tenant-a", "snapshot-1", freight, included, [("line-1", 200), ("line-2", 300)], 2, GstRoundingPolicy.AwayFromZero);
        Assert.Equal([40m, 60m], allocation.Shares.Select(share => share.Amount).ToArray());
        var separate = GstCharges.Decide(freight, new GstChargeRule { Verified = true, SourceReference = "fixture-source", Treatment = GstChargeTreatment.SeparateSupply });
        Assert.Empty(GstCharges.Allocate("tenant-a", "snapshot-1", freight, separate, [("line-1", 1)], 2, GstRoundingPolicy.AwayFromZero).Shares);
        var pureAgent = freight with { ChargedBy = GstChargedBy.ThirdParty, OnSupplierInvoice = false, PureAgentConditionsMet = false };
        Assert.Equal(GstChargeTreatment.Unresolved, GstCharges.Decide(pureAgent, new GstChargeRule { Verified = true, SourceReference = "fixture-source", Treatment = GstChargeTreatment.ExcludedPureAgent }).Treatment);
        var recipient = freight with { ChargedBy = GstChargedBy.Recipient, OnSupplierInvoice = false };
        Assert.Equal(GstChargeTreatment.RecipientCost, GstCharges.Decide(recipient, new GstChargeRule { Verified = true, SourceReference = "fixture-source", Treatment = GstChargeTreatment.IncludedInPrincipalValue }).Treatment);
    }

    [Fact]
    public void Itc_and_capital_disposal_stay_unresolved_without_a_verified_rule()
    {
        var unresolved = GstItc.Assess(new GstItcAssessmentRequest { TenantId = "tenant-a", GstRegistrationId = "reg-a", SourceDocumentId = "invoice-1", AccountingNatureLabel = "machinery spare" });
        Assert.Equal(nameof(GstItcOutcome.Unresolved), unresolved.Outcome);
        var blocked = GstItc.Assess(new GstItcAssessmentRequest
        {
            TenantId = "tenant-a",
            GstRegistrationId = "reg-a",
            SourceDocumentId = "invoice-1",
            CapitalGoods = true,
            Rule = new GstItcEligibilityRule { Verified = true, SourceReference = "fixture-source", Blocked = true }
        });
        Assert.Equal(nameof(GstItcOutcome.Blocked), blocked.Outcome);
        var restricted = GstItc.Assess(new GstItcAssessmentRequest
        {
            TenantId = "tenant-a",
            GstRegistrationId = "reg-a",
            SourceDocumentId = "invoice-1",
            CapitalGoods = true,
            DepreciationClaimed = true,
            Rule = new GstItcEligibilityRule { Verified = true, SourceReference = "fixture-source", DepreciationBlocksItc = true }
        });
        Assert.Equal(nameof(GstItcOutcome.Restricted), restricted.Outcome);
        Assert.Equal(GstItcOutcome.Unresolved, GstItc.AssessDisposal(new GstCapitalDisposalRequest { OriginalItc = 100, TaxOnTransactionValue = 10, QuartersOrPart = 1 }).Outcome);
        var disposal = GstItc.AssessDisposal(new GstCapitalDisposalRequest
        {
            OriginalItc = 100,
            TaxOnTransactionValue = 10,
            QuartersOrPart = 1,
            Formula = new GstCapitalDisposalFormula { Verified = true, SourceReference = "fixture-source", Method = GstCapitalDisposalMethod.HigherOfTaxOnValueOrReducedItc, ReductionPointsPerQuarter = 5 }
        });
        Assert.Equal(95m, disposal.ReducedItc);
        Assert.Equal(95m, disposal.TaxPayable);
    }

    [Fact]
    public void Routes_returns_and_address_snapshots_follow_the_movement_facts()
    {
        var route = new GstRouteDistance
        {
            Id = "route-1",
            TenantId = "tenant-a",
            OriginAddressReference = "origin-a",
            DestinationAddressReference = "destination-a",
            Distance = 12,
            Source = "measured",
            IsActive = true,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = "owner",
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedBy = "owner"
        };
        Assert.Null(GstRoutes.Resolve([route], "origin-b", "destination-a"));
        Assert.Equal(12, GstRoutes.Resolve([route], "origin-a", "destination-a")!.Distance);
        var master = new { City = "Bengaluru" };
        var snapshot = new GstBusinessAddressSnapshot
        {
            Id = "address-1",
            TenantId = "tenant-a",
            SourceAddressReference = "address-master",
            AddressLines = "1 Road",
            City = master.City,
            StateCode = "29",
            PinCode = "560001",
            CountryCode = "IN",
            CapturedAtUtc = DateTimeOffset.UtcNow,
            Category = nameof(GstAddressCategory.Delivery),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CreatedBy = "owner",
            UpdatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedBy = "owner"
        };
        master = new { City = "Mysuru" };
        Assert.Equal("Bengaluru", snapshot.City);
        Assert.Equal(GstMovementDirection.Inward, GstMovement.ForReturn(GstReturnFlow.SalesReturn));
        Assert.Equal(GstMovementDirection.Outward, GstMovement.ForReturn(GstReturnFlow.PurchaseReturn));
        var original = GstMovementDirection.Outward;
        Assert.NotEqual(original, GstMovement.ForReturn(GstReturnFlow.SalesReturn));
    }

    private static GstTaxRuleSet IntraSet() =>
        GstFixtures.Activate("tenant-a", "reg-a", GstFixtures.Rule("tenant-a", "set", 1, GstTaxTreatment.Standard, GstSupplyScope.IntraState, "610910", GstFixtures.Component("tenant-a", "rule", GstTaxComponentType.Cgst, 9), GstFixtures.Component("tenant-a", "rule", GstTaxComponentType.Sgst, 9)));
}
