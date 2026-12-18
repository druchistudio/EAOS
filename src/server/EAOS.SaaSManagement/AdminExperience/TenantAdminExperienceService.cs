using System.Text.Json;
using System.Text.Json.Nodes;

namespace EAOS.SaaSManagement.AdminExperience;

/// <summary>The trusted identity of one tenant application instance. The host builds it from the request identity, never from the request body.</summary>
public sealed record AdminTenantContext(string TenantId, string ApplicationCode, string InstanceId, string ActorId);

public sealed record TenantAdminExperienceRecord(string DocumentJson, string ETag, DateTimeOffset UpdatedAtUtc, string UpdatedBy);

/// <summary>Persistence of one tenant application instance. Tenant data stays in that instance's own database.</summary>
public interface ITenantAdminExperienceStore
{
    Task<TenantAdminExperienceRecord?> ReadAsync(AdminTenantContext context, CancellationToken cancellationToken);

    /// <summary>Creates or replaces the selection. Returns null when <paramref name="expectedETag"/> no longer matches.</summary>
    Task<TenantAdminExperienceRecord?> WriteAsync(AdminTenantContext context, string documentJson, string? expectedETag, CancellationToken cancellationToken);

    /// <summary>Removes the selection so that the application defaults apply. Returns false when the ETag no longer matches.</summary>
    Task<bool> DeleteAsync(AdminTenantContext context, string expectedETag, CancellationToken cancellationToken);

    Task AppendAuditAsync(AdminTenantContext context, string action, string detail, CancellationToken cancellationToken);
}

/// <summary>Read access to the platform catalogue. The tenant side calls this and never writes to it.</summary>
public interface IAdminExperienceCatalogueSource
{
    Task<AdminApplicationCatalogue?> GetApplicationAsync(string applicationCode, string tenantId, CancellationToken cancellationToken);
    Task<AdminAssetVersionView?> GetVersionAsync(string applicationCode, string tenantId, string assetType, string assetKey, Guid versionId, CancellationToken cancellationToken);
}

/// <summary>Catalogue source for hosts that run the catalogue in the same process. Used in tests.</summary>
public sealed class InProcessAdminExperienceCatalogueSource(AdminExperienceCatalogueService service, AdminExperienceActor consumer) : IAdminExperienceCatalogueSource
{
    public async Task<AdminApplicationCatalogue?> GetApplicationAsync(string applicationCode, string tenantId, CancellationToken cancellationToken)
        => (await service.GetApplicationCatalogueAsync(consumer, applicationCode, tenantId, cancellationToken)).Catalogue;

    public async Task<AdminAssetVersionView?> GetVersionAsync(string applicationCode, string tenantId, string assetType, string assetKey, Guid versionId, CancellationToken cancellationToken)
        => (await service.GetVersionViewAsync(consumer, assetType, assetKey, versionId, applicationCode, tenantId, cancellationToken)).View;
}

public sealed class MemoryTenantAdminExperienceStore : ITenantAdminExperienceStore
{
    private readonly object gate = new();
    private readonly Dictionary<string, TenantAdminExperienceRecord> records = [];
    private readonly List<(string Key, string Action, string Detail)> audits = [];
    private long revision;

    public IReadOnlyList<(string Key, string Action, string Detail)> Audits { get { lock (gate) return audits.ToArray(); } }

    private static string KeyOf(AdminTenantContext context) => $"{context.TenantId}|{context.ApplicationCode}|{context.InstanceId}";

    public Task<TenantAdminExperienceRecord?> ReadAsync(AdminTenantContext context, CancellationToken cancellationToken)
    {
        lock (gate) return Task.FromResult(records.GetValueOrDefault(KeyOf(context)));
    }

