using EAOS.Contracts.Identity;

namespace EAOS.Contracts.Modules;

/// <summary>
/// Stable module identity. Independent of display name and module version.
/// Character rules match the accepted platform identifiers. This is not a plugin id.
/// </summary>
public readonly record struct ModuleId
{
    private ModuleId(string value) => Value = value;
    public string Value { get; }
    public bool IsAssigned => Value is not null;
    public static ModuleId Parse(string? value) => new(PlatformIdentifier.Require(value, "Module id"));
    public override string ToString() => Value ?? "";
}

/// <summary>
/// Version of one module. Independent of application, plugin, metadata, composition, and migration versions.
/// </summary>
public readonly record struct ModuleVersion
{
    private ModuleVersion(SemanticVersion value) => Value = value;
    public SemanticVersion Value { get; }
    public bool IsAssigned => Value is not null;
    public static ModuleVersion Parse(string? text) => new(SemanticVersion.Parse(text, "Module version"));
    public override string ToString() => Value?.ToString() ?? "";
}

/// <summary>
/// Discovery category from the approved commerce module architecture.
/// A category does not restrict compatible cross-industry selection.
/// </summary>
public enum ModuleCategory
{
    Foundational = 1,
    Operational = 2,
    IndustrySpecific = 3,
    Integration = 4
}

/// <summary>How a module publisher is governed. This does not certify or trust the publisher.</summary>
public enum ModulePublisherClassification
{
    FirstParty = 1,
    CertifiedThirdParty = 2,
    PrivateOrganization = 3
}

/// <summary>Whether a declared domain event is published or consumed. This does not dispatch the event.</summary>
public enum DomainEventParticipation
{
    Published = 1,
    Consumed = 2
}

/// <summary>
/// Assignable permission catalogue from the accepted product specification.
/// GlobalAccess and UnauthorisedAccess remain operation objects and are not module permissions.
/// View and CreateSubviews are not permissions. Declaring a permission does not grant it.
/// </summary>
public enum ModulePermission
{
    Read = 1,
    VisibleInMenu = 2,
    Create = 3,
    Update = 4,
    Delete = 5,
    Print = 6,
    Import = 7,
    Export = 8,
    Share = 9,
    UiCustomization = 10
}

/// <summary>Whether the module requires an entitlement or provides one. This does not grant the entitlement.</summary>
public enum EntitlementRole
{
    Requires = 1,
    Provides = 2
}

/// <summary>Declared synchronization requirement. This does not synchronize data.</summary>
public enum OfflineSyncRequirement
{
    None = 1,
    OnReconnect = 2,
    Continuous = 3
}

/// <summary>How the module is licensed for combined-subscription metadata. This does not start a subscription.</summary>
public enum ModuleLicenseModel
{
    Included = 1,
    Subscription = 2,
    PrivateOrganization = 3
}

/// <summary>
/// A required module dependency and the semantic version range it accepts.
/// This is a declaration. It does not resolve, install, or activate the dependency.
/// </summary>
public readonly record struct ModuleDependencyDeclaration
{
    public ModuleDependencyDeclaration(ModuleId moduleId, SemanticVersionRange versionRange)
    {
        if (!moduleId.IsAssigned)
            throw new ArgumentException("Module dependency requires a module id.", nameof(moduleId));
        ArgumentNullException.ThrowIfNull(versionRange);
        ModuleId = moduleId;
        VersionRange = versionRange;
    }

    public ModuleId ModuleId { get; }
    public SemanticVersionRange VersionRange { get; }
    public bool IsAssigned => ModuleId.IsAssigned && VersionRange is not null;
}

/// <summary>
/// Database boundary owned by the declaring module, and the migrations that belong to that boundary.
/// The boundary id is a stable identifier. It is not a connection string, catalog, or another module's tables.
/// Declaring ownership does not apply migrations.
/// </summary>
public sealed class DatabaseOwnershipDeclaration
{
    private DatabaseOwnershipDeclaration(string schemaBoundaryId, IReadOnlyList<DatabaseMigrationVersion> migrations)
    {
        SchemaBoundaryId = schemaBoundaryId;
        Migrations = migrations;
    }

