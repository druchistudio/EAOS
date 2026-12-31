using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using EAOS.SaaSManagement.AppConfiguration;

namespace EAOS.SaaSManagement.AdminExperience;

public sealed record AdminExperienceOptions(bool RequireSeparationOfDuties = false);

public sealed record AdminApplicationCatalogue(string ApplicationCode, AdminApplicationPolicyView? Policy, IReadOnlyList<AdminAssetVersionView> Items, string ETag);

public sealed record CreateAssetRequest(string? AssetType, string? AssetKey, string? Name, string? Description, JsonElement? Document, AdminCompatibility? Compatibility, IReadOnlyList<AdminAssetReference>? References);
public sealed record CreateVersionRequest(string? Bump, Guid? BaseVersionId);
public sealed record UpdateDraftRequest(string? Name, string? Description, JsonElement? Document, AdminCompatibility? Compatibility, IReadOnlyList<AdminAssetReference>? References);
public sealed record AdminCompatibility(string? RuntimeMin, int? RuntimeMaxMajor);
public sealed record PublishRequest(string? ScopeKind, IReadOnlyList<string>? ScopeValues);
public sealed record LifecycleRequest(Guid? ReplacementVersionId, string? Reason);
public sealed record PolicyRequest(
    AdminAssetRef? DefaultTemplate,
    AdminAssetRef? DefaultTheme,
    IReadOnlyList<AdminAssetRef>? AllowedTemplates,
    IReadOnlyList<AdminAssetRef>? AllowedThemes,
    IReadOnlyList<AdminAssetRef>? AllowedTreatments,
    bool AllowTenantTemplateSelection,
    bool AllowTenantThemeCustomization,
    bool AllowTenantTreatmentCustomization,
    bool AllowUserOverride,
    bool? AllowTenantThemeSelection = null)
{
    /// <summary>
    /// Theme selection and theme customization are separate capabilities. A client that does not send `allowTenantThemeSelection`
    /// keeps the earlier single-flag meaning, so selection follows customization. Neither flag grants the other once both are sent.
    /// </summary>
    public bool ThemeSelectionAllowed => AllowTenantThemeSelection ?? AllowTenantThemeCustomization;
}

