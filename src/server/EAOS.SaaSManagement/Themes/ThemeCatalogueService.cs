using System.Text.Json;
using EAOS.SaaSManagement.AppConfiguration;

namespace EAOS.SaaSManagement.Themes;

public sealed class ThemeCatalogueService
{
    private readonly IThemeCatalogueStore _store;
    private readonly IPlatformExecutionContextAccessor _identity;
    private readonly TimeProvider _time;

    public ThemeCatalogueService(IThemeCatalogueStore store, IPlatformExecutionContextAccessor identity, TimeProvider? time = null)
    {
        _store = store;
        _identity = identity;
        _time = time ?? TimeProvider.System;
    }

    public Task<ThemeCatalogueResult> ListAsync(CancellationToken cancellationToken) => WithOwner(async owner =>
    {
        var read = await _store.ReadAsync(owner.PlatformOwnerId, cancellationToken);
        return Ok(CatalogueJson(read, owner.PlatformOwnerId));
    });

    public Task<ThemeCatalogueResult> GetAsync(string themeKey, CancellationToken cancellationToken) => WithOwner(async owner =>
    {
        var read = await _store.ReadAsync(owner.PlatformOwnerId, cancellationToken);
        var theme = Find(read, themeKey);
        if (theme is null) return NotFound();
        return Ok(ThemeJson(read, theme));
    });

    public Task<ThemeCatalogueResult> CreateAsync(JsonElement body, CancellationToken cancellationToken) => Mutate(body, (read, owner, definition, now) =>
    {
        if (ThemePayload.DeclaresTenant(body)) return FeatureDisabled();
        var key = ThemePayload.ThemeKey(definition);
        if (key is null || Find(read, key) is not null) return Validation("themeId", "IDENTITY", "Theme identity is missing or already exists.");
        var stamped = Stamp(definition, key, owner.PlatformOwnerId, 1, "draft");
        var validation = ThemeDefinitionValidator.Validate(stamped, true);
        if (!validation.Ok) return InvalidTheme(validation);
        var theme = NewTheme(read, key, stamped, owner, now);
        var version = NewVersion(theme, 1, stamped, owner.ActorId, now);
        theme.CurrentDraftVersionId = version.Id;
        read.Themes.Add(theme);
        read.Versions.Add(version);
        return Saved(read, Audit(owner, "theme.created", key, 1, "Draft theme created.", now), theme.Token);
    });

    public Task<ThemeCatalogueResult> UpdateDraftAsync(string themeKey, JsonElement body, string? ifMatch, CancellationToken cancellationToken) => Mutate(body, (read, owner, definition, now) =>
    {
        if (!RowVersionCodec.TryParse(ifMatch, out var token)) return string.IsNullOrWhiteSpace(ifMatch) ? PreconditionRequired() : InvalidPrecondition();
        if (ThemePayload.DeclaresTenant(body)) return FeatureDisabled();
        var theme = Find(read, themeKey);
        if (theme is null) return NotFound();
        if (theme.Lifecycle == "Archived") return Transition("An archived theme cannot be edited.");
        var draft = CurrentDraft(read, theme);
        if (draft is null)
        {
            var published = Published(read, theme);
            if (published is null) return Transition("This theme has no editable draft.");
            if (!token.SequenceEqual(published.Token)) return Stale();
            var createdNumber = NextNumber(read, theme);
            draft = NewVersion(theme, createdNumber, Stamp(definition, theme.ThemeKey, owner.PlatformOwnerId, createdNumber, "draft"), owner.ActorId, now);
            read.Versions.Add(draft);
            theme.CurrentDraftVersionId = draft.Id;
        }
        else if (!token.SequenceEqual(draft.Token))
        {
            return Stale();
        }
        var number = draft.VersionNumber;
        var stamped = Stamp(definition, theme.ThemeKey, owner.PlatformOwnerId, number, "draft");
        var validation = ThemeDefinitionValidator.Validate(stamped, theme.Applicability == "admin");
        if (!validation.Ok) return InvalidTheme(validation);
        draft.Payload = stamped;
        draft.Status = "Draft";
        draft.ValidationSummary = null;
        draft.ValidationPayloadHash = null;
        theme.Name = ThemePayload.Name(stamped) ?? theme.Name;
        theme.Description = ThemePayload.Description(stamped);
        theme.UpdatedAtUtc = now;
        theme.UpdatedBy = owner.ActorId;
        return Saved(read, Audit(owner, "draft.updated", theme.ThemeKey, number, "Draft version updated.", now), draft.Token);
    });