    public Task<TenantAdminExperienceRecord?> WriteAsync(AdminTenantContext context, string documentJson, string? expectedETag, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            var key = KeyOf(context);
            var current = records.GetValueOrDefault(key);
            if (current is not null && current.ETag != expectedETag) return Task.FromResult<TenantAdminExperienceRecord?>(null);
            if (current is null && expectedETag is not null) return Task.FromResult<TenantAdminExperienceRecord?>(null);
            var saved = new TenantAdminExperienceRecord(documentJson, $"\"t{++revision}\"", DateTimeOffset.UtcNow, context.ActorId);
            records[key] = saved;
            return Task.FromResult<TenantAdminExperienceRecord?>(saved);
        }
    }

    public Task<bool> DeleteAsync(AdminTenantContext context, string expectedETag, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            var key = KeyOf(context);
            if (!records.TryGetValue(key, out var current) || current.ETag != expectedETag) return Task.FromResult(false);
            records.Remove(key);
            return Task.FromResult(true);
        }
    }

    public Task AppendAuditAsync(AdminTenantContext context, string action, string detail, CancellationToken cancellationToken)
    {
        lock (gate) audits.Add((KeyOf(context), action, detail));
        return Task.CompletedTask;
    }
}

public sealed record TenantSelectionRequest(AdminAssetRef? Template, AdminAssetRef? Theme, AdminAssetRef? Treatment, JsonElement? ThemeOverrides, JsonElement? TreatmentOverrides);
public sealed record TenantUpgradeRequest(string? AssetType, Guid? TargetVersionId, bool AcknowledgeConflicts);

/// <summary>
/// Tenant customization: select from what the application allows, customize what the application permits, upgrade on the tenant's own
/// decision, and restore the application defaults. A tenant is never moved to a new version unless its own administrator asks for it.
/// </summary>
public sealed class TenantAdminExperienceService(IAdminExperienceCatalogueSource catalogue, ITenantAdminExperienceStore store, TimeProvider clock)
{
    public const string ConfigurationKey = "admin.experience.selection";

    public async Task<AdminExperienceResult> GetStateAsync(AdminTenantContext context, AdminSelection? user, CancellationToken ct)
    {
        var app = await catalogue.GetApplicationAsync(context.ApplicationCode, context.TenantId, ct);
        if (app is null) return AdminExperienceCatalogueService.Fail(503, "CATALOGUE_UNAVAILABLE", "Catalogue unavailable", "The platform catalogue could not be reached.");
        var record = await store.ReadAsync(context, ct);
        var selection = record is null ? null : ParseSelection(record.DocumentJson);
        var versions = await VersionsAsync(context, app, selection, user, ct);
        var resolution = AdminExperienceResolver.Resolve(new AdminResolutionInput(context.ApplicationCode, context.TenantId, app.Policy, versions, selection, user));
        return AdminExperienceCatalogueService.Ok(StateBody(context, app, record, selection, resolution, versions), record?.ETag);
    }

    public async Task<AdminExperienceResult> ResolveAsync(AdminTenantContext context, AdminSelection? user, CancellationToken ct)
        => await GetStateAsync(context, user, ct);

