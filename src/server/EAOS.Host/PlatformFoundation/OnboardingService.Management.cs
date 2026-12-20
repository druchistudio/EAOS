using EAOS.Contracts.Identity;
using EAOS.Contracts.Modules;
using EAOS.ModulePlatform.Lifecycle;
using EAOS.ModulePlatform.Resolution;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

public static class ManagementAuthorization
{
    public const string Permission = "platform-management";
}

public sealed record ManagementPluginSummary(
    string Id, string Name, string Description, string Version, string Publisher, string Category, string Status,
    IReadOnlyList<string> Applications, bool Mandatory, decimal? Price, string? CurrencyCode, bool RequiresApproval,
    IReadOnlyList<string> Dependencies, string Migration);

public sealed record ManagementPluginDetail(
    ManagementPluginSummary Summary,
    IReadOnlyList<string> RequiredDependencies,
    IReadOnlyList<string> OptionalDependents,
    IReadOnlyList<string> Features,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<string> Entitlements,
    bool MetadataAvailable,
    bool OperatesOffline,
    string SchemaBoundary);

public sealed record ManagementApplicationDetail(
    string Code, string Name, string Summary, string Version, string Status,
    IReadOnlyList<string> MandatoryPluginIds,
    IReadOnlyList<string> OptionalPluginIds,
    IReadOnlyList<string> PlanIds);

public sealed record ManagementPlanDetail(
    string Id, string ApplicationCode, string DisplayName, string Description, decimal PriceAmount, string CurrencyCode,
    string BillingPeriod, string Status, int Revision, int InternalLevel, bool CataloguePlan,
    IReadOnlyList<string> Benefits, IReadOnlyList<string> IncludedPluginIds, IReadOnlyList<ManagementFeatureDetail> Features);

public sealed record ManagementFeatureDetail(string Id, string Name, string PluginId, bool Enabled, int? InternalMinimumLevel, string? CustomerUpgrade);

public sealed record ManagementCompositionPreview(
    string Status, IReadOnlyList<string> Mandatory, IReadOnlyList<string> Selected, IReadOnlyList<string> RequiredDependencies,
    IReadOnlyList<string> PaidDependencies, IReadOnlyList<string> Issues, decimal EstimatedCharges, bool Valid, bool Activated);

public sealed record ManagementTenantSummary(
    string Id, string Name, string Email, string Status, string? RegisteredAtUtc, int ApplicationCount, int InstanceCount,
    string SubscriptionStatus, string PaymentStatus, string ProvisioningStatus, string? MobileNumber = null);

public sealed record ManagementTenantPage(IReadOnlyList<ManagementTenantSummary> Items, int Page, int PageSize, int Total);

public sealed record ManagementTenantDetail(
    ManagementTenantSummary Summary,
    IReadOnlyList<ManagementInstanceSummary> Instances,
    IReadOnlyList<ManagementPaymentRow> Payments,
    IReadOnlyList<ManagementDatabaseRow> Databases,
    IReadOnlyList<string> Timeline,
    IReadOnlyList<ManagementAuditRow> Audits);

public sealed record ManagementInstanceSummary(
    string Id, string TenantId, string TenantName, string ApplicationCode, string PlanId, string PlanName, string Status,
    string ProvisioningState, string? DatabaseName, int PluginCount, int PlanRevision,
    string? Hostname = null, string ProvisioningMode = "", string DatabaseAvailability = "", string? ProvisioningError = null, string? UpdatedAtUtc = null);

public sealed record ManagementInstanceDetail(
    ManagementInstanceSummary Summary,
    IReadOnlyList<ManagementInstancePlugin> Plugins,
    IReadOnlyList<string> Timeline,
    string? ProvisioningError,
    string? LeaseOwner,
    string? LeaseStartedAtUtc);

public sealed record ManagementInstancePlugin(
    string Id, string Name, string Version, string Lifecycle, string Classification, string DependencyStatus, string EntitlementStatus,
    bool Registered, bool IncludedInPlan, bool Selected, bool Approved, bool Installed, bool Active);

public sealed record ManagementDatabaseRow(
    string? DatabaseName, string TenantId, string TenantName, string ApplicationCode, string InstanceId,
    string ConfigurationReference, string NamePrefix, string ProvisioningState, string? Error,
    string ProvisioningMode = "", string DatabaseAvailability = "", string? ConnectionProfileId = null);

public sealed record ManagementMigrationRow(
    string InstanceId, string TenantId, string ApplicationCode, string PluginId, string MigrationId, string Status,
    string? StartedAtUtc, string? FinishedAtUtc, string? Error);

public sealed record ManagementPaymentRow(
    string PaymentId, string InvoiceNumber, string TenantId, string? InstanceId, decimal Amount, string CurrencyCode,
    string Method, string? Reference, string SubmittedAtUtc, string State);

public sealed record ManagementAuditRow(string ActorId, string Action, string Resource, string Detail, string AtUtc);