    public Task<ThemeCatalogueResult> CloneAsync(string themeKey, CancellationToken cancellationToken) => Mutate(null, (read, owner, _, now) =>
    {
        var source = Find(read, themeKey);
        var version = source is null ? null : CurrentDraft(read, source) ?? Published(read, source);
        if (source is null || version is null) return NotFound();
        var key = CopyKey(read, source.ThemeKey);
        var stamped = Stamp(version.Payload, key, owner.PlatformOwnerId, 1, "draft");
        var theme = NewTheme(read, key, stamped, owner, now);
        var copy = NewVersion(theme, 1, stamped, owner.ActorId, now);
        theme.CurrentDraftVersionId = copy.Id;
        read.Themes.Add(theme);
        read.Versions.Add(copy);
        return Saved(read, Audit(owner, "theme.cloned", key, 1, $"Cloned from {source.ThemeKey}.", now), theme.Token);
    });

    public Task<ThemeCatalogueResult> DeleteDraftAsync(string themeKey, JsonElement body, CancellationToken cancellationToken) => Mutate(body, (read, owner, _, now) =>
    {
        if (!body.TryGetProperty("confirm", out var confirm) || confirm.ValueKind != JsonValueKind.True)
            return Validation("confirm", "CONFIRMATION_REQUIRED", "Draft deletion requires confirm: true.");
        var theme = Find(read, themeKey);
        if (theme is null) return NotFound();
        if (read.Versions.Any(version => version.ThemeDefinitionId == theme.Id && version.Status is "Published" or "Archived"))
            return DeleteBlocked("A published or archived version cannot be deleted.");
        if (read.Assignment?.ThemeDefinitionId == theme.Id)
            return DeleteBlocked("A theme selected for the Admin runtime cannot be deleted.");
        read.Versions.RemoveAll(version => version.ThemeDefinitionId == theme.Id);
        read.Themes.Remove(theme);
        return Saved(read, Audit(owner, "draft.deleted", theme.ThemeKey, null, "Draft theme deleted.", now), null);
    });

    public Task<ThemeCatalogueResult> ValidateAsync(string themeKey, string? ifMatch, CancellationToken cancellationToken) => Mutate(null, (read, owner, _, now) =>
    {
        if (!RowVersionCodec.TryParse(ifMatch, out var token)) return string.IsNullOrWhiteSpace(ifMatch) ? PreconditionRequired() : InvalidPrecondition();
        var theme = Find(read, themeKey);
        var draft = theme is null ? null : CurrentDraft(read, theme);
        if (theme is null || draft is null) return NotFound();
        if (!token.SequenceEqual(draft.Token)) return Stale();
        var validation = ThemeDefinitionValidator.Validate(draft.Payload, theme.Applicability == "admin");
        draft.ValidationSummary = validation.ToJson();
        draft.ValidationPayloadHash = validation.Ok ? ThemeDefinitionValidator.Hash(draft.Payload) : null;
        draft.Status = validation.Ok ? "Validated" : "Draft";
        theme.UpdatedAtUtc = now;
        theme.UpdatedBy = owner.ActorId;
        var saved = Saved(read, Audit(owner, "validation.completed", theme.ThemeKey, draft.VersionNumber, validation.Ok ? "Validation passed." : "Validation failed.", now), draft.Token);
        if (validation.Ok) return saved;
        return new Mutation(null, saved.Audit, catalogue =>
        {
            var ok = saved.Complete!(catalogue);
            return new ThemeCatalogueResult
            {
                Status = StatusCodes.Status422UnprocessableEntity,
                Code = "THEME_VALIDATION_FAILED",
                Title = "Theme validation failed",
                Detail = "The draft has blocking validation issues and was not published.",
                Body = ok.Body,
                ETag = ok.ETag
            };
        });
    });

