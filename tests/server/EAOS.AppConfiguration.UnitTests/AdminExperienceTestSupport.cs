using System.Text.Json;
using EAOS.SaaSManagement.AdminExperience;
using EAOS.SaaSManagement.AppConfiguration;

namespace EAOS.AppConfiguration.UnitTests;

internal static class AdminExperienceFixtures
{
    public const string Owner = "platform";

    public static AdminExperienceActor Actor(string id, params string[] roles)
        => new ConfiguredAdminExperienceAuthorizer(new Dictionary<string, string[]> { [id] = roles }).Resolve(id, Owner)!;

    public static JsonElement Json(string json) => JsonDocument.Parse(json).RootElement.Clone();

    public static JsonElement Template(string layoutId = "classic-sidebar")
    {
        var layout = AdminRuntimeContract.Layout(layoutId)!;
        return Json($"{{\"schemaVersion\":1,\"layoutTemplateId\":\"{layout.Id}\",\"navigation\":\"{layout.Navigation}\",\"sidebar\":{{\"visible\":true,\"defaultCollapsed\":{(layout.SidebarDefaultCollapsed ? "true" : "false")}}},\"rightPanel\":{{\"visible\":{(layout.RightPanelVisible ? "true" : "false")}}}}}");
    }

    public static JsonElement Treatment(string presetId = "enterprise-minimal", string surfaceKind = "solid", int blur = 0)
    {
        var treatment = "{\"schemaVersion\":1,\"id\":\"t\",\"presetId\":\"" + presetId + "\",\"surface\":{\"kind\":\"" + surfaceKind + "\",\"backdropBlurPx\":" + blur + ",\"elevation\":1,\"gradient\":null,\"overlay\":null},\"border\":{\"style\":\"solid\",\"sides\":null},\"shadow\":{\"layers\":[],\"glow\":null,\"neumorphic\":null},\"decoration\":{\"noise\":false,\"shape\":\"none\"},\"interaction\":{\"hoverPreset\":\"none\",\"hover\":null,\"focus\":null,\"active\":null,\"selected\":null}}";
        var slot = "{\"name\":\"Slot\",\"presetId\":\"" + presetId + "\",\"treatment\":" + treatment + ",\"overrides\":{}}";
        return Json("{\"schemaVersion\":1,\"context\":\"admin\",\"customPresets\":[],\"clipboard\":null,\"elements\":[],\"admin\":{\"mode\":\"light\",\"activeSlot\":\"a\",\"slots\":{\"a\":" + slot + ",\"b\":" + slot + "}}}");
    }

    private static readonly string[] SemanticKeys =
    [
        "primary", "primaryForeground", "secondary", "secondaryForeground", "accent", "accentForeground", "surface", "surfaceForeground", "background", "foreground",
        "successBackground", "successForeground", "successBorder", "warningBackground", "warningForeground", "warningBorder", "errorBackground", "errorForeground", "errorBorder",
        "infoBackground", "infoForeground", "infoBorder", "mutedBackground", "mutedForeground", "border", "subtleBorder", "ring", "disabledForeground", "placeholderForeground",
        "overlay", "selectionBackground", "selectionForeground"
    ];

    private static readonly string[] RoleIds =
    [
        "application-name-text", "page-header-text", "page-description-text", "section-header-text", "section-description-text", "panel-title-text", "primary-content-text",
        "secondary-content-text", "card-title-text", "card-description-text", "navigation-text", "navigation-group-text", "breadcrumb-text", "tab-text", "button-text",
        "form-label-text", "input-text", "placeholder-text", "helper-text", "table-header-text", "table-cell-text", "badge-text", "caption-text", "footer-status-text", "tooltip-text"
    ];

    /// <summary>A valid Theme document. <paramref name="primaryForeground"/> is the Foreground used for readability checks of color overrides.</summary>
    public static JsonElement Theme(double scale = 1, string primaryForeground = "#ffffff", string roleExtra = "", double? darkScale = null, string fontFamily = "")
    {
        string Semantic() => string.Join(',', SemanticKeys.Select(key => $"\"{key}\":{{\"source\":\"hex\",\"value\":\"{(key == "primaryForeground" || key == "accentForeground" ? primaryForeground : "#112233")}\"}}"));
        var roles = string.Join(',', RoleIds.Select((role, index) => $"\"{role}\":{{\"size\":\"md\"{(index == 0 ? roleExtra : "")}{(index == 1 && fontFamily.Length > 0 ? $",\"fontFamily\":\"{fontFamily}\"" : "")}}}"));
        var shades = string.Join(',', new[] { "50", "100", "200", "300", "400", "500", "600", "700", "800", "900" }.Select(shade => $"\"{shade}\":\"#112233\""));
        var palettes = string.Join(',', new[] { "primary", "secondary", "accent", "neutral", "custom" }.Select(palette => $"\"{palette}\":{{\"displayName\":\"{palette}\",\"shades\":{{{shades}}}}}"));
        string Appearance(double typographyScale) => "{\"palettes\":{" + palettes + "},\"white\":\"#ffffff\",\"black\":\"#000000\",\"semantic\":{" + Semantic() + "},\"roles\":{" + roles + "},\"typographyScale\":" + typographyScale.ToString(System.Globalization.CultureInfo.InvariantCulture) + ",\"components\":{\"radiusScale\":{\"none\":\"0px\",\"xs\":\"2px\",\"sm\":\"4px\",\"md\":\"6px\",\"lg\":\"12px\",\"xl\":\"16px\",\"full\":\"9999px\"}},\"layout\":{\"topBarHeight\":\"48px\",\"sidebarWidth\":\"248px\",\"density\":\"comfortable\",\"elevation\":\"soft\",\"motion\":\"snappy\"},\"visualTreatment\":{\"schemaVersion\":1,\"presetId\":\"enterprise-minimal\"}}";
        return Json("{\"schemaVersion\":1,\"themeId\":\"harbor\",\"themeName\":\"harbor\",\"description\":\"\",\"themeVersion\":1,\"ownerType\":\"eaos\",\"ownerId\":\"platform\",\"applicability\":\"admin\",\"designMode\":\"light\",\"runtimeAppearance\":\"system\",\"appearances\":{\"light\":" + Appearance(scale) + ",\"dark\":" + Appearance(darkScale ?? scale) + "}}");
    }