public sealed class PlanDraftRequest
{
    public string? Id { get; set; }
    public string? ApplicationCode { get; set; }
    public string? DisplayName { get; set; }
    public string? Description { get; set; }
    public decimal? PriceAmount { get; set; }
    public string? BillingPeriod { get; set; }
    public string? Status { get; set; }
    public int? InternalLevel { get; set; }
    public string[]? Benefits { get; set; }
    public FeatureDraft[]? Features { get; set; }
}

public sealed class FeatureDraft
{
    public string? Id { get; set; }
    public int? MinimumLevel { get; set; }
    public bool Enabled { get; set; } = true;
}

public sealed class CompositionPreviewRequest
{
    public string? PlanId { get; set; }
    public string[]? SelectedPluginIds { get; set; }
    public string[]? ApprovedDependencyIds { get; set; }
}

public sealed partial class OnboardingService
{
    public IReadOnlyList<ManagementPluginSummary> ManagementPlugins(string? actor, string? permission) =>
        WithManager(actor, permission, state => PlatformCatalogue.Plugins.Select(plugin => PluginSummary(plugin, state)).ToArray());

    public ManagementPluginDetail ManagementPlugin(string? actor, string? permission, string? pluginId)
    {
        return WithManager(actor, permission, state =>
        {
            var plugin = PlatformCatalogue.FindPlugin(pluginId) ?? throw new OnboardingException(404, "plugin-not-found", "Plugin is not in the catalogue.");
            if (!_registry.TryGet(ModuleId.Parse(plugin.Id), ModuleVersion.Parse(plugin.Version), out var manifest) || manifest is null)
                throw new OnboardingException(500, "plugin-missing", "The registered manifest could not be opened.");
            var dependents = PlatformCatalogue.Plugins.Where(item => item.Dependencies.Contains(plugin.Id)).Select(item => item.Id).ToArray();
            var features = PlatformCatalogue.Features.Where(item => item.PluginId == plugin.Id).Select(item => item.Id).Distinct().ToArray();
            return new ManagementPluginDetail(
                PluginSummary(plugin, state),
                plugin.Dependencies,
                dependents,
                features,
                manifest.Permissions.Select(item => item.ResourceId + "." + item.Permission).ToArray(),
                manifest.Entitlements.Select(item => item.EntitlementId).ToArray(),
                manifest.Configuration.Count > 0,
                manifest.Offline.OperatesOffline,
                manifest.Database.SchemaBoundaryId);
        });
    }

    public IReadOnlyList<ManagementApplicationDetail> ManagementApplications(string? actor, string? permission) =>
        WithManager(actor, permission, _ => PlatformCatalogue.Applications.Select(ApplicationDetail).ToArray());

    public ManagementApplicationDetail ManagementApplication(string? actor, string? permission, string? code) =>
        WithManager(actor, permission, _ =>
        {
            var application = PlatformCatalogue.FindApplication(code) ?? throw new OnboardingException(404, "application-not-found", "Application was not found.");
            return ApplicationDetail(application);
        });

    public ManagementCompositionPreview PreviewComposition(string? actor, string? permission, string? applicationCode, CompositionPreviewRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return WithManager(actor, permission, state =>
        {
            var plan = RequirePlan(applicationCode, request.PlanId, state);
            var selected = NormalizeIds(request.SelectedPluginIds, "selected plugin");
            var approved = NormalizeIds(request.ApprovedDependencyIds, "approved dependency");
            RejectForeignPlugins(plan.ApplicationCode, selected);
            var mandatory = PlatformCatalogue.Mandatory(plan.ApplicationCode);
            var included = PlatformCatalogue.ForApplication(plan.ApplicationCode)
                .Where(plugin => !PlatformCatalogue.IsMandatory(plugin.Id, plan.ApplicationCode) && PlatformCatalogue.IsIncluded(plugin, plan.ApplicationCode, plan.NumericLevel))
                .Select(plugin => plugin.Id);
            var already = included.Concat(selected).Concat(approved).Distinct(StringComparer.Ordinal).Select(ModuleId.Parse).ToArray();
            var result = ModuleDependencyResolver.Resolve(_registry, mandatory, already);
            var paid = result.PendingApprovals.Select(item => item.ModuleId.Value).ToArray();
            var issues = result.Diagnostics.Select(item => item.Message).ToArray();
            var charges = result.PendingApprovals.Sum(item => item.PriceAmount);
            return new ManagementCompositionPreview(
                result.Status.ToString(),
                mandatory.Select(item => item.Value).ToArray(),
                selected,
                result.InstallationOrder.Select(item => item.Value).Where(id => !selected.Contains(id) && !mandatory.Any(item => item.Value == id)).ToArray(),
                paid,
                issues,
                charges,
                result.Status == ModuleResolutionStatus.Resolved && paid.Length == 0,
                false);
        });
    }

