using EAOS.DruChi.Studio.Persistence;
using ApplicationId = EAOS.Contracts.Identity.ApplicationId;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Modules;
using EAOS.ModulePlatform.Lifecycle;
using EAOS.Metadata;
using EAOS.ModulePlatform.Registration;
using EAOS.ModulePlatform.Resolution;
using EAOS.PluginPlatform.Contributions;
using EAOS.PluginInstallation;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Tenant onboarding over the accepted module registry, dependency resolver, and lifecycle.
/// Payment is verified by recomputing the invoice. A client success flag is not payment.
/// Each application instance gets its own SQL Server database.
/// Installed plugins receive tenant scripts registered with PluginContributionRegistry.
/// </summary>
public sealed partial class OnboardingService : IPluginTenantSchemaStateSource
{
    private const string Currency = "USD";
    private readonly object _gate = new();
    private readonly ModuleRegistry _registry;
    private readonly IPluginActiveVersionBindingReader? _activeVersionBindings;
    private readonly ModuleLifecycle _lifecycle;
    private readonly OnboardingStore _store;
    private readonly TenantDatabaseOptions _databases;
    private readonly TenantSqlDatabase _sql;
    private readonly PaymentVerificationOptions _payments;
    private readonly AuthorizationOptions _authorization;
    private readonly IdentityProviderOptions _identity;
    private readonly EntitlementSigner _signer;
    private readonly string _accessPath;
    private readonly string _auditPath;
    private readonly ListPreferenceStore _listPreferences;
    private readonly HashSet<string> _trustedProxies;
    private IIdentityTokenValidator _tokens;
    private bool _identityConfigured;
    private readonly bool _auditEnabled;
    internal int ProvisionFailuresRemaining { get; set; }

    public OnboardingService(string directory, TenantDatabaseOptions? databases = null, PaymentVerificationOptions? payments = null, AuthorizationOptions? authorization = null, IdentityProviderOptions? identity = null, IReadOnlyCollection<string>? trustedProxies = null, bool auditEnabled = true, IPluginMetadataRepository? metadataRepository = null, IPluginActiveVersionBindingReader? activeVersionBindings = null)
    {
        _auditEnabled = auditEnabled;
        _activeVersionBindings = activeVersionBindings;
        _store = new OnboardingStore(directory);
        HostPluginRegistration.RegisterContributions();
        CatalogueDatabase.ConfigureMetadataRepository(metadataRepository);
        CatalogueDatabase.EnsureLoaded();
        _registry = PlatformCatalogue.CreateRegistry();
        _lifecycle = new ModuleLifecycle(_registry);
        _databases = databases ?? new TenantDatabaseOptions();
        _sql = new TenantSqlDatabase(_databases);
        _payments = payments ?? new PaymentVerificationOptions();
        _authorization = authorization ?? new AuthorizationOptions();
        _identity = identity ?? new IdentityProviderOptions();
        var allowDevelopmentKey = _authorization.AllowDevelopmentSigningKey ?? _authorization.DevelopmentIdentity;
        _signer = allowDevelopmentKey ? new EntitlementSigner(directory) : EntitlementSigner.ForProduction(directory);
        _accessPath = Path.Combine(directory, "access-control.json");
        _auditPath = Path.Combine(directory, "authorization-audit.log");
        _listPreferences = new ListPreferenceStore(Path.Combine(directory, "list-preferences.json"));
        _signer.Audit = message => Audit("server", "signing-key", "key-event", message);
        _tokens = new OidcIdentityTokenValidator(_identity);
        _identityConfigured = _identity.IsConfigured;
        _trustedProxies = new HashSet<string>(trustedProxies ?? [], StringComparer.OrdinalIgnoreCase);
    }

    private Func<DateTimeOffset> _utcNow = () => DateTimeOffset.UtcNow;
    private readonly Dictionary<string, string> _developmentOtps = new(StringComparer.Ordinal);

    internal void UseClock(Func<DateTimeOffset> clock) => _utcNow = clock;

    public bool DevelopmentIdentityEnabled => _authorization.DevelopmentIdentity;

    public bool IdentityConfigured => _identityConfigured;

    internal void UseTokenValidator(IIdentityTokenValidator validator)
    {
        _tokens = validator;
        _identityConfigured = true;
    }

    public IReadOnlyList<ApplicationView> Applications() =>
        PlatformCatalogue.CustomerApplications.Select(application => new ApplicationView(
            application.Code,
            application.Name,
            application.Summary,
            PlatformCatalogue.Mandatory(application.Code).Select(plugin => PlatformCatalogue.FindPlugin(plugin.Value)!.Name).ToArray())).ToArray();

