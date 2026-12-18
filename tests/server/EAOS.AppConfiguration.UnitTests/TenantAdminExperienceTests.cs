using System.Text.Json;
using EAOS.SaaSManagement.AdminExperience;
using static EAOS.AppConfiguration.UnitTests.AdminExperienceFixtures;

namespace EAOS.AppConfiguration.UnitTests;

public sealed class TenantAdminExperienceTests
{
    private const string Template = AdminExperienceAssetTypes.Template;
    private const string Theme = AdminExperienceAssetTypes.Theme;
    private const string Treatment = AdminExperienceAssetTypes.VisualTreatment;
    private static CancellationToken Ct => CancellationToken.None;

    private sealed class Rig
    {
        public AdminExperienceHarness Catalogue { get; } = new();
        public MemoryTenantAdminExperienceStore Tenants { get; } = new();
        public TenantAdminExperienceService Service { get; }
        public Guid Classic, Compact, Harbor, Dusk, Calm;

        public Rig() => Service = new TenantAdminExperienceService(
            new InProcessAdminExperienceCatalogueSource(Catalogue.Service, Catalogue.Consumer), Tenants, TimeProvider.System);

        public static AdminTenantContext Tenant(string tenant = "tenant-1", string application = "commerce", string instance = "main")
            => new(tenant, application, instance, "tenant-admin");

        public async Task<Rig> SeedAsync(bool templateSelection = true, bool themeCustomization = true, bool treatmentCustomization = true, bool userOverride = false, bool? themeSelection = null)
        {
            Classic = await Catalogue.PublishNewAsync(AdminExperienceAssetTypes.Template, "finance-classic", Template());
            Compact = await Catalogue.PublishNewAsync(AdminExperienceAssetTypes.Template, "finance-compact", Template("compact-sidebar"));
            Calm = await Catalogue.PublishNewAsync(AdminExperienceAssetTypes.VisualTreatment, "calm-treatment", Treatment());
            var reference = new[] { new AdminAssetReference(AdminExperienceAssetTypes.VisualTreatment, "calm-treatment", Calm) };
            Harbor = await Catalogue.PublishNewAsync(AdminExperienceAssetTypes.Theme, "harbor", Theme(), references: reference);
            Dusk = await Catalogue.PublishNewAsync(AdminExperienceAssetTypes.Theme, "dusk", Theme(1.2, "#ffffff"));
            var policy = await Catalogue.SetPolicyAsync("commerce", new PolicyRequest(
                new AdminAssetRef("finance-classic", Classic), new AdminAssetRef("harbor", Harbor),
                [new AdminAssetRef("finance-compact", null)], [new AdminAssetRef("dusk", null)], [new AdminAssetRef("calm-treatment", null)],
                templateSelection, themeCustomization, treatmentCustomization, userOverride, themeSelection));
            Assert.True(policy.Ok, string.Join(';', policy.Errors.Select(item => $"{item.Field}:{item.Message}")));
            return this;
        }

        public static string Layout(AdminExperienceResult state) => state.Body!.Value.GetProperty("effective").GetProperty("layoutTemplateId").GetString()!;
        public static string Source(AdminExperienceResult state, string asset) => state.Body!.Value.GetProperty("effective").GetProperty(asset).GetProperty("source").GetString()!;
    }

    // -- Defaults and precedence --------------------------------------------------------------------------------------

    [Fact]
    public async Task A_tenant_with_no_selection_follows_the_application_defaults()
    {
        var rig = await new Rig().SeedAsync();
        var state = await rig.Service.GetStateAsync(Rig.Tenant(), null, Ct);
        Assert.True(state.Ok);
        Assert.Equal("classic-sidebar", Rig.Layout(state));
        Assert.Equal("application-default", Rig.Source(state, "template"));
        Assert.Equal("application-default", Rig.Source(state, "theme"));
        Assert.Equal("application-default", Rig.Source(state, "treatment"));
        Assert.Null(state.ETag);
    }