    public IReadOnlyList<ManagementPlanDetail> ManagementPlans(string? actor, string? permission, string? applicationCode) =>
        WithManager(actor, permission, state =>
        {
            var code = string.IsNullOrWhiteSpace(applicationCode) ? null : RequireApplication(applicationCode);
            return AllPlanSeeds(state).Where(plan => code is null || plan.ApplicationCode == code).Select(plan => PlanDetail(state, plan)).ToArray();
        });

    public ManagementPlanDetail SavePlan(string? actor, string? permission, PlanDraftRequest request, bool create)
    {
        ArgumentNullException.ThrowIfNull(request);
        return WithManager(actor, permission, state =>
        {
            var actorId = actor!.Trim();
            PlanSeed seed;
            if (create)
            {
                var id = RequireToken(request.Id, "plan id");
                if (PlatformCatalogue.FindPlan(id) is not null || state.CustomPlans.Any(item => item.Id == id))
                    throw new OnboardingException(409, "plan-exists", "That plan id is already registered.");
                var code = RequireApplication(request.ApplicationCode);
                var level = request.InternalLevel ?? throw new OnboardingException(400, "invalid-plan", "An internal level is required for a new plan.");
                if (level is < 1 or > 9)
                    throw new OnboardingException(400, "invalid-plan", "The internal level must stay between 1 and 9.");
                seed = new PlanSeed(id, code, RequireText(request.DisplayName, "Plan name"), RequireText(request.Description, "Description"), level, RequirePrice(request.PriceAmount), RequireBenefits(request.Benefits));
                state.CustomPlans.Add(new StoredCustomPlan
                {
                    Id = seed.Id, ApplicationCode = seed.ApplicationCode, DisplayName = seed.DisplayName, Description = seed.Description,
                    NumericLevel = seed.NumericLevel, Price = seed.Price ?? throw new OnboardingException(409, "plan-unpriced", "This plan has no approved price."), Benefits = seed.Benefits.ToList(), ActorId = actorId, AtUtc = DateTimeOffset.UtcNow
                });
            }
            else
            {
                seed = FindAnyPlan(state, request.Id) ?? throw new OnboardingException(404, "plan-not-found", "Choose a plan offered by this application.");
            }

            var revision = new StoredPlanRevision
            {
                PlanId = seed.Id,
                Revision = CurrentPlanRevision(state, seed.Id) + 1,
                DisplayName = string.IsNullOrWhiteSpace(request.DisplayName) ? seed.DisplayName : RequireText(request.DisplayName, "Plan name"),
                Description = string.IsNullOrWhiteSpace(request.Description) ? seed.Description : RequireText(request.Description, "Description"),
                Price = request.PriceAmount is null ? CurrentCustomerPrice(state, seed) : RequirePrice(request.PriceAmount),
                BillingPeriod = string.IsNullOrWhiteSpace(request.BillingPeriod) ? "Monthly" : RequireText(request.BillingPeriod, "Billing period"),
                Status = NormalizePlanStatus(request.Status),
                Benefits = request.Benefits is null ? seed.Benefits.ToList() : RequireBenefits(request.Benefits).ToList(),
                Features = NormalizeFeatures(request.Features),
                ActorId = actorId,
                AtUtc = DateTimeOffset.UtcNow
            };
            state.PlanRevisions.Add(revision);
            AuditManagement(state, actorId, create ? "plan-created" : "plan-revised", seed.Id, "Revision " + revision.Revision + ". Existing subscriptions were not rewritten.");
            _store.Save(state);
            return PlanDetail(state, seed);
        });
    }