    public Task<ThemeCatalogueResult> PublishAsync(string themeKey, string? ifMatch, CancellationToken cancellationToken) => Mutate(null, (read, owner, _, now) =>
    {
        if (!RowVersionCodec.TryParse(ifMatch, out var token)) return string.IsNullOrWhiteSpace(ifMatch) ? PreconditionRequired() : InvalidPrecondition();
        var theme = Find(read, themeKey);
        var draft = theme is null ? null : CurrentDraft(read, theme);
        if (theme is null || draft is null) return NotFound();
        if (theme.Lifecycle == "Archived") return Transition("An archived theme cannot be published.");
        if (!token.SequenceEqual(draft.Token)) return Stale();
        if (draft.Status != "Validated" || draft.ValidationPayloadHash != ThemeDefinitionValidator.Hash(draft.Payload))
            return Transition("Publish the draft that was just validated. Validation does not survive a later edit.");
        draft.Payload = Stamp(draft.Payload, theme.ThemeKey, owner.PlatformOwnerId, draft.VersionNumber, "published");
        draft.Status = "Published";
        draft.PublishedAtUtc = now;
        draft.PublishedBy = owner.ActorId;
        theme.PublishedVersionId = draft.Id;
        theme.CurrentDraftVersionId = null;
        theme.Lifecycle = "Published";
        theme.Name = ThemePayload.Name(draft.Payload) ?? theme.Name;
        theme.UpdatedAtUtc = now;
        theme.UpdatedBy = owner.ActorId;
        return Saved(read, Audit(owner, "theme.published", theme.ThemeKey, draft.VersionNumber, "Published version is immutable.", now), draft.Token);
    });

    public Task<ThemeCatalogueResult> ArchiveAsync(string themeKey, CancellationToken cancellationToken) => Mutate(null, (read, owner, _, now) =>
    {
        var theme = Find(read, themeKey);
        if (theme is null) return NotFound();
        if (theme.Lifecycle == "Archived") return Transition("The theme is already archived.");
        if (theme.Lifecycle != "Published") return Transition("Only a published theme can be archived.");
        theme.Lifecycle = "Archived";
        theme.UpdatedAtUtc = now;
        theme.UpdatedBy = owner.ActorId;
        if (read.Assignment?.ThemeDefinitionId == theme.Id)
            read.Assignment = FallbackAssignment(read, owner, now);
        return Saved(read, Audit(owner, "theme.archived", theme.ThemeKey, null, "Archived themes cannot be newly selected. Published history remains readable.", now), theme.Token);
    });

    public Task<ThemeCatalogueResult> ReactivateAsync(string themeKey, CancellationToken cancellationToken) => Mutate(null, (read, owner, _, now) =>
    {
        var theme = Find(read, themeKey);
        if (theme is null) return NotFound();
        if (theme.Lifecycle != "Archived") return Transition("Only an archived theme can be reactivated.");
        var published = Published(read, theme);
        if (published is null || published.Status != "Published")
            return Transition("Reactivation requires the existing published version. Published history is not rewritten.");
        theme.Lifecycle = "Published";
        theme.UpdatedAtUtc = now;
        theme.UpdatedBy = owner.ActorId;
        return Saved(read, Audit(owner, "theme.reactivated", theme.ThemeKey, published.VersionNumber, "Reactivated for selection. The published payload was not modified.", now), theme.Token);
    });

    public Task<ThemeCatalogueResult> GetAuditsAsync(CancellationToken cancellationToken) => WithOwner(async owner =>
    {
        var audits = await _store.ReadAuditsAsync(owner.PlatformOwnerId, cancellationToken);
        var items = audits.Select(audit => new
        {
            occurredAtUtc = audit.OccurredAtUtc,
            actorId = audit.ActorId,
            action = audit.Action,
            themeKey = audit.ThemeKey,
            versionNumber = audit.VersionNumber,
            detail = audit.Detail
        });
        return Ok(JsonSerializer.SerializeToElement(new { kind = "admin-theme-audit", items }));
    });

    public Task<ThemeCatalogueResult> GetAssignmentAsync(CancellationToken cancellationToken) => WithOwner(async owner =>
    {
        var read = await _store.ReadAsync(owner.PlatformOwnerId, cancellationToken);
        return Ok(AssignmentJson(read));
    });

