namespace EAOS.Host.PlatformFoundation;

public sealed class OnboardingException : Exception
{
    public OnboardingException(int status, string code, string message) : base(message)
    {
        Status = status;
        Code = code;
    }

    public int Status { get; }
    public string Code { get; }
}

public sealed record ApplicationView(string Code, string Name, string Summary, IReadOnlyList<string> MandatoryPlugins);

public sealed record PlanView(
    string Id,
    string DisplayName,
    string Description,
    IReadOnlyList<string> Benefits,
    decimal PriceAmount,
    string CurrencyCode,
    string BillingPeriod,
    IReadOnlyList<string> IncludedPluginNames);

public sealed record PluginView(
    string Id,
    string Name,
    string Description,
    IReadOnlyList<string> Features,
    bool Mandatory,
    bool IncludedInPlan,
    decimal? AdditionalPrice,
    string? CurrencyCode,
    IReadOnlyList<string> DependencyNames);

public sealed record TenantView(string Id, string OrganizationName, string AdminEmail, string Status, string? MobileNumber = null);

public sealed record InvoiceLineView(string Kind, string? PluginId, string Description, decimal Amount);

public sealed record PendingApprovalView(string PluginId, string Name, decimal Amount, string CurrencyCode, string RequiredBy);

public sealed record QuoteView(
    string CheckoutId,
    string TenantId,
    string ApplicationCode,
    string ApplicationName,
    string PlanId,
    string PlanName,
    string BillingPeriod,
    string CurrencyCode,
    IReadOnlyList<InvoiceLineView> Lines,
    IReadOnlyList<PendingApprovalView> PendingApprovals,
    IReadOnlyList<string> BlockingMessages,
    decimal AmountDue,
    bool Payable,
    string? InvoiceNumber = null);

public sealed record PaymentView(
    string PaymentId,
    string CheckoutId,
    decimal Amount,
    string CurrencyCode,
    string Status,
    string InvoiceNumber = "",
    decimal ExpectedAmount = 0,
    string? MethodName = null,
    string? Reference = null,
    string? CustomerMessage = null,
    string? InstanceId = null,
    string? ApplicationCode = null,
    bool Provisioned = false);

public sealed record PaymentMethodView(string Id, string Name, string Instructions, bool RequiresReference);

public sealed record PaymentReviewItem(
    string PaymentId,
    string InvoiceNumber,
    string TenantId,
    string TenantName,
    string ApplicationCode,
    string? InstanceId,
    string PlanName,
    string MethodName,
    decimal Amount,
    decimal ExpectedAmount,
    string CurrencyCode,
    string SubmittedAtUtc,
    string State,
    string StatusLabel);

public sealed record PaymentSubmissionView(string MethodName, string? Reference, string PaymentDate, decimal Amount, string? Notes, bool HasProof, string SubmittedAtUtc);

public sealed record PaymentAuditView(string ActorId, string ActorRole, string PreviousState, string NewState, string Action, string Reason, string AtUtc);

public sealed record PaymentReviewDetail(
    string PaymentId,
    string InvoiceNumber,
    string TenantName,
    string ApplicationCode,
    string? InstanceId,
    string PlanName,
    string State,
    string StatusLabel,
    decimal ExpectedAmount,
    decimal SubmittedAmount,
    string CurrencyCode,
    string MethodName,
    string? Reference,
    string PaymentDate,
    string? Notes,
    bool HasProof,
    string? CustomerMessage,
    bool Provisioned,
    IReadOnlyList<InvoiceLineView> Lines,
    IReadOnlyList<PaymentSubmissionView> Submissions,
    IReadOnlyList<PaymentAuditView> Audits);

public sealed class PaymentDecisionRequest
{
    public string? Note { get; set; }
}

public sealed record HostResolution(string Kind, string ApplicationCode, string? TenantId, string? InstanceId, string? DatabaseName, string Hostname);

/// <summary>Customer-facing host result. Database assignment stays on the server.</summary>
public sealed record PublicHostView(string Kind, string ApplicationCode, string? TenantId, string? InstanceId, string Hostname, string Availability);

public sealed record DiscoveryAck(string Status, string Message);

public sealed record DiscoverySession(string SessionToken, string ExpiresAt);

public sealed record WorkspaceInstanceView(string InstanceId, string OrganizationName, string DisplayName, string Code, string ApplicationName, string Availability, bool CanOpen);

public sealed record WorkspaceOrganizationView(string TenantId, string OrganizationName, IReadOnlyList<WorkspaceInstanceView> Instances);

public sealed record WorkspaceDiscoveryView(string ApplicationCode, string ApplicationName, IReadOnlyList<WorkspaceOrganizationView> Organizations);

public sealed record OpenedWorkspaceView(string InstanceId, string TenantId, string ApplicationCode, string ApplicationName, string OrganizationName, string DisplayName, string Availability);

public sealed class DiscoveryRequest
{
    public string? Contact { get; set; }
    public string? ClientId { get; set; }
}

public sealed class DiscoveryVerifyRequest
{
    public string? Contact { get; set; }
    public string? Code { get; set; }
    public string? ClientId { get; set; }
}

public sealed class OpenWorkspaceRequest
{
    public string? ClientId { get; set; }
    public string? InstanceId { get; set; }
}

public sealed record LaunchPluginView(string PluginId, string Name, string State);

public sealed record LaunchFeatureView(string FeatureId, string Name, string PluginId, bool Entitled, string? UpgradePlanName);

public sealed record LaunchView(
    string InstanceId,
    string TenantId,
    string ApplicationCode,
    string ApplicationName,
    string PlanName,
    string Status,
    string DatabaseKey,
    IReadOnlyList<LaunchPluginView> Plugins,
    IReadOnlyList<LaunchFeatureView> Features,
    string? Hostname = null);

public sealed record PluginRecordView(string Id, string PluginId, string Kind, string Title, string? ReferenceId, decimal? Amount, string? LinkedRecordId, string? Payload = null);

public sealed record PluginActivationResult(string PluginId, string State, bool SchemaRetained, int MigrationCount);

public sealed class RegisterTenantRequest
{
    public string? OrganizationName { get; set; }
    public string? AdminEmail { get; set; }
    public string? MobileNumber { get; set; }
}

public sealed class QuoteRequest
{
    public string? TenantId { get; set; }
    public string? ApplicationCode { get; set; }
    public string? PlanId { get; set; }
    public string? CheckoutId { get; set; }
    public string[]? SelectedPluginIds { get; set; }
    public string[]? ApprovedDependencyIds { get; set; }
}

public sealed class PayRequest
{
    public string? TenantId { get; set; }
    public string? MethodId { get; set; }
    public string? Reference { get; set; }
    public string? PaymentDate { get; set; }
    public decimal? Amount { get; set; }
    public string? Notes { get; set; }
    public bool? PaymentSucceeded { get; set; }
}

public sealed record PaymentProof(string ContentType, byte[] Bytes);

public sealed class PluginRecordInput
{
    public string? Kind { get; set; }
    public string? Title { get; set; }
    public string? ReferenceId { get; set; }
    public decimal? Amount { get; set; }
}
