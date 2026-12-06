using System.Text.Json;
using EAOS.SaaSManagement.AppConfiguration;
using EAOS.SaaSManagement.Themes;

namespace EAOS.AppConfiguration.UnitTests;

public sealed class ThemeCatalogueServiceTests
{
    [Fact]
    public async Task Lifecycle_keeps_published_versions_immutable()
    {
        var store = new MemoryThemeCatalogueStore();
        var service = Service(store, "platform");
        var created = await service.CreateAsync(Body("eaos-admin-default", "EAOS Admin Default"), CancellationToken.None);
        Assert.Equal(200, created.Status);
        var draft = Etag(created, "eaos-admin-default", 1);
        var validated = await service.ValidateAsync("eaos-admin-default", draft, CancellationToken.None);
        Assert.Equal(200, validated.Status);
        var published = await service.PublishAsync("eaos-admin-default", Etag(validated, "eaos-admin-default", 1), CancellationToken.None);
        Assert.Equal(200, published.Status);
        Assert.Equal("Published", StatusOf(published, "eaos-admin-default", 1));

        var edited = await service.UpdateDraftAsync("eaos-admin-default", Body("eaos-admin-default", "Renamed"), Etag(published, "eaos-admin-default", 1), CancellationToken.None);
        Assert.Equal(200, edited.Status);
        Assert.Equal("Published", StatusOf(edited, "eaos-admin-default", 1));
        Assert.Equal("Draft", StatusOf(edited, "eaos-admin-default", 2));
        Assert.Equal("EAOS Admin Default", NameOf(edited, "eaos-admin-default", 1));
        Assert.Equal("Renamed", NameOf(edited, "eaos-admin-default", 2));

        var stale = await service.UpdateDraftAsync("eaos-admin-default", Body("eaos-admin-default", "Lost"), Etag(edited, "eaos-admin-default", 2), CancellationToken.None);
        Assert.Equal(200, stale.Status);
        var conflict = await service.UpdateDraftAsync("eaos-admin-default", Body("eaos-admin-default", "Lost"), Etag(edited, "eaos-admin-default", 2), CancellationToken.None);
        Assert.Equal(412, conflict.Status);

        var blocked = await service.DeleteDraftAsync("eaos-admin-default", JsonDocument.Parse("{\"confirm\":true}").RootElement, CancellationToken.None);
        Assert.Equal(409, blocked.Status);
        Assert.Contains("theme.published", store.Audits.Select(audit => audit.Action));
        Assert.DoesNotContain(store.Audits, audit => audit.Detail.Contains("primary", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Security_boundary_rejects_missing_identity_tenant_and_other_owners()
    {
        var store = new MemoryThemeCatalogueStore();
        var owner = Service(store, "platform");
        var created = await owner.CreateAsync(Body("harbor", "Harbor"), CancellationToken.None);
        Assert.Equal(200, created.Status);
        var stranger = Service(store, "other-owner");
        Assert.Equal(404, (await stranger.GetAsync("harbor", CancellationToken.None)).Status);
        Assert.Equal(404, (await stranger.UpdateDraftAsync("harbor", Body("harbor", "Stolen"), Etag(created, "harbor", 1), CancellationToken.None)).Status);
        Assert.Equal(501, (await owner.CreateAsync(JsonDocument.Parse("{\"tenantId\":\"browser-tenant\",\"definition\":" + Theme("harbor", "Harbor") + "}").RootElement, CancellationToken.None)).Status);
        Assert.Equal(401, (await new ThemeCatalogueService(store, new UnauthenticatedPlatformExecutionContextAccessor()).ListAsync(CancellationToken.None)).Status);
        Assert.Equal(503, (await new ThemeCatalogueService(new UnconfiguredThemeCatalogueStore(), Accessor("platform")).ListAsync(CancellationToken.None)).Status);
        var listed = await owner.ListAsync(CancellationToken.None);
        Assert.Equal("admin-theme-catalogue", listed.Body!.Value.GetProperty("kind").GetString());
        Assert.False(listed.Body.Value.GetProperty("tenantThemesEnabled").GetBoolean());
    }

    [Fact]
    public async Task Publishing_rejects_invalid_drafts_and_archived_selection()
    {
        var store = new MemoryThemeCatalogueStore();
        var service = Service(store, "platform");
        var created = await service.CreateAsync(Body("eaos-admin-default", "EAOS Admin Default"), CancellationToken.None);
        var invalid = await service.UpdateDraftAsync("eaos-admin-default", JsonDocument.Parse("{\"definition\":{\"schemaVersion\":1,\"themeId\":\"eaos-admin-default\",\"themeName\":\"Broken\",\"themeVersion\":1,\"ownerType\":\"eaos\",\"ownerId\":\"platform\",\"scope\":\"global\",\"applicability\":\"admin\",\"appearances\":{}}}").RootElement, Etag(created, "eaos-admin-default", 1), CancellationToken.None);
        Assert.Equal(422, invalid.Status);
        var unpublished = await service.PublishAsync("eaos-admin-default", Etag(created, "eaos-admin-default", 1), CancellationToken.None);
        Assert.Equal(409, unpublished.Status);
        var validated = await service.ValidateAsync("eaos-admin-default", Etag(created, "eaos-admin-default", 1), CancellationToken.None);
        var published = await service.PublishAsync("eaos-admin-default", Etag(validated, "eaos-admin-default", 1), CancellationToken.None);
        var selected = await service.SetAssignmentAsync(JsonDocument.Parse("{\"themeKey\":\"eaos-admin-default\"}").RootElement, CancellationToken.None);
        Assert.Equal(200, selected.Status);
        Assert.Equal("eaos-admin-default", selected.Body!.Value.GetProperty("assignment").GetProperty("themeKey").GetString());
        var publishedPayload = published.Body!.Value.GetProperty("items")[0].GetProperty("versions")[0].GetProperty("definition").GetRawText();
        var archived = await service.ArchiveAsync("eaos-admin-default", CancellationToken.None);
        Assert.Equal(200, archived.Status);
        Assert.Equal("Archived", archived.Body!.Value.GetProperty("items")[0].GetProperty("lifecycle").GetString());
        Assert.Equal("Published", StatusOf(archived, "eaos-admin-default", 1));
        Assert.Equal(publishedPayload, Version(archived, "eaos-admin-default", 1).GetProperty("definition").GetRawText());
        var rejected = await service.SetAssignmentAsync(JsonDocument.Parse("{\"themeKey\":\"eaos-admin-default\"}").RootElement, CancellationToken.None);
        Assert.Equal(409, rejected.Status);
        Assert.Equal(404, (await service.ReactivateAsync("missing", CancellationToken.None)).Status);
        Assert.Equal(409, (await service.ArchiveAsync("eaos-admin-default", CancellationToken.None)).Status);
        var reactivated = await service.ReactivateAsync("eaos-admin-default", CancellationToken.None);
        Assert.Equal(200, reactivated.Status);
        Assert.Equal("Published", reactivated.Body!.Value.GetProperty("items")[0].GetProperty("lifecycle").GetString());
        Assert.Equal(publishedPayload, Version(reactivated, "eaos-admin-default", 1).GetProperty("definition").GetRawText());
        Assert.Equal(409, (await service.ReactivateAsync("eaos-admin-default", CancellationToken.None)).Status);
        var selectedAgain = await service.SetAssignmentAsync(JsonDocument.Parse("{\"themeKey\":\"eaos-admin-default\"}").RootElement, CancellationToken.None);
        Assert.Equal(200, selectedAgain.Status);
        var audits = await service.GetAuditsAsync(CancellationToken.None);
        Assert.Equal(200, audits.Status);
        Assert.Equal("admin-theme-audit", audits.Body!.Value.GetProperty("kind").GetString());
        Assert.Contains(audits.Body.Value.GetProperty("items").EnumerateArray(), item => item.GetProperty("action").GetString() == "theme.reactivated" && item.GetProperty("actorId").GetString() == "dev-platform-administrator");
        Assert.DoesNotContain("\"payload\"", JsonSerializer.Serialize(audits.Body), StringComparison.Ordinal);
    }

    [Fact]
    public void Contrast_names_the_pair_and_does_not_block_publishable_structure()
    {
        var result = ThemeDefinitionValidator.Validate(Theme("harbor", "Harbor"), true);
        Assert.True(result.Ok);
        Assert.Contains(result.Issues, issue => issue.Severity == "warning" && issue.Code == "CONTRAST_BELOW_THRESHOLD" && issue.Path.StartsWith("appearances.light", StringComparison.Ordinal) && issue.Message.Contains("primaryForeground on primary", StringComparison.Ordinal));
        Assert.Contains(result.Issues, issue => issue.Severity == "warning" && issue.Code == "CONTRAST_BELOW_THRESHOLD" && issue.Path.StartsWith("appearances.dark", StringComparison.Ordinal));
        Assert.Contains(result.Issues, issue => issue.Code == "CONTRAST_UNCLAIMED" && issue.Message.Contains("not a WCAG conformance claim", StringComparison.Ordinal));
    }

    private static ThemeCatalogueService Service(IThemeCatalogueStore store, string ownerId) => new(store, Accessor(ownerId));

    private static DevelopmentPlatformExecutionContextAccessor Accessor(string ownerId)
        => new(new PlatformExecutionContext(ownerId == "platform" ? "dev-platform-administrator" : "other-platform-administrator", ownerId));

    private static JsonElement Body(string themeId, string name) => JsonDocument.Parse("{\"definition\":" + Theme(themeId, name) + "}").RootElement;

    private static string Theme(string themeId, string name)
    {
        var semantic = string.Join(',', new[]
        {
            "primary","primaryForeground","secondary","secondaryForeground","accent","accentForeground","surface","surfaceForeground","background","foreground",
            "successBackground","successForeground","successBorder","warningBackground","warningForeground","warningBorder","errorBackground","errorForeground","errorBorder",
            "infoBackground","infoForeground","infoBorder","mutedBackground","mutedForeground","border","subtleBorder","ring","disabledForeground","placeholderForeground",
            "overlay","selectionBackground","selectionForeground"
        }.Select(key => $"\"{key}\":{{\"source\":\"hex\",\"value\":\"#112233\"}}"));
        var roles = string.Join(',', new[]
        {
            "application-name-text","page-header-text","page-description-text","section-header-text","section-description-text","panel-title-text","primary-content-text",
            "secondary-content-text","card-title-text","card-description-text","navigation-text","navigation-group-text","breadcrumb-text","tab-text","button-text",
            "form-label-text","input-text","placeholder-text","helper-text","table-header-text","table-cell-text","badge-text","caption-text","footer-status-text","tooltip-text"
        }.Select(role => $"\"{role}\":{{\"size\":\"md\"}}"));
        var shades = string.Join(',', new[] { "50", "100", "200", "300", "400", "500", "600", "700", "800", "900" }.Select(shade => $"\"{shade}\":\"#112233\""));
        var palettes = string.Join(',', new[] { "primary", "secondary", "accent", "neutral", "custom" }.Select(palette => $"\"{palette}\":{{\"displayName\":\"{palette}\",\"shades\":{{{shades}}}}}"));
        var appearance = "{\"palettes\":{" + palettes + "},\"white\":\"#ffffff\",\"black\":\"#000000\",\"semantic\":{" + semantic + "},\"roles\":{" + roles + "},\"typographyScale\":1,\"components\":{\"radiusScale\":{\"none\":\"0px\",\"xs\":\"2px\",\"sm\":\"4px\",\"md\":\"6px\",\"lg\":\"12px\",\"xl\":\"16px\",\"full\":\"9999px\"}},\"layout\":{\"topBarHeight\":\"48px\",\"sidebarWidth\":\"248px\",\"density\":\"comfortable\",\"elevation\":\"soft\",\"motion\":\"snappy\"},\"visualTreatment\":{\"schemaVersion\":1,\"presetId\":\"enterprise-minimal\"}}";
        return "{\"schemaVersion\":1,\"themeId\":\"" + themeId + "\",\"themeName\":\"" + name + "\",\"description\":\"\",\"themeVersion\":1,\"ownerType\":\"eaos\",\"ownerId\":\"platform\",\"scope\":\"global\",\"status\":\"draft\",\"applicability\":\"admin\",\"designMode\":\"light\",\"runtimeAppearance\":\"system\",\"appearances\":{\"light\":" + appearance + ",\"dark\":" + appearance + "}}";
    }

    private static string Etag(ThemeCatalogueResult result, string themeKey, int version)
    {
        var item = result.Body!.Value.GetProperty("items").EnumerateArray().First(theme => theme.GetProperty("themeKey").GetString() == themeKey);
        var match = item.GetProperty("versions").EnumerateArray().First(row => row.GetProperty("versionNumber").GetInt32() == version);
        return match.GetProperty("eTag").GetString()!;
    }

    private static string? StatusOf(ThemeCatalogueResult result, string themeKey, int version)
        => Version(result, themeKey, version).GetProperty("status").GetString();

    private static string? NameOf(ThemeCatalogueResult result, string themeKey, int version)
        => Version(result, themeKey, version).GetProperty("definition").GetProperty("themeName").GetString();

    private static JsonElement Version(ThemeCatalogueResult result, string themeKey, int version)
    {
        var item = result.Body!.Value.GetProperty("items").EnumerateArray().First(theme => theme.GetProperty("themeKey").GetString() == themeKey);
        return item.GetProperty("versions").EnumerateArray().First(row => row.GetProperty("versionNumber").GetInt32() == version);
    }
}