    public Task<ThemeCatalogueResult> SetAssignmentAsync(JsonElement body, CancellationToken cancellationToken) => Mutate(body, (read, owner, _, now) =>
    {
        var themeKey = body.TryGetProperty("themeKey", out var key) && key.ValueKind == JsonValueKind.String ? key.GetString() : null;
        var theme = themeKey is null ? null : Find(read, themeKey);
        var published = theme is null ? null : Published(read, theme);
        if (theme is null || published is null || published.Status != "Published" || theme.Lifecycle != "Published" || theme.Applicability != "admin")
            return new ThemeCatalogueResult { Status = StatusCodes.Status409Conflict, Code = "THEME_NOT_SELECTABLE", Title = "Theme cannot be selected", Detail = "Select a published Admin theme. Drafts and archived themes are not eligible." };
        read.Assignment = new AssignmentRow
        {
            OwnerId = owner.PlatformOwnerId,
            ThemeDefinitionId = theme.Id,
            ThemeVersionId = published.Id,
            UpdatedAtUtc = now,
            UpdatedBy = owner.ActorId
        };
        return Saved(read, Audit(owner, "theme.selected", theme.ThemeKey, published.VersionNumber, "Runtime assignment updated.", now), null);
    });

    private async Task<ThemeCatalogueResult> WithOwner(Func<PlatformExecutionContext, Task<ThemeCatalogueResult>> action)
    {
        if (!_store.DatabaseConfigured)
            return Unavailable();
        var owner = _identity.Current;
        if (owner is null) return Unauthenticated();
        return await action(owner);
    }

    private Task<ThemeCatalogueResult> Mutate(JsonElement? body, Func<ThemeCatalogueRead, PlatformExecutionContext, string, DateTimeOffset, Mutation> change)
        => WithOwner(async owner =>
        {
            if (body is JsonElement document && document.ValueKind != JsonValueKind.Object)
                return new ThemeCatalogueResult { Status = StatusCodes.Status400BadRequest, Code = "INVALID_JSON", Title = "Invalid JSON", Detail = "Request body must be a JSON object." };
            var definition = body is JsonElement documentBody && documentBody.TryGetProperty("definition", out var nested) && nested.ValueKind == JsonValueKind.Object
                ? nested.GetRawText()
                : body?.GetRawText() ?? "{}";
            var before = await _store.ReadAsync(owner.PlatformOwnerId, CancellationToken.None);
            var after = Clone(before);
            var mutation = change(after, owner, definition, _time.GetUtcNow());
            if (mutation.Result is not null) return mutation.Result;
            var saved = await _store.TryWriteAsync(owner.PlatformOwnerId, before, after, mutation.Audit!, CancellationToken.None);
            if (saved is null) return Stale();
            return mutation.Complete!(saved);
        });

    private static Mutation Saved(ThemeCatalogueRead after, ThemeAuditRow audit, byte[]? etag)
        => new(null, audit, saved =>
        {
            var body = CatalogueJson(saved, audit.OwnerId);
            return new ThemeCatalogueResult
            {
                Status = StatusCodes.Status200OK,
                Code = "OK",
                Title = "OK",
                Detail = audit.Detail,
                Body = body,
                ETag = etag is null ? null : RowVersionCodec.ToETag(ResolveToken(saved, audit) ?? etag),
                Created = audit.Action is "theme.created" or "theme.cloned"
            };
        });

    private static byte[]? ResolveToken(ThemeCatalogueRead saved, ThemeAuditRow audit)
    {
        var theme = saved.Themes.FirstOrDefault(item => item.ThemeKey == audit.ThemeKey);
        if (theme is null) return null;
        var version = audit.VersionNumber is int number
            ? saved.Versions.FirstOrDefault(item => item.ThemeDefinitionId == theme.Id && item.VersionNumber == number)
            : null;
        return version?.Token ?? theme.Token;
    }

    private static ThemeCatalogueResult Ok(JsonElement body) => new()
    {
        Status = StatusCodes.Status200OK,
        Code = "OK",
        Title = "OK",
        Detail = "OK",
        Body = body
    };