    [Fact]
    public async Task An_application_without_a_policy_gets_the_platform_fallback()
    {
        var rig = new Rig();
        var state = await rig.Service.GetStateAsync(Rig.Tenant(application: "hospitality"), null, Ct);
        Assert.True(state.Ok);
        Assert.Equal("classic-sidebar", Rig.Layout(state));
        Assert.Equal("platform-fallback", Rig.Source(state, "template"));
        Assert.Equal("platform-fallback", Rig.Source(state, "theme"));
        Assert.Equal(JsonValueKind.Null, state.Body!.Value.GetProperty("effective").GetProperty("treatment").ValueKind);
    }

    [Fact]
    public async Task Tenant_selection_overrides_the_default_when_permitted()
    {
        var rig = await new Rig().SeedAsync();
        var saved = await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(new AdminAssetRef("finance-compact", rig.Compact), new AdminAssetRef("dusk", rig.Dusk), null, null, null), Ct);
        Assert.True(saved.Ok, saved.Detail + string.Join(';', saved.Errors.Select(item => item.Message)));
        Assert.Equal("compact-sidebar", Rig.Layout(saved));
        Assert.Equal("tenant", Rig.Source(saved, "template"));
        Assert.Equal("tenant", Rig.Source(saved, "theme"));
        Assert.NotNull(saved.ETag);
    }

    [Fact]
    public async Task Selection_is_refused_when_the_application_does_not_permit_it()
    {
        var rig = await new Rig().SeedAsync(templateSelection: false, themeCustomization: false, treatmentCustomization: false);
        var result = await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(new AdminAssetRef("finance-compact", rig.Compact), null, null, null, null), Ct);
        Assert.Equal(422, result.Status);
        Assert.Contains(result.Errors, error => error.Code == "TENANT_SELECTION_NOT_PERMITTED" && error.Field == "template");

        var overrides = await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(null, null, null, Json("{\"typographyScale\":1.2}"), null), Ct);
        Assert.Contains(overrides.Errors, error => error.Field == "themeOverrides" && error.Code == "TENANT_SELECTION_NOT_PERMITTED");
        Assert.Null((await rig.Tenants.ReadAsync(Rig.Tenant(), Ct)));
    }

    [Fact]
    public async Task Selection_is_limited_to_what_the_application_makes_available()
    {
        var rig = await new Rig().SeedAsync();
        var unlisted = await rig.Catalogue.PublishNewAsync(Template, "unlisted-layout", Template("workspace-layout"));
        var result = await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(new AdminAssetRef("unlisted-layout", unlisted), null, null, null, null), Ct);
        Assert.Equal(422, result.Status);
        Assert.Contains(result.Errors, error => error.Code == "REFERENCE_UNRESOLVED" || error.Code == "NOT_AVAILABLE");
    }

    [Fact]
    public async Task Restricted_asset_is_selectable_only_by_its_tenants()
    {
        var rig = await new Rig().SeedAsync();
        var restricted = await rig.Catalogue.PublishNewAsync(Template, "private-layout", Template("workspace-layout"), "Restricted", ["tenant-1"]);
        var policy = await rig.Catalogue.ReloadPolicyAsync("commerce");
        // A restricted version cannot be an available entry for the application as a whole when it names a tenant list only. Listing by key is allowed.
        var update = await rig.Catalogue.SetPolicyAsync("commerce", new PolicyRequest(
            new AdminAssetRef("finance-classic", rig.Classic), new AdminAssetRef("harbor", rig.Harbor),
            [new AdminAssetRef("finance-compact", null)], [new AdminAssetRef("dusk", null)], [new AdminAssetRef("calm-treatment", null)], true, true, true, false), Token(policy));
        Assert.True(update.Ok);
        var result = await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(new AdminAssetRef("private-layout", restricted), null, null, null, null), Ct);
        Assert.Equal(422, result.Status);
    }

    // -- Typography: tenants cannot define it, except the one global scale ----------------------------------------

    [Theory]
    [InlineData("{\"fontSize\":18}")]
    [InlineData("{\"fontFamily\":\"Papyrus\"}")]
    [InlineData("{\"lineHeight\":2}")]
    [InlineData("{\"headingScale\":2}")]
    [InlineData("{\"typographyScale\":0.5}")]
    [InlineData("{\"typographyScale\":3.5}")]
    [InlineData("{\"typographyScale\":1.25}")]
    public async Task Tenant_cannot_define_typography_beyond_the_single_scale(string overrides)
    {
        var rig = await new Rig().SeedAsync();
        var result = await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(null, null, null, Json(overrides), null), Ct);
        Assert.Equal(422, result.Status);
        Assert.Contains(result.Errors, error => error.Field.StartsWith("themeOverrides", StringComparison.Ordinal));
        Assert.Null(await rig.Tenants.ReadAsync(Rig.Tenant(), Ct));
    }

    [Theory]
    [InlineData(0.6)]
    [InlineData(1.0)]
    [InlineData(1.8)]
    [InlineData(3.0)]
    public async Task Tenant_can_set_the_single_global_scale_inside_the_range(double scale)
    {
        var rig = await new Rig().SeedAsync();
        var json = $"{{\"typographyScale\":{scale.ToString(System.Globalization.CultureInfo.InvariantCulture)}}}";
        var result = await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(null, null, null, Json(json), null), Ct);
        Assert.True(result.Ok, string.Join(';', result.Errors.Select(item => item.Message)));
        Assert.Equal(scale, result.Body!.Value.GetProperty("effective").GetProperty("themeOverrides").GetProperty("typographyScale").GetDouble());
    }

    [Fact]
    public async Task Template_selection_never_carries_typography()
    {
        var rig = await new Rig().SeedAsync();
        var state = await rig.Service.GetStateAsync(Rig.Tenant(), null, Ct);
        var template = state.Body!.Value.GetProperty("effective").GetProperty("template").GetProperty("document");
        foreach (var forbidden in new[] { "fontSize", "fontFamily", "fontWeight", "lineHeight", "letterSpacing", "typographyScale" })
            Assert.False(template.TryGetProperty(forbidden, out _), forbidden);
    }

    // -- Overrides against the theme ----------------------------------------------------------------------------------

    [Fact]
    public async Task Color_override_that_would_be_unreadable_is_rejected()
    {
        var rig = await new Rig().SeedAsync();
        var result = await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(null, null, null, Json("{\"colors\":{\"primary\":\"#f5f5f5\"}}"), null), Ct);
        Assert.Equal(422, result.Status);
        Assert.Contains(result.Errors, error => error.Code == "OVERRIDE_CONTRAST");
    }

    [Fact]
    public async Task Treatment_overrides_need_an_effective_treatment()
    {
        var rig = await new Rig().SeedAsync();
        // dusk references no treatment, so there is nothing to customize.
        var result = await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(null, new AdminAssetRef("dusk", rig.Dusk), null, null, Json("{\"mode\":\"dark\"}")), Ct);
        // The default treatment of the application default theme (harbor) is replaced by dusk, which has none.
        Assert.Equal(422, result.Status);
        Assert.Contains(result.Errors, error => error.Code == "OVERRIDE_UNSUPPORTED");

        var ok = await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(null, null, null, null, Json("{\"mode\":\"dark\",\"activeSlot\":\"b\"}")), Ct);
        Assert.True(ok.Ok, string.Join(';', ok.Errors.Select(item => item.Message)));
    }

    // -- Concurrency and restore --------------------------------------------------------------------------------------

    [Fact]
    public async Task Saving_again_needs_the_current_etag()
    {
        var rig = await new Rig().SeedAsync();
        var first = await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(new AdminAssetRef("finance-compact", rig.Compact), null, null, null, null), Ct);
        var missing = await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(null, new AdminAssetRef("dusk", rig.Dusk), null, null, null), Ct);
        Assert.Equal(428, missing.Status);
        var stale = await rig.Service.SaveAsync(Rig.Tenant(), "\"t999\"", new TenantSelectionRequest(null, new AdminAssetRef("dusk", rig.Dusk), null, null, null), Ct);
        Assert.Equal(412, stale.Status);
        var ok = await rig.Service.SaveAsync(Rig.Tenant(), first.ETag, new TenantSelectionRequest(null, new AdminAssetRef("dusk", rig.Dusk), null, null, null), Ct);
        Assert.True(ok.Ok);
    }

    [Fact]
    public async Task Restore_defaults_removes_the_tenant_selection()
    {
        var rig = await new Rig().SeedAsync();
        var first = await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(new AdminAssetRef("finance-compact", rig.Compact), null, null, Json("{\"typographyScale\":1.5}"), null), Ct);
        var restored = await rig.Service.RestoreDefaultsAsync(Rig.Tenant(), first.ETag, Ct);
        Assert.True(restored.Ok);
        Assert.Equal("classic-sidebar", Rig.Layout(restored));
        Assert.Equal("application-default", Rig.Source(restored, "template"));
        Assert.Null(await rig.Tenants.ReadAsync(Rig.Tenant(), Ct));
        Assert.Contains(rig.Tenants.Audits, audit => audit.Action == "tenant.selection.restored");
    }

    // -- No silent upgrades -------------------------------------------------------------------------------------------

    [Fact]
    public async Task New_publication_and_new_default_do_not_change_an_existing_tenant_selection()
    {
        var rig = await new Rig().SeedAsync();
        var saved = await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(new AdminAssetRef("finance-compact", rig.Compact), new AdminAssetRef("dusk", rig.Dusk), null, Json("{\"typographyScale\":1.5}"), null), Ct);
        var stored = (await rig.Tenants.ReadAsync(Rig.Tenant(), Ct))!.DocumentJson;

        // SMP publishes finance-compact 1.1.0 and moves the application default to a new template version.
        var draft = await rig.Catalogue.NewVersionAsync(Template, "finance-compact", "minor");
        var compact2 = await rig.Catalogue.AdvanceAsync(Template, "finance-compact", draft);
        var classicDraft = await rig.Catalogue.NewVersionAsync(Template, "finance-classic", "minor");
        var classic2 = await rig.Catalogue.AdvanceAsync(Template, "finance-classic", classicDraft);
        var policy = await rig.Catalogue.ReloadPolicyAsync("commerce");
        var moved = await rig.Catalogue.SetPolicyAsync("commerce", new PolicyRequest(new AdminAssetRef("finance-classic", classic2), new AdminAssetRef("harbor", rig.Harbor),
            [new AdminAssetRef("finance-compact", null)], [new AdminAssetRef("dusk", null)], [new AdminAssetRef("calm-treatment", null)], true, true, true, false), Token(policy));
        Assert.True(moved.Ok);

        Assert.Equal(stored, (await rig.Tenants.ReadAsync(Rig.Tenant(), Ct))!.DocumentJson);
        var state = await rig.Service.GetStateAsync(Rig.Tenant(), null, Ct);
        Assert.Equal(rig.Compact, state.Body!.Value.GetProperty("effective").GetProperty("template").GetProperty("versionId").GetGuid());
        Assert.NotEqual(compact2, state.Body!.Value.GetProperty("effective").GetProperty("template").GetProperty("versionId").GetGuid());
        Assert.Equal(1.5, state.Body!.Value.GetProperty("effective").GetProperty("themeOverrides").GetProperty("typographyScale").GetDouble());

        // The upgrade is offered, not applied.
        var upgrades = state.Body!.Value.GetProperty("upgrades").EnumerateArray().ToArray();
        Assert.Contains(upgrades, upgrade => upgrade.GetProperty("assetKey").GetString() == "finance-compact" && upgrade.GetProperty("targetVersionId").GetGuid() == compact2);
        Assert.True(saved.Ok);
    }

    [Fact]
    public async Task Upgrade_is_previewed_then_applied_on_the_tenants_own_request()
    {
        var rig = await new Rig().SeedAsync();
        var saved = await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(new AdminAssetRef("finance-compact", rig.Compact), null, null, null, null), Ct);
        var draft = await rig.Catalogue.NewVersionAsync(Template, "finance-compact", "minor");
        var compact2 = await rig.Catalogue.AdvanceAsync(Template, "finance-compact", draft);

        var preview = await rig.Service.PreviewUpgradeAsync(Rig.Tenant(), new TenantUpgradeRequest(Template, compact2, false), Ct);
        Assert.True(preview.Ok);
        Assert.True(preview.Body!.Value.GetProperty("canApplyWithoutLoss").GetBoolean());
        Assert.Equal("minor", preview.Body!.Value.GetProperty("change").GetString());
        Assert.Equal(rig.Compact, (await rig.Service.GetStateAsync(Rig.Tenant(), null, Ct)).Body!.Value.GetProperty("effective").GetProperty("template").GetProperty("versionId").GetGuid());

        var applied = await rig.Service.ApplyUpgradeAsync(Rig.Tenant(), saved.ETag, new TenantUpgradeRequest(Template, compact2, false), Ct);
        Assert.True(applied.Ok, applied.Detail);
        Assert.Equal(compact2, applied.Body!.Value.GetProperty("effective").GetProperty("template").GetProperty("versionId").GetGuid());
        Assert.Contains(rig.Tenants.Audits, audit => audit.Action == "tenant.upgrade.applied");
    }

    [Fact]
    public async Task Upgrade_reports_conflicts_with_customizations_and_removes_only_those_on_acknowledgement()
    {
        var rig = await new Rig().SeedAsync();
        var saved = await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(null, new AdminAssetRef("dusk", rig.Dusk), null, Json("{\"typographyScale\":1.5,\"colors\":{\"primary\":\"#0b3d91\"}}"), null), Ct);
        Assert.True(saved.Ok, string.Join(';', saved.Errors.Select(item => item.Message)));

        // dusk 2.0.0 uses a light primary foreground that no longer reads on the tenant's primary color.
        var draft = await rig.Catalogue.NewVersionAsync(Theme, "dusk", "major");
        var update = await rig.Catalogue.Service.UpdateDraftAsync(rig.Catalogue.Author, Theme, "dusk", VersionId(draft), Token(draft), new UpdateDraftRequest(null, null, Theme(1.2, primaryForeground: "#0b3d90"), null, null), Ct);
        Assert.True(update.Ok);
        var dusk2 = await rig.Catalogue.AdvanceAsync(Theme, "dusk", update);
        var policy = await rig.Catalogue.ReloadPolicyAsync("commerce");
        Assert.True(policy.Ok);

        var preview = await rig.Service.PreviewUpgradeAsync(Rig.Tenant(), new TenantUpgradeRequest(Theme, dusk2, false), Ct);
        Assert.True(preview.Ok, preview.Detail);
        Assert.False(preview.Body!.Value.GetProperty("canApplyWithoutLoss").GetBoolean());
        Assert.Equal("major", preview.Body!.Value.GetProperty("change").GetString());
        Assert.Contains(preview.Body!.Value.GetProperty("conflicts").EnumerateArray(), conflict => conflict.GetProperty("code").GetString() == "OVERRIDE_CONTRAST");

        var refused = await rig.Service.ApplyUpgradeAsync(Rig.Tenant(), saved.ETag, new TenantUpgradeRequest(Theme, dusk2, false), Ct);
        Assert.Equal(409, refused.Status);
        Assert.Equal("UPGRADE_CONFLICTS", refused.Code);
        Assert.Equal(rig.Dusk, (await rig.Service.GetStateAsync(Rig.Tenant(), null, Ct)).Body!.Value.GetProperty("effective").GetProperty("theme").GetProperty("versionId").GetGuid());

        var applied = await rig.Service.ApplyUpgradeAsync(Rig.Tenant(), saved.ETag, new TenantUpgradeRequest(Theme, dusk2, true), Ct);
        Assert.True(applied.Ok, applied.Detail);
        var overrides = applied.Body!.Value.GetProperty("effective").GetProperty("themeOverrides");
        Assert.Equal(1.5, overrides.GetProperty("typographyScale").GetDouble());
        Assert.False(overrides.TryGetProperty("colors", out _));
    }

    [Fact]
    public async Task A_retired_pinned_version_keeps_working_with_a_diagnostic()
    {
        var rig = await new Rig().SeedAsync();
        await rig.Service.SaveAsync(Rig.Tenant(), null, new TenantSelectionRequest(new AdminAssetRef("finance-compact", rig.Compact), null, null, null, null), Ct);
        var current = await rig.Catalogue.Service.GetVersionAsync(rig.Catalogue.Publisher, Template, "finance-compact", rig.Compact, null, null, Ct);
        var retired = await rig.Catalogue.Service.RetireAsync(rig.Catalogue.Publisher, Template, "finance-compact", rig.Compact, Token(current), new LifecycleRequest(null, "retired"), Ct);
        Assert.True(retired.Ok);

        var state = await rig.Service.GetStateAsync(Rig.Tenant(), null, Ct);
        Assert.Equal("compact-sidebar", Rig.Layout(state));
        Assert.Contains(state.Body!.Value.GetProperty("effective").GetProperty("diagnostics").EnumerateArray(), item => item.GetProperty("code").GetString() == "VERSION_RETIRED");
        var other = await rig.Service.SaveAsync(Rig.Tenant(), state.ETag, new TenantSelectionRequest(new AdminAssetRef("finance-compact", rig.Compact), new AdminAssetRef("dusk", rig.Dusk), null, null, null), Ct);
        Assert.True(other.Ok, "Saving other choices must not be blocked by an existing retired pin.");
    }

    // -- Isolation ----------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Tenant_selections_are_isolated_by_tenant_application_and_instance()
    {
        var rig = await new Rig().SeedAsync();
        await rig.Service.SaveAsync(Rig.Tenant("tenant-1"), null, new TenantSelectionRequest(new AdminAssetRef("finance-compact", rig.Compact), null, null, null, null), Ct);

        Assert.Equal("compact-sidebar", Rig.Layout(await rig.Service.GetStateAsync(Rig.Tenant("tenant-1"), null, Ct)));
        Assert.Equal("classic-sidebar", Rig.Layout(await rig.Service.GetStateAsync(Rig.Tenant("tenant-2"), null, Ct)));
        Assert.Equal("classic-sidebar", Rig.Layout(await rig.Service.GetStateAsync(Rig.Tenant("tenant-1", instance: "second"), null, Ct)));
        Assert.Null((await rig.Service.GetStateAsync(Rig.Tenant("tenant-2"), null, Ct)).ETag);
    }

    // -- Resolver -----------------------------------------------------------------------------------------------------

    [Fact]
    public async Task User_layer_stays_off_until_a_preference_store_exists()
    {
        // Owner decision D-07. The platform has no per-user preference store, so the policy cannot enable user overrides.
        var rig = await new Rig().SeedAsync(userOverride: false);
        var user = new AdminSelection(new AdminAssetReference(Template, "finance-compact", rig.Compact), null, null, null, null);
        var denied = await rig.Service.GetStateAsync(Rig.Tenant(), user, Ct);
        Assert.Equal("classic-sidebar", Rig.Layout(denied));
        Assert.Contains(denied.Body!.Value.GetProperty("effective").GetProperty("diagnostics").EnumerateArray(), item => item.GetProperty("code").GetString() == "USER_OVERRIDE_NOT_PERMITTED");
        Assert.False(denied.Body!.Value.GetProperty("capabilities").GetProperty("userOverride").GetBoolean());

        Assert.False(AdminRuntimeContract.UserOverrideSupported);
        var enable = await rig.Catalogue.SetPolicyAsync("other", new PolicyRequest(null, null, null, null, null, true, false, false, true));
        Assert.Equal(422, enable.Status);
        Assert.Contains(enable.Errors, error => error.Field == "allowUserOverride" && error.Message.Contains("not available", StringComparison.Ordinal));
    }

    [Fact]
    public void Resolver_user_layer_still_obeys_the_policy_when_a_future_store_supplies_it()
    {
        var versionId = Guid.NewGuid();
        var view = new AdminAssetVersionView(Template, "finance-compact", versionId, "1.0.0", "Published", "Compact", "d", "abc", Template("compact-sidebar"), "1.0.0", 1, new AdminPublicationScope("Platform", []), [], null, null);
        var versions = new Dictionary<Guid, AdminAssetVersionView> { [versionId] = view };
        var user = new AdminSelection(new AdminAssetReference(Template, "finance-compact", versionId), null, null, null, null);
        var allowed = new AdminApplicationPolicyView("commerce", null, null, [new AdminAssetRef("finance-compact", null)], [], [], true, false, false, false, true, "\"x\"");
        var resolved = AdminExperienceResolver.Resolve(new AdminResolutionInput("commerce", "tenant-1", allowed, versions, null, user));
        Assert.Equal("user", resolved.Template.Source);
        var refused = AdminExperienceResolver.Resolve(new AdminResolutionInput("commerce", "tenant-1", allowed with { AllowUserOverride = false }, versions, null, user));
        Assert.Equal("platform-fallback", refused.Template.Source);
        Assert.Contains(refused.Diagnostics, item => item.Code == "USER_OVERRIDE_NOT_PERMITTED");
    }

    // -- Theme selection and theme customization are separate (owner decision D-06) --------------------------------------

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task Theme_selection_and_theme_customization_are_independent_capabilities(bool selection, bool customization)
    {
        var rig = await new Rig().SeedAsync(themeCustomization: customization, themeSelection: selection);
        var state = await rig.Service.GetStateAsync(Rig.Tenant(), null, Ct);
        var capabilities = state.Body!.Value.GetProperty("capabilities");
        Assert.Equal(selection, capabilities.GetProperty("themeSelection").GetBoolean());
        Assert.Equal(customization, capabilities.GetProperty("themeCustomization").GetBoolean());

        var pick = await rig.Service.SaveAsync(Rig.Tenant("pick"), null, new TenantSelectionRequest(null, new AdminAssetRef("dusk", rig.Dusk), null, null, null), Ct);
        Assert.Equal(selection, pick.Ok);
        if (!selection) Assert.Contains(pick.Errors, error => error.Code == "TENANT_SELECTION_NOT_PERMITTED" && error.Field == "theme");

        var tweak = await rig.Service.SaveAsync(Rig.Tenant("tweak"), null, new TenantSelectionRequest(null, null, null, Json("{\"typographyScale\":1.2}"), null), Ct);
        Assert.Equal(customization, tweak.Ok);
        if (!customization) Assert.Contains(tweak.Errors, error => error.Code == "TENANT_SELECTION_NOT_PERMITTED" && error.Field == "themeOverrides");

        // The effective result agrees with the policy.
        if (selection) Assert.Equal("tenant", Rig.Source(pick, "theme"));
        if (customization) Assert.Equal(1.2, tweak.Body!.Value.GetProperty("effective").GetProperty("themeOverrides").GetProperty("typographyScale").GetDouble());
    }

    [Fact]
    public async Task A_policy_request_without_the_new_flag_keeps_the_single_flag_meaning_and_the_flags_can_differ()
    {
        var rig = new Rig();
        rig.Dusk = await rig.Catalogue.PublishNewAsync(AdminExperienceAssetTypes.Theme, "dusk", Theme(1.2, "#ffffff"));
        // An older client sends no allowTenantThemeSelection. Customization alone then also allows choosing, as before.
        var legacy = await rig.Catalogue.SetPolicyAsync("legacy", new PolicyRequest(null, null, null, [new AdminAssetRef("dusk", null)], null, false, true, false, false));
        Assert.True(legacy.Ok, legacy.Detail);
        Assert.True(legacy.Body!.Value.GetProperty("allowTenantThemeSelection").GetBoolean());
        Assert.True(legacy.Body!.Value.GetProperty("allowTenantThemeCustomization").GetBoolean());

        // A client that sends both flags gets exactly what it sent.
        var split = await rig.Catalogue.SetPolicyAsync("split", new PolicyRequest(null, null, null, [new AdminAssetRef("dusk", null)], null, false, false, false, false, true));
        Assert.True(split.Ok, split.Detail);
        Assert.True(split.Body!.Value.GetProperty("allowTenantThemeSelection").GetBoolean());
        Assert.False(split.Body!.Value.GetProperty("allowTenantThemeCustomization").GetBoolean());

        // Selection needs a theme to choose from.
        var empty = await rig.Catalogue.SetPolicyAsync("empty", new PolicyRequest(null, null, null, null, null, false, false, false, false, true));
        Assert.Contains(empty.Errors, error => error.Field == "allowTenantThemeSelection" && error.Code == "CAPABILITY_UNSUPPORTED");
    }

    [Fact]
    public async Task Unusable_layers_fall_back_to_the_layer_below_with_a_diagnostic()
    {
        var rig = await new Rig().SeedAsync();
        var bogus = new AdminSelection(new AdminAssetReference(Template, "finance-compact", Guid.NewGuid()), null, null, null, null);
        var state = await rig.Service.GetStateAsync(Rig.Tenant(), bogus, Ct);
        Assert.Equal("classic-sidebar", Rig.Layout(state));
        Assert.Contains(state.Body!.Value.GetProperty("effective").GetProperty("diagnostics").EnumerateArray(), item => item.GetProperty("code").GetString() == "VERSION_UNRESOLVED" || item.GetProperty("code").GetString() == "USER_OVERRIDE_NOT_PERMITTED");
    }

    [Fact]
    public void Resolver_skips_a_runtime_incompatible_default_and_uses_the_platform_fallback()
    {
        var versionId = Guid.NewGuid();
        var view = new AdminAssetVersionView(Template, "future", versionId, "1.0.0", "Published", "Future", "d", "abc", Template("compact-sidebar"), "9.0.0", 9, new AdminPublicationScope("Platform", []), [], null, null);
        var policy = new AdminApplicationPolicyView("commerce", new AdminAssetRef("future", versionId), null, [], [], [], false, false, false, false, false, "\"x\"");
        var resolution = AdminExperienceResolver.Resolve(new AdminResolutionInput("commerce", "tenant-1", policy, new Dictionary<Guid, AdminAssetVersionView> { [versionId] = view }, null, null));
        Assert.Equal("platform-fallback", resolution.Template.Source);
        Assert.Equal("classic-sidebar", resolution.LayoutTemplateId);
        Assert.Contains(resolution.Diagnostics, item => item.Code == "RUNTIME_INCOMPATIBLE");
    }

    [Fact]
    public void Resolver_never_applies_overrides_the_policy_does_not_permit()
    {
        var policy = new AdminApplicationPolicyView("commerce", null, null, [], [], [], false, false, false, false, false, "\"x\"");
        var tenant = new AdminSelection(null, null, null, Json("{\"typographyScale\":2}"), Json("{\"mode\":\"dark\"}"));
        var resolution = AdminExperienceResolver.Resolve(new AdminResolutionInput("commerce", "tenant-1", policy, new Dictionary<Guid, AdminAssetVersionView>(), tenant, null));
        Assert.Null(resolution.ThemeOverrides);
        Assert.Null(resolution.TreatmentOverrides);
        Assert.Equal(2, resolution.Diagnostics.Count(item => item.Code == "OVERRIDES_NOT_PERMITTED"));
    }

    [Fact]
    public void Platform_geometry_contract_matches_the_registered_layouts()
    {
        Assert.Equal(["classic-sidebar", "compact-sidebar", "horizontal-navigation", "workspace-layout"], AdminRuntimeContract.Layouts.Select(item => item.Id).ToArray());
        Assert.Equal("classic-sidebar", AdminRuntimeContract.PlatformFallbackTemplateKey);
    }
}
