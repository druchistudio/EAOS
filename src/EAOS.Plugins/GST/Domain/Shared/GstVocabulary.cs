namespace EAOS.Plugins.GST;

public enum GstVerificationState { Unverified = 1, Verified = 2 }

public enum GstPublicationState { Draft = 1, Active = 2, Retired = 3 }

public enum GstSupplyCategory { Goods = 1, Services = 2, Composite = 3, Mixed = 4 }

public enum GstSupplyScope { Any = 1, IntraState = 2, InterState = 3 }

public enum GstRecipientType { Regular = 1, Composition = 2, Unregistered = 3, Sez = 4, Export = 5, Government = 6 }

public enum GstTaxTreatment { Standard = 1, Exempt = 2, NilRated = 3, ZeroRated = 4, NonGst = 5, Export = 6, Sez = 7, ReverseCharge = 8 }

public enum GstTaxComponentType { Cgst = 1, Sgst = 2, Utgst = 3, Igst = 4, Cess = 5 }

public enum GstCalculationBasis { TaxableValue = 1 }

public enum GstValueBasis { PerUnit = 1, PerItem = 2, PerLine = 3, PerServiceOccurrence = 4, PerRoomNight = 5, PerConsignment = 6, DocumentTotal = 7 }

public enum GstComparisonOperator { Lt = 1, Lte = 2, Gt = 3, Gte = 4, Eq = 5, Between = 6 }

public enum GstValueTiming { BeforeDiscount = 1, AfterDiscount = 2, BeforeChargeAllocation = 3, AfterChargeAllocation = 4 }

public enum GstRoundingPolicy { ToEven = 1, AwayFromZero = 2, TowardZero = 3, TowardPositiveInfinity = 4, TowardNegativeInfinity = 5 }

public enum GstRoundingScope { PerLine = 1, PerDocument = 2 }

public enum GstPricingMode { Exclusive = 1, Inclusive = 2 }

public enum GstDeterminationOutcome { Determined = 1, ReviewRequired = 2, NotASupply = 3, Ambiguous = 4, Invalid = 5 }

public enum GstRatePeriod { BeforeChange = 1, AfterChange = 2 }

public enum GstEvidenceKind { Invoice = 1, Supply = 2, Payment = 3, Dispatch = 4, Delivery = 5, Contract = 6 }

public enum GstDatePosition { Before = 1, On = 2, After = 3 }

public enum GstDocumentKind { Invoice = 1, CreditNote = 2, DebitNote = 3, Advance = 4 }

public enum GstChargeKind { Freight = 1, Packing = 2, Loading = 3, Handling = 4, Insurance = 5, Commission = 6, Other = 7 }

public enum GstChargedBy { Supplier = 1, Transporter = 2, ThirdParty = 3, Recipient = 4 }

public enum GstChargeTreatment { Unresolved = 1, IncludedInPrincipalValue = 2, SeparateSupply = 3, ExcludedPureAgent = 4, RecipientCost = 5 }

public enum GstAllocationMethod { Direct = 1, ProportionalTaxableValue = 2, Quantity = 3, Weight = 4, Volume = 5, Manual = 6 }

public enum GstItcOutcome { Unresolved = 1, Eligible = 2, Blocked = 3, Restricted = 4 }

public enum GstCapitalDisposalMethod { HigherOfTaxOnValueOrReducedItc = 1 }

public enum GstProviderJobState
{
    Queued = 1,
    Validating = 2,
    ReadyToSubmit = 3,
    Submitting = 4,
    Succeeded = 5,
    ValidationFailed = 6,
    ProviderRejected = 7,
    RetryScheduled = 8,
    OutcomeUnknown = 9,
    Cancelled = 10,
    RequiresManualReview = 11
}

public enum GstExecutionHost { EaosServer = 1, Browser = 2, Desktop = 3, Mobile = 4 }

public enum GstMovementDirection { Outward = 1, Inward = 2 }

public enum GstReturnFlow { SalesReturn = 1, PurchaseReturn = 2 }

public enum GstAddressCategory { RegisteredOffice = 1, Billing = 2, Branch = 3, Factory = 4, Warehouse = 5, ConstructionSite = 6, Delivery = 7, Other = 8 }

public enum GstClassificationKind { Hsn = 1, Sac = 2 }

public enum GstTransportMode { Road = 1, Rail = 2, Air = 3, Ship = 4 }

public enum GstProviderOperation { GenerateEInvoice = 1, GenerateEWayBill = 2, SubmitReturn = 3, GetDocumentStatus = 4 }