    private static ThemeRow? Find(ThemeCatalogueRead read, string themeKey)
        => read.Themes.FirstOrDefault(theme => theme.ThemeKey.Equals(themeKey, StringComparison.Ordinal));

    private static VersionRow? CurrentDraft(ThemeCatalogueRead read, ThemeRow theme)
        => theme.CurrentDraftVersionId is Guid id ? read.Versions.FirstOrDefault(version => version.Id == id && version.Status is "Draft" or "Validated") : null;

    private static VersionRow? Published(ThemeCatalogueRead read, ThemeRow theme)
        => theme.PublishedVersionId is Guid id ? read.Versions.FirstOrDefault(version => version.Id == id) : null;

    private static int NextNumber(ThemeCatalogueRead read, ThemeRow theme)
        => read.Versions.Where(version => version.ThemeDefinitionId == theme.Id).Select(version => version.VersionNumber).DefaultIfEmpty(0).Max() + 1;

    private static ThemeRow NewTheme(ThemeCatalogueRead read, string key, string payload, PlatformExecutionContext owner, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        ThemeKey = key,
        Name = ThemePayload.Name(payload) ?? key,
        Description = ThemePayload.Description(payload),
        OwnerType = ThemeCatalogueRules.OwnerType,
        OwnerId = owner.PlatformOwnerId,
        PublishingScope = ThemeCatalogueRules.PublishingScope,
        Applicability = ThemePayload.Applicability(payload),
        Lifecycle = "Draft",
        CreatedAtUtc = now,
        CreatedBy = owner.ActorId,
        UpdatedAtUtc = now,
        UpdatedBy = owner.ActorId
    };

    private static VersionRow NewVersion(ThemeRow theme, int number, string payload, string actor, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        ThemeDefinitionId = theme.Id,
        VersionNumber = number,
        Payload = payload,
        Status = "Draft",
        CreatedAtUtc = now,
        CreatedBy = actor
    };

    private static string Stamp(string payload, string key, string ownerId, int version, string status)
        => ThemePayload.Stamp(payload, key, ownerId, version, status);

    private static string CopyKey(ThemeCatalogueRead read, string source)
    {
        var candidate = source.Length > 58 ? source[..58] : source;
        var key = candidate + "-copy";
        var suffix = 2;
        while (Find(read, key) is not null)
        {
            key = candidate + "-copy-" + suffix.ToString(System.Globalization.CultureInfo.InvariantCulture);
            suffix++;
        }
        return key;
    }

    private static AssignmentRow? FallbackAssignment(ThemeCatalogueRead read, PlatformExecutionContext owner, DateTimeOffset now)
    {
        var fallback = read.Themes.FirstOrDefault(theme => theme.ThemeKey == ThemeCatalogueRules.DefaultThemeKey && theme.Lifecycle == "Published" && theme.Applicability == "admin")
            ?? read.Themes.FirstOrDefault(theme => theme.Lifecycle == "Published" && theme.Applicability == "admin");
        var version = fallback is null ? null : Published(read, fallback);
        if (fallback is null || version is null || version.Status != "Published") return null;
        return new AssignmentRow
        {
            OwnerId = owner.PlatformOwnerId,
            ThemeDefinitionId = fallback.Id,
            ThemeVersionId = version.Id,
            UpdatedAtUtc = now,
            UpdatedBy = owner.ActorId
        };
    }

    private static ThemeAuditRow Audit(PlatformExecutionContext owner, string action, string themeKey, int? version, string detail, DateTimeOffset now) => new()
    {
        OccurredAtUtc = now,
        ActorId = owner.ActorId,
        OwnerId = owner.PlatformOwnerId,
        Action = action,
        ThemeKey = themeKey,
        VersionNumber = version,
        Detail = detail
    };