    public string SchemaBoundaryId { get; }
    public IReadOnlyList<DatabaseMigrationVersion> Migrations { get; }

    public static DatabaseOwnershipDeclaration Create(string? schemaBoundaryId, IReadOnlyList<DatabaseMigrationVersion>? migrations)
    {
        var boundary = PlatformIdentifier.Require(schemaBoundaryId, "Database schema boundary");
        var copy = IdentityCollections.Copy(migrations, nameof(migrations));
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var migration in copy)
        {
            if (!migration.IsAssigned)
                throw new ArgumentException("Database migration version is required.", nameof(migrations));
            if (!seen.Add(migration.Value))
                throw new ArgumentException("A database migration can be declared only once.", nameof(migrations));
        }

        return new DatabaseOwnershipDeclaration(boundary, Array.AsReadOnly(copy));
    }
}

/// <summary>
/// Compatibility with the EAOS contract surface and supported application definition versions.
/// Ranges stay on the accepted semantic-version types. This does not select an application instance.
/// </summary>
public sealed class ModuleCompatibility
{
    private ModuleCompatibility(
        EaosContractCompatibility contract,
        IReadOnlyList<SupportedApplicationDeclaration> applications)
    {
        Contract = contract;
        Applications = applications;
    }

    public EaosContractCompatibility Contract { get; }
    public IReadOnlyList<SupportedApplicationDeclaration> Applications { get; }

    public static ModuleCompatibility Create(
        EaosContractCompatibility contract,
        IReadOnlyList<SupportedApplicationDeclaration>? applications)
    {
        if (!contract.IsAssigned)
            throw new ArgumentException("EAOS contract compatibility is required.", nameof(contract));

        var copy = IdentityCollections.Copy(applications, nameof(applications));
        if (copy.Length == 0)
            throw new ArgumentException("A module must declare at least one supported application.", nameof(applications));

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var application in copy)
        {
            if (!application.IsAssigned)
                throw new ArgumentException("Supported application declaration is incomplete.", nameof(applications));
            if (!seen.Add(application.ApplicationId.Value))
                throw new ArgumentException("A module can declare an application only once.", nameof(applications));
        }

        return new ModuleCompatibility(contract, Array.AsReadOnly(copy));
    }
}

/// <summary>
/// Publisher identity and package-signature metadata.
/// A certified third-party module must name a certification id and a sha256 signature reference.
/// First-party and private-organization modules do not declare package signature metadata.
/// This declaration does not verify a signature, load a certificate, or trust a publisher.
/// </summary>
public readonly record struct ModulePublisherDeclaration
{
    public ModulePublisherDeclaration(
        PublisherId publisher,
        ModulePublisherClassification classification,
        string? certificationId,
        string? signatureReference)
    {
        if (!publisher.IsAssigned)
            throw new ArgumentException("Publisher id is required.", nameof(publisher));
        if (!Enum.IsDefined(classification))
            throw new ArgumentException("Publisher classification is not valid.", nameof(classification));

        var certification = NormalizeAbsent(certificationId);
        var signature = NormalizeAbsent(signatureReference);
        if (classification == ModulePublisherClassification.CertifiedThirdParty)
        {
            if (certification is null)
                throw new ArgumentException("A certified third-party module must declare a certification id.", nameof(certificationId));
            if (signature is null)
                throw new ArgumentException("A certified third-party module must declare a signature reference.", nameof(signatureReference));
            CertificationId = PlatformIdentifier.Require(certification, "Certification id");
            SignatureReference = RequireSignatureReference(signature);
        }
        else
        {
            if (certification is not null)
                throw new ArgumentException("Certification metadata is only declared for a certified third-party module.", nameof(certificationId));
            if (signature is not null)
                throw new ArgumentException("Signature metadata is only declared for a certified third-party module.", nameof(signatureReference));
            CertificationId = null;
            SignatureReference = null;
        }

        Publisher = publisher;
        Classification = classification;
    }

    public PublisherId Publisher { get; }
    public ModulePublisherClassification Classification { get; }
    public string? CertificationId { get; }
    public string? SignatureReference { get; }
    public bool IsAssigned => Publisher.IsAssigned && Enum.IsDefined(Classification);

    private static string? NormalizeAbsent(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        return value.Trim();
    }

    private static string RequireSignatureReference(string value)
    {
        const string prefix = "sha256:";
        if (value.Length == prefix.Length + 64 && value.StartsWith(prefix, StringComparison.Ordinal))
        {
            for (var i = prefix.Length; i < value.Length; i++)
            {
                if (value[i] is not ((>= '0' and <= '9') or (>= 'a' and <= 'f')))
                    throw InvalidSignature();
            }

            return value;
        }

        throw InvalidSignature();
    }

    private static ArgumentException InvalidSignature() =>
        new("Signature reference must be sha256: followed by 64 lowercase hexadecimal characters.", "signatureReference");
}