    public async Task<AdminExperienceResult> SaveAsync(AdminTenantContext context, string? expectedETag, TenantSelectionRequest request, CancellationToken ct)
    {
        var app = await catalogue.GetApplicationAsync(context.ApplicationCode, context.TenantId, ct);
        if (app is null) return AdminExperienceCatalogueService.Fail(503, "CATALOGUE_UNAVAILABLE", "Catalogue unavailable", "The platform catalogue could not be reached.");
        var policy = app.Policy;
        var record = await store.ReadAsync(context, ct);
        if (record is not null && expectedETag is null) return AdminExperienceCatalogueService.Fail(428, "PRECONDITION_REQUIRED", "If-Match is required", "Send the ETag from the last read in the If-Match header.");
        if (record is not null && record.ETag != expectedETag) return AdminExperienceCatalogueService.Fail(412, "PRECONDITION_FAILED", "The record changed", "Another change was saved first. Reload and try again.");
        var current = record is null ? null : ParseSelection(record.DocumentJson);

        var errors = new List<AdminExperienceFieldError>();
        if (policy is null)
            return AdminExperienceCatalogueService.Fail(403, "TENANT_SELECTION_NOT_PERMITTED", "Customization is not enabled", "This application has no Admin Experience policy. The platform fallback applies.");

        async Task<AdminAssetReference?> Pin(string field, string assetType, AdminAssetRef? requested, AdminAssetReference? existing, bool permitted, IReadOnlyList<AdminAssetRef> allowed, AdminAssetRef? defaultRef)
        {
            if (requested is null) return null;
            if (!permitted) { errors.Add(new(field, "TENANT_SELECTION_NOT_PERMITTED", "The application does not allow this choice for tenants.")); return null; }
            if (requested.VersionId is not { } versionId) { errors.Add(new(field, "VERSION_REQUIRED", "Choose one exact version.")); return null; }
            var unchanged = existing is not null && existing.AssetKey == requested.AssetKey && existing.VersionId == versionId;
            var view = app.Items.FirstOrDefault(item => item.VersionId == versionId) ?? await catalogue.GetVersionAsync(context.ApplicationCode, context.TenantId, assetType, requested.AssetKey, versionId, ct);
            if (view is null || view.AssetType != assetType || view.AssetKey != requested.AssetKey) { errors.Add(new(field, "REFERENCE_UNRESOLVED", "The version could not be found.")); return null; }
            if (!unchanged)
            {
                if (view.Status != AdminExperienceStatuses.Published) { errors.Add(new(field, "NOT_PUBLISHED", "Choose a published version.")); return null; }
                if (!AdminExperienceResolver.PermittedForNewSelection(allowed, defaultRef, requested.AssetKey, versionId)) { errors.Add(new(field, "NOT_AVAILABLE", "This version is not available to the application.")); return null; }
            }
            if (!view.Scope.Allows(context.ApplicationCode, context.TenantId)) { errors.Add(new(field, "SCOPE_EXCLUDED", "This version is not published to this tenant.")); return null; }
            if (!AdminExperienceResolver.IsCompatible(view)) { errors.Add(new(field, "RUNTIME_INCOMPATIBLE", "This version does not support the current shell runtime.")); return null; }
            return new AdminAssetReference(assetType, requested.AssetKey, versionId);
        }

        var template = await Pin("template", AdminExperienceAssetTypes.Template, request.Template, current?.Template, policy.AllowTenantTemplateSelection, policy.AllowedTemplates, policy.DefaultTemplate);
        var theme = await Pin("theme", AdminExperienceAssetTypes.Theme, request.Theme, current?.Theme, policy.AllowTenantThemeSelection, policy.AllowedThemes, policy.DefaultTheme);
        var treatment = await Pin("treatment", AdminExperienceAssetTypes.VisualTreatment, request.Treatment, current?.Treatment, policy.AllowTenantTreatmentCustomization, policy.AllowedTreatments, null);

        if (request.ThemeOverrides is { ValueKind: not JsonValueKind.Null } && !policy.AllowTenantThemeCustomization)
            errors.Add(new("themeOverrides", "TENANT_SELECTION_NOT_PERMITTED", "The application does not allow theme customization for tenants."));
        if (request.TreatmentOverrides is { ValueKind: not JsonValueKind.Null } && !policy.AllowTenantTreatmentCustomization)
            errors.Add(new("treatmentOverrides", "TENANT_SELECTION_NOT_PERMITTED", "The application does not allow visual treatment customization for tenants."));

        JsonElement? themeOverrides = request.ThemeOverrides is { ValueKind: JsonValueKind.Object } t ? t : null;
        JsonElement? treatmentOverrides = request.TreatmentOverrides is { ValueKind: JsonValueKind.Object } r ? r : null;
        errors.AddRange(AdminExperienceOverrideRules.ValidateShape(themeOverrides, treatmentOverrides));

        if (errors.Count == 0 && (themeOverrides is not null || treatmentOverrides is not null))
        {
            var candidate = new AdminSelection(template, theme, treatment, themeOverrides, treatmentOverrides);
            var versions = await VersionsAsync(context, app, candidate, null, ct);
            var resolution = AdminExperienceResolver.Resolve(new AdminResolutionInput(context.ApplicationCode, context.TenantId, policy, versions, candidate, null));
            if (themeOverrides is { } themeValue)
            {
                if (resolution.Theme.VersionId is { } themeVersionId && versions.TryGetValue(themeVersionId, out var themeView))
                    errors.AddRange(AdminExperienceOverrideRules.ValidateAgainstTheme(themeValue, themeView.Document));
                else if (themeValue.TryGetProperty("colors", out _))
                    errors.Add(new("themeOverrides.colors", "OVERRIDE_UNSUPPORTED", "Color customization needs a catalogue theme. The platform fallback theme cannot be customized."));
            }
            if (treatmentOverrides is not null && resolution.Treatment is null)
                errors.Add(new("treatmentOverrides", "OVERRIDE_UNSUPPORTED", "There is no visual treatment in effect to customize."));
        }
        if (errors.Count > 0) return AdminExperienceCatalogueService.Fail(422, "VALIDATION_FAILED", "Selection is not valid", "The selection has problems.", errors);

        var selection = new AdminSelection(template, theme, treatment, themeOverrides, treatmentOverrides);
        if (template is null && theme is null && treatment is null && themeOverrides is null && treatmentOverrides is null)
            return await RestoreDefaultsAsync(context, expectedETag, ct);

        var saved = await store.WriteAsync(context, Serialize(selection), expectedETag, ct);
        if (saved is null) return AdminExperienceCatalogueService.Fail(412, "PRECONDITION_FAILED", "The record changed", "Another change was saved first. Reload and try again.");
        await store.AppendAuditAsync(context, "tenant.selection.saved", Describe(selection), ct);
        return await GetStateAsync(context, null, ct);
    }

