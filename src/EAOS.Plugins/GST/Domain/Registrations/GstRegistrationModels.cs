namespace EAOS.Plugins.GST;

/// <summary>
/// GST-specific attributes for an existing legal-entity reference.
/// EAOS already has firm identity. This record does not create a second legal-entity master.
/// </summary>
public sealed record GstLegalEntityProfile : GstRecord
{
    public required string LegalEntityReference { get; init; }

    public required string LegalName { get; init; }

    public string? PanReference { get; init; }

    public required string EntityStatus { get; init; }

    public static GstLegalEntityProfile Create(string tenantId, string legalEntityReference, string legalName, string? panReference, string createdBy)
    {
        var now = DateTimeOffset.UtcNow;
        var actor = GstText.Required(createdBy, "Actor");
        return new GstLegalEntityProfile
        {
            Id = GstIds.New(),
            TenantId = GstText.Required(tenantId, "Tenant id"),
            LegalEntityReference = GstText.Required(legalEntityReference, "Legal entity reference"),
            LegalName = GstText.Required(legalName, "Legal name"),
            PanReference = GstPanToken.Normalize(panReference),
            EntityStatus = "Active",
            CreatedAtUtc = now,
            CreatedBy = actor,
            UpdatedAtUtc = now,
            UpdatedBy = actor
        };
    }
}

public sealed record GstRegistration : GstRecord
{
    public required string LegalEntityReference { get; init; }

    public required string Gstin { get; init; }

    public required string StateCode { get; init; }

    public required string RegistrationType { get; init; }

    public required string Status { get; init; }

    public DateOnly EffectiveFrom { get; init; }

    public DateOnly? EffectiveTo { get; init; }

    public string? PrincipalPlaceReference { get; init; }

    public bool EnableEinvoice { get; init; }

    public bool EnableEwayBill { get; init; }

    public static GstRegistration Create(
        string tenantId,
        string legalEntityReference,
        string gstin,
        string stateCode,
        string registrationType,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        string? principalPlaceReference,
        string createdBy,
        bool enableEinvoice = false,
        bool enableEwayBill = false)
    {
        var parsed = GstinNumber.Parse(gstin);
        var state = GstText.Required(stateCode, "State code");
        if (!string.Equals(parsed.StateCode, state, StringComparison.Ordinal))
            throw new GstValidationException("GSTIN state code does not match the registration state.");
        if (effectiveTo is not null && effectiveTo.Value < effectiveFrom)
            throw new GstValidationException("Effective to is before effective from.");
        var now = DateTimeOffset.UtcNow;
        var actor = GstText.Required(createdBy, "Actor");
        return new GstRegistration
        {
            Id = GstIds.New(),
            TenantId = GstText.Required(tenantId, "Tenant id"),
            LegalEntityReference = GstText.Required(legalEntityReference, "Legal entity reference"),
            Gstin = parsed.Value,
            StateCode = state,
            RegistrationType = GstText.Required(registrationType, "Registration type"),
            Status = "Active",
            EffectiveFrom = effectiveFrom,
            EffectiveTo = effectiveTo,
            PrincipalPlaceReference = string.IsNullOrWhiteSpace(principalPlaceReference) ? null : principalPlaceReference.Trim(),
            EnableEinvoice = enableEinvoice,
            EnableEwayBill = enableEwayBill,
            CreatedAtUtc = now,
            CreatedBy = actor,
            UpdatedAtUtc = now,
            UpdatedBy = actor
        };
    }

    public bool IsEffectiveOn(DateOnly day) => day >= EffectiveFrom && (EffectiveTo is null || day <= EffectiveTo.Value);

    public GstRegistration WithCapabilities(bool enableEinvoice, bool enableEwayBill, string actor) => this with
    {
        EnableEinvoice = enableEinvoice,
        EnableEwayBill = enableEwayBill,
        UpdatedBy = GstText.Required(actor, "Actor"),
        UpdatedAtUtc = DateTimeOffset.UtcNow,
        Version = Version + 1
    };

    public void RequireCapability(string capability)
    {
        if (!string.Equals(Status, "Active", StringComparison.Ordinal))
            throw new GstValidationException("The GST registration is not active.");
        var enabled = capability switch
        {
            "e-invoice" => EnableEinvoice,
            "e-way-bill" => EnableEwayBill,
            _ => throw new GstValidationException("The GST capability is not recognized.")
        };
        if (!enabled)
            throw new GstValidationException("The GST registration does not have this capability enabled.");
    }
}