/// <summary>A public API contract version owned by the module. This does not expose or call the API.</summary>
public readonly record struct PublicApiDeclaration
{
    public PublicApiDeclaration(string? apiId, string? version)
    {
        ApiId = PlatformIdentifier.Require(apiId, "API id");
        Version = SemanticVersion.Parse(version, "API contract version");
    }

    public string ApiId { get; }
    public SemanticVersion Version { get; }
    public bool IsAssigned => ApiId is not null && Version is not null;
}

/// <summary>
/// A domain event contract the module publishes or consumes.
/// Idempotent consumption is a consumer declaration. This does not publish or deliver the event.
/// </summary>
public readonly record struct DomainEventDeclaration
{
    public DomainEventDeclaration(string? eventId, string? version, DomainEventParticipation participation, bool idempotentConsumption)
    {
        if (!Enum.IsDefined(participation))
            throw new ArgumentException("Domain event participation is not valid.", nameof(participation));
        if (participation == DomainEventParticipation.Published && idempotentConsumption)
            throw new ArgumentException("Idempotent consumption applies to a consumed event.", nameof(idempotentConsumption));

        EventId = PlatformIdentifier.Require(eventId, "Event id");
        Version = SemanticVersion.Parse(version, "Event contract version");
        Participation = participation;
        IdempotentConsumption = idempotentConsumption;
    }

    public string EventId { get; }
    public SemanticVersion Version { get; }
    public DomainEventParticipation Participation { get; }
    public bool IdempotentConsumption { get; }
    public bool IsAssigned => EventId is not null && Version is not null && Enum.IsDefined(Participation);
}

/// <summary>A permission the module declares for a resource. This does not authorize a caller.</summary>
public readonly record struct PermissionDeclaration
{
    public PermissionDeclaration(string? resourceId, ModulePermission permission)
    {
        if (!Enum.IsDefined(permission))
            throw new ArgumentException("Permission is not in the approved catalogue.", nameof(permission));
        ResourceId = PlatformIdentifier.Require(resourceId, "Permission resource id");
        Permission = permission;
    }

    public string ResourceId { get; }
    public ModulePermission Permission { get; }
    public bool IsAssigned => ResourceId is not null && Enum.IsDefined(Permission);
}

/// <summary>An entitlement the module requires or provides. This does not grant or price the entitlement.</summary>
public readonly record struct EntitlementDeclaration
{
    public EntitlementDeclaration(string? entitlementId, string? name, EntitlementRole role)
    {
        if (!Enum.IsDefined(role))
            throw new ArgumentException("Entitlement role is not valid.", nameof(role));
        EntitlementId = PlatformIdentifier.Require(entitlementId, "Entitlement id");
        Name = IdentityText.RequireName(name);
        Role = role;
    }

    public string EntitlementId { get; }
    public string Name { get; }
    public EntitlementRole Role { get; }
    public bool IsAssigned => EntitlementId is not null && Name is not null && Enum.IsDefined(Role);
}

/// <summary>
/// A configuration key the module declares. The declaration has no configuration value and no secret.
/// </summary>
public readonly record struct ConfigurationDeclaration
{
    public ConfigurationDeclaration(string? configurationId, bool required)
    {
        ConfigurationId = PlatformIdentifier.Require(configurationId, "Configuration id");
        Required = required;
    }

    public string ConfigurationId { get; }
    public bool Required { get; }
    public bool IsAssigned => ConfigurationId is not null;
}