    public ManagementTenantPage ManagementTenants(string? actor, string? permission, string? search, string? status, string? sort, int? page, int? pageSize)
    {
        return WithManager(actor, permission, state =>
        {
            var filtered = state.Tenants.Select(tenant => TenantSummary(state, tenant)).Where(item =>
                (string.IsNullOrWhiteSpace(status) || status == "All" || item.Status == status)
                && (string.IsNullOrWhiteSpace(search) || item.Name.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase) || item.Id.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase))).ToList();
            filtered.Sort((left, right) => string.Equals(sort, "id", StringComparison.OrdinalIgnoreCase)
                ? string.CompareOrdinal(left.Id, right.Id)
                : string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase));
            var size = pageSize is null or < 1 ? 25 : Math.Min(pageSize.Value, 100);
            var index = page is null or < 1 ? 1 : page.Value;
            return new ManagementTenantPage(filtered.Skip((index - 1) * size).Take(size).ToArray(), index, size, filtered.Count);
        });
    }

    public ManagementTenantDetail ManagementTenant(string? actor, string? permission, string? tenantId) =>
        WithManager(actor, permission, state =>
        {
            var tenant = FindTenant(state, tenantId);
            var instances = state.Instances.Where(item => item.TenantId == tenant.Id).Select(item => InstanceSummary(state, item)).ToArray();
            var payments = state.Payments.Where(item => item.TenantId == tenant.Id).Select(item => PaymentRow(state, item)).ToArray();
            var databases = instances.Select(item => DatabaseRow(state, state.Instances.Single(instance => instance.Id == item.Id))).ToArray();
            return new ManagementTenantDetail(TenantSummary(state, tenant), instances, payments, databases, TenantTimeline(state, tenant), Audits(state, tenant.Id));
        });

    public ManagementTenantSummary SetTenantStatus(string? actor, string? permission, string? tenantId, string? status)
    {
        return WithManager(actor, permission, state =>
        {
            var tenant = FindTenant(state, tenantId);
            var next = status?.Trim();
            if (next is not ("active" or "suspended"))
                throw new OnboardingException(400, "invalid-tenant", "A tenant can be activated or suspended.");
            tenant.Status = next;
            AuditManagement(state, actor!.Trim(), "tenant-" + next, tenant.Id, "Tenant records and databases were kept.");
            _store.Save(state);
            return TenantSummary(state, tenant);
        });
    }

    public IReadOnlyList<ManagementInstanceSummary> ManagementInstances(string? actor, string? permission, string? tenantId, string? applicationCode) =>
        WithManager(actor, permission, state => state.Instances.Where(item =>
            (string.IsNullOrWhiteSpace(tenantId) || item.TenantId == tenantId)
            && (string.IsNullOrWhiteSpace(applicationCode) || item.ApplicationCode == applicationCode))
            .Select(item => InstanceSummary(state, item)).ToArray());

    public ManagementInstanceDetail ManagementInstance(string? actor, string? permission, string? instanceId) =>
        WithManager(actor, permission, state =>
        {
            var instance = FindInstance(state, instanceId);
            return new ManagementInstanceDetail(InstanceSummary(state, instance), InstancePlugins(state, instance), InstanceTimeline(state, instance), string.IsNullOrWhiteSpace(instance.ProvisioningError) ? null : Sanitize(instance.ProvisioningError), instance.ProvisioningOwner, Format(instance.ProvisioningStartedAtUtc));
        });

    public IReadOnlyList<ManagementDatabaseRow> ManagementDatabases(string? actor, string? permission)
    {
        RequireManager(actor, permission);
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var changed = false;
            foreach (var instance in state.Instances)
            {
                if (instance.ProvisioningState != "Completed" || string.IsNullOrWhiteSpace(instance.DatabaseName))
                    continue;
                bool exists;
                try
                {
                    exists = _sql.Exists(instance.DatabaseName);
                }
                catch (OnboardingException)
                {
                    continue;
                }

                if (exists)
                    continue;
                instance.ProvisioningState = "RecoveryRequired";
                instance.DatabaseAvailability = "Unavailable";
                instance.ProvisioningError = "The registered application database is missing. It was not recreated.";
                AuditManagement(state, actor!.Trim(), "database-recovery-required", instance.Id, "The assigned database is missing. It was not recreated.");
                changed = true;
            }

            if (changed)
                _store.Save(state);
            return state.Instances.Select(item => DatabaseRow(state, item)).ToArray();
        }
    }

    public IReadOnlyList<ManagementMigrationRow> ManagementMigrations(string? actor, string? permission, string? tenantId, string? applicationCode, string? instanceId, string? pluginId, string? status)
    {
        RequireManager(actor, permission);
        List<(StoredInstance Instance, string TenantId, string Application)> targets;
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var loaded = _store.Load();
            targets = loaded.Instances.Where(item =>
                !string.IsNullOrWhiteSpace(item.DatabaseName)
                && (string.IsNullOrWhiteSpace(tenantId) || item.TenantId == tenantId)
                && (string.IsNullOrWhiteSpace(applicationCode) || item.ApplicationCode == applicationCode)
                && (string.IsNullOrWhiteSpace(instanceId) || item.Id == instanceId))
                .Select(item => (item, item.TenantId, item.ApplicationCode)).ToList();
        }

        var rows = new List<ManagementMigrationRow>();
        foreach (var target in targets)
        {
            try
            {
                foreach (var row in _sql.History(target.Instance.DatabaseName!))
                {
                    if (!string.IsNullOrWhiteSpace(pluginId) && row.PluginId != pluginId)
                        continue;
                    if (!string.IsNullOrWhiteSpace(status) && !string.Equals(row.Status, status, StringComparison.OrdinalIgnoreCase))
                        continue;
                    rows.Add(new ManagementMigrationRow(target.Instance.Id, target.TenantId, target.Application, row.PluginId, row.MigrationId, row.Status, Format(row.StartedAtUtc), Format(row.FinishedAtUtc), Sanitize(row.ErrorMessage ?? "")));
                }
            }
            catch (Exception exception)
            {
                rows.Add(new ManagementMigrationRow(target.Instance.Id, target.TenantId, target.Application, "", "", "unavailable", null, null, Sanitize(exception.Message)));
            }
        }

        return rows;
    }

    public LaunchView RetryProvisioning(string? actor, string? permission, string? instanceId)
    {
        RequireManager(actor, permission);
        string checkoutId;
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            var state = _store.Load();
            var instance = FindInstance(state, instanceId);
            if (instance.ProvisioningState == "Completed")
                throw new OnboardingException(409, "already-provisioned", "A completed application database is not created again.");
            if (instance.ProvisioningState == "RecoveryRequired")
                throw new OnboardingException(409, "recovery-required", Sanitize(instance.ProvisioningError ?? "The registered database is missing and was not recreated."));
            if (instance.ProvisioningState is not ("Failed" or "Pending"))
                throw new OnboardingException(409, "not-retryable", "Only a failed or waiting provisioning attempt can be retried.");
            checkoutId = instance.CheckoutId;
            AuditManagement(state, actor!.Trim(), "provisioning-retry", instance.Id, "Retry uses the existing provisioning service.");
            _store.Save(state);
        }

        return Provision(checkoutId);
    }

    public ListViewPreference? ReadManagementListPreference(string? actor, string? permission, string? listId)
    {
        var id = ManagementListCatalogue.Require(listId);
        RequireListActor(actor, permission, id);
        var userId = actor!.Trim();
        try
        {
            var fromSql = ReadListPreferenceFromUserSetting(SmpDatabaseName(), userId, id);
            if (fromSql is not null)
                return fromSql;
        }
        catch (OnboardingException)
        {
            // Fall back to the file store when the SMP database is unavailable in this process.
        }

        var fromFile = _listPreferences.Read(userId, ManagementListCatalogue.Scope, id);
        if (fromFile is not null)
        {
            try
            {
                MirrorListPreferenceToUserSetting(SmpDatabaseName(), userId, id, fromFile);
            }
            catch (OnboardingException)
            {
            }
        }

        return fromFile;
    }

    public ListViewPreference SaveManagementListPreference(string? actor, string? permission, string? listId, ListViewPreference? preference)
    {
        var id = ManagementListCatalogue.Require(listId);
        RequireListActor(actor, permission, id);
        if (preference is null)
            throw new OnboardingException(400, "invalid-preference", "A list preference is required.");
        try
        {
            ListPreferenceStore.Validate(ManagementListCatalogue.Entity(id), preference);
        }
        catch (RuntimeValidationException exception)
        {
            throw new OnboardingException(400, exception.Code, exception.Message);
        }

        var userId = actor!.Trim();
        try
        {
            MirrorListPreferenceToUserSetting(SmpDatabaseName(), userId, id, preference);
        }
        catch (OnboardingException)
        {
            // File store remains authoritative when the SMP database is unavailable in this process.
        }

        _listPreferences.Write(userId, ManagementListCatalogue.Scope, id, preference);
        return preference;
    }

    private void RequireListActor(string? actor, string? permission, string listId)
    {
        if (listId == "smp.payments" && string.Equals(permission, PaymentVerificationOptions.Permission, StringComparison.Ordinal))
        {
            RequireAdministrator(actor);
            return;
        }

        RequireManager(actor, permission);
    }

    private T WithManager<T>(string? actor, string? permission, Func<FoundationState, T> action)
    {
        RequireManager(actor, permission);
        lock (_gate)
        {
            using var planeLock = _store.AcquireLock();
            return action(_store.Load());
        }
    }

    private void RequireManager(string? actor, string? permission)
    {
        if (!string.Equals(permission, ManagementAuthorization.Permission, StringComparison.Ordinal))
            throw new OnboardingException(403, "management-forbidden", "Platform management requires the platform-management permission.");
        if (string.IsNullOrWhiteSpace(actor))
            throw new OnboardingException(403, "management-forbidden", "This actor is not a platform administrator.");
        var id = actor.Trim();
        if (_payments.Administrators.Contains(id, StringComparer.Ordinal) || IsSmpAdministrator(id))
            return;
        throw new OnboardingException(403, "management-forbidden", "This actor is not a platform administrator.");
    }

    private bool IsSmpAdministrator(string userId)
    {
        var database = string.IsNullOrWhiteSpace(_databases.SmpIdentityDatabase) ? "SaaSManagementDB" : _databases.SmpIdentityDatabase.Trim();
        if (!TenantSqlDatabase.IsSmpIdentityDatabaseName(database))
            return false;
        try
        {
            if (!_sql.Exists(database) || !_sql.ObjectExists(database, TenantSqlDatabase.SmpIdentitySchema, "AspNetUsers"))
                return false;
            return _sql.IdentityUserHasRole(IdentityBoundaryScope.Smp(database), userId, "ADMIN");
        }
        catch (Exception exception) when (exception is OnboardingException or SqlException)
        {
            return false;
        }
    }

    private IReadOnlyList<PlanSeed> VisiblePlans(FoundationState state, string code) =>
        AllPlanSeeds(state).Where(plan => plan.ApplicationCode == code && LatestRevision(state, plan.Id)?.Status != "inactive").Select(plan => Present(plan, LatestRevision(state, plan.Id))).Where(plan => plan.Price is not null).ToArray();

    private IReadOnlyList<PlanSeed> AllPlanSeeds(FoundationState state) =>
        PlatformCatalogue.Plans.Concat(state.CustomPlans.Select(CustomSeed)).ToArray();

    private static PlanSeed Present(PlanSeed seed, StoredPlanRevision? revision) =>
        revision is null ? seed : seed with { DisplayName = revision.DisplayName, Description = revision.Description, Price = revision.Price, Benefits = revision.Benefits.ToArray() };

    private decimal CurrentCustomerPrice(FoundationState state, PlanSeed plan) =>
        LatestRevision(state, plan.Id)?.Price ?? plan.Price ?? throw new OnboardingException(409, "plan-unpriced", "This plan has no approved price.");

    private static int CurrentPlanRevision(FoundationState state, string planId) => LatestRevision(state, planId)?.Revision ?? 0;

    private static StoredPlanRevision? LatestRevision(FoundationState state, string planId) =>
        state.PlanRevisions.Where(item => item.PlanId == planId).OrderByDescending(item => item.Revision).FirstOrDefault();

    private PlanSeed? CustomPlan(FoundationState? state, string? planId) =>
        state?.CustomPlans.Select(CustomSeed).SingleOrDefault(item => item.Id == planId);

    private PlanSeed? FindAnyPlan(FoundationState state, string? planId) =>
        PlatformCatalogue.FindPlan(planId) ?? CustomPlan(state, planId);

    private static PlanSeed CustomSeed(StoredCustomPlan plan) =>
        new(plan.Id, plan.ApplicationCode, plan.DisplayName, plan.Description, plan.NumericLevel, plan.Price, plan.Benefits.ToArray());

    private (bool Enabled, int? Minimum) FeatureRule(FoundationState state, StoredInstance instance, FeatureSeed feature)
    {
        if (instance.PlanRevision == 0)
            return (true, feature.MinimumLevel);
        var revision = state.PlanRevisions.FirstOrDefault(item => item.PlanId == instance.PlanId && item.Revision == instance.PlanRevision);
        var match = revision?.Features.FirstOrDefault(item => item.FeatureId == feature.Id);
        return match is null ? (true, feature.MinimumLevel) : (match.Enabled, match.MinimumLevel);
    }

    private ManagementPlanDetail PlanDetail(FoundationState state, PlanSeed seed)
    {
        var revision = LatestRevision(state, seed.Id);
        var shown = Present(seed, revision);
        var features = PlatformCatalogue.Features.Where(item => item.ApplicationCode == seed.ApplicationCode).Select(item =>
        {
            var match = revision?.Features.FirstOrDefault(feature => feature.FeatureId == item.Id);
            var enabled = match?.Enabled ?? true;
            var minimum = match?.MinimumLevel ?? item.MinimumLevel;
            var upgrade = minimum is null ? null : PlatformCatalogue.Plans.Where(plan => plan.ApplicationCode == seed.ApplicationCode && plan.NumericLevel >= minimum.Value).OrderBy(plan => plan.NumericLevel).FirstOrDefault()?.DisplayName;
            return new ManagementFeatureDetail(item.Id, item.Name, item.PluginId, enabled, minimum, upgrade);
        }).ToArray();
        return new ManagementPlanDetail(
            seed.Id, seed.ApplicationCode, shown.DisplayName, shown.Description, shown.Price ?? throw new OnboardingException(409, "plan-unpriced", "This plan has no approved price."), Currency,
            revision?.BillingPeriod ?? "Monthly", revision?.Status ?? "active", revision?.Revision ?? 0, seed.NumericLevel,
            PlatformCatalogue.FindPlan(seed.Id) is not null, shown.Benefits,
            PlatformCatalogue.ForApplication(seed.ApplicationCode).Where(plugin => PlatformCatalogue.IsIncluded(plugin, seed.ApplicationCode, seed.NumericLevel)).Select(plugin => plugin.Id).ToArray(),
            features);
    }

    private ManagementPluginSummary PluginSummary(PluginSeed plugin, FoundationState state)
    {
        _ = state;
        var applications = PlatformCatalogue.ApplicationCodes(plugin.Id);
        var mandatory = applications.Any(code => PlatformCatalogue.IsMandatory(plugin.Id, code));
        return new ManagementPluginSummary(plugin.Id, plugin.Name, plugin.Description, plugin.Version, plugin.Publisher, mandatory ? "Foundational" : "Operational", "registered", applications, mandatory, plugin.Price, plugin.Price is null ? null : Currency, plugin.Price is not null, plugin.Dependencies, plugin.Migration);
    }

    private static ManagementApplicationDetail ApplicationDetail(ApplicationSeed application)
    {
        var plugins = PlatformCatalogue.ForApplication(application.Code);
        return new ManagementApplicationDetail(application.Code, application.Name, application.Summary, "1.0.0", "active", plugins.Where(item => PlatformCatalogue.IsMandatory(item.Id, application.Code)).Select(item => item.Id).ToArray(), plugins.Where(item => !PlatformCatalogue.IsMandatory(item.Id, application.Code)).Select(item => item.Id).ToArray(), PlatformCatalogue.Plans.Where(item => item.ApplicationCode == application.Code).Select(item => item.Id).ToArray());
    }

    private ManagementTenantSummary TenantSummary(FoundationState state, StoredTenant tenant)
    {
        var instances = state.Instances.Where(item => item.TenantId == tenant.Id).ToArray();
        var payments = state.Payments.Where(item => item.TenantId == tenant.Id).ToArray();
        var subscription = instances.Any(item => item.Status == "ready") ? "active" : state.Checkouts.Any(item => item.TenantId == tenant.Id && item.Paid) ? "paid" : "none";
        var payment = payments.OrderByDescending(item => item.SubmittedAtUtc).FirstOrDefault()?.State ?? "none";
        var provisioning = instances.Select(item => item.ProvisioningState).Distinct().ToArray();
        return new ManagementTenantSummary(tenant.Id, tenant.OrganizationName, tenant.AdminEmail, tenant.Status, Format(tenant.RegisteredAtUtc), instances.Select(item => item.ApplicationCode).Distinct().Count(), instances.Length, subscription, payment, provisioning.Length == 0 ? "none" : string.Join(", ", provisioning), tenant.MobileNumber);
    }

    private ManagementInstanceSummary InstanceSummary(FoundationState state, StoredInstance instance)
    {
        var tenant = state.Tenants.SingleOrDefault(item => item.Id == instance.TenantId);
        var plan = FindAnyPlan(state, instance.PlanId);
        var hostname = state.Domains.FirstOrDefault(item => item.InstanceId == instance.Id && item.DomainType == "subdomain")?.Hostname;
        return new ManagementInstanceSummary(instance.Id, instance.TenantId, tenant?.OrganizationName ?? "", instance.ApplicationCode, instance.PlanId, plan?.DisplayName ?? instance.PlanId, instance.Status, instance.ProvisioningState, instance.DatabaseName, instance.PluginIds.Count, instance.PlanRevision, hostname, instance.ProvisioningMode, instance.DatabaseAvailability, string.IsNullOrWhiteSpace(instance.ProvisioningError) ? null : Sanitize(instance.ProvisioningError), Format(instance.ProvisioningStartedAtUtc));
    }

    private List<ManagementInstancePlugin> InstancePlugins(FoundationState state, StoredInstance instance)
    {
        var checkout = state.Checkouts.SingleOrDefault(item => item.Id == instance.CheckoutId);
        var plan = FindAnyPlan(state, instance.PlanId);
        var rows = new List<ManagementInstancePlugin>();
        foreach (var plugin in PlatformCatalogue.ForApplication(instance.ApplicationCode))
        {
            var installed = instance.PluginIds.Contains(plugin.Id);
            var active = installed && _lifecycle.TryGet(Identity(instance), ModuleId.Parse(plugin.Id), out var installation) && installation!.State == ModuleLifecycleState.Active;
            var included = plan is not null && PlatformCatalogue.IsIncluded(plugin, instance.ApplicationCode, plan.NumericLevel);
            rows.Add(new ManagementInstancePlugin(
                plugin.Id, plugin.Name, plugin.Version, active ? "active" : installed ? "installed" : "not-installed",
                PlatformCatalogue.IsMandatory(plugin.Id, instance.ApplicationCode) ? "mandatory" : "optional",
                plugin.Dependencies.Length == 0 ? "none" : string.Join(", ", plugin.Dependencies),
                included ? "included" : plugin.Price is null ? "not-included" : "paid",
                true, included, checkout?.SelectedPluginIds.Contains(plugin.Id) == true, checkout?.ApprovedDependencyIds.Contains(plugin.Id) == true, installed, active));
        }

        return rows;
    }

    private ManagementDatabaseRow DatabaseRow(FoundationState state, StoredInstance instance)
    {
        var tenant = state.Tenants.SingleOrDefault(item => item.Id == instance.TenantId);
        return new ManagementDatabaseRow(instance.DatabaseName, instance.TenantId, tenant?.OrganizationName ?? "", instance.ApplicationCode, instance.Id, "TenantDatabases", _databases.NamePrefix, instance.ProvisioningState, string.IsNullOrWhiteSpace(instance.ProvisioningError) ? null : Sanitize(instance.ProvisioningError), instance.ProvisioningMode, instance.DatabaseAvailability, instance.ConnectionProfileId);
    }

    private static ManagementPaymentRow PaymentRow(FoundationState state, StoredPayment payment)
    {
        var method = state.PaymentMethods.SingleOrDefault(item => item.Id == payment.MethodId);
        var instance = state.Instances.SingleOrDefault(item => item.CheckoutId == payment.CheckoutId);
        return new ManagementPaymentRow(payment.Id, payment.InvoiceNumber, payment.TenantId, instance?.Id, payment.SubmittedAmount, Currency, method?.Name ?? payment.MethodId, payment.Reference, Format(payment.SubmittedAtUtc) ?? "", payment.State);
    }

    private static List<string> TenantTimeline(FoundationState state, StoredTenant tenant)
    {
        var lines = new List<string> { "Tenant registered: " + tenant.Status };
        foreach (var payment in state.Payments.Where(item => item.TenantId == tenant.Id))
            lines.Add("Payment " + payment.InvoiceNumber + " is " + payment.State);
        foreach (var instance in state.Instances.Where(item => item.TenantId == tenant.Id))
            lines.AddRange(InstanceTimeline(state, instance));
        return lines;
    }

    private static List<string> InstanceTimeline(FoundationState state, StoredInstance instance)
    {
        var checkout = state.Checkouts.SingleOrDefault(item => item.Id == instance.CheckoutId);
        var lines = new List<string>
        {
            "Application " + instance.ApplicationCode + " instance " + instance.Id,
            "Payment verification: " + (checkout?.Paid == true ? "verified" : "not verified"),
            "Database allocation: " + (string.IsNullOrWhiteSpace(instance.DatabaseName) ? "not allocated" : "allocated"),
            "Provisioning state: " + instance.ProvisioningState
        };
        if (!string.IsNullOrWhiteSpace(instance.ProvisioningError))
            lines.Add("Provisioning error: " + instance.ProvisioningError);
        return lines;
    }

    private static StoredTenant FindTenant(FoundationState state, string? tenantId) =>
        state.Tenants.SingleOrDefault(item => item.Id == tenantId) ?? throw new OnboardingException(404, "tenant-not-found", "Tenant was not found.");

    private static StoredInstance FindInstance(FoundationState state, string? instanceId) =>
        state.Instances.SingleOrDefault(item => item.Id == instanceId) ?? throw new OnboardingException(404, "instance-not-found", "Application instance was not found.");

    private void AuditManagement(FoundationState state, string actor, string action, string resource, string detail)
    {
        if (!_auditEnabled)
            return;
        state.ManagementAudits.Add(new StoredManagementAudit { ActorId = actor, Action = action, Resource = resource, Detail = detail, AtUtc = DateTimeOffset.UtcNow });
    }

    private static IReadOnlyList<ManagementAuditRow> Audits(FoundationState state, string resource) =>
        state.ManagementAudits.Where(item => item.Resource == resource).Select(item => new ManagementAuditRow(item.ActorId, item.Action, item.Resource, item.Detail, Format(item.AtUtc) ?? "")).ToArray();

    private static List<StoredFeatureOverride> NormalizeFeatures(FeatureDraft[]? features)
    {
        var rows = new List<StoredFeatureOverride>();
        foreach (var feature in features ?? [])
        {
            var id = RequireToken(feature.Id, "feature id");
            if (PlatformCatalogue.Features.All(item => item.Id != id))
                throw new OnboardingException(400, "unknown-feature", "Feature '" + id + "' is not in the entitlement catalogue.");
            if (feature.MinimumLevel is < 1 or > 9)
                throw new OnboardingException(400, "invalid-plan", "A feature minimum level must stay between 1 and 9.");
            rows.Add(new StoredFeatureOverride { FeatureId = id, MinimumLevel = feature.MinimumLevel, Enabled = feature.Enabled });
        }

        return rows;
    }

    private static string NormalizePlanStatus(string? status)
    {
        var value = string.IsNullOrWhiteSpace(status) ? "active" : status.Trim();
        if (value is not ("active" or "inactive"))
            throw new OnboardingException(400, "invalid-plan", "A plan is active or inactive.");
        return value;
    }

    private static decimal RequirePrice(decimal? price)
    {
        if (price is null || price < 0 || decimal.Round(price.Value, 2) != price)
            throw new OnboardingException(400, "invalid-plan", "Plan price must be zero or a positive amount with two decimal places.");
        return price.Value;
    }

    private static string RequireText(string? value, string name)
    {
        var text = (value ?? "").Trim();
        if (text.Length is < 2 or > 200)
            throw new OnboardingException(400, "invalid-plan", name + " must be 2 to 200 characters.");
        return text;
    }

    private static string RequireToken(string? value, string name)
    {
        var text = (value ?? "").Trim();
        if (text.Length is < 3 or > 40 || text.Any(character => !char.IsAsciiLetterOrDigit(character) && character != '-'))
            throw new OnboardingException(400, "invalid-plan", name + " must use letters, digits, and hyphens.");
        return text;
    }

    private static string[] RequireBenefits(string[]? benefits)
    {
        var rows = (benefits ?? []).Select(item => (item ?? "").Trim()).Where(item => item.Length > 0).ToArray();
        if (rows.Length == 0 || rows.Any(item => item.Length > 200))
            throw new OnboardingException(400, "invalid-plan", "Enter at least one benefit.");
        return rows;
    }

    private static string? Format(DateTimeOffset? value) => value is null || value == default ? null : value.Value.ToString("O");
}