/// <summary>
/// Capability checks use the registration supplied by the caller.
/// When several registrations exist, this type does not choose one.
/// </summary>
public static class GstRegistrationCapabilities
{
    public static void Require(GstRegistration? registration, string capability)
    {
        if (registration is null)
            throw new GstValidationException("A GST registration must be supplied for this operation.");
        registration.RequireCapability(capability);
    }
}

public sealed record GstApplicationRegistration : GstRecord
{
    public required string GstRegistrationId { get; init; }

    public required string ApplicationId { get; init; }

    public DateOnly EffectiveFrom { get; init; }

    public DateOnly? EffectiveTo { get; init; }

    public bool Enabled { get; init; }
}

public sealed record GstConfiguration : GstRecord
{
    public required string GstRegistrationId { get; init; }

    public required string CurrencyCode { get; init; }

    public int RoundingScale { get; init; }

    public required string RoundingPolicy { get; init; }

    public string? PlaceOfSupplyPolicy { get; init; }
}

public sealed record GstAutomationSettings : GstRecord
{
    public required string GstRegistrationId { get; init; }

    public bool AutoGenerateEinvoice { get; init; }

    public bool AutoGenerateEwayBill { get; init; }

    public static GstAutomationSettings Create(string tenantId, string registrationId, string createdBy)
    {
        var now = DateTimeOffset.UtcNow;
        var actor = GstText.Required(createdBy, "Actor");
        return new GstAutomationSettings
        {
            Id = GstIds.New(),
            TenantId = GstText.Required(tenantId, "Tenant id"),
            GstRegistrationId = GstText.Required(registrationId, "GST registration id"),
            AutoGenerateEinvoice = false,
            AutoGenerateEwayBill = false,
            CreatedAtUtc = now,
            CreatedBy = actor,
            UpdatedAtUtc = now,
            UpdatedBy = actor
        };
    }

    public GstAutomationSettings EnableEinvoice(string actor) => this with
    {
        AutoGenerateEinvoice = true,
        UpdatedBy = GstText.Required(actor, "Actor"),
        UpdatedAtUtc = DateTimeOffset.UtcNow,
        Version = Version + 1
    };

    public GstAutomationSettings EnableEwayBill(string actor) => this with
    {
        AutoGenerateEwayBill = true,
        UpdatedBy = GstText.Required(actor, "Actor"),
        UpdatedAtUtc = DateTimeOffset.UtcNow,
        Version = Version + 1
    };
}

public sealed record GstRegistrationSeries : GstRecord
{
    public required string GstRegistrationId { get; init; }

    public required string DocumentType { get; init; }

    public required string SeriesCode { get; init; }

    public DateOnly EffectiveFrom { get; init; }

    public DateOnly? EffectiveTo { get; init; }
}

public sealed record GstBusinessAddressSnapshot : GstRecord
{
    public string? GstRegistrationId { get; init; }

    public required string SourceAddressReference { get; init; }

    public required string AddressLines { get; init; }

    public required string City { get; init; }

    public string? District { get; init; }

    public required string StateCode { get; init; }

    public required string PinCode { get; init; }

    public required string CountryCode { get; init; }

    public string? Gstin { get; init; }

    public string? Contact { get; init; }

    public DateTimeOffset CapturedAtUtc { get; init; }

    public required string Category { get; init; }
}

public sealed record GstHsnSacCode : GstRecord
{
    public required string Code { get; init; }

    public required string ClassificationType { get; init; }

    public required string Description { get; init; }

    public string? ParentCode { get; init; }

    public DateOnly EffectiveFrom { get; init; }

    public DateOnly? EffectiveTo { get; init; }

    public bool IsActive { get; init; }
}

public sealed record GstClassificationAttribute : GstRecord
{
    public required string HsnSacId { get; init; }

    public required string AttributeKey { get; init; }

    public required string AttributeValue { get; init; }

    public DateOnly EffectiveFrom { get; init; }

    public DateOnly? EffectiveTo { get; init; }
}

public sealed record GstNotification : GstRecord
{
    public required string Authority { get; init; }

    public required string ReferenceNumber { get; init; }

    public DateOnly? PublishedOn { get; init; }

    public DateOnly EffectiveFrom { get; init; }

    public DateOnly? EffectiveTo { get; init; }

    public required string SourceReference { get; init; }

    public required string VerificationState { get; init; }
}
