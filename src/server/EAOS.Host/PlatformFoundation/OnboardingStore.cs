using System.Text.Json;
using EAOS.Infrastructure.AppConfiguration;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

internal sealed class OnboardingStore
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string _root;
    private readonly string _statePath;
    private readonly ControlPlaneDatabase? _plane;
    private readonly string _storeId;

    public OnboardingStore(string directory)
    {
        if (string.IsNullOrWhiteSpace(directory))
            throw new ArgumentException("Platform foundation directory is required.", nameof(directory));
        _root = Path.GetFullPath(directory);
        Directory.CreateDirectory(_root);
        _statePath = Path.Combine(_root, "control-plane.json");
        _storeId = ControlPlaneDatabase.StoreIdFor(_root);
        try
        {
            var connectionString = SaaSManagementConnection.Resolve();
            _plane = new ControlPlaneDatabase(connectionString);
            _plane.EnsureSchema();
            var catalog = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
            if (TenantSqlDatabase.IsSmpIdentityDatabaseName(catalog))
                new TenantSqlDatabase(new TenantDatabaseOptions()).EnsureSmpIdentity(catalog);
            _plane.ImportIfEmpty(_storeId, _statePath);
        }
        catch (InvalidOperationException)
        {
            _plane = null;
        }
    }

    public bool UsesSql => _plane is not null;

    public string StoreId => _storeId;

    public FoundationState Load()
    {
        if (_plane is not null)
            return _plane.Load(_storeId);
        if (!File.Exists(_statePath))
            return new FoundationState();
        var state = JsonSerializer.Deserialize<FoundationState>(File.ReadAllText(_statePath), Json);
        return state ?? new FoundationState();
    }

    public void Save(FoundationState state)
    {
        if (_plane is not null)
        {
            _plane.Save(_storeId, state);
            return;
        }

        var temp = _statePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(state, Json));
        File.Move(temp, _statePath, overwrite: true);
    }

    public void DeleteStore() => _plane?.DeleteStore(_storeId);

    public string RegisterConnectionProfile(string name, string secretReference)
    {
        if (_plane is null)
            throw new OnboardingException(409, "control-plane-file", "Connection profiles require the SQL control plane.");
        return _plane.RegisterConnectionProfile(_storeId, name, secretReference);
    }

    public void ResetDevelopmentStore(string confirmation, string backupPath)
    {
        if (_plane is null)
            throw new OnboardingException(409, "control-plane-file", "SQL control-plane reset is not available.");
        _plane.ResetDevelopmentStore(_storeId, confirmation, backupPath);
    }

    public IDisposable AcquireLock()
    {
        if (_plane is not null)
            return _plane.AcquireLock(_storeId);
        Directory.CreateDirectory(_root);
        return new FileStream(Path.Combine(_root, "control-plane.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }

    public string InstanceRoot(string tenantId, string applicationCode, string instanceId)
    {
        var root = Path.GetFullPath(Path.Combine(_root, "databases", tenantId, applicationCode, instanceId));
        var databases = Path.GetFullPath(Path.Combine(_root, "databases"));
        if (!root.StartsWith(databases + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new OnboardingException(400, "invalid-instance", "Instance database path is not inside the platform database root.");
        return root;
    }

    public IReadOnlyList<StoredRecord> Records(string instanceRoot, PluginSeed plugin)
    {
        var file = RecordsPath(instanceRoot, plugin);
        if (!File.Exists(file))
            return [];
        var document = JsonSerializer.Deserialize<RecordFile>(File.ReadAllText(file), Json);
        return document?.Records ?? [];
    }

    private static string PluginDirectory(string instanceRoot, PluginSeed plugin)
    {
        if (plugin.Id.Contains("..", StringComparison.Ordinal) || plugin.Id.IndexOfAny(['/', '\\']) >= 0)
            throw new OnboardingException(400, "invalid-plugin", "Plugin id cannot choose a path.");
        var directory = Path.GetFullPath(Path.Combine(instanceRoot, "plugins", plugin.Id + "-data"));
        var root = Path.GetFullPath(instanceRoot);
        if (!directory.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new OnboardingException(400, "invalid-plugin", "Plugin schema is outside the instance database.");
        return directory;
    }

    private static string RecordsPath(string instanceRoot, PluginSeed plugin) =>
        Path.Combine(PluginDirectory(instanceRoot, plugin), "records.json");

    public void SaveProof(string proofId, string extension, byte[] bytes)
    {
        var path = ProofPath(proofId, extension);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, bytes);
    }

    public byte[] ReadProof(string proofId, string extension)
    {
        var path = ProofPath(proofId, extension);
        if (!File.Exists(path))
            throw new OnboardingException(404, "proof-not-found", "Payment proof was not found.");
        return File.ReadAllBytes(path);
    }

    private string ProofPath(string proofId, string extension)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(proofId, "^proof-[a-z0-9]{8}$") || extension is not ("png" or "jpg" or "webp" or "pdf"))
            throw new OnboardingException(400, "invalid-proof", "Payment proof is not valid.");
        var root = Path.GetFullPath(Path.Combine(_root, "payment-proofs"));
        var path = Path.GetFullPath(Path.Combine(root, proofId + "." + extension));
        if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new OnboardingException(400, "invalid-proof", "Payment proof is not valid.");
        return path;
    }
}

internal sealed class FoundationState
{
    public List<StoredTenant> Tenants { get; set; } = [];
    public List<StoredCheckout> Checkouts { get; set; } = [];
    public List<StoredInstance> Instances { get; set; } = [];
    public List<StoredPaymentMethod> PaymentMethods { get; set; } = [];
    public List<StoredInvoice> Invoices { get; set; } = [];
    public List<StoredPayment> Payments { get; set; } = [];
    public List<StoredPaymentAudit> PaymentAudits { get; set; } = [];
    public List<StoredPlanRevision> PlanRevisions { get; set; } = [];
    public List<StoredCustomPlan> CustomPlans { get; set; } = [];
    public List<StoredManagementAudit> ManagementAudits { get; set; } = [];
    public List<StoredInstanceDomain> Domains { get; set; } = [];
    public string DefaultProvisioningMode { get; set; } = "AutomaticDatabase";
}

internal sealed class StoredTenant
{
    public string Id { get; set; } = "";
    public string OrganizationName { get; set; } = "";
    public string AdminEmail { get; set; } = "";
    public string? MobileNumber { get; set; }
    public string Status { get; set; } = "registered";
    public DateTimeOffset? RegisteredAtUtc { get; set; }
}

internal sealed class StoredCheckout
{
    public string Id { get; set; } = "";
    public string TenantId { get; set; } = "";
    public string ApplicationCode { get; set; } = "";
    public string PlanId { get; set; } = "";
    public List<string> SelectedPluginIds { get; set; } = [];
    public List<string> ApprovedDependencyIds { get; set; } = [];
    public bool Paid { get; set; }
    public string? PaymentId { get; set; }
    public decimal? PaidAmount { get; set; }
    public string? InstanceId { get; set; }
    public string? FirmId { get; set; }
    public string PaymentState { get; set; } = "PendingPayment";
        public string? InvoiceNumber { get; set; }
        public decimal? QuotedPrice { get; set; }
        public int PriceRevision { get; set; }
    }

internal sealed class StoredInstance
{
    public string Id { get; set; } = "";
    public string TenantId { get; set; } = "";
    public string FirmId { get; set; } = "";
    public string ApplicationCode { get; set; } = "";
    public string PlanId { get; set; } = "";
    public int NumericLevel { get; set; }
    public string CheckoutId { get; set; } = "";
    public List<string> PluginIds { get; set; } = [];
    public string Status { get; set; } = "provisioning";
    public string? DatabaseName { get; set; }
    public string ProvisioningState { get; set; } = "Pending";
    public string? ProvisioningError { get; set; }
    public string? ProvisioningOwner { get; set; }
        public DateTimeOffset? ProvisioningStartedAtUtc { get; set; }
        public int PlanRevision { get; set; }
        public string ProvisioningMode { get; set; } = "";
        public string DatabaseAvailability { get; set; } = "NameAssigned";
        public string InstanceCode { get; set; } = "";
        public string? ConnectionProfileId { get; set; }
    }

internal sealed class StoredInstanceDomain
{
    public string Hostname { get; set; } = "";
    public string InstanceId { get; set; } = "";
    public string ApplicationCode { get; set; } = "";
    public string DomainType { get; set; } = "subdomain";
    public string VerificationState { get; set; } = "unverified";
    public string? VerificationToken { get; set; }
}

internal sealed class StoredPaymentMethod
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Instructions { get; set; } = "";
    public bool RequiresReference { get; set; }
    public bool Enabled { get; set; } = true;
}

internal sealed class StoredInvoiceLine
{
    public string Kind { get; set; } = "";
    public string? PluginId { get; set; }
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
}

internal sealed class StoredInvoice
{
    public string Number { get; set; } = "";
    public string CheckoutId { get; set; } = "";
    public string TenantId { get; set; } = "";
    public decimal AmountDue { get; set; }
    public string CurrencyCode { get; set; } = "USD";
    public string Status { get; set; } = "open";
    public string? SettledPaymentId { get; set; }
    public decimal? SettledAmount { get; set; }
    public List<StoredInvoiceLine> Lines { get; set; } = [];
}

internal sealed class StoredPaymentSubmission
{
    public string MethodId { get; set; } = "";
    public string? Reference { get; set; }
    public string PaymentDate { get; set; } = "";
    public decimal Amount { get; set; }
    public string? Notes { get; set; }
    public string? ProofId { get; set; }
    public string? ProofExtension { get; set; }
    public DateTimeOffset SubmittedAtUtc { get; set; }
}

internal sealed class StoredPayment
{
    public string Id { get; set; } = "";
    public string CheckoutId { get; set; } = "";
    public string TenantId { get; set; } = "";
    public string InvoiceNumber { get; set; } = "";
    public string MethodId { get; set; } = "";
    public string? Reference { get; set; }
    public string PaymentDate { get; set; } = "";
    public decimal SubmittedAmount { get; set; }
    public decimal ExpectedAmount { get; set; }
    public string? Notes { get; set; }
    public string? ProofId { get; set; }
    public string? ProofExtension { get; set; }
    public string? ProofContentType { get; set; }
    public string State { get; set; } = "PendingPayment";
    public string? CustomerMessage { get; set; }
    public string? ProvisioningError { get; set; }
    public DateTimeOffset SubmittedAtUtc { get; set; }
    public List<StoredPaymentSubmission> Submissions { get; set; } = [];
}

internal sealed class StoredPlanRevision
{
    public string PlanId { get; set; } = "";
    public int Revision { get; set; }
    public string DisplayName { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Price { get; set; }
    public string BillingPeriod { get; set; } = "Monthly";
    public string Status { get; set; } = "active";
    public List<string> Benefits { get; set; } = [];
    public List<StoredFeatureOverride> Features { get; set; } = [];
    public string ActorId { get; set; } = "";
    public DateTimeOffset AtUtc { get; set; }
}

internal sealed class StoredFeatureOverride
{
    public string FeatureId { get; set; } = "";
    public int? MinimumLevel { get; set; }
    public bool Enabled { get; set; } = true;
}

internal sealed class StoredCustomPlan
{
    public string Id { get; set; } = "";
    public string ApplicationCode { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Description { get; set; } = "";
    public int NumericLevel { get; set; }
    public decimal Price { get; set; }
    public List<string> Benefits { get; set; } = [];
    public string ActorId { get; set; } = "";
    public DateTimeOffset AtUtc { get; set; }
}

internal sealed class StoredManagementAudit
{
    public string ActorId { get; set; } = "";
    public string Action { get; set; } = "";
    public string Resource { get; set; } = "";
    public string Detail { get; set; } = "";
    public DateTimeOffset AtUtc { get; set; }
}

internal sealed class StoredPaymentAudit
{
    public string Id { get; set; } = "";
    public string PaymentId { get; set; } = "";
    public string ActorId { get; set; } = "";
    public string ActorRole { get; set; } = "";
    public string PreviousState { get; set; } = "";
    public string NewState { get; set; } = "";
    public string Action { get; set; } = "";
    public string Reason { get; set; } = "";
    public DateTimeOffset AtUtc { get; set; }
}

internal sealed class StoredRecord
{
    public string Id { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Title { get; set; } = "";
    public string? ReferenceId { get; set; }
    public decimal? Amount { get; set; }
    public string? LinkedRecordId { get; set; }
    public string? Payload { get; set; }
}

internal sealed class RecordFile
{
    public List<StoredRecord> Records { get; set; } = [];
}