    public async Task<AdminExperienceResult> RestoreDefaultsAsync(AdminTenantContext context, string? expectedETag, CancellationToken ct)
    {
        var record = await store.ReadAsync(context, ct);
        if (record is not null)
        {
            if (expectedETag is null) return AdminExperienceCatalogueService.Fail(428, "PRECONDITION_REQUIRED", "If-Match is required", "Send the ETag from the last read in the If-Match header.");
            if (!await store.DeleteAsync(context, expectedETag, ct)) return AdminExperienceCatalogueService.Fail(412, "PRECONDITION_FAILED", "The record changed", "Another change was saved first. Reload and try again.");
            await store.AppendAuditAsync(context, "tenant.selection.restored", "Tenant selection removed. Application defaults apply.", ct);
        }
        return await GetStateAsync(context, null, ct);
    }

    public async Task<AdminExperienceResult> PreviewUpgradeAsync(AdminTenantContext context, TenantUpgradeRequest request, CancellationToken ct)
    {
        var (failure, plan) = await PlanUpgradeAsync(context, request, ct);
        if (failure is not null) return failure;
        return AdminExperienceCatalogueService.Ok(new
        {
            assetType = plan!.AssetType,
            assetKey = plan.Target.AssetKey,
            currentVersion = plan.CurrentVersion,
            targetVersionId = plan.Target.VersionId,
            targetVersion = plan.Target.Version,
            change = plan.Change,
            canApplyWithoutLoss = plan.Conflicts.Count == 0,
            conflicts = plan.Conflicts.Select(item => new { path = item.Field, code = item.Code, message = item.Message }).ToArray(),
            retainedOverrides = plan.Retained
        });
    }