/// <summary>A UI contribution id. This does not render a screen or open a window.</summary>
public readonly record struct UiDeclaration
{
    public UiDeclaration(string? contributionId)
    {
        ContributionId = PlatformIdentifier.Require(contributionId, "UI contribution id");
    }

    public string ContributionId { get; }
    public bool IsAssigned => ContributionId is not null;
}

/// <summary>
/// Offline capability and its synchronization requirement.
/// An offline module must name a synchronization requirement. A module that does not operate offline cannot name one.
/// </summary>
public readonly record struct OfflineCapabilityDeclaration
{
    public OfflineCapabilityDeclaration(bool operatesOffline, OfflineSyncRequirement synchronization)
    {
        if (!Enum.IsDefined(synchronization))
            throw new ArgumentException("Offline synchronization requirement is not valid.", nameof(synchronization));
        if (operatesOffline && synchronization == OfflineSyncRequirement.None)
            throw new ArgumentException("An offline module must declare a synchronization requirement.", nameof(synchronization));
        if (!operatesOffline && synchronization != OfflineSyncRequirement.None)
            throw new ArgumentException("A module that does not operate offline cannot declare synchronization.", nameof(synchronization));

        OperatesOffline = operatesOffline;
        Synchronization = synchronization;
    }

    public bool OperatesOffline { get; }
    public OfflineSyncRequirement Synchronization { get; }
    public bool IsAssigned => Enum.IsDefined(Synchronization);
}

/// <summary>
/// License and price metadata for a later combined-subscription calculation.
/// A positive price is accepted only on a subscription license and only when explicit customer approval is required.
/// This declaration does not charge, invoice, activate, or entitle a customer.
/// </summary>
public readonly record struct ModuleLicenseDeclaration
{
    public ModuleLicenseDeclaration(
        ModuleLicenseModel license,
        decimal? priceAmount,
        string? currencyCode,
        bool requiresCustomerApproval)
    {
        if (!Enum.IsDefined(license))
            throw new ArgumentException("License model is not valid.", nameof(license));

        var currency = NormalizeCurrency(currencyCode);
        if (priceAmount is null)
        {
            if (currency is not null)
                throw new ArgumentException("Currency requires a price.", nameof(currencyCode));
            if (requiresCustomerApproval)
                throw new ArgumentException("Customer approval is declared only when a module declares a price.", nameof(requiresCustomerApproval));
        }
        else
        {
            var price = priceAmount.Value;
            if (price <= 0 || decimal.Round(price, 2) != price)
                throw new ArgumentException("A declared price must be greater than zero and use at most two decimal places.", nameof(priceAmount));
            if (license != ModuleLicenseModel.Subscription)
                throw new ArgumentException("Only a subscription license can declare a price.", nameof(license));
            if (currency is null)
                throw new ArgumentException("A declared price requires a three-letter currency code.", nameof(currencyCode));
            if (!requiresCustomerApproval)
                throw new ArgumentException("A priced module must require explicit customer approval.", nameof(requiresCustomerApproval));
        }

        License = license;
        PriceAmount = priceAmount;
        CurrencyCode = currency;
        RequiresCustomerApproval = requiresCustomerApproval;
    }

    public ModuleLicenseModel License { get; }
    public decimal? PriceAmount { get; }
    public string? CurrencyCode { get; }
    public bool RequiresCustomerApproval { get; }
    public bool IsAssigned => Enum.IsDefined(License);

    private static string? NormalizeCurrency(string? currencyCode)
    {
        if (string.IsNullOrWhiteSpace(currencyCode))
            return null;
        var text = currencyCode.Trim();
        if (text.Length != 3)
            throw new ArgumentException("Currency code must be three uppercase letters.", nameof(currencyCode));
        foreach (var character in text)
        {
            if (character is < 'A' or > 'Z')
                throw new ArgumentException("Currency code must be three uppercase letters.", nameof(currencyCode));
        }

        return text;
    }
}