    public IReadOnlyList<PlanView> Plans(string? applicationCode)
    {
        var code = RequireApplication(applicationCode);
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            return VisiblePlans(_store.Load(), code).Select(CustomerPlan).ToArray();
        }
    }

    public IReadOnlyList<PluginView> Plugins(string? applicationCode, string? planId)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var plan = RequirePlan(applicationCode, planId, _store.Load());
            return PlatformCatalogue.ForApplication(plan.ApplicationCode).Select(plugin => CustomerPlugin(plugin, plan)).ToArray();
        }
    }

    public TenantView RegisterTenant(string? organizationName, string? adminEmail, string? mobileNumber)
    {
        var name = (organizationName ?? "").Trim();
        var email = (adminEmail ?? "").Trim();
        var mobile = ContactAddress.Mobile(mobileNumber);
        if (name.Length is < 2 or > 200)
            throw new OnboardingException(400, "invalid-tenant", "Organization name must be 2 to 200 characters.");
        if (email.Length is < 6 or > 200 || !email.Contains('@') || email.Contains(' ') || email.EndsWith('@'))
            throw new OnboardingException(400, "invalid-tenant", "Admin email is not valid.");

        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            RememberDefaultMode(state);
            var existing = state.Tenants.FirstOrDefault(item => string.Equals(item.AdminEmail, email, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                if (!string.Equals(existing.OrganizationName, name, StringComparison.OrdinalIgnoreCase))
                    throw new OnboardingException(409, "tenant-exists", "This email is already registered to another organization.");
                if (string.IsNullOrWhiteSpace(existing.MobileNumber))
                    existing.MobileNumber = mobile;
                else if (!string.Equals(existing.MobileNumber, mobile, StringComparison.Ordinal))
                    throw new OnboardingException(409, "tenant-exists", "This email is already registered with a different mobile number.");
                _store.Save(state);
                return new TenantView(existing.Id, existing.OrganizationName, existing.AdminEmail, existing.Status, existing.MobileNumber);
            }

            var tenant = new StoredTenant
            {
                Id = NextId(state, "tenant"),
                OrganizationName = name,
                AdminEmail = email,
                MobileNumber = mobile,
                Status = "registered",
                RegisteredAtUtc = DateTimeOffset.UtcNow
            };
            state.Tenants.Add(tenant);
            _store.Save(state);
            return new TenantView(tenant.Id, tenant.OrganizationName, tenant.AdminEmail, tenant.Status, tenant.MobileNumber);
        }
    }

    public QuoteView Quote(QuoteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var tenant = state.Tenants.SingleOrDefault(item => item.Id == request.TenantId)
                ?? throw new OnboardingException(404, "tenant-not-found", "Register the tenant before choosing a plan.");
            var plan = RequirePlan(request.ApplicationCode, request.PlanId, state);
            var selected = NormalizeIds(request.SelectedPluginIds, "selected plugin");
            var approved = NormalizeIds(request.ApprovedDependencyIds, "approved dependency");
            RejectForeignPlugins(plan.ApplicationCode, selected);

            StoredCheckout checkout;
            if (string.IsNullOrWhiteSpace(request.CheckoutId))
            {
                checkout = new StoredCheckout { Id = NextId(state, "checkout"), TenantId = tenant.Id };
                state.Checkouts.Add(checkout);
            }
            else
            {
                checkout = state.Checkouts.SingleOrDefault(item => item.Id == request.CheckoutId)
                    ?? throw new OnboardingException(404, "checkout-not-found", "Checkout was not found.");
                if (checkout.TenantId != tenant.Id)
                    throw new OnboardingException(409, "checkout-tenant", "Checkout belongs to a different tenant.");
                if (checkout.Paid || checkout.PaymentState is "Submitted" or "UnderVerification" or "Verified")
                    throw new OnboardingException(409, "checkout-paid", "This checkout is already paid and cannot be changed.");
            }

            checkout.ApplicationCode = plan.ApplicationCode;
            checkout.PlanId = plan.Id;
            checkout.SelectedPluginIds = selected.ToList();
            var pendingBeforeApproval = Resolve(plan, selected, []).Pending;
            foreach (var pluginId in approved)
            {
                if (!pendingBeforeApproval.Contains(pluginId))
                    throw new OnboardingException(409, "approval-not-required", $"Plugin '{pluginId}' is not a chargeable dependency waiting for approval.");
            }

            checkout.ApprovedDependencyIds = approved.ToList();
            if (!checkout.Paid)
            {
                checkout.QuotedPrice = CurrentCustomerPrice(state, plan);
                checkout.PriceRevision = CurrentPlanRevision(state, plan.Id);
            }
            var quote = BuildQuote(checkout, plan, selected, approved);
            if (quote.Payable)
                quote = RememberInvoice(state, checkout, quote);
            _store.Save(state);
            return quote;
        }
    }

    public LaunchView Provision(string? checkoutId)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            return ProvisionHoldingLock(state, FindCheckout(state, checkoutId));
        }
    }

    private LaunchView ProvisionHoldingLock(FoundationState state, StoredCheckout checkout)
    {
            if (!checkout.Paid || checkout.PaymentId is null)
                throw new OnboardingException(409, "payment-required", "Provisioning starts only after the server verifies payment.");

            var plan = RequirePlan(checkout.ApplicationCode, checkout.PlanId, state);
            var quote = BuildQuote(checkout, plan, checkout.SelectedPluginIds, checkout.ApprovedDependencyIds);
            if (!quote.Payable || quote.AmountDue != checkout.PaidAmount)
                throw new OnboardingException(409, "payment-mismatch", "The paid invoice no longer matches this checkout.");

            var existing = state.Instances.SingleOrDefault(item => item.CheckoutId == checkout.Id);
            if (existing is { Status: "ready" })
            {
                PrepareDatabase(state, existing);
                EnsureInitialApplicationAdministratorLocked(state, existing, null);
                return LaunchLocked(state, existing);
            }

            if (existing is not null)
                RejectBusy(existing);

            if (checkout.InstanceId is null || checkout.FirmId is null)
            {
                checkout.InstanceId = NextId(state, plan.ApplicationCode);
                checkout.FirmId = NextId(state, "firm");
            }

            var instance = existing ?? new StoredInstance
            {
                Id = checkout.InstanceId,
                TenantId = checkout.TenantId,
                FirmId = checkout.FirmId,
                ApplicationCode = plan.ApplicationCode,
                PlanId = plan.Id,
                NumericLevel = plan.NumericLevel,
                CheckoutId = checkout.Id,
                Status = "provisioning"
            };
            if (existing is null)
            {
                instance.PlanRevision = checkout.PriceRevision;
                instance.ProvisioningMode = RememberDefaultMode(state);
                instance.DatabaseAvailability = "NameAssigned";
                instance.InstanceCode = instance.Id;
                var hostname = ProductDomains.Normalize(instance.InstanceCode + "." + ProductDomains.Root(instance.ApplicationCode));
                if (state.Domains.Any(item => string.Equals(item.Hostname, hostname, StringComparison.Ordinal)))
                    throw new OnboardingException(409, "domain-conflict", "That host name is already assigned.");
                state.Domains.Add(new StoredInstanceDomain
                {
                    Hostname = hostname,
                    InstanceId = instance.Id,
                    ApplicationCode = instance.ApplicationCode,
                    DomainType = "subdomain",
                    VerificationState = "verified"
                });
                var publicDomain = PlatformCatalogue.PublicDomain(instance.ApplicationCode);
                if (!string.IsNullOrWhiteSpace(publicDomain))
                {
                    var publicHost = ProductDomains.Normalize(instance.InstanceCode + "." + publicDomain);
                    if (state.Domains.Any(item => string.Equals(item.Hostname, publicHost, StringComparison.Ordinal)))
                        throw new OnboardingException(409, "domain-conflict", "That host name is already assigned.");
                    state.Domains.Add(new StoredInstanceDomain
                    {
                        Hostname = publicHost,
                        InstanceId = instance.Id,
                        ApplicationCode = instance.ApplicationCode,
                        DomainType = "subdomain",
                        VerificationState = "verified"
                    });
                }
                state.Instances.Add(instance);
            }

            var composition = Resolve(plan, checkout.SelectedPluginIds, checkout.ApprovedDependencyIds);
            instance.PluginIds = composition.Result.InstallationOrder.Select(id => id.Value).ToList();
            instance.Status = "provisioning";
            _store.Save(state);

            try
            {
                if (ProvisionFailuresRemaining > 0)
                {
                    ProvisionFailuresRemaining--;
                    throw new InvalidOperationException("Provisioning stopped after payment verification.");
                }

                PrepareDatabase(state, instance);
                Activate(instance, composition.Result);
                EnsureInitialApplicationAdministratorLocked(state, instance, null);
                instance.ProvisioningState = "Completed";
                instance.ProvisioningError = null;
                instance.ProvisioningOwner = null;
                instance.Status = "ready";
                var tenant = state.Tenants.Single(item => item.Id == instance.TenantId);
                tenant.Status = "active";
                _store.Save(state);
                return LaunchLocked(state, instance);
            }
            catch (Exception exception)
            {
                if (exception is OnboardingException { Code: "provisioning-in-progress" or "recovery-required" or "database-awaiting-creation" })
                    throw;
                instance.ProvisioningState = "Failed";
                instance.ProvisioningError = Sanitize(exception.Message);
                instance.ProvisioningOwner = null;
                instance.Status = "provisioning";
                _store.Save(state);
                if (exception is OnboardingException)
                    throw;
                throw new OnboardingException(500, "provisioning-failed", Sanitize(exception.Message));
            }
    }

    public LaunchView Launch(string? instanceId, string? applicationCode = null)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = state.Instances.SingleOrDefault(item => item.Id == instanceId)
                ?? throw new OnboardingException(404, "instance-not-found", "This application instance has not been provisioned.");
            RequireApplicationContext(instance, applicationCode);
            if (instance.ProvisioningState == "RecoveryRequired")
                throw new OnboardingException(409, "recovery-required", instance.ProvisioningError ?? "The application database needs recovery and was not recreated.");
            if (instance.Status != "ready")
                throw new OnboardingException(409, "instance-not-ready", "The application is not ready to launch.");
            PrepareDatabase(state, instance);
            var plan = RequirePlan(instance.ApplicationCode, instance.PlanId, state);
            var checkout = state.Checkouts.Single(item => item.Id == instance.CheckoutId);
            var composition = Resolve(plan, checkout.SelectedPluginIds, checkout.ApprovedDependencyIds);
            Activate(instance, composition.Result);
            EnsureInitialApplicationAdministratorLocked(state, instance, null);
            if (instance.ProvisioningState != "Completed")
            {
                instance.ProvisioningState = "Completed";
                instance.ProvisioningError = null;
                instance.ProvisioningOwner = null;
                _store.Save(state);
            }

            return LaunchLocked(state, instance);
        }
    }

    public PluginRecordView PostRecord(string? instanceId, string? pluginId, PluginRecordInput input, string? applicationCode = null)
    {
        ArgumentNullException.ThrowIfNull(input);
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = ReadyInstance(state, instanceId, applicationCode);
            var plugin = ActivePlugin(instance, pluginId);
            var kind = (input.Kind ?? "").Trim();
            var title = (input.Title ?? "").Trim();
            if (kind.Length is < 2 or > 40 || title.Length is < 1 or > 200)
                throw new OnboardingException(400, "invalid-record", "Record kind and title are required.");
            ValidateWorkflow(instance, plugin, kind, input);

            var record = Append(instance, plugin, kind, title, input.ReferenceId, input.Amount, null);
            return ToView(plugin.Id, record);
        }
    }

    public IReadOnlyList<PluginRecordView> ListRecords(string? instanceId, string? pluginId, string? applicationCode = null)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = ReadyInstance(state, instanceId, applicationCode);
            var plugin = ActivePlugin(instance, pluginId);
            var databaseName = DatabaseName(instance);
            if (!_sql.TableExists(databaseName, TenantDatabaseNames.SchemaForPlugin(plugin.Id), "Record"))
                return [];
            return _sql.List(databaseName, plugin.Id).Select(record => ToView(plugin.Id, record)).ToArray();
        }
    }

    public PluginActivationResult ActivatePlugin(string? instanceId, string? applicationCode, string? pluginId, AccessActor? actor = null)
    {
        var user = Normalize(actor);
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = ReadyInstance(state, instanceId, applicationCode);
            DemandInstance(instance, user, "write", "access.role.manage");
            var plugin = PlatformCatalogue.FindPlugin(pluginId)
                ?? throw new OnboardingException(404, "plugin-not-found", "Plugin is not in the catalogue.");
            if (!_registry.TryGet(ModuleId.Parse(plugin.Id), ModuleVersion.Parse("1.0.0"), out _))
                throw new OnboardingException(500, "plugin-missing", $"Plugin '{plugin.Id}' is not registered.");
            if (!PlatformCatalogue.Supports(plugin, instance.ApplicationCode))
                throw new OnboardingException(400, "incompatible-plugin", $"'{plugin.Name}' cannot be added to this application.");
            if (instance.PluginIds.Contains(plugin.Id))
                return new PluginActivationResult(plugin.Id, "active", true, _sql.History(DatabaseName(instance)).Count(item => item.PluginId == plugin.Id));

            var missing = plugin.Dependencies.Where(id => !instance.PluginIds.Contains(id)).ToArray();
            if (missing.Length > 0)
                throw new OnboardingException(409, "dependency-required", $"Activate {string.Join(", ", missing)} before '{plugin.Name}'.");
            if (plugin.Price is > 0 && !PlatformCatalogue.IsIncluded(plugin, instance.ApplicationCode, instance.NumericLevel))
                throw new OnboardingException(409, "payment-required", $"'{plugin.Name}' requires a verified subscription charge before activation.");

            var plan = RequirePlan(instance.ApplicationCode, instance.PlanId, state);
            var checkout = FindCheckout(state, instance.CheckoutId);
            var selected = checkout.SelectedPluginIds.Append(plugin.Id).Distinct(StringComparer.Ordinal).ToArray();
            var composition = Resolve(plan, selected, checkout.ApprovedDependencyIds);
            if (composition.Result.Status != ModuleResolutionStatus.Resolved || composition.Pending.Contains(plugin.Id))
                throw new OnboardingException(409, "approval-required", $"'{plugin.Name}' is not authorized for this subscription.");
            var authorized = composition.Result.Modules.SingleOrDefault(item => item.Id.Value == plugin.Id);
            if (authorized is null || !authorized.IsAuthorized)
                throw new OnboardingException(409, "approval-required", $"'{plugin.Name}' is not authorized for this subscription.");

            checkout.SelectedPluginIds = selected.ToList();
            instance.PluginIds = composition.Result.InstallationOrder.Select(id => id.Value).ToList();
            _store.Save(state);
            PrepareDatabase(state, instance);
            Activate(instance, composition.Result);
            Audit(user.UserId, instance.Id, "plugin-activated", plugin.Id);
            var migrations = _sql.History(DatabaseName(instance)).Count(item => item.PluginId == plugin.Id);
            return new PluginActivationResult(plugin.Id, "active", true, migrations);
        }
    }

    public PluginActivationResult DeactivatePlugin(string? instanceId, string? applicationCode, string? pluginId, AccessActor? actor = null)
    {
        var user = Normalize(actor);
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = ReadyInstance(state, instanceId, applicationCode);
            DemandInstance(instance, user, "write", "access.role.manage");
            var plugin = PlatformCatalogue.FindPlugin(pluginId)
                ?? throw new OnboardingException(404, "plugin-not-found", "Plugin is not in the catalogue.");
            if (PlatformCatalogue.IsMandatory(plugin.Id, instance.ApplicationCode))
                throw new OnboardingException(409, "baseline-protected", $"'{plugin.Name}' is a mandatory baseline plugin and cannot be deactivated.");
            var dependent = instance.PluginIds.Select(PlatformCatalogue.FindPlugin).FirstOrDefault(item => item is not null && item.Dependencies.Contains(plugin.Id));
            if (dependent is not null)
                throw new OnboardingException(409, "dependency-active", $"Deactivate '{dependent.Name}' before '{plugin.Name}'.");
            if (!instance.PluginIds.Contains(plugin.Id))
                return new PluginActivationResult(plugin.Id, "inactive", true, 0);

            if (_lifecycle.TryGet(Identity(instance), ModuleId.Parse(plugin.Id), out var installation) && installation!.State == ModuleLifecycleState.Active)
            {
                var deactivated = _lifecycle.Deactivate(Identity(instance), ModuleId.Parse(plugin.Id));
                if (!deactivated.Succeeded)
                    throw new OnboardingException(409, "lifecycle", deactivated.Message);
            }

            instance.PluginIds.RemoveAll(id => id == plugin.Id);
            var checkout = state.Checkouts.SingleOrDefault(item => item.Id == instance.CheckoutId);
            checkout?.SelectedPluginIds.RemoveAll(id => id == plugin.Id);
            _store.Save(state);
            Audit(user.UserId, instance.Id, "plugin-deactivated", plugin.Id);
            return new PluginActivationResult(plugin.Id, "inactive", true, _sql.History(DatabaseName(instance)).Count(item => item.PluginId == plugin.Id));
        }
    }

    private void Activate(StoredInstance instance, ModuleResolutionResult resolution)
    {
        resolution = BindResolutionToInstance(instance.Id, resolution);
        if (resolution.Status == ModuleResolutionStatus.Resolved && resolution.InstallationOrder.Count == 0)
            return;

        var identity = Identity(instance);
        var applicationVersion = ApplicationDefinitionVersion.Parse("1.0.0");
        var contractVersion = EaosContractVersion.Parse("1.0.0");
        var installed = _lifecycle.InstallChanges(identity, applicationVersion, contractVersion, resolution);
        if (!installed.Succeeded)
            throw new OnboardingException(409, "lifecycle", installed.Message);

        var grants = Grants(resolution);
        foreach (var moduleId in resolution.InstallationOrder)
        {
            var selected = resolution.Modules.SingleOrDefault(item => item.Id == moduleId && item.IsAuthorized)
                ?? throw new OnboardingException(500, "plugin-missing", $"Plugin '{moduleId.Value}' is not present in the authorized instance composition.");
            if (!_registry.TryGet(moduleId, selected.Version, out var manifest))
                throw new OnboardingException(500, "plugin-missing", $"Plugin '{moduleId.Value}' version '{selected.Version}' is not registered.");
            var required = manifest.Configuration.Where(item => item.Required).Select(item => item.ConfigurationId).ToArray();
            if (required.Length > 0)
            {
                var configured = _lifecycle.Configure(identity, moduleId, required);
                if (!configured.Succeeded)
                    throw new OnboardingException(409, "lifecycle", configured.Message);
            }

            if (_lifecycle.TryGet(identity, moduleId, out var current) && current!.State == ModuleLifecycleState.Active)
                continue;
            var activated = _lifecycle.Activate(identity, moduleId, resolution, grants);
            if (!activated.Succeeded)
                throw new OnboardingException(409, "lifecycle", activated.Message);
        }
    }


    private ModuleResolutionResult BindResolutionToInstance(string applicationInstanceId, ModuleResolutionResult requested)
    {
        if (_activeVersionBindings is null || requested.Modules.Count == 0) return requested;
        var requestedPluginIds = requested.Modules.Select(item => item.Id.Value).ToHashSet(StringComparer.Ordinal);
        var bindings = _activeVersionBindings.List(applicationInstanceId)
            .Where(item => requestedPluginIds.Contains(item.PluginId))
            .ToDictionary(item => item.PluginId, StringComparer.Ordinal);
        if (bindings.Count == 0) return requested;

        var instanceRegistry = new ModuleRegistry();
        foreach (var manifest in _registry.Manifests)
        {
            if (!bindings.TryGetValue(manifest.Id.Value, out var binding)
                || string.Equals(manifest.Version.Value.ToString(), binding.PluginVersion, StringComparison.Ordinal))
                instanceRegistry.Register(manifest);
        }
        foreach (var binding in bindings.Values)
        {
            var current = _activeVersionBindings!.ResolveCurrentVersion(applicationInstanceId, binding.PluginId);
            if (current is null
                || current.VersionRecordId != binding.VersionRecordId
                || current.InstallationId != binding.InstallationId
                || !string.Equals(current.Version, binding.PluginVersion, StringComparison.Ordinal))
                throw new OnboardingException(409, "active-version-binding-inconsistent",
                    $"The active version binding for plugin '{binding.PluginId}' does not resolve to its Current version record.");

            if (!instanceRegistry.TryGet(ModuleId.Parse(binding.PluginId), ModuleVersion.Parse(binding.PluginVersion), out _))
                throw new OnboardingException(409, "active-version-not-registered",
                    $"The active version '{binding.PluginVersion}' for plugin '{binding.PluginId}' is not registered by this Host.");

            if (!PluginContributionRegistry.TryGetRuntimeSource(binding.PluginId, binding.PluginVersion, out var runtime)
                || !PluginContributionRegistry.TryGetMigrationSource(binding.PluginId, binding.PluginVersion, out var migration)
                || !runtime.TenantSchemaCompatibility.EqualsContract(migration.TenantSchemaCompatibility)
                || !string.Equals(current.TrustedProviderId,
                    runtime.GetType().FullName + ";" + migration.GetType().FullName, StringComparison.Ordinal))
                throw new OnboardingException(409, "trusted-provider-unavailable",
                    $"The active version '{binding.PluginVersion}' for plugin '{binding.PluginId}' has no matching trusted runtime and migration providers.");
        }

        var mandatory = requested.Modules.Where(item => item.Membership == ModuleMembership.MandatoryBaseline)
            .Select(item => item.Id).Distinct().ToArray();
        var selected = requested.Modules.Where(item => item.Membership == ModuleMembership.AlreadySelected)
            .Select(item => item.Id).Distinct().ToArray();
        var resolved = ModuleDependencyResolver.Resolve(instanceRegistry, mandatory, selected);
        if (resolved.Status == ModuleResolutionStatus.Failed)
        {
            var detail = resolved.Diagnostics.Count == 0 ? "Instance-specific plugin version resolution failed." : resolved.Diagnostics[0].Message;
            throw new OnboardingException(409, "instance-version-composition-unresolved", detail);
        }
        foreach (var binding in bindings.Values)
        {
            var selectedVersion = resolved.Modules.SingleOrDefault(item => item.Id.Value == binding.PluginId);
            if (selectedVersion is null || !string.Equals(selectedVersion.Version.Value.ToString(), binding.PluginVersion, StringComparison.Ordinal))
                throw new OnboardingException(409, "instance-version-composition-conflict",
                    $"Dependency resolution cannot honor active plugin version '{binding.PluginVersion}' for '{binding.PluginId}'.");
        }
        return resolved;
    }

    public string ResolvePluginVersionForInstance(string applicationInstanceId, string pluginId)
    {
        var binding = _activeVersionBindings?.Get(applicationInstanceId, pluginId);
        if (binding is not null)
        {
            var current = _activeVersionBindings!.ResolveCurrentVersion(applicationInstanceId, pluginId);
            if (current is null || current.VersionRecordId != binding.VersionRecordId
                || current.InstallationId != binding.InstallationId
                || !string.Equals(current.Version, binding.PluginVersion, StringComparison.Ordinal))
                throw new OnboardingException(409, "active-version-binding-inconsistent",
                    $"The active version binding for plugin '{pluginId}' does not resolve to its Current version record.");
            if (!PluginContributionRegistry.TryGetRuntimeSource(pluginId, binding.PluginVersion, out var runtime)
                || !PluginContributionRegistry.TryGetMigrationSource(pluginId, binding.PluginVersion, out var migration)
                || !runtime.TenantSchemaCompatibility.EqualsContract(migration.TenantSchemaCompatibility)
                || !string.Equals(current.TrustedProviderId,
                    runtime.GetType().FullName + ";" + migration.GetType().FullName, StringComparison.Ordinal))
                throw new OnboardingException(409, "trusted-provider-unavailable",
                    $"No matching trusted runtime and migration providers are registered for '{pluginId}' {binding.PluginVersion}.");
            return binding.PluginVersion;
        }
        return PlatformCatalogue.FindPlugin(pluginId)?.Version
            ?? throw new OnboardingException(404, "plugin-not-found", "Plugin is not in the platform catalogue.");
    }

    private List<string> Grants(ModuleResolutionResult resolution)
    {
        var grants = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var module in resolution.Modules)
        {
            if (!module.IsAuthorized || !_registry.TryGet(module.Id, module.Version, out var manifest))
                continue;
            foreach (var entitlement in manifest.Entitlements)
            {
                if (entitlement.Role == EntitlementRole.Requires && seen.Add(entitlement.EntitlementId))
                    grants.Add(entitlement.EntitlementId);
            }
        }

        return grants;
    }

    private void PrepareDatabase(FoundationState state, StoredInstance instance)
    {
        RejectBusy(instance);
        if (!string.IsNullOrEmpty(instance.DatabaseName)
            && instance.ProvisioningState == "Completed"
            && !_sql.Exists(instance.DatabaseName))
        {
            instance.ProvisioningState = "RecoveryRequired";
            instance.ProvisioningError = "The registered application database is missing. It was not recreated.";
            instance.ProvisioningOwner = null;
            _store.Save(state);
            throw new OnboardingException(409, "recovery-required", instance.ProvisioningError);
        }

        var upgrade = instance.ProvisioningState == "Completed"
            && !string.IsNullOrEmpty(instance.DatabaseName)
            && _sql.Exists(instance.DatabaseName);
        if (string.IsNullOrWhiteSpace(instance.ProvisioningMode))
            instance.ProvisioningMode = "AutomaticDatabase";
        if (!upgrade)
        {
            instance.ProvisioningOwner = Guid.NewGuid().ToString("N");
            instance.ProvisioningStartedAtUtc = DateTimeOffset.UtcNow;
            instance.ProvisioningError = null;
            if (string.IsNullOrEmpty(instance.DatabaseName))
                instance.DatabaseName = TenantDatabaseNames.Create(_databases.NamePrefix, instance.ApplicationCode, instance.TenantId, instance.Id);
            instance.DatabaseAvailability = "NameAssigned";
            if (instance.ProvisioningMode == "PreCreatedDatabase")
            {
                instance.ProvisioningState = "Pending";
                instance.DatabaseAvailability = _sql.Exists(instance.DatabaseName!) ? "Verifying" : "AwaitingCreation";
            }
            else
            {
                instance.ProvisioningState = "DatabaseCreating";
            }

            _store.Save(state);
        }

        try
        {
            var databaseName = DatabaseName(instance);
            if (!upgrade)
            {
                if (instance.ProvisioningMode == "PreCreatedDatabase")
                {
                    if (!_sql.Exists(databaseName))
                        throw new OnboardingException(409, "database-awaiting-creation", "The assigned database must be created by an administrator before provisioning.");
                    instance.DatabaseAvailability = "Verified";
                }
                else if (instance.ProvisioningMode == "AutomaticDatabase")
                {
                    _sql.CreateIfMissing(databaseName);
                    instance.DatabaseAvailability = "Verified";
                }
                else
                {
                    throw new OnboardingException(500, "invalid-provisioning-mode", "Provisioning mode is not valid.");
                }

                SetProvisioning(state, instance, "Migrating");
            }

            _sql.EnsurePlatform(databaseName);
            _sql.EnsureTenantIdentity(databaseName, instance.TenantId, instance.Id);
            _sql.EnsureUserSetting(databaseName);
            _sql.Apply(databaseName, MigrationsFor(instance));
            // Studio owns this additive schema in the tenant application database.
            // PrepareDatabase is reused by runtime entry points; the version check keeps steady-state requests DDL-free.
            EnsureStudioTenantSchema(databaseName);
            if (!upgrade)
                SetProvisioning(state, instance, "Initializing");
            var plan = RequirePlan(instance.ApplicationCode, instance.PlanId, state);
            _sql.InitializeConfiguration(databaseName, instance.TenantId, instance.ApplicationCode, instance.Id, plan.DisplayName);
            ImportFilesystem(instance);
            if (!upgrade)
            {
                instance.ProvisioningOwner = null;
                _store.Save(state);
            }
        }
        catch (Exception exception)
        {
            if (exception is OnboardingException { Code: "provisioning-in-progress" or "recovery-required" or "database-awaiting-creation" })
                throw;
            instance.ProvisioningState = "Failed";
            instance.ProvisioningError = Sanitize(exception.Message);
            instance.ProvisioningOwner = null;
            _store.Save(state);
            if (exception is OnboardingException)
                throw;
            throw new OnboardingException(500, "provisioning-failed", Sanitize(exception.Message));
        }
    }

    private void EnsureStudioTenantSchema(string databaseName)
    {
        using var connection = new SqlConnection(_sql.TenantConnectionString(databaseName));
        connection.Open();
        if (!StudioTenantSchema.IsCurrent(connection))
            StudioTenantSchema.EnsureCreated(connection);
    }

    private void RejectBusy(StoredInstance instance)
    {
        if (instance.ProvisioningState == "RecoveryRequired")
            throw new OnboardingException(409, "recovery-required", instance.ProvisioningError ?? "The application database needs recovery and was not recreated.");
        if (instance.ProvisioningState is not ("DatabaseCreating" or "Migrating" or "Initializing"))
            return;
        if (string.IsNullOrEmpty(instance.ProvisioningOwner) || instance.ProvisioningStartedAtUtc is null)
            return;
        if (DateTimeOffset.UtcNow - instance.ProvisioningStartedAtUtc.Value < TimeSpan.FromSeconds(_databases.LeaseSeconds))
            throw new OnboardingException(409, "provisioning-in-progress", "This application instance is already being provisioned.");
    }

    private void SetProvisioning(FoundationState state, StoredInstance instance, string provisioningState)
    {
        instance.ProvisioningState = provisioningState;
        instance.ProvisioningStartedAtUtc = DateTimeOffset.UtcNow;
        _store.Save(state);
    }

    private IReadOnlyList<TenantMigration> MigrationsFor(StoredInstance instance)
    {
        var migrations = new List<TenantMigration>();
        foreach (var pluginId in instance.PluginIds)
        {
            var schema = TenantDatabaseNames.SchemaForPlugin(pluginId);
            var plugin = PlatformCatalogue.FindPlugin(pluginId);
            if (plugin is null)
                continue;
            if (!PluginContributionRegistry.TryGetMigrationSource(pluginId, plugin.Version, out var source))
                continue;
            foreach (var script in source.Scripts)
            {
                migrations.Add(new TenantMigration(
                    script.MigrationId,
                    pluginId,
                    script.PluginVersion,
                    schema,
                    source.TenantSchemaCompatibility.SchemaVersion,
                    script.Script(schema)));
            }
        }

        return migrations;
    }

    private void ImportFilesystem(StoredInstance instance)
    {
        var root = _store.InstanceRoot(instance.TenantId, instance.ApplicationCode, instance.Id);
        if (!Directory.Exists(root))
            return;
        foreach (var pluginId in instance.PluginIds)
        {
            var plugin = PlatformCatalogue.FindPlugin(pluginId);
            if (plugin is null)
                continue;
            var records = _store.Records(root, plugin);
            if (records.Count > 0 && _sql.TableExists(DatabaseName(instance), TenantDatabaseNames.SchemaForPlugin(plugin.Id), "Record"))
                _sql.ImportIfEmpty(DatabaseName(instance), plugin.Id, records);
        }
    }

    private void ValidateWorkflow(StoredInstance instance, PluginSeed plugin, string kind, PluginRecordInput input)
    {
        var kinds = PluginContributionRegistry.RecordKindsFor(plugin.Id);
        if (kinds.Count == 0 || !kinds.Contains(kind, StringComparer.Ordinal))
            throw new OnboardingException(400, "invalid-record", $"'{plugin.Name}' does not accept '{kind}'.");
        if (input.Amount is not null)
            RequireAmount(input.Amount);
    }

    private static void RequireAmount(decimal? amount)
    {
        if (amount is null || amount <= 0 || decimal.Round(amount.Value, 2) != amount)
            throw new OnboardingException(400, "invalid-record", "Amount must be greater than zero and use at most two decimal places.");
    }

    private StoredRecord Append(StoredInstance instance, PluginSeed plugin, string kind, string title, string? referenceId, decimal? amount, string? linkedId)
    {
        var record = new StoredRecord
        {
            Id = "rec-" + Guid.NewGuid().ToString("N")[..8],
            Kind = kind,
            Title = title,
            ReferenceId = string.IsNullOrWhiteSpace(referenceId) ? null : referenceId.Trim(),
            Amount = amount,
            LinkedRecordId = linkedId
        };
        _sql.Insert(DatabaseName(instance), plugin.Id, record);
        return record;
    }

    private static string DatabaseName(StoredInstance instance) =>
        instance.DatabaseName ?? throw new OnboardingException(409, "instance-not-ready", "The application database is not registered.");

    private static void RequireApplicationContext(StoredInstance instance, string? applicationCode)
    {
        if (string.IsNullOrWhiteSpace(applicationCode))
            return;
        if (!string.Equals(applicationCode.Trim(), instance.ApplicationCode, StringComparison.Ordinal))
            throw new OnboardingException(409, "application-mismatch", "This instance belongs to a different application.");
    }

    private static string Sanitize(string message)
    {
        if (message.Contains("Password=", StringComparison.OrdinalIgnoreCase) || message.Contains("Pwd=", StringComparison.OrdinalIgnoreCase) || message.Contains("connection string", StringComparison.OrdinalIgnoreCase))
            return "The application database operation failed.";
        return message.Length > 500 ? message[..500] : message;
    }

    internal string RegisteredDatabaseName(string instanceId)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var instance = _store.Load().Instances.Single(item => item.Id == instanceId);
            return DatabaseName(instance);
        }
    }

    internal IReadOnlyList<TenantMigrationStatus> MigrationHistory(string instanceId)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var instance = _store.Load().Instances.Single(item => item.Id == instanceId);
            return _sql.History(DatabaseName(instance));
        }
    }

    internal string? ApplicationConfiguration(string instanceId)
    {
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var instance = _store.Load().Instances.Single(item => item.Id == instanceId);
            return _sql.ConfigurationValue(DatabaseName(instance), "application.profile");
        }
    }

    private QuoteView BuildQuote(StoredCheckout checkout, PlanSeed plan, IReadOnlyList<string> selected, IReadOnlyList<string> approved)
    {
        var composition = Resolve(plan, selected, approved);
        var application = PlatformCatalogue.Application(plan.ApplicationCode);
        var lines = new List<InvoiceLineView>
        {
            new("plan", null, plan.DisplayName + " subscription", checkout.QuotedPrice ?? plan.Price ?? throw new OnboardingException(409, "plan-unpriced", "This plan has no approved price."))
        };
        foreach (var module in composition.Result.Modules.OrderBy(item => item.Id.Value, StringComparer.Ordinal))
        {
            if (!module.IsAuthorized)
                continue;
            var plugin = PlatformCatalogue.FindPlugin(module.Id.Value)!;
            var included = PlatformCatalogue.IsIncluded(plugin, plan.ApplicationCode, plan.NumericLevel);
            var amount = included ? 0m : plugin.Price ?? 0m;
            var kind = included ? "included" : selected.Contains(plugin.Id) ? "ala-carte" : "dependency";
            lines.Add(new InvoiceLineView(kind, plugin.Id, plugin.Name, amount));
        }

        lines.Add(new InvoiceLineView("discount", null, "Discounts", 0m));
        lines.Add(new InvoiceLineView("tax", null, "Tax", 0m));
        var pending = composition.Result.PendingApprovals.Select(item =>
        {
            var plugin = PlatformCatalogue.FindPlugin(item.ModuleId.Value)!;
            var consumer = composition.Result.Edges.FirstOrDefault(edge => edge.DependencyId == item.ModuleId);
            var requiredBy = consumer is null ? "Selected composition" : PlatformCatalogue.FindPlugin(consumer.ConsumerId.Value)!.Name;
            return new PendingApprovalView(plugin.Id, plugin.Name, item.PriceAmount, item.CurrencyCode, requiredBy);
        }).ToArray();
        var blocked = composition.Result.Modules
            .Where(module => module.Authorization == ModuleAuthorization.BlockedByPendingApproval)
            .Select(module => $"'{module.Id.Value}' is blocked until its chargeable dependency is approved.")
            .ToArray();
        var amountDue = lines.Where(line => line.Kind is "plan" or "ala-carte" or "dependency").Sum(line => line.Amount);
        var payable = composition.Result.Status == ModuleResolutionStatus.Resolved && pending.Length == 0 && blocked.Length == 0;
        return new QuoteView(
            checkout.Id,
            checkout.TenantId,
            plan.ApplicationCode,
            application.Name,
            plan.Id,
            plan.DisplayName,
            "Monthly",
            Currency,
            lines,
            pending,
            blocked,
            amountDue,
            payable);
    }

    private Composition Resolve(PlanSeed plan, IReadOnlyList<string> selected, IReadOnlyList<string> approved)
    {
        var mandatory = PlatformCatalogue.Mandatory(plan.ApplicationCode);
        var includedOptional = PlatformCatalogue.ForApplication(plan.ApplicationCode)
            .Where(plugin => !PlatformCatalogue.IsMandatory(plugin.Id, plan.ApplicationCode) && PlatformCatalogue.IsIncluded(plugin, plan.ApplicationCode, plan.NumericLevel))
            .Select(plugin => plugin.Id);
        var already = includedOptional.Concat(selected).Concat(approved).Distinct(StringComparer.Ordinal).Select(ModuleId.Parse).ToArray();
        var result = ModuleDependencyResolver.Resolve(_registry, mandatory, already);
        if (result.Status == ModuleResolutionStatus.Failed)
        {
            var message = result.Diagnostics.Count == 0 ? "Dependency resolution failed." : result.Diagnostics[0].Message;
            throw new OnboardingException(409, "resolution-failed", message);
        }

        return new Composition(result, result.PendingApprovals.Select(item => item.ModuleId.Value).ToHashSet(StringComparer.Ordinal));
    }

    private LaunchView LaunchLocked(FoundationState state, StoredInstance instance)
    {
        var plan = RequirePlan(instance.ApplicationCode, instance.PlanId, state);
        var application = PlatformCatalogue.Application(instance.ApplicationCode);
        var plugins = instance.PluginIds.Select(id =>
        {
            var plugin = PlatformCatalogue.FindPlugin(id)!;
            var active = _lifecycle.TryGet(Identity(instance), ModuleId.Parse(id), out var installation) && installation!.Operational;
            return new LaunchPluginView(plugin.Id, plugin.Name, active ? "active" : instance.Status);
        }).ToArray();
        var features = PlatformCatalogue.Features.Where(feature => feature.ApplicationCode == instance.ApplicationCode).Select(feature =>
        {
            var pluginActive = instance.PluginIds.Contains(feature.PluginId);
            var rule = FeatureRule(state, instance, feature);
            var minimum = rule.Minimum;
            var levelMet = rule.Enabled && (minimum is null || instance.NumericLevel >= minimum.Value);
            var entitled = pluginActive && levelMet;
            string? upgrade = entitled || minimum is null || levelMet
                ? null
                : PlatformCatalogue.UpgradePlanName(instance.ApplicationCode, minimum!.Value);
            return new LaunchFeatureView(feature.Id, feature.Name, feature.PluginId, entitled, upgrade);
        }).ToArray();
        var hostname = state.Domains.FirstOrDefault(item => item.InstanceId == instance.Id && item.DomainType == "subdomain" && item.VerificationState == "verified")?.Hostname;
        return new LaunchView(
            instance.Id,
            instance.TenantId,
            instance.ApplicationCode,
            application.Name,
            plan.DisplayName,
            instance.Status,
            instance.TenantId + "/" + instance.ApplicationCode + "/" + instance.Id,
            plugins,
            features,
            hostname);
    }

    private static ApplicationInstanceIdentity Identity(StoredInstance instance) =>
        ApplicationInstanceIdentity.Create(
            ApplicationInstanceId.Parse(instance.Id),
            TenantId.Parse(instance.TenantId),
            ApplicationId.Parse(instance.ApplicationCode),
            FirmId.Parse(instance.FirmId),
            InstanceCode.Parse(instance.Id),
            ApplicationInstanceStatus.Active,
            CompositionVersion.Parse("1.0.0"),
            InstanceMetadataVersion.Parse("1.0.0"),
            ConfigurationVersion.Parse("1.0.0"));

    private static StoredInstance ReadyInstance(FoundationState state, string? instanceId, string? applicationCode)
    {
        var instance = state.Instances.SingleOrDefault(item => item.Id == instanceId)
            ?? throw new OnboardingException(404, "instance-not-found", "This application instance has not been provisioned.");
        RequireApplicationContext(instance, applicationCode);
        if (instance.Status != "ready" || instance.ProvisioningState is "Failed" or "RecoveryRequired" or "DatabaseCreating" or "Migrating" or "Initializing")
            throw new OnboardingException(409, "instance-not-ready", "The application is not ready.");
        return instance;
    }

    private static PluginSeed ActivePlugin(StoredInstance instance, string? pluginId)
    {
        var plugin = PlatformCatalogue.FindPlugin(pluginId)
            ?? throw new OnboardingException(404, "plugin-not-found", "Plugin is not in the catalogue.");
        if (!PlatformCatalogue.Supports(plugin, instance.ApplicationCode) || !instance.PluginIds.Contains(plugin.Id))
            throw new OnboardingException(409, "plugin-not-active", $"'{plugin.Name}' is not active for this application instance.");
        return plugin;
    }

    private static void RejectForeignPlugins(string applicationCode, IReadOnlyList<string> selected)
    {
        foreach (var pluginId in selected)
        {
            var plugin = PlatformCatalogue.FindPlugin(pluginId)
                ?? throw new OnboardingException(400, "unknown-plugin", $"Plugin '{pluginId}' is not in the catalogue.");
            if (!PlatformCatalogue.Supports(plugin, applicationCode) || PlatformCatalogue.IsMandatory(plugin.Id, applicationCode))
                throw new OnboardingException(400, "incompatible-plugin", $"'{plugin.Name}' cannot be added to this application.");
        }
    }

    private PlanSeed RequirePlan(string? applicationCode, string? planId, FoundationState? state = null)
    {
        var code = RequireApplication(applicationCode);
        var plan = PlatformCatalogue.FindPlan(planId) ?? CustomPlan(state, planId);
        if (plan is null)
            throw new OnboardingException(404, "plan-not-found", "Choose a plan offered by this application.");
        if (plan.ApplicationCode != code)
            throw new OnboardingException(400, "plan-application", "That plan belongs to a different application.");
        return plan;
    }

    private static string RequireApplication(string? applicationCode)
    {
        var code = (applicationCode ?? "").Trim();
        if (!PlatformCatalogue.IsApplication(code))
            throw new OnboardingException(404, "application-not-found", "Choose DruChi Commerce.");
        return code;
    }

    private static StoredCheckout FindCheckout(FoundationState state, string? checkoutId) =>
        state.Checkouts.SingleOrDefault(item => item.Id == checkoutId)
            ?? throw new OnboardingException(404, "checkout-not-found", "Checkout was not found.");

    private static List<string> NormalizeIds(IReadOnlyList<string>? ids, string role)
    {
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in ids ?? [])
        {
            var value = (id ?? "").Trim();
            if (value.Length == 0)
                throw new OnboardingException(400, "invalid-plugin", $"A {role} id is required.");
            if (!seen.Add(value))
                throw new OnboardingException(400, "invalid-plugin", $"'{value}' is listed more than once.");
            result.Add(value);
        }

        return result;
    }

    private static PlanView CustomerPlan(PlanSeed plan) =>
        new(
            plan.Id,
            plan.DisplayName,
            plan.Description,
            plan.Benefits,
            plan.Price ?? throw new OnboardingException(409, "plan-unpriced", "This plan has no approved price."),
            Currency,
            "Monthly",
            PlatformCatalogue.ForApplication(plan.ApplicationCode)
                .Where(plugin => PlatformCatalogue.IsIncluded(plugin, plan.ApplicationCode, plan.NumericLevel))
                .Select(plugin => plugin.Name)
                .ToArray());

    private static PluginView CustomerPlugin(PluginSeed plugin, PlanSeed plan)
    {
        var included = PlatformCatalogue.IsIncluded(plugin, plan.ApplicationCode, plan.NumericLevel);
        return new PluginView(
            plugin.Id,
            plugin.Name,
            plugin.Description,
            plugin.Features,
            PlatformCatalogue.IsMandatory(plugin.Id, plan.ApplicationCode),
            included,
            included ? null : plugin.Price,
            included ? null : plugin.Price is null ? null : Currency,
            plugin.Dependencies.Select(id => PlatformCatalogue.FindPlugin(id)!.Name).ToArray());
    }

    private static PluginRecordView ToView(string pluginId, StoredRecord record) =>
        new(record.Id, pluginId, record.Kind, record.Title, record.ReferenceId, record.Amount, record.LinkedRecordId, record.Payload);

    private static string NextId(FoundationState state, string prefix)
    {
        var used = new HashSet<string>(StringComparer.Ordinal);
        foreach (var tenant in state.Tenants) used.Add(tenant.Id);
        foreach (var checkout in state.Checkouts)
        {
            used.Add(checkout.Id);
            if (checkout.PaymentId is not null) used.Add(checkout.PaymentId);
            if (checkout.InstanceId is not null) used.Add(checkout.InstanceId);
            if (checkout.FirmId is not null) used.Add(checkout.FirmId);
        }

        foreach (var instance in state.Instances)
        {
            used.Add(instance.Id);
            used.Add(instance.FirmId);
        }

        for (var attempt = 0; attempt < 8; attempt++)
        {
            var id = prefix + "-" + Guid.NewGuid().ToString("N")[..8];
            if (used.Add(id))
                return id;
        }

        throw new OnboardingException(500, "identifier", "Could not allocate an identifier.");
    }

    private sealed record Composition(ModuleResolutionResult Result, HashSet<string> Pending);
}