    public async Task<AdminExperienceResult> ApplyUpgradeAsync(AdminTenantContext context, string? expectedETag, TenantUpgradeRequest request, CancellationToken ct)
    {
        var (failure, plan) = await PlanUpgradeAsync(context, request, ct);
        if (failure is not null) return failure;
        if (plan!.Conflicts.Count > 0 && !request.AcknowledgeConflicts)
            return AdminExperienceCatalogueService.Fail(409, "UPGRADE_CONFLICTS", "The upgrade conflicts with your customization",
                "Some customizations do not fit the new version. Review them. Apply the upgrade with acknowledgeConflicts to remove only those customizations.", plan.Conflicts);
        var record = await store.ReadAsync(context, ct);
        if (record is null) return AdminExperienceCatalogueService.Fail(409, "NOTHING_TO_UPGRADE", "No selection", "This tenant follows the application default and has no selection to upgrade.");
        if (expectedETag is null) return AdminExperienceCatalogueService.Fail(428, "PRECONDITION_REQUIRED", "If-Match is required", "Send the ETag from the last read in the If-Match header.");
        if (record.ETag != expectedETag) return AdminExperienceCatalogueService.Fail(412, "PRECONDITION_FAILED", "The record changed", "Another change was saved first. Reload and try again.");

        var next = plan.Selection;
        var target = new AdminAssetReference(plan.AssetType, plan.Target.AssetKey, plan.Target.VersionId);
        next = plan.AssetType switch
        {
            AdminExperienceAssetTypes.Template => next with { Template = target },
            AdminExperienceAssetTypes.Theme => next with { Theme = target },
            _ => next with { Treatment = target }
        };
        if (plan.Conflicts.Count > 0) next = next with { ThemeOverrides = plan.ThemeOverridesAfterConflicts, TreatmentOverrides = next.TreatmentOverrides };
        var saved = await store.WriteAsync(context, Serialize(next), expectedETag, ct);
        if (saved is null) return AdminExperienceCatalogueService.Fail(412, "PRECONDITION_FAILED", "The record changed", "Another change was saved first. Reload and try again.");
        await store.AppendAuditAsync(context, "tenant.upgrade.applied", $"{plan.AssetType} {plan.Target.AssetKey} {plan.CurrentVersion} to {plan.Target.Version}. Removed customizations: {plan.Conflicts.Count}.", ct);
        return await GetStateAsync(context, null, ct);
    }

    // -- Internals ----------------------------------------------------------------------------------------------------

    private sealed record UpgradePlan(string AssetType, AdminAssetVersionView Target, string CurrentVersion, string Change, AdminSelection Selection, IReadOnlyList<AdminExperienceFieldError> Conflicts, JsonElement? ThemeOverridesAfterConflicts, object Retained);

