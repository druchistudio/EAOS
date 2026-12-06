namespace EAOS.Contracts.Identity;

/// <summary>
/// Availability of an application instance.
/// These values are not plugin lifecycle states and do not provision a database.
/// </summary>
public enum ApplicationInstanceStatus
{
    Active,
    Inactive
}

/// <summary>
/// Immutable identity of one application instance.
/// The instance belongs to exactly one tenant, one application definition, and one firm.
/// No member changes <see cref="Id"/>, <see cref="TenantId"/>, <see cref="ApplicationId"/>, or <see cref="FirmId"/>.
/// Values placed in this contract are server-resolved. The type does not read a browser request
/// and exposes no database connection string or credential.
/// A single instance cannot prove that its firm is unused by every other stored instance.
/// </summary>
public sealed class ApplicationInstanceIdentity
{
    private ApplicationInstanceIdentity(
        ApplicationInstanceId id,
        TenantId tenantId,
        ApplicationId applicationId,
        FirmId firmId,
        InstanceCode code,
        ApplicationInstanceStatus status,
        CompositionVersion compositionVersion,
        InstanceMetadataVersion metadataVersion,
        ConfigurationVersion configurationVersion)
    {
        if (!id.IsAssigned)
            throw new ArgumentException("Application instance id is required.", nameof(id));
        if (!tenantId.IsAssigned)
            throw new ArgumentException("Tenant id is required.", nameof(tenantId));
        if (!applicationId.IsAssigned)
            throw new ArgumentException("Application id is required.", nameof(applicationId));
        if (!firmId.IsAssigned)
            throw new ArgumentException("Firm id is required.", nameof(firmId));
        if (!code.IsAssigned)
            throw new ArgumentException("Instance code is required.", nameof(code));
        if (!compositionVersion.IsAssigned)
            throw new ArgumentException("Composition version is required.", nameof(compositionVersion));
        if (!metadataVersion.IsAssigned)
            throw new ArgumentException("Instance metadata version is required.", nameof(metadataVersion));
        if (!configurationVersion.IsAssigned)
            throw new ArgumentException("Configuration version is required.", nameof(configurationVersion));
        if (!Enum.IsDefined(status))
            throw new ArgumentException("Application instance status is not valid.", nameof(status));

        Id = id;
        TenantId = tenantId;
        ApplicationId = applicationId;
        FirmId = firmId;
        InstanceCode = code;
        InstanceStatus = status;
        CompositionVersion = compositionVersion;
        MetadataVersion = metadataVersion;
        ConfigurationVersion = configurationVersion;
    }

    /// <summary>Primary identity. The property name stays <c>Id</c>; the value type is the application-instance id.</summary>
    public ApplicationInstanceId Id { get; }
    public TenantId TenantId { get; }
    public ApplicationId ApplicationId { get; }
    public FirmId FirmId { get; }
    public InstanceCode InstanceCode { get; }
    public ApplicationInstanceStatus InstanceStatus { get; }

    /// <summary>Version of this instance's plugin composition. Not a plugin version.</summary>
    public CompositionVersion CompositionVersion { get; }

    /// <summary>Version of this instance's metadata customization. Not a schema or definition version.</summary>
    public InstanceMetadataVersion MetadataVersion { get; }

    /// <summary>Version of this instance's configuration snapshot. Not an app-configuration schema integer.</summary>
    public ConfigurationVersion ConfigurationVersion { get; }

    public static ApplicationInstanceIdentity Create(
        ApplicationInstanceId id,
        TenantId tenantId,
        ApplicationId applicationId,
        FirmId firmId,
        InstanceCode code,
        ApplicationInstanceStatus status,
        CompositionVersion compositionVersion,
        InstanceMetadataVersion metadataVersion,
        ConfigurationVersion configurationVersion) =>
        new(id, tenantId, applicationId, firmId, code, status, compositionVersion, metadataVersion, configurationVersion);

    public ApplicationInstanceIdentity WithInstanceStatus(ApplicationInstanceStatus status) =>
        new(Id, TenantId, ApplicationId, FirmId, InstanceCode, status, CompositionVersion, MetadataVersion, ConfigurationVersion);

    public ApplicationInstanceIdentity WithCompositionVersion(CompositionVersion compositionVersion) =>
        new(Id, TenantId, ApplicationId, FirmId, InstanceCode, InstanceStatus, compositionVersion, MetadataVersion, ConfigurationVersion);

    public ApplicationInstanceIdentity WithMetadataVersion(InstanceMetadataVersion metadataVersion) =>
        new(Id, TenantId, ApplicationId, FirmId, InstanceCode, InstanceStatus, CompositionVersion, metadataVersion, ConfigurationVersion);

    public ApplicationInstanceIdentity WithConfigurationVersion(ConfigurationVersion configurationVersion) =>
        new(Id, TenantId, ApplicationId, FirmId, InstanceCode, InstanceStatus, CompositionVersion, MetadataVersion, configurationVersion);
}

/// <summary>
/// Checks the one-firm-one-instance rule inside a supplied set.
/// Creating two objects with the same firm does not throw: this method is the contract check,
/// and the authoritative uniqueness rule belongs to persistence.
/// </summary>
public static class ApplicationInstanceIdentityRules
{
    public static void EnsureDistinctDeclarations(IReadOnlyList<ApplicationInstanceIdentity>? instances)
    {
        if (instances is null)
            throw new ArgumentNullException(nameof(instances));

        var instanceIds = new HashSet<string>(StringComparer.Ordinal);
        var firmIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var instance in instances)
        {
            if (instance is null)
                throw new ArgumentException("Application instance is required.", nameof(instances));
            if (!instanceIds.Add(instance.Id.Value))
                throw new ArgumentException("An application instance id is declared more than once.");
            if (!firmIds.Add(instance.FirmId.Value))
                throw new ArgumentException("A firm cannot be assigned to more than one application instance.");
        }
    }
}