    public static byte[] Token(AdminExperienceResult result)
    {
        Assert.NotNull(result.ETag);
        Assert.True(RowVersionCodec.TryParse(result.ETag, out var token), "ETag is a row version.");
        return token;
    }

    public static Guid VersionId(AdminExperienceResult result) => result.Body!.Value.GetProperty("versionId").GetGuid();
}

/// <summary>A catalogue with every role wired up, backed by the in-memory store.</summary>
internal sealed class AdminExperienceHarness
{
    public MemoryAdminExperienceStore Store { get; } = new();
    public AdminExperienceCatalogueService Service { get; }
    public AdminExperienceActor Author { get; } = AdminExperienceFixtures.Actor("author", AdminExperienceRoles.Author);
    public AdminExperienceActor Reviewer { get; } = AdminExperienceFixtures.Actor("reviewer", AdminExperienceRoles.Reviewer);
    public AdminExperienceActor Publisher { get; } = AdminExperienceFixtures.Actor("publisher", AdminExperienceRoles.Publisher);
    public AdminExperienceActor Administrator { get; } = AdminExperienceFixtures.Actor("administrator", AdminExperienceRoles.Administrator);
    public AdminExperienceActor Auditor { get; } = AdminExperienceFixtures.Actor("auditor", AdminExperienceRoles.Auditor);
    public AdminExperienceActor Consumer { get; } = AdminExperienceFixtures.Actor("consumer", AdminExperienceRoles.Consumer);
    public AdminExperienceActor Nobody { get; } = AdminExperienceFixtures.Actor("nobody");

    public AdminExperienceHarness(AdminExperienceOptions? options = null) => Service = new AdminExperienceCatalogueService(Store, TimeProvider.System, options);

    public async Task<AdminExperienceResult> CreateAsync(string type, string key, JsonElement document, AdminExperienceActor? actor = null, IReadOnlyList<AdminAssetReference>? references = null)
        => await Service.CreateAssetAsync(actor ?? Author, new CreateAssetRequest(type, key, $"{key} name", $"{key} description", document, null, references), CancellationToken.None);

    /// <summary>Creates, submits, validates, and publishes one asset. Returns the published version id.</summary>
    public async Task<Guid> PublishNewAsync(string type, string key, JsonElement document, string scopeKind = AdminExperienceScopeKinds.Platform, string[]? scopeValues = null, IReadOnlyList<AdminAssetReference>? references = null)
    {
        var created = await CreateAsync(type, key, document, references: references);
        Assert.True(created.Ok, created.Detail + string.Join(';', created.Errors.Select(item => item.Message)));
        return await AdvanceAsync(type, key, created, scopeKind, scopeValues);
    }

    public async Task<Guid> AdvanceAsync(string type, string key, AdminExperienceResult draft, string scopeKind = AdminExperienceScopeKinds.Platform, string[]? scopeValues = null)
    {
        var id = AdminExperienceFixtures.VersionId(draft);
        var submitted = await Service.SubmitAsync(Author, type, key, id, AdminExperienceFixtures.Token(draft), CancellationToken.None);
        Assert.True(submitted.Ok, submitted.Detail);
        var validated = await Service.ValidateAsync(Reviewer, type, key, id, AdminExperienceFixtures.Token(submitted), CancellationToken.None);
        Assert.True(validated.Ok && validated.Body!.Value.GetProperty("ok").GetBoolean(), validated.Body?.GetRawText());
        var published = await Service.PublishAsync(Publisher, type, key, id, AdminExperienceFixtures.Token(validated), new PublishRequest(scopeKind, scopeValues), CancellationToken.None);
        Assert.True(published.Ok, published.Detail + string.Join(';', published.Errors.Select(item => item.Message)));
        return id;
    }

    public async Task<AdminExperienceResult> NewVersionAsync(string type, string key, string bump = "minor")
        => await Service.CreateVersionAsync(Author, type, key, new CreateVersionRequest(bump, null), CancellationToken.None);

    public async Task<AdminExperienceResult> SetPolicyAsync(string application, PolicyRequest request, byte[]? token = null, AdminExperienceActor? actor = null)
        => await Service.PutPolicyAsync(actor ?? Administrator, application, token, request, CancellationToken.None);

    public async Task<AdminExperienceResult> ReloadPolicyAsync(string application)
        => await Service.GetPolicyAsync(Administrator, application, CancellationToken.None);
}