    private async Task<(AdminExperienceResult? Failure, UpgradePlan? Plan)> PlanUpgradeAsync(AdminTenantContext context, TenantUpgradeRequest request, CancellationToken ct)
    {
        if (!AdminExperienceAssetTypes.IsValid(request.AssetType) || request.TargetVersionId is not { } targetId)
            return (AdminExperienceCatalogueService.Fail(400, "VALIDATION", "Invalid request", "assetType and targetVersionId are required."), null);
        var app = await catalogue.GetApplicationAsync(context.ApplicationCode, context.TenantId, ct);
        if (app?.Policy is null) return (AdminExperienceCatalogueService.Fail(503, "CATALOGUE_UNAVAILABLE", "Catalogue unavailable", "The platform catalogue or its policy is unavailable."), null);
        var record = await store.ReadAsync(context, ct);
        var selection = record is null ? null : ParseSelection(record.DocumentJson);
        var pinned = request.AssetType switch { AdminExperienceAssetTypes.Template => selection?.Template, AdminExperienceAssetTypes.Theme => selection?.Theme, _ => selection?.Treatment };
        if (selection is null || pinned is null)
            return (AdminExperienceCatalogueService.Fail(409, "NOTHING_TO_UPGRADE", "Nothing is pinned", "This tenant follows the application default for this asset. Select a version first."), null);

        var target = app.Items.FirstOrDefault(item => item.VersionId == targetId) ?? await catalogue.GetVersionAsync(context.ApplicationCode, context.TenantId, request.AssetType!, pinned.AssetKey, targetId, ct);
        if (target is null || target.AssetType != request.AssetType || target.AssetKey != pinned.AssetKey)
            return (AdminExperienceCatalogueService.Fail(404, "NOT_FOUND", "Target not found", "The target must be another version of the pinned asset."), null);
        if (target.Status != AdminExperienceStatuses.Published || !target.Scope.Allows(context.ApplicationCode, context.TenantId) || !AdminExperienceResolver.IsCompatible(target))
            return (AdminExperienceCatalogueService.Fail(409, "TARGET_NOT_AVAILABLE", "Target is not available", "The target version is not published to this tenant or does not support the shell runtime."), null);
        if (target.VersionId == pinned.VersionId)
            return (AdminExperienceCatalogueService.Fail(409, "SAME_VERSION", "Already on this version", "The tenant already uses this version."), null);

        var current = app.Items.FirstOrDefault(item => item.VersionId == pinned.VersionId) ?? await catalogue.GetVersionAsync(context.ApplicationCode, context.TenantId, request.AssetType!, pinned.AssetKey, pinned.VersionId, ct);
        var currentText = current?.Version ?? "unknown";
        var change = "update";
        if (current is not null && AdminSemVer.TryParse(current.Version, out var from) && AdminSemVer.TryParse(target.Version, out var to))
            change = to.Major != from.Major ? "major" : to.Minor != from.Minor ? "minor" : "patch";

        var conflicts = new List<AdminExperienceFieldError>();
        JsonElement? themeOverrides = selection.ThemeOverrides;
        if (request.AssetType == AdminExperienceAssetTypes.Theme && selection.ThemeOverrides is { } overrides)
        {
            conflicts.AddRange(AdminExperienceOverrideRules.ValidateAgainstTheme(overrides, target.Document));
            if (conflicts.Count > 0) themeOverrides = DropConflicting(overrides, conflicts);
        }
        if (change == "major") conflicts = conflicts.ToList();
        var retained = new { themeOverrides = themeOverrides, treatmentOverrides = selection.TreatmentOverrides };
        return (null, new UpgradePlan(request.AssetType!, target, currentText, change, selection, conflicts, themeOverrides, retained));
    }

    private static JsonElement? DropConflicting(JsonElement overrides, IReadOnlyList<AdminExperienceFieldError> conflicts)
    {
        var node = JsonNode.Parse(overrides.GetRawText()) as JsonObject;
        if (node is null) return null;
        foreach (var conflict in conflicts)
        {
            var parts = conflict.Field.Split('.');
            if (parts.Length == 3 && parts[1] == "colors" && node["colors"] is JsonObject colors) colors.Remove(parts[2]);
        }
        if (node["colors"] is JsonObject remaining && remaining.Count == 0) node.Remove("colors");
        return node.Count == 0 ? null : JsonDocument.Parse(node.ToJsonString()).RootElement.Clone();
    }

    private async Task<IReadOnlyDictionary<Guid, AdminAssetVersionView>> VersionsAsync(AdminTenantContext context, AdminApplicationCatalogue app, AdminSelection? tenant, AdminSelection? user, CancellationToken ct)
    {
        var versions = app.Items.ToDictionary(item => item.VersionId);
        foreach (var reference in new[] { tenant?.Template, tenant?.Theme, tenant?.Treatment, user?.Template, user?.Theme, user?.Treatment })
        {
            if (reference is null || versions.ContainsKey(reference.VersionId)) continue;
            var view = await catalogue.GetVersionAsync(context.ApplicationCode, context.TenantId, reference.AssetType, reference.AssetKey, reference.VersionId, ct);
            if (view is not null) versions[view.VersionId] = view;
        }
        // A selected theme can reference a treatment that the catalogue list did not include.
        foreach (var theme in versions.Values.Where(item => item.AssetType == AdminExperienceAssetTypes.Theme).ToArray())
            foreach (var reference in theme.References)
                if (!versions.ContainsKey(reference.VersionId) && await catalogue.GetVersionAsync(context.ApplicationCode, context.TenantId, reference.AssetType, reference.AssetKey, reference.VersionId, ct) is { } view)
                    versions[view.VersionId] = view;
        return versions;
    }