    private static ThemeCatalogueRead Clone(ThemeCatalogueRead source) => new()
    {
        Themes = source.Themes.Select(theme => new ThemeRow
        {
            Id = theme.Id,
            ThemeKey = theme.ThemeKey,
            Name = theme.Name,
            Description = theme.Description,
            OwnerType = theme.OwnerType,
            OwnerId = theme.OwnerId,
            PublishingScope = theme.PublishingScope,
            Applicability = theme.Applicability,
            Lifecycle = theme.Lifecycle,
            CurrentDraftVersionId = theme.CurrentDraftVersionId,
            PublishedVersionId = theme.PublishedVersionId,
            Token = theme.Token.ToArray(),
            CreatedAtUtc = theme.CreatedAtUtc,
            CreatedBy = theme.CreatedBy,
            UpdatedAtUtc = theme.UpdatedAtUtc,
            UpdatedBy = theme.UpdatedBy
        }).ToList(),
        Versions = source.Versions.Select(version => new VersionRow
        {
            Id = version.Id,
            ThemeDefinitionId = version.ThemeDefinitionId,
            VersionNumber = version.VersionNumber,
            SchemaVersion = version.SchemaVersion,
            ProfileVersion = version.ProfileVersion,
            Payload = version.Payload,
            Status = version.Status,
            ValidationSummary = version.ValidationSummary,
            ValidationPayloadHash = version.ValidationPayloadHash,
            Token = version.Token.ToArray(),
            CreatedAtUtc = version.CreatedAtUtc,
            CreatedBy = version.CreatedBy,
            PublishedAtUtc = version.PublishedAtUtc,
            PublishedBy = version.PublishedBy
        }).ToList(),
        Assignment = source.Assignment is null ? null : new AssignmentRow
        {
            OwnerId = source.Assignment.OwnerId,
            ThemeDefinitionId = source.Assignment.ThemeDefinitionId,
            ThemeVersionId = source.Assignment.ThemeVersionId,
            Token = source.Assignment.Token.ToArray(),
            UpdatedAtUtc = source.Assignment.UpdatedAtUtc,
            UpdatedBy = source.Assignment.UpdatedBy
        }
    };

    private static JsonElement CatalogueJson(ThemeCatalogueRead read, string ownerId)
    {
        var items = read.Themes.Where(theme => theme.OwnerId == ownerId).OrderBy(theme => theme.ThemeKey, StringComparer.Ordinal).Select(theme => ThemeObject(read, theme)).ToArray();
        return JsonSerializer.SerializeToElement(new
        {
            kind = ThemeCatalogueRules.Kind,
            tenantThemesEnabled = false,
            items,
            assignment = AssignmentObject(read)
        });
    }

    private static JsonElement ThemeJson(ThemeCatalogueRead read, ThemeRow theme)
        => JsonSerializer.SerializeToElement(ThemeObject(read, theme));

    private static object ThemeObject(ThemeCatalogueRead read, ThemeRow theme)
    {
        var versions = read.Versions.Where(version => version.ThemeDefinitionId == theme.Id).OrderBy(version => version.VersionNumber).Select(VersionObject).ToArray();
        return new
        {
            themeKey = theme.ThemeKey,
            name = theme.Name,
            description = theme.Description,
            ownerType = ThemeCatalogueRules.OwnerType,
            publishingScope = ThemeCatalogueRules.PublishingScope,
            applicability = theme.Applicability,
            lifecycle = theme.Lifecycle,
            eTag = RowVersionCodec.ToETag(theme.Token.Length == 8 ? theme.Token : new byte[8]),
            versions
        };
    }

    private static object VersionObject(VersionRow version) => new
    {
        versionNumber = version.VersionNumber,
        status = version.Status,
        editable = version.Status is "Draft" or "Validated",
        eTag = RowVersionCodec.ToETag(version.Token.Length == 8 ? version.Token : new byte[8]),
        definition = JsonDocument.Parse(version.Payload).RootElement,
        validation = version.ValidationSummary is null ? (JsonElement?)null : JsonDocument.Parse(version.ValidationSummary).RootElement,
        createdAtUtc = version.CreatedAtUtc,
        publishedAtUtc = version.PublishedAtUtc
    };

    private static JsonElement AssignmentJson(ThemeCatalogueRead read) => JsonSerializer.SerializeToElement(new { kind = ThemeCatalogueRules.Kind, assignment = AssignmentObject(read) });