/// <summary>
/// Platform catalogue of Admin Experience assets and reusable website composition assets. All rules live here. Controllers and endpoints only map HTTP.
/// Lifecycle: Draft, Submitted, Validated, Published, Deprecated, Retired. Published versions are immutable.
/// </summary>
public sealed class AdminExperienceCatalogueService(IAdminExperienceStore store, TimeProvider clock, AdminExperienceOptions? options = null)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly Regex ApplicationCode = new("^[a-z][a-z0-9-]{1,31}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex TenantId = new(@"^[A-Za-z0-9][A-Za-z0-9_.:-]{0,127}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private readonly AdminExperienceOptions settings = options ?? new AdminExperienceOptions();

    public const string SystemActor = "system";

    // -- Reads --------------------------------------------------------------------------------------------------------

    public async Task<AdminExperienceResult> ListAssetsAsync(AdminExperienceActor actor, string? assetType, CancellationToken ct)
    {
        if (!actor.Has(AdminExperiencePermissions.CatalogueRead)) return await DenyAsync(actor, AdminExperiencePermissions.CatalogueRead, "catalogue.list", null, null, ct);
        if (assetType is not null && !AdminExperienceAssetTypes.IsValid(assetType)) return Fail(400, "ASSET_TYPE", "Unknown asset type", "Asset type must be AdminTemplate, Theme, VisualTreatment, Element, Block, Section, PageTemplate, or WebsiteTemplate.");
        var assets = await store.ListAssetsAsync(actor.OwnerId, assetType, ct);
        var versions = await store.ListVersionsAsync(actor.OwnerId, assets.Select(item => item.Id).ToArray(), ct);
        var items = assets.OrderBy(item => item.AssetType).ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .Select(asset => AssetSummary(actor, asset, versions.Where(item => item.AssetId == asset.Id).ToArray()))
            .Where(item => item is not null).ToArray();
        return Ok(new { items, total = items.Length });
    }

    public async Task<AdminExperienceResult> GetAssetAsync(AdminExperienceActor actor, string assetType, string assetKey, CancellationToken ct)
    {
        if (!actor.Has(AdminExperiencePermissions.CatalogueRead)) return await DenyAsync(actor, AdminExperiencePermissions.CatalogueRead, "catalogue.read", assetType, assetKey, ct);
        var asset = await store.FindAssetAsync(actor.OwnerId, assetType, assetKey, ct);
        if (asset is null) return NotFound(assetType, assetKey);
        var versions = await store.ListVersionsAsync(actor.OwnerId, [asset.Id], ct);
        return Ok(AssetDetail(actor, asset, versions));
    }

    public async Task<AdminExperienceResult> GetVersionAsync(AdminExperienceActor actor, string assetType, string assetKey, Guid versionId, string? applicationCode, string? tenantId, CancellationToken ct)
    {
        var (result, _, row, asset) = await LoadVersionAsync(actor, assetType, assetKey, versionId, applicationCode, tenantId, ct);
        if (result is not null) return result;
        return Ok(VersionDto(asset!, row!, includeDocument: true), RowVersionCodec.ToETag(row!.Token));
    }

    /// <summary>
    /// The document of a published, deprecated, or retired version. The body never changes for the same version id, so it can be cached for a year.
    /// </summary>
    public async Task<AdminExperienceResult> GetImmutableDocumentAsync(AdminExperienceActor actor, Guid versionId, string? applicationCode, string? tenantId, CancellationToken ct)
    {
        if (!actor.Has(AdminExperiencePermissions.CatalogueRead)) return await DenyAsync(actor, AdminExperiencePermissions.CatalogueRead, "catalogue.document", null, null, ct);
        var row = await store.FindVersionAsync(actor.OwnerId, versionId, ct);
        if (row is null || !AdminExperienceStatuses.IsImmutable(row.Status)) return Fail(404, "NOT_FOUND", "Version not found", "No published version has this id.");
        if (!InScope(row, applicationCode, tenantId)) return Fail(404, "NOT_FOUND", "Version not found", "No published version has this id.");
        var document = JsonDocument.Parse(row.Document).RootElement.Clone();
        var body = JsonSerializer.SerializeToElement(new { versionId = row.Id, checksum = row.Checksum, document }, Json);
        return new AdminExperienceResult { Status = 200, Code = "OK", Title = "OK", Detail = "", Body = body, ETag = $"\"{row.Checksum}\"", Immutable = true };
    }

    public async Task<(AdminExperienceResult? Failure, AdminAssetVersionView? View)> GetVersionViewAsync(AdminExperienceActor actor, string assetType, string assetKey, Guid versionId, string? applicationCode, string? tenantId, CancellationToken ct)
    {
        var (result, _, row, asset) = await LoadVersionAsync(actor, assetType, assetKey, versionId, applicationCode, tenantId, ct);
        if (result is not null) return (result, null);
        if (!AdminExperienceStatuses.IsImmutable(row!.Status)) return (Fail(404, "NOT_FOUND", "Version not found", "The version is not published."), null);
        return (null, ToView(asset!, row));
    }

    public async Task<(AdminExperienceResult? Failure, AdminApplicationCatalogue? Catalogue)> GetApplicationCatalogueAsync(AdminExperienceActor actor, string applicationCode, string? tenantId, CancellationToken ct)
    {
        if (!actor.Has(AdminExperiencePermissions.CatalogueRead)) return (await DenyAsync(actor, AdminExperiencePermissions.CatalogueRead, "catalogue.application", null, null, ct), null);
        if (!ApplicationCode.IsMatch(applicationCode)) return (Fail(400, "APPLICATION_CODE", "Invalid application", "Application code is invalid."), null);
        var policyRow = await store.FindPolicyAsync(actor.OwnerId, applicationCode, ct);
        var policy = policyRow is null ? null : ToPolicyView(policyRow);
        var assets = await store.ListAssetsAsync(actor.OwnerId, null, ct);
        var versions = await store.ListVersionsAsync(actor.OwnerId, assets.Select(item => item.Id).ToArray(), ct);
        var byAsset = assets.ToDictionary(item => item.Id);
        var views = new Dictionary<Guid, AdminAssetVersionView>();
        var defaultIds = new HashSet<Guid>();
        if (policy?.DefaultTemplate?.VersionId is { } t) defaultIds.Add(t);
        if (policy?.DefaultTheme?.VersionId is { } h) defaultIds.Add(h);

        foreach (var row in versions)
        {
            if (!AdminExperienceStatuses.IsImmutable(row.Status) || !byAsset.TryGetValue(row.AssetId, out var asset)) continue;
            if (!InScope(row, applicationCode, tenantId)) continue;
            var permitted = policy is not null && asset.AssetType switch
            {
                AdminExperienceAssetTypes.Template => AdminExperienceResolver.Permitted(policy.AllowedTemplates, policy.DefaultTemplate, asset.AssetKey),
                AdminExperienceAssetTypes.Theme => AdminExperienceResolver.Permitted(policy.AllowedThemes, policy.DefaultTheme, asset.AssetKey),
                _ => AdminExperienceResolver.Permitted(policy.AllowedTreatments, null, asset.AssetKey)
            };
            if (permitted && (row.Status != AdminExperienceStatuses.Retired || defaultIds.Contains(row.Id)) || defaultIds.Contains(row.Id))
                views[row.Id] = ToView(asset, row);
        }
        // Treatments referenced by an included theme are part of the same catalogue.
        foreach (var theme in views.Values.Where(item => item.AssetType == AdminExperienceAssetTypes.Theme).ToArray())
            foreach (var reference in theme.References)
                if (!views.ContainsKey(reference.VersionId) && versions.FirstOrDefault(item => item.Id == reference.VersionId) is { } row && byAsset.TryGetValue(row.AssetId, out var asset) && AdminExperienceStatuses.IsImmutable(row.Status))
                    views[row.Id] = ToView(asset, row);

        var ordered = views.Values.OrderBy(item => item.AssetType).ThenBy(item => item.AssetKey, StringComparer.Ordinal).ThenBy(item => item.Version, StringComparer.Ordinal).ToArray();
        var etag = AdminExperienceJson.Sha256Hex($"{applicationCode}|{tenantId}|{policy?.ETag}|{string.Join(',', ordered.Select(item => $"{item.VersionId}:{item.Status}:{item.Checksum}"))}")[..32];
        return (null, new AdminApplicationCatalogue(applicationCode, policy, ordered, $"\"{etag}\""));
    }

    public async Task<AdminExperienceResult> ListDraftsAsync(AdminExperienceActor actor, CancellationToken ct)
    {
        if (!actor.Has(AdminExperiencePermissions.CatalogueRead)) return await DenyAsync(actor, AdminExperiencePermissions.CatalogueRead, "draft.list", null, null, ct);
        var drafts = await store.ListOpenDraftsAsync(actor.OwnerId, ct);
        var assets = (await store.ListAssetsAsync(actor.OwnerId, null, ct)).ToDictionary(item => item.Id);
        var items = drafts.Where(row => CanSeeDraft(actor, row) && assets.ContainsKey(row.AssetId)).Select(row => VersionDto(assets[row.AssetId], row, includeDocument: false)).ToArray();
        return Ok(new { items, total = items.Length });
    }

    public async Task<AdminExperienceResult> ReadAuditAsync(AdminExperienceActor actor, AdminExperienceAuditQuery query, CancellationToken ct)
    {
        if (!actor.Has(AdminExperiencePermissions.AuditRead)) return await DenyAsync(actor, AdminExperiencePermissions.AuditRead, "audit.read", null, null, ct);
        var page = Math.Max(1, query.Page);
        var size = Math.Clamp(query.PageSize, 1, 200);
        var (items, total) = await store.ReadAuditsAsync(actor.OwnerId, query with { Page = page, PageSize = size }, ct);
        return Ok(new
        {
            items = items.Select(item => new
            {
                id = item.Id, occurredAtUtc = item.OccurredAtUtc, actorId = item.ActorId, action = item.Action, assetType = item.AssetType, assetKey = item.AssetKey,
                versionId = item.VersionId, applicationCode = item.ApplicationCode, scope = item.Scope, outcome = item.Outcome, detail = item.Detail
            }).ToArray(),
            total, page, pageSize = size
        });
    }

    // -- Draft authoring ----------------------------------------------------------------------------------------------

    public async Task<AdminExperienceResult> CreateAssetAsync(AdminExperienceActor actor, CreateAssetRequest request, CancellationToken ct)
    {
        if (!actor.Has(AdminExperiencePermissions.DraftWrite)) return await DenyAsync(actor, AdminExperiencePermissions.DraftWrite, "asset.create", request.AssetType, request.AssetKey, ct);
        var errors = new List<AdminExperienceFieldError>();
        if (!AdminExperienceAssetTypes.IsValid(request.AssetType)) errors.Add(new("assetType", "ASSET_TYPE", "Asset type must be AdminTemplate, Theme, VisualTreatment, Element, Block, Section, PageTemplate, or WebsiteTemplate."));
        if (!AdminExperienceDocumentValidator.IsValidAssetKey(request.AssetKey)) errors.Add(new("assetKey", "ASSET_KEY", "Asset key must be 3 to 64 lowercase letters, digits, or hyphens."));
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 80) errors.Add(new("name", "REQUIRED", "A display name of 1 to 80 characters is required."));
        if (request.Description is { Length: > 280 }) errors.Add(new("description", "TOO_LONG", "Description is longer than 280 characters."));
        if (request.Document is null) errors.Add(new("document", "REQUIRED", "A document is required."));
        AddCompatibilityErrors(request.Compatibility, errors);
        if (errors.Count > 0) return Fail(400, "VALIDATION", "Invalid request", "The request is not valid.", errors);

        var assetType = request.AssetType!;
        var assetKey = request.AssetKey!;
        if (await store.FindAssetAsync(actor.OwnerId, assetType, assetKey, ct) is not null)
            return Fail(409, "ASSET_EXISTS", "Asset already exists", $"{assetType} {assetKey} already exists. Create a new version instead.");

        var now = clock.GetUtcNow();
        var asset = new AdminAssetRow { Id = Guid.NewGuid(), OwnerId = actor.OwnerId, AssetType = assetType, AssetKey = assetKey, Name = request.Name!.Trim(), Description = (request.Description ?? "").Trim(), CreatedBy = actor.ActorId, CreatedAtUtc = now, UpdatedBy = actor.ActorId, UpdatedAtUtc = now };
        var version = NewDraft(asset, 1, 0, 0, request.Name!.Trim(), asset.Description, request.Compatibility, request.References, actor, now, null);
        if (!Normalize(assetType, assetKey, version, actor.OwnerId, request.Document!.Value, out var normalizeError))
            return Fail(400, "VALIDATION", "Invalid document", normalizeError!, [new("document", "INVALID", normalizeError!)]);
        if (assetType == AdminExperienceAssetTypes.Block)
            version.ReferencesJson = JsonSerializer.Serialize(await ResolveBlockReferencesAsync(actor.OwnerId, JsonDocument.Parse(version.Document).RootElement, ct), Json);
        var change = new AdminExperienceChange();
        change.AssetsAdded.Add(asset);
        change.VersionsAdded.Add(version);
        change.Audits.Add(Audit(actor, "draft.created", asset, version, null, null, "Draft 1.0.0 created."));
        if (!await store.CommitAsync(actor.OwnerId, change, ct)) return Fail(409, "CONFLICT", "Conflict", "The asset was created by another request. Reload and retry.");
        var created = await store.FindVersionAsync(actor.OwnerId, version.Id, ct) ?? version;
        return Ok(VersionDto(asset, created, includeDocument: true), RowVersionCodec.ToETag(created.Token), created: true);
    }

    public async Task<AdminExperienceResult> CreateVersionAsync(AdminExperienceActor actor, string assetType, string assetKey, CreateVersionRequest request, CancellationToken ct)
    {
        if (!actor.Has(AdminExperiencePermissions.DraftWrite)) return await DenyAsync(actor, AdminExperiencePermissions.DraftWrite, "version.create", assetType, assetKey, ct);
        var asset = await store.FindAssetAsync(actor.OwnerId, assetType, assetKey, ct);
        if (asset is null) return NotFound(assetType, assetKey);
        var versions = await store.ListVersionsAsync(actor.OwnerId, [asset.Id], ct);
        if (versions.Any(item => AdminExperienceStatuses.IsOpen(item.Status)))
            return Fail(409, "DRAFT_EXISTS", "A draft is already open", "Finish or delete the open draft before you create another version.");
        var bump = request.Bump?.ToLowerInvariant();
        if (bump is not ("major" or "minor" or "patch")) return Fail(400, "VALIDATION", "Invalid request", "bump must be major, minor, or patch.", [new("bump", "INVALID", "bump must be major, minor, or patch.")]);
        var baseRow = request.BaseVersionId is { } baseId
            ? versions.FirstOrDefault(item => item.Id == baseId)
            : versions.Where(item => item.Status == AdminExperienceStatuses.Published).OrderByDescending(item => new AdminSemVer(item.Major, item.Minor, item.Patch)).FirstOrDefault();
        if (baseRow is null || AdminExperienceStatuses.IsOpen(baseRow.Status)) return Fail(400, "BASE_VERSION", "Base version not found", "Choose a published, deprecated, or retired version as the base.");
        var highest = versions.Max(item => new AdminSemVer(item.Major, item.Minor, item.Patch));
        var next = bump switch { "major" => new AdminSemVer(highest.Major + 1, 0, 0), "minor" => new AdminSemVer(highest.Major, highest.Minor + 1, 0), _ => new AdminSemVer(highest.Major, highest.Minor, highest.Patch + 1) };

        var now = clock.GetUtcNow();
        var draft = NewDraft(asset, next.Major, next.Minor, next.Patch, baseRow.Name, baseRow.Description, new AdminCompatibility(baseRow.RuntimeMin, baseRow.RuntimeMaxMajor), ParseReferences(baseRow.ReferencesJson), actor, now, baseRow.Id);
        var root = JsonDocument.Parse(baseRow.Document).RootElement;
        if (!Normalize(assetType, assetKey, draft, actor.OwnerId, root, out var error)) return Fail(500, "NORMALIZE", "Document could not be copied", error!);
        if (assetType == AdminExperienceAssetTypes.Block)
            draft.ReferencesJson = JsonSerializer.Serialize(await ResolveBlockReferencesAsync(actor.OwnerId, JsonDocument.Parse(draft.Document).RootElement, ct), Json);
        var change = new AdminExperienceChange();
        change.VersionsAdded.Add(draft);
        change.Audits.Add(Audit(actor, "draft.created", asset, draft, null, null, $"Draft {next} created from {baseRow.SemanticVersion}."));
        if (!await store.CommitAsync(actor.OwnerId, change, ct)) return Fail(409, "CONFLICT", "Conflict", "Another request changed this asset. Reload and retry.");
        var created = await store.FindVersionAsync(actor.OwnerId, draft.Id, ct) ?? draft;
        return Ok(VersionDto(asset, created, includeDocument: true), RowVersionCodec.ToETag(created.Token), created: true);
    }

    public async Task<AdminExperienceResult> UpdateDraftAsync(AdminExperienceActor actor, string assetType, string assetKey, Guid versionId, byte[]? expected, UpdateDraftRequest request, CancellationToken ct)
    {
        if (!actor.Has(AdminExperiencePermissions.DraftWrite)) return await DenyAsync(actor, AdminExperiencePermissions.DraftWrite, "draft.update", assetType, assetKey, ct);
        if (expected is null) return PreconditionRequired();
        var (failure, asset, row) = await LoadOwnDraftAsync(actor, assetType, assetKey, versionId, ct);
        if (failure is not null) return failure;
        if (!row!.Token.SequenceEqual(expected)) return PreconditionFailed();
        if (row.Status == AdminExperienceStatuses.Submitted || row.Status == AdminExperienceStatuses.Validated)
            return Fail(409, "INVALID_TRANSITION", "Draft is locked", "A submitted or validated draft cannot be edited. Return it to draft first.");

        var errors = new List<AdminExperienceFieldError>();
        if (request.Name is not null && (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 80)) errors.Add(new("name", "REQUIRED", "A display name of 1 to 80 characters is required."));
        if (request.Description is { Length: > 280 }) errors.Add(new("description", "TOO_LONG", "Description is longer than 280 characters."));
        AddCompatibilityErrors(request.Compatibility, errors);
        if (errors.Count > 0) return Fail(400, "VALIDATION", "Invalid request", "The request is not valid.", errors);

        if (request.Name is not null) row.Name = request.Name.Trim();
        if (request.Description is not null) row.Description = request.Description.Trim();
        if (request.Compatibility?.RuntimeMin is not null) row.RuntimeMin = request.Compatibility.RuntimeMin;
        if (request.Compatibility?.RuntimeMaxMajor is not null) row.RuntimeMaxMajor = request.Compatibility.RuntimeMaxMajor.Value;
        if (request.References is not null) row.ReferencesJson = JsonSerializer.Serialize(request.References, Json);
        var document = request.Document ?? JsonDocument.Parse(row.Document).RootElement;
        if (!Normalize(assetType, assetKey, row, actor.OwnerId, document, out var normalizeError))
            return Fail(400, "VALIDATION", "Invalid document", normalizeError!, [new("document", "INVALID", normalizeError!)]);
        if (assetType == AdminExperienceAssetTypes.Block)
            row.ReferencesJson = JsonSerializer.Serialize(await ResolveBlockReferencesAsync(actor.OwnerId, JsonDocument.Parse(row.Document).RootElement, ct), Json);
        row.Status = AdminExperienceStatuses.Draft;
        row.ValidationSummary = null;
        row.ValidatedChecksum = null;
        row.UpdatedAtUtc = clock.GetUtcNow();

        var change = new AdminExperienceChange();
        change.VersionsUpdated.Add(row);
        change.Audits.Add(Audit(actor, "draft.updated", asset!, row, null, null, "Draft saved."));
        if (!await store.CommitAsync(actor.OwnerId, change, ct)) return PreconditionFailed();
        var saved = await store.FindVersionAsync(actor.OwnerId, row.Id, ct) ?? row;
        return Ok(VersionDto(asset!, saved, includeDocument: true), RowVersionCodec.ToETag(saved.Token));
    }

    public async Task<AdminExperienceResult> DeleteDraftAsync(AdminExperienceActor actor, string assetType, string assetKey, Guid versionId, byte[]? expected, CancellationToken ct)
    {
        if (!actor.Has(AdminExperiencePermissions.DraftWrite)) return await DenyAsync(actor, AdminExperiencePermissions.DraftWrite, "draft.delete", assetType, assetKey, ct);
        if (expected is null) return PreconditionRequired();
        var (failure, asset, row) = await LoadOwnDraftAsync(actor, assetType, assetKey, versionId, ct);
        if (failure is not null) return failure;
        if (!row!.Token.SequenceEqual(expected)) return PreconditionFailed();
        var all = await store.ListVersionsAsync(actor.OwnerId, [asset!.Id], ct);
        var change = new AdminExperienceChange();
        change.VersionsDeleted.Add(row);
        // An asset that never had a published version leaves the catalogue with its only draft.
        if (all.Count == 1) change.AssetsDeleted.Add(asset);
        change.Audits.Add(Audit(actor, "draft.deleted", asset, row, null, null, $"Draft {row.SemanticVersion} deleted."));
        if (!await store.CommitAsync(actor.OwnerId, change, ct)) return PreconditionFailed();
        return new AdminExperienceResult { Status = 204, Code = "OK", Title = "Deleted", Detail = "" };
    }

    // -- Lifecycle ----------------------------------------------------------------------------------------------------

    public async Task<AdminExperienceResult> SubmitAsync(AdminExperienceActor actor, string assetType, string assetKey, Guid versionId, byte[]? expected, CancellationToken ct)
    {
        if (!actor.Has(AdminExperiencePermissions.Submit)) return await DenyAsync(actor, AdminExperiencePermissions.Submit, "draft.submit", assetType, assetKey, ct);
        if (expected is null) return PreconditionRequired();
        var (failure, asset, row) = await LoadOwnDraftAsync(actor, assetType, assetKey, versionId, ct);
        if (failure is not null) return failure;
        if (!row!.Token.SequenceEqual(expected)) return PreconditionFailed();
        if (row.Status is not (AdminExperienceStatuses.Draft or AdminExperienceStatuses.ValidationFailed))
            return Fail(409, "INVALID_TRANSITION", "Cannot submit", $"A {row.Status} version cannot be submitted.");
        var now = clock.GetUtcNow();
        row.Status = AdminExperienceStatuses.Submitted;
        row.SubmittedBy = actor.ActorId;
        row.SubmittedAtUtc = now;
        row.UpdatedAtUtc = now;
        var change = new AdminExperienceChange();
        change.VersionsUpdated.Add(row);
        change.Audits.Add(Audit(actor, "version.submitted", asset!, row, null, null, "Submitted for validation."));
        if (!await store.CommitAsync(actor.OwnerId, change, ct)) return PreconditionFailed();
        var saved = await store.FindVersionAsync(actor.OwnerId, row.Id, ct) ?? row;
        return Ok(VersionDto(asset!, saved, includeDocument: false), RowVersionCodec.ToETag(saved.Token));
    }

    /// <summary>Returns a submitted or validated version to Draft so that the author can edit it.</summary>
    public async Task<AdminExperienceResult> ReturnToDraftAsync(AdminExperienceActor actor, string assetType, string assetKey, Guid versionId, byte[]? expected, CancellationToken ct)
    {
        if (!actor.Has(AdminExperiencePermissions.Validate) && !actor.Has(AdminExperiencePermissions.DraftWrite)) return await DenyAsync(actor, AdminExperiencePermissions.Validate, "version.return", assetType, assetKey, ct);
        if (expected is null) return PreconditionRequired();
        var (result, _, row, asset) = await LoadVersionAsync(actor, assetType, assetKey, versionId, null, null, ct);
        if (result is not null) return result;
        if (!row!.Token.SequenceEqual(expected)) return PreconditionFailed();
        if (row.Status is not (AdminExperienceStatuses.Submitted or AdminExperienceStatuses.Validated or AdminExperienceStatuses.ValidationFailed))
            return Fail(409, "INVALID_TRANSITION", "Cannot return to draft", $"A {row.Status} version cannot return to draft.");
        if (!actor.Has(AdminExperiencePermissions.Validate) && row.CreatedBy != actor.ActorId) return await DenyAsync(actor, AdminExperiencePermissions.Validate, "version.return", assetType, assetKey, ct);
        row.Status = AdminExperienceStatuses.Draft;
        row.ValidatedChecksum = null;
        row.UpdatedAtUtc = clock.GetUtcNow();
        var change = new AdminExperienceChange();
        change.VersionsUpdated.Add(row);
        change.Audits.Add(Audit(actor, "version.returned", asset!, row, null, null, "Returned to draft."));
        if (!await store.CommitAsync(actor.OwnerId, change, ct)) return PreconditionFailed();
        var saved = await store.FindVersionAsync(actor.OwnerId, row.Id, ct) ?? row;
        return Ok(VersionDto(asset!, saved, includeDocument: false), RowVersionCodec.ToETag(saved.Token));
    }

    /// <summary>
    /// Validates a version. A Submitted version becomes Validated or ValidationFailed. A Draft is checked without a status change, so an author can preview diagnostics.
    /// </summary>
    public async Task<AdminExperienceResult> ValidateAsync(AdminExperienceActor actor, string assetType, string assetKey, Guid versionId, byte[]? expected, CancellationToken ct)
    {
        var (result, _, row, asset) = await LoadVersionAsync(actor, assetType, assetKey, versionId, null, null, ct);
        if (result is not null) return result;
        var isAuthor = row!.CreatedBy == actor.ActorId && actor.Has(AdminExperiencePermissions.DraftWrite);
        if (!actor.Has(AdminExperiencePermissions.Validate) && !isAuthor) return await DenyAsync(actor, AdminExperiencePermissions.Validate, "version.validate", assetType, assetKey, ct);
        if (!AdminExperienceStatuses.IsOpen(row.Status)) return Fail(409, "INVALID_TRANSITION", "Cannot validate", $"A {row.Status} version has already been validated.");

        var report = await RunValidationAsync(actor, asset!, row, ct);
        var persist = row.Status is AdminExperienceStatuses.Submitted or AdminExperienceStatuses.Validated or AdminExperienceStatuses.ValidationFailed;
        if (persist)
        {
            if (expected is null) return PreconditionRequired();
            if (!row.Token.SequenceEqual(expected)) return PreconditionFailed();
            row.Status = report.Ok ? AdminExperienceStatuses.Validated : AdminExperienceStatuses.ValidationFailed;
            row.ValidationSummary = SummaryOf(report);
            row.ValidatedChecksum = report.Ok ? row.Checksum : null;
            row.UpdatedAtUtc = clock.GetUtcNow();
            var change = new AdminExperienceChange();
            change.VersionsUpdated.Add(row);
            change.Audits.Add(Audit(actor, report.Ok ? "version.validated" : "version.validation-failed", asset!, row, null, null, row.ValidationSummary, report.Ok ? "Success" : "Rejected"));
            if (!await store.CommitAsync(actor.OwnerId, change, ct)) return PreconditionFailed();
            row = await store.FindVersionAsync(actor.OwnerId, row.Id, ct) ?? row;
        }
        var body = new
        {
            ok = report.Ok,
            persisted = persist,
            errorCount = report.ErrorCount,
            warningCount = report.WarningCount,
            issues = report.Issues.Select(issue => new { path = issue.Path, code = issue.Code, message = issue.Message, severity = issue.Severity }).ToArray(),
            version = VersionDto(asset!, row, includeDocument: false)
        };
        return Ok(body, RowVersionCodec.ToETag(row.Token));
    }

    public async Task<AdminExperienceResult> PublishAsync(AdminExperienceActor actor, string assetType, string assetKey, Guid versionId, byte[]? expected, PublishRequest request, CancellationToken ct)
    {
        if (!actor.Has(AdminExperiencePermissions.Publish)) return await DenyAsync(actor, AdminExperiencePermissions.Publish, "version.publish", assetType, assetKey, ct);
        if (expected is null) return PreconditionRequired();
        var (result, _, row, asset) = await LoadVersionAsync(actor, assetType, assetKey, versionId, null, null, ct);
        if (result is not null) return result;
        if (!row!.Token.SequenceEqual(expected)) return PreconditionFailed();
        if (row.Status != AdminExperienceStatuses.Validated)
            return Fail(409, "INVALID_TRANSITION", "Cannot publish", "Only a validated version can be published. Submit and validate it first.");
        if (settings.RequireSeparationOfDuties && row.SubmittedBy == actor.ActorId)
            return Fail(403, "SEPARATION_OF_DUTIES", "A second person must publish", "The person who submitted a version cannot publish it.");

        var scope = NormalizeScope(request.ScopeKind, request.ScopeValues, out var scopeErrors);
        if (scope is null) return Fail(400, "VALIDATION", "Invalid scope", "Publication scope is required and must be explicit.", scopeErrors);

        // The document must be unchanged since validation, and the references must still be publishable.
        if (row.ValidatedChecksum != row.Checksum)
            return Fail(409, "STALE_VALIDATION", "Validation is stale", "The document changed after validation. Validate it again.");
        var report = await RunValidationAsync(actor, asset!, row, ct);
        if (!report.Ok)
        {
            row.Status = AdminExperienceStatuses.ValidationFailed;
            row.ValidationSummary = SummaryOf(report);
            row.ValidatedChecksum = null;
            var failed = new AdminExperienceChange();
            failed.VersionsUpdated.Add(row);
            failed.Audits.Add(Audit(actor, "version.publish-rejected", asset!, row, null, scope.Kind, row.ValidationSummary, "Rejected"));
            await store.CommitAsync(actor.OwnerId, failed, ct);
            return Fail(422, "VALIDATION_FAILED", "Validation failed", row.ValidationSummary!, report.Issues.Where(item => item.IsError).Select(item => new AdminExperienceFieldError(item.Path, item.Code, item.Message)).ToArray());
        }

        var now = clock.GetUtcNow();
        row.Status = AdminExperienceStatuses.Published;
        row.PublishedBy = actor.ActorId;
        row.PublishedAtUtc = now;
        row.ScopeKind = scope.Kind;
        row.ScopeValuesJson = JsonSerializer.Serialize(scope.Values, Json);
        row.UpdatedAtUtc = now;
        asset!.Name = row.Name;
        asset.Description = row.Description;
        asset.UpdatedBy = actor.ActorId;
        asset.UpdatedAtUtc = now;
        var change = new AdminExperienceChange();
        change.VersionsUpdated.Add(row);
        change.AssetsUpdated.Add(asset);
        change.Audits.Add(Audit(actor, "version.published", asset, row, null, ScopeText(scope), $"Published {row.SemanticVersion}. Application defaults are unchanged."));
        if (!await store.CommitAsync(actor.OwnerId, change, ct)) return PreconditionFailed();
        var saved = await store.FindVersionAsync(actor.OwnerId, row.Id, ct) ?? row;
        return Ok(VersionDto(asset, saved, includeDocument: false), RowVersionCodec.ToETag(saved.Token));
    }

    public Task<AdminExperienceResult> DeprecateAsync(AdminExperienceActor actor, string assetType, string assetKey, Guid versionId, byte[]? expected, LifecycleRequest request, CancellationToken ct)
        => RetireOrDeprecateAsync(actor, assetType, assetKey, versionId, expected, request, retire: false, ct);

    public Task<AdminExperienceResult> RetireAsync(AdminExperienceActor actor, string assetType, string assetKey, Guid versionId, byte[]? expected, LifecycleRequest request, CancellationToken ct)
        => RetireOrDeprecateAsync(actor, assetType, assetKey, versionId, expected, request, retire: true, ct);

    private async Task<AdminExperienceResult> RetireOrDeprecateAsync(AdminExperienceActor actor, string assetType, string assetKey, Guid versionId, byte[]? expected, LifecycleRequest request, bool retire, CancellationToken ct)
    {
        var permission = retire ? AdminExperiencePermissions.Retire : AdminExperiencePermissions.Deprecate;
        var action = retire ? "version.retired" : "version.deprecated";
        if (!actor.Has(permission)) return await DenyAsync(actor, permission, action, assetType, assetKey, ct);
        if (expected is null) return PreconditionRequired();
        var (result, _, row, asset) = await LoadVersionAsync(actor, assetType, assetKey, versionId, null, null, ct);
        if (result is not null) return result;
        if (!row!.Token.SequenceEqual(expected)) return PreconditionFailed();
        if (retire && (assetType is AdminExperienceAssetTypes.Element or AdminExperienceAssetTypes.Block or AdminExperienceAssetTypes.Section or AdminExperienceAssetTypes.PageTemplate or AdminExperienceAssetTypes.WebsiteTemplate))
            return Fail(409, "REFERENCE_SAFETY_NOT_READY", "Retirement is blocked",
                "Element, Block, Section, Page Template and Website Template retirement remains disabled until the platform reference registry, publication reservations and authoritative tenant reconciliation are active. This is a fail-closed safety gate.");
        var allowed = retire
            ? row.Status is AdminExperienceStatuses.Published or AdminExperienceStatuses.Deprecated
            : row.Status == AdminExperienceStatuses.Published;
        if (!allowed) return Fail(409, "INVALID_TRANSITION", retire ? "Cannot retire" : "Cannot deprecate", $"A {row.Status} version cannot be {(retire ? "retired" : "deprecated")}.");

        // A version that is an application default needs a replacement. Otherwise that application would lose its default silently.
        var policies = await store.ListPoliciesAsync(actor.OwnerId, ct);
        var affected = policies.Where(policy => policy.DefaultTemplateVersionId == row.Id || policy.DefaultThemeVersionId == row.Id).ToArray();
        AdminAssetVersionRow? replacement = null;
        var change = new AdminExperienceChange();
        if (request.ReplacementVersionId is { } replacementId)
        {
            replacement = await store.FindVersionAsync(actor.OwnerId, replacementId, ct);
            var replacementAsset = replacement is null ? null : (await store.ListAssetsAsync(actor.OwnerId, assetType, ct)).FirstOrDefault(item => item.Id == replacement.AssetId);
            if (replacement is null || replacement.Id == row.Id || replacement.Status != AdminExperienceStatuses.Published || replacementAsset is null)
                return Fail(400, "REPLACEMENT", "Invalid replacement", "The replacement must be a different published version of the same asset type.");
            foreach (var policy in affected)
            {
                var view = ToView(replacementAsset, replacement);
                if (!view.Scope.Allows(policy.ApplicationCode, null) || view.Scope.Kind == AdminExperienceScopeKinds.Restricted)
                    return Fail(400, "REPLACEMENT", "Invalid replacement", $"The replacement is not published to application {policy.ApplicationCode}.");
            }
            row.ReplacementVersionId = replacement.Id;
            foreach (var policy in affected)
            {
                if (assetType == AdminExperienceAssetTypes.Template && policy.DefaultTemplateVersionId == row.Id)
                {
                    policy.DefaultTemplateKey = replacementAsset!.AssetKey;
                    policy.DefaultTemplateVersionId = replacement.Id;
                }
                if (assetType == AdminExperienceAssetTypes.Theme && policy.DefaultThemeVersionId == row.Id)
                {
                    policy.DefaultThemeKey = replacementAsset!.AssetKey;
                    policy.DefaultThemeVersionId = replacement.Id;
                }
                policy.UpdatedBy = actor.ActorId;
                policy.UpdatedAtUtc = clock.GetUtcNow();
                change.PoliciesUpdated.Add(policy);
                change.Audits.Add(Audit(actor, "defaults.replaced", asset!, row, policy.ApplicationCode, null, $"Default moved to {replacementAsset!.AssetKey} {replacement.SemanticVersion} because {row.SemanticVersion} was {(retire ? "retired" : "deprecated")}."));
            }
        }
        else if (affected.Length > 0)
        {
            return Fail(409, "DEFAULT_IN_USE", "Version is an application default",
                $"This version is the default for: {string.Join(", ", affected.Select(item => item.ApplicationCode))}. Choose a replacement version so that each application keeps a valid default.",
                affected.Select(item => new AdminExperienceFieldError("replacementVersionId", "DEFAULT_IN_USE", item.ApplicationCode)).ToArray());
        }

        var now = clock.GetUtcNow();
        if (retire) { row.Status = AdminExperienceStatuses.Retired; row.RetiredBy = actor.ActorId; row.RetiredAtUtc = now; }
        else { row.Status = AdminExperienceStatuses.Deprecated; row.DeprecatedBy = actor.ActorId; row.DeprecatedAtUtc = now; }
        row.UpdatedAtUtc = now;
        change.VersionsUpdated.Add(row);
        change.Audits.Add(Audit(actor, action, asset!, row, null, null, string.IsNullOrWhiteSpace(request.Reason) ? $"{row.SemanticVersion} {(retire ? "retired" : "deprecated")}." : request.Reason!.Trim()));
        if (!await store.CommitAsync(actor.OwnerId, change, ct)) return PreconditionFailed();
        var saved = await store.FindVersionAsync(actor.OwnerId, row.Id, ct) ?? row;
        return Ok(VersionDto(asset!, saved, includeDocument: false), RowVersionCodec.ToETag(saved.Token));
    }

    // -- Application defaults and availability ------------------------------------------------------------------------

    public async Task<AdminExperienceResult> ListPoliciesAsync(AdminExperienceActor actor, CancellationToken ct)
    {
        if (!actor.Has(AdminExperiencePermissions.CatalogueRead)) return await DenyAsync(actor, AdminExperiencePermissions.CatalogueRead, "policy.list", null, null, ct);
        var rows = await store.ListPoliciesAsync(actor.OwnerId, ct);
        return Ok(new { items = rows.OrderBy(item => item.ApplicationCode, StringComparer.Ordinal).Select(row => PolicyDto(ToPolicyView(row))).ToArray(), total = rows.Count });
    }

    public async Task<AdminExperienceResult> GetPolicyAsync(AdminExperienceActor actor, string applicationCode, CancellationToken ct)
    {
        if (!actor.Has(AdminExperiencePermissions.CatalogueRead)) return await DenyAsync(actor, AdminExperiencePermissions.CatalogueRead, "policy.read", null, null, ct);
        if (!ApplicationCode.IsMatch(applicationCode)) return Fail(400, "APPLICATION_CODE", "Invalid application", "Application code is invalid.");
        var row = await store.FindPolicyAsync(actor.OwnerId, applicationCode, ct);
        if (row is null) return Fail(404, "NOT_FOUND", "No policy", $"Application {applicationCode} has no Admin Experience policy yet. The platform fallback is in effect.");
        return Ok(PolicyDto(ToPolicyView(row)), RowVersionCodec.ToETag(row.Token));
    }

    public async Task<AdminExperienceResult> PutPolicyAsync(AdminExperienceActor actor, string applicationCode, byte[]? expected, PolicyRequest request, CancellationToken ct)
    {
        if (!ApplicationCode.IsMatch(applicationCode)) return Fail(400, "APPLICATION_CODE", "Invalid application", "Application code is invalid.");
        var existing = await store.FindPolicyAsync(actor.OwnerId, applicationCode, ct);
        if (existing is not null && expected is null) return PreconditionRequired();
        if (existing is not null && !existing.Token.SequenceEqual(expected!)) return PreconditionFailed();

        var previous = existing is null ? null : ToPolicyView(existing);
        var defaultsChanged = !Same(previous?.DefaultTemplate, request.DefaultTemplate) || !Same(previous?.DefaultTheme, request.DefaultTheme);
        var availabilityChanged = previous is null
            ? request.AllowedTemplates?.Count > 0 || request.AllowedThemes?.Count > 0 || request.AllowedTreatments?.Count > 0 || request.AllowTenantTemplateSelection || request.ThemeSelectionAllowed || request.AllowTenantThemeCustomization || request.AllowTenantTreatmentCustomization || request.AllowUserOverride
            : !SameList(previous.AllowedTemplates, request.AllowedTemplates) || !SameList(previous.AllowedThemes, request.AllowedThemes) || !SameList(previous.AllowedTreatments, request.AllowedTreatments)
              || previous.AllowTenantTemplateSelection != request.AllowTenantTemplateSelection || previous.AllowTenantThemeSelection != request.ThemeSelectionAllowed || previous.AllowTenantThemeCustomization != request.AllowTenantThemeCustomization
              || previous.AllowTenantTreatmentCustomization != request.AllowTenantTreatmentCustomization || previous.AllowUserOverride != request.AllowUserOverride;
        if (defaultsChanged && !actor.Has(AdminExperiencePermissions.ConfigureDefaults)) return await DenyAsync(actor, AdminExperiencePermissions.ConfigureDefaults, "policy.defaults", null, null, ct, applicationCode);
        if (availabilityChanged && !actor.Has(AdminExperiencePermissions.ConfigureAvailability)) return await DenyAsync(actor, AdminExperiencePermissions.ConfigureAvailability, "policy.availability", null, null, ct, applicationCode);
        if (!defaultsChanged && !availabilityChanged && existing is not null)
            return Ok(PolicyDto(ToPolicyView(existing)), RowVersionCodec.ToETag(existing.Token));
        if (existing is null && !actor.Has(AdminExperiencePermissions.ConfigureDefaults) && !actor.Has(AdminExperiencePermissions.ConfigureAvailability))
            return await DenyAsync(actor, AdminExperiencePermissions.ConfigureDefaults, "policy.create", null, null, ct, applicationCode);

        var errors = new List<AdminExperienceFieldError>();
        var assets = (await store.ListAssetsAsync(actor.OwnerId, null, ct)).ToDictionary(item => item.Id);
        var versions = (await store.ListVersionsAsync(actor.OwnerId, assets.Keys.ToArray(), ct)).ToList();
        AdminAssetVersionRow? Version(Guid id) => versions.FirstOrDefault(item => item.Id == id);

        void CheckDefault(string field, string assetType, AdminAssetRef? reference)
        {
            if (reference is null) return;
            if (reference.VersionId is not { } versionId) { errors.Add(new(field, "VERSION_REQUIRED", "A default must name one exact published version.")); return; }
            var row = Version(versionId);
            var asset = row is null ? null : assets.GetValueOrDefault(row.AssetId);
            if (row is null || asset is null || asset.AssetType != assetType || asset.AssetKey != reference.AssetKey) { errors.Add(new(field, "REFERENCE_UNRESOLVED", "The version does not exist.")); return; }
            if (row.Status != AdminExperienceStatuses.Published) { errors.Add(new(field, "NOT_PUBLISHED", "A new default must be a published version.")); return; }
            var view = ToView(asset, row);
            if (view.Scope.Kind == AdminExperienceScopeKinds.Restricted || !view.Scope.Allows(applicationCode, null)) errors.Add(new(field, "SCOPE_EXCLUDED", $"This version is not published to application {applicationCode}."));
            if (!AdminExperienceResolver.IsCompatible(view)) errors.Add(new(field, "RUNTIME_INCOMPATIBLE", "This version does not support the current shell runtime."));
        }

        void CheckList(string field, string assetType, IReadOnlyList<AdminAssetRef>? list)
        {
            foreach (var (item, index) in (list ?? []).Select((item, index) => (item, index)))
            {
                var path = $"{field}[{index}]";
                var asset = assets.Values.FirstOrDefault(candidate => candidate.AssetType == assetType && candidate.AssetKey == item.AssetKey);
                if (asset is null) { errors.Add(new(path, "REFERENCE_UNRESOLVED", $"{item.AssetKey} does not exist.")); continue; }
                var published = versions.Where(candidate => candidate.AssetId == asset.Id && candidate.Status == AdminExperienceStatuses.Published && ToView(asset, candidate).Scope.Allows(applicationCode, null)).ToArray();
                if (item.VersionId is { } id)
                {
                    if (!published.Any(candidate => candidate.Id == id)) errors.Add(new(path, "NOT_PUBLISHED", "The version must be published to this application."));
                }
                else if (published.Length == 0) errors.Add(new(path, "NO_PUBLISHED_VERSION", "The asset has no version published to this application."));
            }
        }

        CheckDefault("defaultTemplate", AdminExperienceAssetTypes.Template, request.DefaultTemplate);
        CheckDefault("defaultTheme", AdminExperienceAssetTypes.Theme, request.DefaultTheme);
        CheckList("allowedTemplates", AdminExperienceAssetTypes.Template, request.AllowedTemplates);
        CheckList("allowedThemes", AdminExperienceAssetTypes.Theme, request.AllowedThemes);
        CheckList("allowedTreatments", AdminExperienceAssetTypes.VisualTreatment, request.AllowedTreatments);

        // A policy cannot enable what the assets do not support.
        if (request.AllowTenantTemplateSelection && request.AllowedTemplates?.Count is null or 0 && request.DefaultTemplate is null)
            errors.Add(new("allowTenantTemplateSelection", "CAPABILITY_UNSUPPORTED", "Tenant template selection needs at least one available template."));
        if (request.ThemeSelectionAllowed && request.DefaultTheme is null && request.AllowedThemes?.Count is null or 0)
            errors.Add(new("allowTenantThemeSelection", "CAPABILITY_UNSUPPORTED", "Tenant theme selection needs a default theme or an available theme."));
        if (request.AllowTenantThemeCustomization && request.DefaultTheme is null && request.AllowedThemes?.Count is null or 0)
            errors.Add(new("allowTenantThemeCustomization", "CAPABILITY_UNSUPPORTED", "Tenant theme customization needs a default theme or an available theme."));
        if (request.AllowTenantTreatmentCustomization)
        {
            var themeHasTreatment = request.DefaultTheme?.VersionId is { } themeId && Version(themeId) is { } themeRow && ParseReferences(themeRow.ReferencesJson).Any(item => item.AssetType == AdminExperienceAssetTypes.VisualTreatment);
            if (!themeHasTreatment && request.AllowedTreatments?.Count is null or 0)
                errors.Add(new("allowTenantTreatmentCustomization", "CAPABILITY_UNSUPPORTED", "Tenant visual treatment customization needs a default theme that references a visual treatment, or an available visual treatment."));
        }
        if (request.AllowUserOverride && !AdminRuntimeContract.UserOverrideSupported)
            errors.Add(new("allowUserOverride", "CAPABILITY_UNSUPPORTED", "Individual-user overrides are not available yet. They need a per-user preference store, which the platform does not have."));
        else if (request.AllowUserOverride && !request.AllowTenantTemplateSelection && !request.ThemeSelectionAllowed && !request.AllowTenantThemeCustomization && !request.AllowTenantTreatmentCustomization)
            errors.Add(new("allowUserOverride", "CAPABILITY_UNSUPPORTED", "Individual-user overrides need at least one tenant-level capability to be enabled."));
        if (errors.Count > 0) return Fail(422, "VALIDATION_FAILED", "Policy is not valid", "The application policy has problems.", errors);

        var now = clock.GetUtcNow();
        var row2 = existing ?? new AdminApplicationPolicyRow { OwnerId = actor.OwnerId, ApplicationCode = applicationCode };
        row2.DefaultTemplateKey = request.DefaultTemplate?.AssetKey;
        row2.DefaultTemplateVersionId = request.DefaultTemplate?.VersionId;
        row2.DefaultThemeKey = request.DefaultTheme?.AssetKey;
        row2.DefaultThemeVersionId = request.DefaultTheme?.VersionId;
        row2.AllowedTemplatesJson = JsonSerializer.Serialize(request.AllowedTemplates ?? [], Json);
        row2.AllowedThemesJson = JsonSerializer.Serialize(request.AllowedThemes ?? [], Json);
        row2.AllowedTreatmentsJson = JsonSerializer.Serialize(request.AllowedTreatments ?? [], Json);
        row2.AllowTenantTemplateSelection = request.AllowTenantTemplateSelection;
        row2.AllowTenantThemeSelection = request.ThemeSelectionAllowed;
        row2.AllowTenantThemeCustomization = request.AllowTenantThemeCustomization;
        row2.AllowTenantTreatmentCustomization = request.AllowTenantTreatmentCustomization;
        row2.AllowUserOverride = request.AllowUserOverride;
        row2.UpdatedBy = actor.ActorId;
        row2.UpdatedAtUtc = now;
        var change = new AdminExperienceChange();
        if (existing is null) change.PoliciesAdded.Add(row2); else change.PoliciesUpdated.Add(row2);
        if (defaultsChanged) change.Audits.Add(Audit(actor, "defaults.changed", null, null, applicationCode, null, $"Template {Describe(request.DefaultTemplate)}; theme {Describe(request.DefaultTheme)}. Existing tenant selections are not changed."));
        if (availabilityChanged) change.Audits.Add(Audit(actor, "availability.changed", null, null, applicationCode, null,
            $"Templates {request.AllowedTemplates?.Count ?? 0}, themes {request.AllowedThemes?.Count ?? 0}, treatments {request.AllowedTreatments?.Count ?? 0}; tenant template {request.AllowTenantTemplateSelection}, theme selection {request.ThemeSelectionAllowed}, theme customization {request.AllowTenantThemeCustomization}, treatment {request.AllowTenantTreatmentCustomization}, user {request.AllowUserOverride}."));
        if (!await store.CommitAsync(actor.OwnerId, change, ct)) return PreconditionFailed();
        var saved = await store.FindPolicyAsync(actor.OwnerId, applicationCode, ct) ?? row2;
        return Ok(PolicyDto(ToPolicyView(saved)), RowVersionCodec.ToETag(saved.Token), created: existing is null);
    }

    // -- System seed --------------------------------------------------------------------------------------------------

    /// <summary>Publishes the four registered layout templates as catalogue entries. It never changes or removes an existing entry.</summary>
    public async Task<int> SeedSystemTemplatesAsync(string ownerId, CancellationToken ct)
    {
        var added = 0;
        foreach (var layout in AdminRuntimeContract.Layouts)
        {
            if (await store.FindAssetAsync(ownerId, AdminExperienceAssetTypes.Template, layout.Id, ct) is not null) continue;
            var now = clock.GetUtcNow();
            var document = JsonSerializer.SerializeToElement(new
            {
                schemaVersion = 1,
                layoutTemplateId = layout.Id,
                displayName = layout.Name,
                description = layout.Description,
                navigation = layout.Navigation,
                sidebar = new { visible = true, defaultCollapsed = layout.SidebarDefaultCollapsed },
                topbar = new { visible = true },
                footer = new { visible = true },
                rightPanel = new { visible = layout.RightPanelVisible }
            }, Json);
            var asset = new AdminAssetRow { Id = Guid.NewGuid(), OwnerId = ownerId, AssetType = AdminExperienceAssetTypes.Template, AssetKey = layout.Id, Name = layout.Name, Description = layout.Description, CreatedBy = SystemActor, CreatedAtUtc = now, UpdatedBy = SystemActor, UpdatedAtUtc = now };
            var version = new AdminAssetVersionRow { Id = Guid.NewGuid(), AssetId = asset.Id, Major = 1, Minor = 0, Patch = 0, Name = layout.Name, Description = layout.Description, CreatedBy = SystemActor, CreatedAtUtc = now, UpdatedAtUtc = now };
            if (!Normalize(AdminExperienceAssetTypes.Template, layout.Id, version, ownerId, document, out var error)) throw new InvalidOperationException($"System template {layout.Id} is invalid: {error}");
            var report = AdminExperienceDocumentValidator.Validate(asset.AssetType, asset.AssetKey, JsonDocument.Parse(version.Document).RootElement, version.Name, version.Description);
            if (!report.Ok) throw new InvalidOperationException($"System template {layout.Id} failed validation: {SummaryOf(report)}");
            version.Status = AdminExperienceStatuses.Published;
            version.PublishedBy = SystemActor;
            version.PublishedAtUtc = now;
            version.SubmittedBy = SystemActor;
            version.SubmittedAtUtc = now;
            version.ValidatedChecksum = version.Checksum;
            version.ValidationSummary = "System template.";
            version.ScopeKind = AdminExperienceScopeKinds.Platform;
            version.ScopeValuesJson = "[]";
            var change = new AdminExperienceChange();
            change.AssetsAdded.Add(asset);
            change.VersionsAdded.Add(version);
            change.Audits.Add(new AdminExperienceAuditRow { OccurredAtUtc = now, OwnerId = ownerId, ActorId = SystemActor, Action = "system.seeded", AssetType = asset.AssetType, AssetKey = asset.AssetKey, VersionId = version.Id, Scope = AdminExperienceScopeKinds.Platform, Detail = "Registered layout template added to the catalogue. Application defaults are unchanged." });
            if (await store.CommitAsync(ownerId, change, ct)) added++;
        }
        return added;
    }

    /// <summary>
    /// Seeds source-controlled, published Block assets for the Studio visual library.
    /// The seed is additive and idempotent; it never changes an existing asset or version.
    /// A registered Button Element is the only current Element adapter, so each sample Block
    /// composes that real Element through an immutable version pin.
    /// </summary>
    public async Task<int> SeedStudioBlocksAsync(string ownerId, CancellationToken ct)
    {
        const string elementKey = "studio-button";
        var element = await store.FindAssetAsync(ownerId, AdminExperienceAssetTypes.Element, elementKey, ct);
        AdminAssetVersionRow? elementVersion = null;

        if (element is null)
        {
            var now = clock.GetUtcNow();
            var elementDocument = JsonSerializer.SerializeToElement(new
            {
                schemaVersion = 1,
                exportId = "eaos.ui.Button",
                display = new { name = "Button", category = "Actions", description = "Source-controlled EAOS button adapter used by Studio composition samples." },
                compatibility = new { uiPackage = "@eaos/ui", runtimeMin = AdminRuntimeContract.ShellRuntimeVersion, runtimeMaxMajor = AdminRuntimeContract.ShellRuntimeMajor },
                properties = new
                {
                    type = "object",
                    properties = new
                    {
                        content = new { type = "string", minLength = 1, maxLength = 120 },
                        variant = new { type = "string", @enum = new[] { "default", "secondary", "outline", "ghost", "success", "danger", "info" } },
                        size = new { type = "string", @enum = new[] { "sm", "md", "lg" } },
                        disabled = new { type = "boolean" },
                        type = new { type = "string", @enum = new[] { "button", "submit", "reset" } }
                    },
                    required = new[] { "content" },
                    additionalProperties = false
                },
                slots = Array.Empty<object>()
            }, Json);
            element = await CreateSeededPublishedAssetAsync(ownerId, AdminExperienceAssetTypes.Element, elementKey,
                "EAOS Button", "The registered @eaos/ui Button adapter used by reusable Studio Blocks.", elementDocument, [], ct);
            elementVersion = (await store.ListVersionsAsync(ownerId, [element.Id], ct)).SingleOrDefault(item => item.Status == AdminExperienceStatuses.Published);
        }
        else
        {
            var versions = await store.ListVersionsAsync(ownerId, [element.Id], ct);
            elementVersion = versions.Where(item => item.Status == AdminExperienceStatuses.Published)
                .OrderByDescending(item => new AdminSemVer(item.Major, item.Minor, item.Patch)).FirstOrDefault();
        }

        if (element is null || elementVersion is null)
            throw new InvalidOperationException("Studio Block samples require a published studio-button Element version.");

        var samples = new[]
        {
            ("manufacturing-hero-cta", "Manufacturing Hero CTA", "Manufacturing", "Primary call to action for a manufacturing capability hero.", "Explore Capabilities", "default"),
            ("manufacturing-rfq-action", "Manufacturing RFQ Action", "Manufacturing", "Request-for-quote action for engineered products and services.", "Request a Quote", "secondary"),
            ("retail-offer-action", "Retail Offer Action", "Retail & Grocery", "Call to action for a featured retail offer.", "Shop This Offer", "success"),
            ("retail-product-action", "Retail Product Action", "Retail & Grocery", "Product detail and purchase action for a retail catalogue card.", "View Product", "default"),
            ("healthcare-appointment-action", "Healthcare Appointment Action", "Healthcare", "Appointment booking action for a clinic or specialist service.", "Book Appointment", "default"),
            ("hospitality-booking-action", "Hospitality Booking Action", "Hospitality", "Room and experience reservation action for a hospitality website.", "Check Availability", "default"),
            ("education-enrolment-action", "Education Enrolment Action", "Education", "Enrolment action for a course or learning programme.", "Enrol Now", "default"),
            ("real-estate-enquiry-action", "Real Estate Enquiry Action", "Real Estate", "Lead-generation action for a property listing or project.", "Enquire Now", "outline")
        };

        var added = 0;
        foreach (var sample in samples)
        {
            ct.ThrowIfCancellationRequested();
            if (await store.FindAssetAsync(ownerId, AdminExperienceAssetTypes.Block, sample.Item1, ct) is not null) continue;
            var document = JsonSerializer.SerializeToElement(new
            {
                schemaVersion = 1,
                display = new { name = sample.Item2, category = sample.Item3, description = sample.Item4 },
                layout = new { kind = "stack", gapToken = "space-2", responsive = new { small = "stack", medium = "stack", large = "stack" } },
                slots = new[] { new { id = "action", allowedChildTypes = new[] { "Element" }, minItems = 1, maxItems = 1 } },
                children = new[]
                {
                    new
                    {
                        slotId = "action",
                        order = 0,
                        element = new { assetId = element.Id, versionId = elementVersion.Id },
                        propertyDefaults = new { content = sample.Item5, variant = sample.Item6, size = "md", disabled = false, type = "button" }
                    }
                }
            }, Json);
            var references = new[] { new AdminAssetReference(AdminExperienceAssetTypes.Element, element.AssetKey, elementVersion.Id) };
            await CreateSeededPublishedAssetAsync(ownerId, AdminExperienceAssetTypes.Block, sample.Item1,
                sample.Item2, sample.Item4, document, references, ct);
            added++;
        }
        return added;
    }

    private async Task<AdminAssetRow> CreateSeededPublishedAssetAsync(
        string ownerId,
        string assetType,
        string assetKey,
        string name,
        string description,
        JsonElement document,
        IReadOnlyList<AdminAssetReference> references,
        CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var asset = new AdminAssetRow
        {
            Id = Guid.NewGuid(), OwnerId = ownerId, AssetType = assetType, AssetKey = assetKey,
            Name = name, Description = description, CreatedBy = SystemActor, CreatedAtUtc = now,
            UpdatedBy = SystemActor, UpdatedAtUtc = now
        };
        var version = new AdminAssetVersionRow
        {
            Id = Guid.NewGuid(), AssetId = asset.Id, Major = 1, Minor = 0, Patch = 0,
            Name = name, Description = description, ReferencesJson = JsonSerializer.Serialize(references, Json),
            CreatedBy = SystemActor, CreatedAtUtc = now, UpdatedAtUtc = now
        };
        if (!Normalize(assetType, assetKey, version, ownerId, document, out var normalizeError))
            throw new InvalidOperationException($"System {assetType} {assetKey} could not be normalized: {normalizeError}");
        if (assetType == AdminExperienceAssetTypes.Block)
            version.ReferencesJson = JsonSerializer.Serialize(await ResolveBlockReferencesAsync(ownerId, JsonDocument.Parse(version.Document).RootElement, ct), Json);
        using var parsed = JsonDocument.Parse(version.Document);
        var report = AdminExperienceDocumentValidator.Validate(assetType, assetKey, parsed.RootElement, name, description);
        if (!report.Ok)
            throw new InvalidOperationException($"System {assetType} {assetKey} failed validation: {SummaryOf(report)}");
        if (!string.Equals(version.Checksum, AdminExperienceJson.Sha256Hex(version.Document), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"System {assetType} {assetKey} checksum does not match its canonical document.");
        if (assetType == AdminExperienceAssetTypes.Block)
        {
            var graphIssues = await AdminExperienceBlockGraphValidator.ValidateAsync(ownerId, version.Id, parsed.RootElement, store, ct);
            if (graphIssues.Any(issue => issue.IsError))
                throw new InvalidOperationException($"System Block {assetKey} has unresolved dependencies: {string.Join("; ", graphIssues.Where(issue => issue.IsError).Select(issue => issue.Code))}");
        }
        var seedActor = new AdminExperienceActor(SystemActor, ownerId, new HashSet<string>(AdminExperienceRoles.Permissions[AdminExperienceRoles.Administrator], StringComparer.Ordinal));
        var governance = await RunValidationAsync(seedActor, asset, version, ct);
        if (!governance.Ok)
            throw new InvalidOperationException($"System {assetType} {assetKey} failed catalogue validation: {SummaryOf(governance)}");
        version.Status = AdminExperienceStatuses.Published;
        version.PublishedBy = SystemActor;
        version.PublishedAtUtc = now;
        version.SubmittedBy = SystemActor;
        version.SubmittedAtUtc = now;
        version.ValidatedChecksum = version.Checksum;
        version.ValidationSummary = "System-seeded Studio catalogue asset; validated against the Admin Experience contract.";
        version.ScopeKind = AdminExperienceScopeKinds.Platform;
        version.ScopeValuesJson = "[]";
        var change = new AdminExperienceChange();
        change.AssetsAdded.Add(asset);
        change.VersionsAdded.Add(version);
        change.Audits.Add(new AdminExperienceAuditRow
        {
            OccurredAtUtc = now, OwnerId = ownerId, ActorId = SystemActor, Action = "system.seeded",
            AssetType = assetType, AssetKey = assetKey, VersionId = version.Id,
            Scope = AdminExperienceScopeKinds.Platform,
            Detail = $"Registered published {assetType} {assetKey} for the Studio visual catalogue."
        });
        if (!await store.CommitAsync(ownerId, change, ct))
            throw new InvalidOperationException($"System {assetType} {assetKey} could not be committed to the catalogue.");
        return asset;
    }

    // -- Internals ----------------------------------------------------------------------------------------------------

    private async Task<(AdminExperienceResult? Failure, AdminAssetRow? Asset, AdminAssetVersionRow? Row)> LoadOwnDraftAsync(AdminExperienceActor actor, string assetType, string assetKey, Guid versionId, CancellationToken ct)
    {
        var (failure, _, row, asset) = await LoadVersionAsync(actor, assetType, assetKey, versionId, null, null, ct);
        if (failure is not null) return (failure, null, null);
        if (!AdminExperienceStatuses.IsOpen(row!.Status)) return (Fail(409, "IMMUTABLE", "Version is immutable", $"A {row.Status} version cannot be changed. Create a new version."), null, null);
        if (row.CreatedBy != actor.ActorId) return (await DenyAsync(actor, AdminExperiencePermissions.DraftWrite, "draft.other-author", assetType, assetKey, ct, detail: "Only the author can change a draft."), null, null);
        return (null, asset, row);
    }

    private async Task<(AdminExperienceResult? Failure, object? Unused, AdminAssetVersionRow? Row, AdminAssetRow? Asset)> LoadVersionAsync(AdminExperienceActor actor, string assetType, string assetKey, Guid versionId, string? applicationCode, string? tenantId, CancellationToken ct)
    {
        if (!actor.Has(AdminExperiencePermissions.CatalogueRead)) return (await DenyAsync(actor, AdminExperiencePermissions.CatalogueRead, "catalogue.read", assetType, assetKey, ct), null, null, null);
        var asset = await store.FindAssetAsync(actor.OwnerId, assetType, assetKey, ct);
        var row = asset is null ? null : await store.FindVersionAsync(actor.OwnerId, versionId, ct);
        if (asset is null || row is null || row.AssetId != asset.Id) return (NotFound(assetType, assetKey), null, null, null);
        if (AdminExperienceStatuses.IsOpen(row.Status) && !CanSeeDraft(actor, row)) return (NotFound(assetType, assetKey), null, null, null);
        if (AdminExperienceStatuses.IsImmutable(row.Status) && (applicationCode is not null || tenantId is not null) && !InScope(row, applicationCode, tenantId)) return (NotFound(assetType, assetKey), null, null, null);
        return (null, null, row, asset);
    }

    private static bool CanSeeDraft(AdminExperienceActor actor, AdminAssetVersionRow row) => row.CreatedBy == actor.ActorId || actor.Has(AdminExperiencePermissions.DraftReadAll);

    private static bool InScope(AdminAssetVersionRow row, string? applicationCode, string? tenantId)
    {
        if (applicationCode is null && tenantId is null) return true;
        return ScopeOf(row).Allows(applicationCode, tenantId);
    }

    private static AdminPublicationScope ScopeOf(AdminAssetVersionRow row)
        => new(row.ScopeKind ?? AdminExperienceScopeKinds.Platform, ParseStrings(row.ScopeValuesJson));

    private async Task<AdminExperienceValidationResult> RunValidationAsync(AdminExperienceActor actor, AdminAssetRow asset, AdminAssetVersionRow row, CancellationToken ct)
    {
        var document = JsonDocument.Parse(row.Document).RootElement;
        var report = AdminExperienceDocumentValidator.Validate(asset.AssetType, asset.AssetKey, document, row.Name, row.Description);
        var issues = report.Issues.ToList();
        if (!string.Equals(row.Checksum, AdminExperienceJson.Sha256Hex(row.Document), StringComparison.OrdinalIgnoreCase))
            issues.Add(new("checksum", "CHECKSUM_MISMATCH", "The immutable asset document does not match its stored checksum.", "error"));

        if (!AdminSemVer.TryParse(row.RuntimeMin, out var min)) issues.Add(new("compatibility.runtimeMin", "RUNTIME_INCOMPATIBLE", "runtimeMin must be a version such as 1.0.1.", "error"));
        else if (AdminSemVer.TryParse(AdminRuntimeContract.ShellRuntimeVersion, out var current) && min > current)
            issues.Add(new("compatibility.runtimeMin", "RUNTIME_INCOMPATIBLE", $"This version needs shell runtime {min}. The current runtime is {current}.", "error"));
        if (row.RuntimeMaxMajor < AdminRuntimeContract.ShellRuntimeMajor)
            issues.Add(new("compatibility.runtimeMaxMajor", "RUNTIME_INCOMPATIBLE", $"This version supports shell runtime up to major {row.RuntimeMaxMajor}. The current major is {AdminRuntimeContract.ShellRuntimeMajor}.", "error"));
        if (row.SchemaVersion != AdminRuntimeContract.AssetSchemaVersion)
            issues.Add(new("schemaVersion", "SCHEMA_VERSION", "Unsupported asset schema version.", "error"));

        foreach (var (reference, index) in ParseReferences(row.ReferencesJson).Select((item, index) => (item, index)))
        {
            var path = $"references[{index}]";
            var allowed = asset.AssetType switch
            {
                AdminExperienceAssetTypes.Theme => reference.AssetType == AdminExperienceAssetTypes.VisualTreatment,
                AdminExperienceAssetTypes.Template => reference.AssetType == AdminExperienceAssetTypes.Theme,
                AdminExperienceAssetTypes.Block => reference.AssetType is AdminExperienceAssetTypes.Element or AdminExperienceAssetTypes.Block,
                AdminExperienceAssetTypes.Section => reference.AssetType == AdminExperienceAssetTypes.Block,
                AdminExperienceAssetTypes.PageTemplate => reference.AssetType == AdminExperienceAssetTypes.Section,
                AdminExperienceAssetTypes.WebsiteTemplate => reference.AssetType == AdminExperienceAssetTypes.PageTemplate,
                _ => false
            };
            if (!allowed)
            {
                issues.Add(new(path, "REFERENCE_TYPE", $"A {asset.AssetType} cannot reference a {reference.AssetType}.", "error"));
                continue;
            }
            var target = await store.FindVersionAsync(actor.OwnerId, reference.VersionId, ct);
            var targetAsset = target is null ? null : (await store.ListAssetsAsync(actor.OwnerId, reference.AssetType, ct)).FirstOrDefault(item => item.Id == target.AssetId && item.AssetKey == reference.AssetKey);
            if (target is null || targetAsset is null) issues.Add(new(path, "REFERENCE_UNRESOLVED", $"{reference.AssetType} {reference.AssetKey} version could not be found.", "error"));
            else if (target.Status != AdminExperienceStatuses.Published) issues.Add(new(path, "REFERENCE_NOT_PUBLISHED", $"{reference.AssetKey} {target.SemanticVersion} is {target.Status}. Only published versions can be referenced.", "error"));
        }
        if (asset.AssetType == AdminExperienceAssetTypes.Block)
        {
            issues.AddRange(await AdminExperienceBlockGraphValidator.ValidateAsync(
                actor.OwnerId, row.Id, document, store, ct));
            var expected = await ResolveBlockReferencesAsync(actor.OwnerId, document, ct);
            var actual = ParseReferences(row.ReferencesJson)
                .OrderBy(item => item.AssetType, StringComparer.Ordinal)
                .ThenBy(item => item.AssetKey, StringComparer.Ordinal)
                .ThenBy(item => item.VersionId)
                .ToArray();
            if (expected.Count != actual.Length || expected.Where((item, index) => item.AssetType != actual[index].AssetType || item.AssetKey != actual[index].AssetKey || item.VersionId != actual[index].VersionId).Any())
                issues.Add(new("references", "BLOCK_REFERENCE_SNAPSHOT", "Block catalogue references must match the exact Element or nested Block versions pinned in the document.", "error"));
        }

        var distinct = issues.DistinctBy(issue => (issue.Path, issue.Code, issue.Severity)).ToArray();
        return new AdminExperienceValidationResult(distinct.All(issue => !issue.IsError), distinct);
    }

    private static string SummaryOf(AdminExperienceValidationResult report)
    {
        if (report.Ok) return report.WarningCount == 0 ? "Validated." : $"Validated with {report.WarningCount} warning(s).";
        var first = report.Issues.Where(issue => issue.IsError).Take(3).Select(issue => $"{issue.Code} at {issue.Path}");
        return $"{report.ErrorCount} error(s): {string.Join("; ", first)}.";
    }

    private bool Normalize(string assetType, string assetKey, AdminAssetVersionRow row, string ownerId, JsonElement document, out string? error)
    {
        error = null;
        if (document.ValueKind != JsonValueKind.Object) { error = "Document must be a JSON object."; return false; }
        var rawDocument = document.GetRawText();
        if (Encoding.UTF8.GetByteCount(rawDocument) > AdminExperienceJson.MaxDocumentBytes) { error = $"Document is larger than {AdminExperienceJson.MaxDocumentBytes / 1024} KB."; return false; }
        if (AdminExperienceDocumentValidator.ValidateDuplicateProperties(document).Count > 0)
        {
            error = "Document contains duplicate JSON object property names, which are not allowed.";
            return false;
        }
        JsonNode? node;
        try { node = JsonNode.Parse(rawDocument, documentOptions: new JsonDocumentOptions { MaxDepth = 48 }); }
        catch (JsonException exception) { error = exception.Message; return false; }
        if (node is not JsonObject root) { error = "Document must be a JSON object."; return false; }
        // Identity fields belong to the server. A client cannot choose them.
        if (assetType == AdminExperienceAssetTypes.Block)
            AdminExperienceJson.NormalizeBlockChildren(root);
        switch (assetType)
        {
            case AdminExperienceAssetTypes.Theme:
                root["themeId"] = assetKey;
                root["themeName"] = row.Name;
                root["themeVersion"] = row.Major;
                root["description"] = row.Description;
                root["ownerType"] = "eaos";
                root["ownerId"] = ownerId;
                root["applicability"] = "admin";
                root["schemaVersion"] ??= 1;
                break;
            case AdminExperienceAssetTypes.Template:
                root["displayName"] = row.Name;
                root["description"] = row.Description;
                break;
        }
        row.Document = AdminExperienceJson.Canonical(JsonDocument.Parse(root.ToJsonString()).RootElement);
        row.Checksum = AdminExperienceJson.Sha256Hex(row.Document);
        return true;
    }

    private static AdminAssetVersionRow NewDraft(AdminAssetRow asset, int major, int minor, int patch, string name, string description, AdminCompatibility? compatibility, IReadOnlyList<AdminAssetReference>? references, AdminExperienceActor actor, DateTimeOffset now, Guid? baseVersionId)
        => new()
        {
            Id = Guid.NewGuid(), AssetId = asset.Id, Major = major, Minor = minor, Patch = patch, Name = name, Description = description,
            RuntimeMin = compatibility?.RuntimeMin ?? AdminRuntimeContract.ShellRuntimeVersion,
            RuntimeMaxMajor = compatibility?.RuntimeMaxMajor ?? AdminRuntimeContract.ShellRuntimeMajor,
            ReferencesJson = JsonSerializer.Serialize(references ?? [], Json),
            Status = AdminExperienceStatuses.Draft, BaseVersionId = baseVersionId, CreatedBy = actor.ActorId, CreatedAtUtc = now, UpdatedAtUtc = now
        };

    private static void AddCompatibilityErrors(AdminCompatibility? compatibility, List<AdminExperienceFieldError> errors)
    {
        if (compatibility?.RuntimeMin is not null && !AdminSemVer.TryParse(compatibility.RuntimeMin, out _)) errors.Add(new("compatibility.runtimeMin", "INVALID", "runtimeMin must be a version such as 1.0.1."));
        if (compatibility?.RuntimeMaxMajor is < 1 or > 99) errors.Add(new("compatibility.runtimeMaxMajor", "INVALID", "runtimeMaxMajor must be from 1 to 99."));
    }

    private static AdminPublicationScope? NormalizeScope(string? kind, IReadOnlyList<string>? values, out List<AdminExperienceFieldError> errors)
    {
        errors = [];
        if (kind is null || !AdminExperienceScopeKinds.All.Contains(kind, StringComparer.Ordinal))
        {
            errors.Add(new("scopeKind", "REQUIRED", "scopeKind must be Platform, Applications, or Restricted."));
            return null;
        }
        var list = (values ?? []).Select(item => item?.Trim() ?? "").Where(item => item.Length > 0).Distinct(StringComparer.Ordinal).OrderBy(item => item, StringComparer.Ordinal).ToList();
        if (kind == AdminExperienceScopeKinds.Platform)
        {
            if (list.Count > 0) errors.Add(new("scopeValues", "INVALID", "Platform scope takes no values."));
        }
        else if (list.Count == 0 || list.Count > 200) errors.Add(new("scopeValues", "REQUIRED", kind == AdminExperienceScopeKinds.Applications ? "Name at least one application." : "Name at least one tenant."));
        else if (kind == AdminExperienceScopeKinds.Applications && list.Any(item => !ApplicationCode.IsMatch(item))) errors.Add(new("scopeValues", "INVALID", "Application codes use lowercase letters, digits, and hyphens."));
        else if (kind == AdminExperienceScopeKinds.Restricted && list.Any(item => !TenantId.IsMatch(item))) errors.Add(new("scopeValues", "INVALID", "Tenant ids are invalid."));
        return errors.Count > 0 ? null : new AdminPublicationScope(kind, list);
    }

    private static string ScopeText(AdminPublicationScope scope) => scope.Values.Count == 0 ? scope.Kind : $"{scope.Kind}: {string.Join(", ", scope.Values)}";

    private AdminExperienceAuditRow Audit(AdminExperienceActor actor, string action, AdminAssetRow? asset, AdminAssetVersionRow? version, string? applicationCode, string? scope, string detail, string outcome = "Success")
        => new()
        {
            OccurredAtUtc = clock.GetUtcNow(), OwnerId = actor.OwnerId, ActorId = actor.ActorId, Action = action, AssetType = asset?.AssetType, AssetKey = asset?.AssetKey,
            VersionId = version?.Id, ApplicationCode = applicationCode, Scope = scope, Outcome = outcome, Detail = detail.Length > 1000 ? detail[..1000] : detail
        };

    private async Task<AdminExperienceResult> DenyAsync(AdminExperienceActor actor, string permission, string action, string? assetType, string? assetKey, CancellationToken ct, string? applicationCode = null, string? detail = null)
    {
        await store.AppendAuditAsync(new AdminExperienceAuditRow
        {
            OccurredAtUtc = clock.GetUtcNow(), OwnerId = actor.OwnerId, ActorId = actor.ActorId, Action = action, AssetType = assetType, AssetKey = assetKey,
            ApplicationCode = applicationCode, Outcome = "Denied", Detail = detail ?? $"Missing permission {permission}."
        }, ct);
        return Fail(403, "FORBIDDEN", "Not permitted", detail ?? $"This action needs the permission {permission}.");
    }

    private static AdminExperienceResult NotFound(string? assetType, string? assetKey) => Fail(404, "NOT_FOUND", "Not found", $"{assetType} {assetKey} was not found.");
    private static AdminExperienceResult PreconditionRequired() => Fail(428, "PRECONDITION_REQUIRED", "If-Match is required", "Send the ETag from the last read in the If-Match header.");
    private static AdminExperienceResult PreconditionFailed() => Fail(412, "PRECONDITION_FAILED", "The record changed", "Another change was saved first. Reload and try again.");

    public static AdminExperienceResult Fail(int status, string code, string title, string detail, IReadOnlyList<AdminExperienceFieldError>? errors = null)
        => new() { Status = status, Code = code, Title = title, Detail = detail, Errors = errors ?? [] };

    public static AdminExperienceResult Ok(object body, string? etag = null, bool created = false)
        => new() { Status = created ? 201 : 200, Code = "OK", Title = "OK", Detail = "", Body = JsonSerializer.SerializeToElement(body, Json), ETag = etag, Created = created };

    private static string Describe(AdminAssetRef? reference) => reference is null ? "none" : $"{reference.AssetKey} {reference.VersionId}";
    private static bool Same(AdminAssetRef? left, AdminAssetRef? right) => left?.AssetKey == right?.AssetKey && left?.VersionId == right?.VersionId;
    private static bool SameList(IReadOnlyList<AdminAssetRef> left, IReadOnlyList<AdminAssetRef>? right)
        => left.Count == (right?.Count ?? 0) && left.OrderBy(item => item.AssetKey).ThenBy(item => item.VersionId).SequenceEqual((right ?? []).OrderBy(item => item.AssetKey).ThenBy(item => item.VersionId), AdminAssetRefComparer.Instance);

    private sealed class AdminAssetRefComparer : IEqualityComparer<AdminAssetRef>
    {
        public static readonly AdminAssetRefComparer Instance = new();
        public bool Equals(AdminAssetRef? x, AdminAssetRef? y) => x?.AssetKey == y?.AssetKey && x?.VersionId == y?.VersionId;
        public int GetHashCode(AdminAssetRef obj) => HashCode.Combine(obj.AssetKey, obj.VersionId);
    }

    private async Task<IReadOnlyList<AdminAssetReference>> ResolveBlockReferencesAsync(string ownerId, JsonElement document, CancellationToken ct)
    {
        if (document.ValueKind != JsonValueKind.Object || !document.TryGetProperty("children", out var children) || children.ValueKind != JsonValueKind.Array)
            return [];
        var resolved = new List<AdminAssetReference>();
        foreach (var child in children.EnumerateArray())
        {
            if (child.ValueKind != JsonValueKind.Object) continue;
            var isElement = child.TryGetProperty("element", out var pin);
            if (!isElement && !child.TryGetProperty("block", out pin)) continue;
            if (pin.ValueKind != JsonValueKind.Object ||
                !pin.TryGetProperty("versionId", out var versionProperty) || versionProperty.ValueKind != JsonValueKind.String ||
                !Guid.TryParse(versionProperty.GetString(), out var versionId) || versionId == Guid.Empty)
                continue;
            var expectedType = isElement ? AdminExperienceAssetTypes.Element : AdminExperienceAssetTypes.Block;
            var version = await store.FindVersionAsync(ownerId, versionId, ct);
            if (version is null) continue;
            var asset = (await store.ListAssetsAsync(ownerId, expectedType, ct)).FirstOrDefault(item => item.Id == version.AssetId);
            if (asset is null) continue;
            if (pin.TryGetProperty("assetId", out var assetProperty) && assetProperty.ValueKind == JsonValueKind.String &&
                Guid.TryParse(assetProperty.GetString(), out var assetId) && assetId != asset.Id)
                continue;
            resolved.Add(new AdminAssetReference(expectedType, asset.AssetKey, version.Id));
        }
        return resolved
            .Distinct()
            .OrderBy(item => item.AssetType, StringComparer.Ordinal)
            .ThenBy(item => item.AssetKey, StringComparer.Ordinal)
            .ThenBy(item => item.VersionId)
            .ToArray();
    }

    internal static IReadOnlyList<AdminAssetReference> ParseReferences(string json)
    {
        try { return JsonSerializer.Deserialize<AdminAssetReference[]>(json, Json) ?? []; }
        catch (JsonException) { return []; }
    }

    internal static IReadOnlyList<string> ParseStrings(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try { return JsonSerializer.Deserialize<string[]>(json, Json) ?? []; }
        catch (JsonException) { return []; }
    }

    private static IReadOnlyList<AdminAssetRef> ParseRefs(string json)
    {
        try { return JsonSerializer.Deserialize<AdminAssetRef[]>(json, Json) ?? []; }
        catch (JsonException) { return []; }
    }

    internal static AdminApplicationPolicyView ToPolicyView(AdminApplicationPolicyRow row) => new(
        row.ApplicationCode,
        row.DefaultTemplateKey is null ? null : new AdminAssetRef(row.DefaultTemplateKey, row.DefaultTemplateVersionId),
        row.DefaultThemeKey is null ? null : new AdminAssetRef(row.DefaultThemeKey, row.DefaultThemeVersionId),
        ParseRefs(row.AllowedTemplatesJson), ParseRefs(row.AllowedThemesJson), ParseRefs(row.AllowedTreatmentsJson),
        row.AllowTenantTemplateSelection, row.AllowTenantThemeSelection, row.AllowTenantThemeCustomization, row.AllowTenantTreatmentCustomization,
        row.AllowUserOverride && AdminRuntimeContract.UserOverrideSupported,
        RowVersionCodec.ToETag(row.Token));

    internal static AdminAssetVersionView ToView(AdminAssetRow asset, AdminAssetVersionRow row) => new(
        asset.AssetType, asset.AssetKey, row.Id, row.SemanticVersion, row.Status, row.Name, row.Description, row.Checksum,
        JsonDocument.Parse(row.Document).RootElement.Clone(), row.RuntimeMin, row.RuntimeMaxMajor, ScopeOf(row), ParseReferences(row.ReferencesJson),
        row.PublishedAtUtc, row.ReplacementVersionId);

    private static object PolicyDto(AdminApplicationPolicyView policy) => new
    {
        applicationCode = policy.ApplicationCode,
        defaultTemplate = policy.DefaultTemplate,
        defaultTheme = policy.DefaultTheme,
        allowedTemplates = policy.AllowedTemplates,
        allowedThemes = policy.AllowedThemes,
        allowedTreatments = policy.AllowedTreatments,
        allowTenantTemplateSelection = policy.AllowTenantTemplateSelection,
        allowTenantThemeSelection = policy.AllowTenantThemeSelection,
        allowTenantThemeCustomization = policy.AllowTenantThemeCustomization,
        allowTenantTreatmentCustomization = policy.AllowTenantTreatmentCustomization,
        allowUserOverride = policy.AllowUserOverride,
        eTag = policy.ETag
    };

    private static object VersionDto(AdminAssetRow asset, AdminAssetVersionRow row, bool includeDocument) => new
    {
        versionId = row.Id,
        assetType = asset.AssetType,
        assetKey = asset.AssetKey,
        version = row.SemanticVersion,
        status = row.Status,
        name = row.Name,
        description = row.Description,
        checksum = row.Checksum,
        schemaVersion = row.SchemaVersion,
        compatibility = new { runtimeMin = row.RuntimeMin, runtimeMaxMajor = row.RuntimeMaxMajor },
        references = ParseReferences(row.ReferencesJson),
        scope = row.ScopeKind is null ? null : new { kind = row.ScopeKind, values = ParseStrings(row.ScopeValuesJson) },
        baseVersionId = row.BaseVersionId,
        validationSummary = row.ValidationSummary,
        createdBy = row.CreatedBy,
        createdAtUtc = row.CreatedAtUtc,
        updatedAtUtc = row.UpdatedAtUtc,
        submittedBy = row.SubmittedBy,
        submittedAtUtc = row.SubmittedAtUtc,
        publishedBy = row.PublishedBy,
        publishedAtUtc = row.PublishedAtUtc,
        deprecatedBy = row.DeprecatedBy,
        deprecatedAtUtc = row.DeprecatedAtUtc,
        retiredBy = row.RetiredBy,
        retiredAtUtc = row.RetiredAtUtc,
        replacementVersionId = row.ReplacementVersionId,
        eTag = RowVersionCodec.ToETag(row.Token),
        document = includeDocument ? JsonDocument.Parse(row.Document).RootElement.Clone() : (JsonElement?)null
    };

    private object? AssetSummary(AdminExperienceActor actor, AdminAssetRow asset, IReadOnlyList<AdminAssetVersionRow> versions)
    {
        var visible = versions.Where(item => AdminExperienceStatuses.IsImmutable(item.Status) || CanSeeDraft(actor, item)).ToArray();
        if (visible.Length == 0) return null;
        var latest = visible.Where(item => item.Status == AdminExperienceStatuses.Published).OrderByDescending(item => new AdminSemVer(item.Major, item.Minor, item.Patch)).FirstOrDefault();
        var draft = visible.FirstOrDefault(item => AdminExperienceStatuses.IsOpen(item.Status));
        return new
        {
            assetType = asset.AssetType,
            assetKey = asset.AssetKey,
            name = asset.Name,
            description = asset.Description,
            versionCount = visible.Length,
            latestPublished = latest is null ? null : VersionDto(asset, latest, includeDocument: false),
            openDraft = draft is null ? null : VersionDto(asset, draft, includeDocument: false),
            updatedAtUtc = asset.UpdatedAtUtc
        };
    }

    private object AssetDetail(AdminExperienceActor actor, AdminAssetRow asset, IReadOnlyList<AdminAssetVersionRow> versions) => new
    {
        assetType = asset.AssetType,
        assetKey = asset.AssetKey,
        name = asset.Name,
        description = asset.Description,
        createdBy = asset.CreatedBy,
        createdAtUtc = asset.CreatedAtUtc,
        versions = versions.Where(item => AdminExperienceStatuses.IsImmutable(item.Status) || CanSeeDraft(actor, item))
            .OrderByDescending(item => new AdminSemVer(item.Major, item.Minor, item.Patch))
            .Select(item => VersionDto(asset, item, includeDocument: false)).ToArray()
    };
}