    internal static AdminSelection? ParseSelection(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            AdminAssetReference? Ref(string name, string type)
            {
                if (!root.TryGetProperty(name, out var node) || node.ValueKind != JsonValueKind.Object) return null;
                var key = AdminExperienceJson.String(node, "assetKey");
                var id = AdminExperienceJson.String(node, "versionId");
                return key is not null && Guid.TryParse(id, out var guid) ? new AdminAssetReference(type, key, guid) : null;
            }
            JsonElement? Obj(string name) => root.TryGetProperty(name, out var node) && node.ValueKind == JsonValueKind.Object ? node.Clone() : null;
            return new AdminSelection(Ref("template", AdminExperienceAssetTypes.Template), Ref("theme", AdminExperienceAssetTypes.Theme), Ref("treatment", AdminExperienceAssetTypes.VisualTreatment), Obj("themeOverrides"), Obj("treatmentOverrides"));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal static string Serialize(AdminSelection selection)
    {
        object? Pin(AdminAssetReference? reference) => reference is null ? null : new { assetKey = reference.AssetKey, versionId = reference.VersionId };
        return JsonSerializer.Serialize(new
        {
            schemaVersion = 1,
            template = Pin(selection.Template),
            theme = Pin(selection.Theme),
            treatment = Pin(selection.Treatment),
            themeOverrides = selection.ThemeOverrides,
            treatmentOverrides = selection.TreatmentOverrides
        }, AdminExperienceCatalogueService.Json);
    }

    private static string Describe(AdminSelection selection)
        => $"template {selection.Template?.AssetKey ?? "default"}, theme {selection.Theme?.AssetKey ?? "default"}, treatment {selection.Treatment?.AssetKey ?? "default"}, theme overrides {(selection.ThemeOverrides is null ? "none" : "set")}, treatment overrides {(selection.TreatmentOverrides is null ? "none" : "set")}";

    private object StateBody(AdminTenantContext context, AdminApplicationCatalogue app, TenantAdminExperienceRecord? record, AdminSelection? selection, AdminResolution resolution, IReadOnlyDictionary<Guid, AdminAssetVersionView> versions)
    {
        var policy = app.Policy;
        object? Effective(AdminEffectiveAsset? asset) => asset is null ? null : new
        {
            assetType = asset.AssetType,
            assetKey = asset.AssetKey,
            versionId = asset.VersionId,
            version = asset.Version,
            source = asset.Source,
            status = asset.Status,
            checksum = asset.Checksum,
            document = asset.VersionId is { } id && versions.TryGetValue(id, out var view) ? view.Document : (JsonElement?)null
        };

        object[] Available(string assetType)
        {
            var allowedList = assetType switch { AdminExperienceAssetTypes.Template => policy?.AllowedTemplates, AdminExperienceAssetTypes.Theme => policy?.AllowedThemes, _ => policy?.AllowedTreatments };
            var defaultRef = assetType switch { AdminExperienceAssetTypes.Template => policy?.DefaultTemplate, AdminExperienceAssetTypes.Theme => policy?.DefaultTheme, _ => null };
            var result = new List<object>();
            foreach (var group in app.Items.Where(item => item.AssetType == assetType && item.Status == AdminExperienceStatuses.Published).GroupBy(item => item.AssetKey))
            {
                var ordered = group.OrderByDescending(item => AdminSemVer.TryParse(item.Version, out var v) ? v : default).ToArray();
                var selectable = ordered.Where(item => AdminExperienceResolver.PermittedForNewSelection(allowedList, defaultRef, group.Key, item.VersionId))
                    .Select(item => new { versionId = item.VersionId, version = item.Version, checksum = item.Checksum }).ToArray();
                if (selectable.Length == 0) continue;
                result.Add(new { assetKey = group.Key, name = ordered[0].Name, description = ordered[0].Description, versions = selectable });
            }
            return result.ToArray();
        }

        var upgrades = new List<object>();
        if (selection is not null)
        {
            foreach (var pin in new[] { selection.Template, selection.Theme, selection.Treatment })
            {
                if (pin is null || !versions.TryGetValue(pin.VersionId, out var currentView) || !AdminSemVer.TryParse(currentView.Version, out var currentVersion)) continue;
                var allowedList = pin.AssetType switch { AdminExperienceAssetTypes.Template => policy?.AllowedTemplates, AdminExperienceAssetTypes.Theme => policy?.AllowedThemes, _ => policy?.AllowedTreatments };
                var defaultRef = pin.AssetType switch { AdminExperienceAssetTypes.Template => policy?.DefaultTemplate, AdminExperienceAssetTypes.Theme => policy?.DefaultTheme, _ => null };
                var newer = app.Items.Where(item => item.AssetType == pin.AssetType && item.AssetKey == pin.AssetKey && item.Status == AdminExperienceStatuses.Published
                        && AdminSemVer.TryParse(item.Version, out var candidate) && candidate > currentVersion && AdminExperienceResolver.PermittedForNewSelection(allowedList, defaultRef, pin.AssetKey, item.VersionId))
                    .OrderByDescending(item => AdminSemVer.TryParse(item.Version, out var candidate) ? candidate : default).FirstOrDefault();
                if (newer is not null)
                    upgrades.Add(new { assetType = pin.AssetType, assetKey = pin.AssetKey, currentVersionId = pin.VersionId, currentVersion = currentView.Version, targetVersionId = newer.VersionId, targetVersion = newer.Version, currentStatus = currentView.Status });
            }
        }

        return new
        {
            applicationCode = context.ApplicationCode,
            tenantId = context.TenantId,
            capabilities = new
            {
                templateSelection = policy?.AllowTenantTemplateSelection ?? false,
                themeSelection = policy?.AllowTenantThemeSelection ?? false,
                themeCustomization = policy?.AllowTenantThemeCustomization ?? false,
                treatmentCustomization = policy?.AllowTenantTreatmentCustomization ?? false,
                userOverride = AdminRuntimeContract.UserOverrideSupported && (policy?.AllowUserOverride ?? false)
            },
            policy = policy is null ? null : new { defaultTemplate = policy.DefaultTemplate, defaultTheme = policy.DefaultTheme, eTag = policy.ETag },
            selection = selection is null ? (JsonElement?)null : JsonDocument.Parse(Serialize(selection)).RootElement.Clone(),
            eTag = record?.ETag,
            effective = new
            {
                template = Effective(resolution.Template),
                layoutTemplateId = resolution.LayoutTemplateId,
                theme = Effective(resolution.Theme),
                treatment = Effective(resolution.Treatment),
                themeOverrides = resolution.ThemeOverrides,
                treatmentOverrides = resolution.TreatmentOverrides,
                diagnostics = resolution.Diagnostics
            },
            available = new
            {
                templates = Available(AdminExperienceAssetTypes.Template),
                themes = Available(AdminExperienceAssetTypes.Theme),
                treatments = Available(AdminExperienceAssetTypes.VisualTreatment)
            },
            upgrades,
            catalogueETag = app.ETag,
            resolvedAtUtc = clock.GetUtcNow()
        };
    }
}