    private static object? AssignmentObject(ThemeCatalogueRead read)
    {
        if (read.Assignment is null) return null;
        var theme = read.Themes.FirstOrDefault(item => item.Id == read.Assignment.ThemeDefinitionId);
        var version = read.Versions.FirstOrDefault(item => item.Id == read.Assignment.ThemeVersionId);
        if (theme is null || version is null || version.Status != "Published" || theme.Lifecycle != "Published") return null;
        return new { themeKey = theme.ThemeKey, versionNumber = version.VersionNumber, definition = JsonDocument.Parse(version.Payload).RootElement };
    }

    private static ThemeCatalogueResult NotFound() => new() { Status = StatusCodes.Status404NotFound, Code = "THEME_NOT_FOUND", Title = "Theme not found", Detail = "The theme does not exist in the trusted platform owner boundary." };
    private static ThemeCatalogueResult Unauthenticated() => new() { Status = StatusCodes.Status401Unauthorized, Code = "AUTHENTICATION_REQUIRED", Title = "Authentication required", Detail = "A trusted platform administrator identity is not established." };
    private static ThemeCatalogueResult Unavailable() => new() { Status = StatusCodes.Status503ServiceUnavailable, Code = "THEME_CATALOGUE_UNAVAILABLE", Title = "Theme catalogue unavailable", Detail = "The theme catalogue database is not configured." };
    private static ThemeCatalogueResult FeatureDisabled() => new() { Status = StatusCodes.Status501NotImplemented, Code = "FEATURE_NOT_ENABLED", Title = "Feature not enabled", Detail = "Tenant-owned themes are not enabled. No trusted tenant context is available." };
    private static ThemeCatalogueResult Stale() => new() { Status = StatusCodes.Status412PreconditionFailed, Code = "STALE_ROW_VERSION", Title = "Precondition failed", Detail = "The theme changed. Reload it and retry with the current ETag." };
    private static ThemeCatalogueResult PreconditionRequired() => new() { Status = StatusCodes.Status428PreconditionRequired, Code = "PRECONDITION_REQUIRED", Title = "Precondition required", Detail = "If-Match is required for this operation." };
    private static ThemeCatalogueResult InvalidPrecondition() => new() { Status = StatusCodes.Status400BadRequest, Code = "INVALID_PRECONDITION", Title = "Invalid precondition", Detail = "If-Match must be a quoted rowversion ETag." };
    private static ThemeCatalogueResult Transition(string detail) => new() { Status = StatusCodes.Status409Conflict, Code = "INVALID_LIFECYCLE", Title = "Invalid lifecycle transition", Detail = detail };
    private static ThemeCatalogueResult DeleteBlocked(string detail) => new() { Status = StatusCodes.Status409Conflict, Code = "DELETE_BLOCKED", Title = "Draft cannot be deleted", Detail = detail };
    private static ThemeCatalogueResult Validation(string field, string code, string message) => new()
    {
        Status = StatusCodes.Status400BadRequest,
        Code = "REQUEST_VALIDATION_FAILED",
        Title = "Request validation failed",
        Detail = "One or more fields are invalid.",
        Errors = [new ThemeFieldError(field, code, message)]
    };
    private static ThemeCatalogueResult InvalidTheme(ThemeValidationResult validation) => new()
    {
        Status = StatusCodes.Status422UnprocessableEntity,
        Code = "THEME_VALIDATION_FAILED",
        Title = "Theme validation failed",
        Detail = "The theme definition has blocking validation issues.",
        Errors = validation.Issues.Where(issue => issue.Severity == "error").Select(issue => new ThemeFieldError(issue.Path, issue.Code, issue.Message)).ToArray()
    };

    private sealed record Mutation(ThemeCatalogueResult? Result, ThemeAuditRow? Audit, Func<ThemeCatalogueRead, ThemeCatalogueResult>? Complete)
    {
        public static implicit operator Mutation(ThemeCatalogueResult result) => new(result, null, null);
    }
}

file static class StatusCodes
{
    public const int Status200OK = 200;
    public const int Status400BadRequest = 400;
    public const int Status401Unauthorized = 401;
    public const int Status404NotFound = 404;
    public const int Status409Conflict = 409;
    public const int Status412PreconditionFailed = 412;
    public const int Status422UnprocessableEntity = 422;
    public const int Status428PreconditionRequired = 428;
    public const int Status501NotImplemented = 501;
    public const int Status503ServiceUnavailable = 503;
}
