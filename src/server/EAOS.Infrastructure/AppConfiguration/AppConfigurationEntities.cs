using EAOS.Contracts.AppConfiguration;

namespace EAOS.Infrastructure.AppConfiguration;

public sealed class AppConfigurationEntry
{
    public Guid Id { get; set; }
    public AppConfigurationOwnerType OwnerType { get; set; }
    public string OwnerId { get; set; } = "";
    public AppConfigurationScopeType ScopeType { get; set; }
    public string? ScopeId { get; set; }
    public string ScopeIdKey { get; set; } = "";
    public string EnvironmentKey { get; set; } = AppConfigurationLimits.EnvironmentNotSpecific;
    public string ConfigurationKey { get; set; } = "";
    public AppConfigurationValueType ValueType { get; set; }
    public string? ConfigurationValue { get; set; }
    public string? SecretReference { get; set; }
    public int SchemaVersion { get; set; }
    public AppConfigurationStatus Status { get; set; }
    public byte[] RowVersion { get; set; } = [];
    public DateTimeOffset CreatedAtUtc { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTimeOffset UpdatedAtUtc { get; set; }
    public string UpdatedBy { get; set; } = "";
    public string Label { get; set; } = "";
    public string? Description { get; set; }
    public string? Category { get; set; }
}

public sealed class AppConfigurationHistoryEntry
{
    public Guid Id { get; set; }
    public Guid ConfigurationId { get; set; }
    public AppConfigurationHistoryOperation Operation { get; set; }
    public string? PreviousValue { get; set; }
    public string? NewValue { get; set; }
    public bool PreviousSecretReferenceConfigured { get; set; }
    public bool NewSecretReferenceConfigured { get; set; }
    public int? PreviousSchemaVersion { get; set; }
    public int NewSchemaVersion { get; set; }
    public string? PreviousValueType { get; set; }
    public string NewValueType { get; set; } = "";
    public string? PreviousStatus { get; set; }
    public string NewStatus { get; set; } = "";
    public byte[]? PreviousRowVersion { get; set; }
    public byte[] NewRowVersion { get; set; } = [];
    public string ActorId { get; set; } = "";
    public DateTimeOffset OccurredAtUtc { get; set; }
    public string CorrelationId { get; set; } = "";
    public string TraceId { get; set; } = "";
}
