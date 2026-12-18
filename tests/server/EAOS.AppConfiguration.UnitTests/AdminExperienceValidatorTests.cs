using System.Text.Json;
using EAOS.SaaSManagement.AdminExperience;
using static EAOS.AppConfiguration.UnitTests.AdminExperienceFixtures;

namespace EAOS.AppConfiguration.UnitTests;

public sealed class AdminExperienceValidatorTests
{
    private static AdminExperienceValidationResult Validate(string type, string key, JsonElement document)
        => AdminExperienceDocumentValidator.Validate(type, key, document, "Name", "Description");

    // -- Templates ----------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("classic-sidebar")]
    [InlineData("compact-sidebar")]
    [InlineData("horizontal-navigation")]
    [InlineData("workspace-layout")]
    public void Registered_layouts_validate_as_templates(string layoutId)
        => Assert.True(Validate(AdminExperienceAssetTypes.Template, "my-template", Template(layoutId)).Ok);

    [Fact]
    public void Template_cannot_introduce_an_unregistered_layout()
    {
        var result = Validate(AdminExperienceAssetTypes.Template, "my-template", Json("{\"schemaVersion\":1,\"layoutTemplateId\":\"cockpit\"}"));
        Assert.False(result.Ok);
        Assert.Contains(result.Issues, issue => issue.Code == "LAYOUT_UNREGISTERED");
    }

    [Theory]
    [InlineData("{\"schemaVersion\":1,\"layoutTemplateId\":\"classic-sidebar\",\"sidebar\":{\"visible\":true,\"expandedWidth\":264}}")]
    [InlineData("{\"schemaVersion\":1,\"layoutTemplateId\":\"classic-sidebar\",\"topbar\":{\"height\":60}}")]
    [InlineData("{\"schemaVersion\":1,\"layoutTemplateId\":\"classic-sidebar\",\"sidebarWidth\":320}")]
    public void Template_cannot_change_shell_geometry(string json)
    {
        var result = Validate(AdminExperienceAssetTypes.Template, "my-template", Json(json));
        Assert.False(result.Ok);
        Assert.Contains(result.Issues, issue => issue.Code == "GEOMETRY_LOCKED");
    }

    [Fact]
    public void Template_cannot_contradict_the_registered_layout()
    {
        var result = Validate(AdminExperienceAssetTypes.Template, "my-template", Json("{\"schemaVersion\":1,\"layoutTemplateId\":\"compact-sidebar\",\"rightPanel\":{\"visible\":true}}"));
        Assert.Contains(result.Issues, issue => issue.Code == "LAYOUT_MISMATCH");
    }

    // -- Typography: one canonical system ----------------------------------------------------------------------------

    [Theory]
    [InlineData("fontSize")]
    [InlineData("fontFamily")]
    [InlineData("fontWeight")]
    [InlineData("lineHeight")]
    [InlineData("letterSpacing")]
    [InlineData("typographyScale")]
    [InlineData("headingScale")]
    public void Template_cannot_define_typography(string property)
    {
        var result = Validate(AdminExperienceAssetTypes.Template, "my-template", Json("{\"schemaVersion\":1,\"layoutTemplateId\":\"classic-sidebar\",\"" + property + "\":1}"));
        Assert.False(result.Ok);
        Assert.Contains(result.Issues, issue => issue.Code == "TYPOGRAPHY_PROPERTY_FORBIDDEN" && issue.Path.EndsWith(property, StringComparison.Ordinal));
    }

    [Fact]
    public void Treatment_cannot_define_typography()
    {
        var treatment = Treatment();
        var json = treatment.GetRawText().Replace("\"customPresets\":[]", "\"customPresets\":[],\"fontFamily\":\"Comic Sans\"");
        var result = Validate(AdminExperienceAssetTypes.VisualTreatment, "calm-treatment", Json(json));
        Assert.Contains(result.Issues, issue => issue.Code == "TYPOGRAPHY_PROPERTY_FORBIDDEN");
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(0.59)]
    [InlineData(3.1)]
    [InlineData(5)]
    [InlineData(1.05)]
    [InlineData(1.25)]
    public void Theme_typography_scale_outside_range_or_step_is_rejected(double scale)
    {
        var result = Validate(AdminExperienceAssetTypes.Theme, "harbor", Theme(scale));
        Assert.False(result.Ok);
        Assert.Contains(result.Issues, issue => issue.Path.EndsWith("typographyScale", StringComparison.Ordinal) && issue.IsError);
    }

    [Theory]
    [InlineData(0.6)]
    [InlineData(1.0)]
    [InlineData(1.5)]
    [InlineData(3.0)]
    public void Theme_typography_scale_inside_range_is_accepted(double scale)
        => Assert.True(Validate(AdminExperienceAssetTypes.Theme, "harbor", Theme(scale)).Ok);

    [Fact]
    public void Theme_scale_is_one_global_value_for_both_appearances()
    {
        var result = Validate(AdminExperienceAssetTypes.Theme, "harbor", Theme(1.0, darkScale: 1.2));
        Assert.False(result.Ok);
        Assert.Contains(result.Issues, issue => issue.Code == "TYPOGRAPHY_SCALE_MISMATCH");
    }

    [Fact]
    public void Theme_rejects_unsupported_font_family()
    {
        var result = Validate(AdminExperienceAssetTypes.Theme, "harbor", Theme(fontFamily: "Comic Sans MS"));
        Assert.False(result.Ok);
        Assert.Contains(result.Issues, issue => issue.Code == "FONT_FAMILY_UNSUPPORTED");
    }

    [Fact]
    public void Theme_accepts_the_approved_font_stack()
    {
        var stack = AdminRuntimeContract.ApprovedFontStack.Replace("\"", "\\\"");
        Assert.True(Validate(AdminExperienceAssetTypes.Theme, "harbor", Theme(fontFamily: stack)).Ok);
    }

    [Theory]
    [InlineData(",\"fontSize\":\"40px\"")]
    [InlineData(",\"src\":\"x\"")]
    [InlineData(",\"fontDisplay\":\"swap\"")]
    public void Theme_rejects_unsupported_typography_properties(string extra)
    {
        var result = Validate(AdminExperienceAssetTypes.Theme, "harbor", Theme(roleExtra: extra));
        Assert.False(result.Ok);
        Assert.Contains(result.Issues, issue => issue.Code is "TYPOGRAPHY_PROPERTY_UNSUPPORTED" or "EXECUTABLE_CONTENT");
    }

    [Fact]
    public void Theme_rejects_invalid_role_values()
    {
        var result = Validate(AdminExperienceAssetTypes.Theme, "harbor", Theme(roleExtra: ",\"fontWeight\":450,\"lineHeight\":9,\"letterSpacing\":\"3px\""));
        // Three bad values in each of the two appearances.
        Assert.Equal(6, result.Issues.Count(issue => issue.Code == "TYPOGRAPHY_VALUE"));
    }

    // -- Executable content -------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("@font-face { src: url(https://example.test/a.woff2) }")]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("javascript:alert(1)")]
    [InlineData("background: url(x.png)")]
    [InlineData("@import 'x.css'")]
    [InlineData("expression(alert(1))")]
    [InlineData("https://example.test/font.woff2")]
    public void Assets_cannot_carry_executable_or_remote_content(string payload)
    {
        var json = "{\"schemaVersion\":1,\"layoutTemplateId\":\"classic-sidebar\",\"preview\":{\"summary\":" + JsonSerializer.Serialize(payload) + "}}";
        var result = Validate(AdminExperienceAssetTypes.Template, "my-template", Json(json));
        Assert.False(result.Ok);
        Assert.Contains(result.Issues, issue => issue.Code == "EXECUTABLE_CONTENT");
    }

    [Fact]
    public void Theme_with_embedded_font_face_is_rejected()
    {
        var result = Validate(AdminExperienceAssetTypes.Theme, "harbor", Theme(roleExtra: ",\"css\":\"@font-face{src:url(a)}\""));
        Assert.Contains(result.Issues, issue => issue.Code == "EXECUTABLE_CONTENT");
    }

    // -- Treatments ---------------------------------------------------------------------------------------------------

    [Fact]
    public void Treatment_with_approved_preset_validates()
        => Assert.True(Validate(AdminExperienceAssetTypes.VisualTreatment, "calm-treatment", Treatment()).Ok);

    [Fact]
    public void Treatment_with_unapproved_preset_is_rejected()
    {
        var result = Validate(AdminExperienceAssetTypes.VisualTreatment, "calm-treatment", Treatment("custom-neon"));
        Assert.Contains(result.Issues, issue => issue.Code == "TREATMENT_PRESET_UNAVAILABLE");
    }

    [Theory]
    [InlineData("glass", 0)]
    [InlineData("solid", 30)]
    public void Treatment_keeps_admin_restrictions(string surface, int blur)
    {
        var result = Validate(AdminExperienceAssetTypes.VisualTreatment, "calm-treatment", Treatment(surfaceKind: surface, blur: blur));
        Assert.Contains(result.Issues, issue => issue.Code == "ADMIN_RESTRICTION");
    }

    // -- Common ------------------------------------------------------------------------------------------------------

    [Fact]
    public void Preview_metadata_and_asset_key_are_required()
    {
        var result = AdminExperienceDocumentValidator.Validate(AdminExperienceAssetTypes.Template, "A", Template(), "", "");
        Assert.Contains(result.Issues, issue => issue.Code == "ASSET_KEY");
        Assert.Contains(result.Issues, issue => issue.Code == "PREVIEW_NAME");
        Assert.Contains(result.Issues, issue => issue.Code == "PREVIEW_DESCRIPTION");
    }

    [Fact]
    public void Canonical_json_and_checksum_do_not_depend_on_property_order()
    {
        var first = AdminExperienceJson.Canonical(Json("{\"b\":1,\"a\":{\"d\":2,\"c\":3}}"));
        var second = AdminExperienceJson.Canonical(Json("{\"a\":{\"c\":3,\"d\":2},\"b\":1}"));
        Assert.Equal(first, second);
        Assert.Equal(AdminExperienceJson.Sha256Hex(first), AdminExperienceJson.Sha256Hex(second));
    }

    [Fact]
    public void Existing_theme_validator_is_still_applied_to_catalogue_themes()
    {
        var broken = Json(Theme().GetRawText().Replace("\"light\":{\"palettes\"", "\"light\":{\"palettesX\""));
        var result = Validate(AdminExperienceAssetTypes.Theme, "harbor", broken);
        Assert.False(result.Ok);
        Assert.Contains(result.Issues, issue => issue.Code == "PALETTE_SHADE");
    }

    // -- Override surface --------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("{\"fontSize\":18}", "TYPOGRAPHY_PROPERTY_FORBIDDEN")]
    [InlineData("{\"fontFamily\":\"Papyrus\"}", "TYPOGRAPHY_PROPERTY_FORBIDDEN")]
    [InlineData("{\"headingScale\":2}", "TYPOGRAPHY_PROPERTY_FORBIDDEN")]
    [InlineData("{\"roles\":{}}", "TYPOGRAPHY_PROPERTY_FORBIDDEN")]
    [InlineData("{\"typographyScale\":0.5}", "TYPOGRAPHY_SCALE_RANGE")]
    [InlineData("{\"typographyScale\":3.5}", "TYPOGRAPHY_SCALE_RANGE")]
    [InlineData("{\"typographyScale\":1.25}", "TYPOGRAPHY_SCALE_RANGE")]
    [InlineData("{\"typographyScale\":\"big\"}", "TYPOGRAPHY_SCALE_RANGE")]
    [InlineData("{\"colors\":{\"danger\":\"#ff0000\"}}", "UNSUPPORTED_PROPERTY")]
    [InlineData("{\"colors\":{\"primary\":\"red\"}}", "INVALID")]
    [InlineData("{\"density\":\"huge\"}", "INVALID")]
    [InlineData("{\"customCss\":\"a{}\"}", "UNSUPPORTED_PROPERTY")]
    public void Tenant_theme_overrides_accept_only_the_permitted_surface(string json, string code)
    {
        var errors = AdminExperienceOverrideRules.ValidateShape(Json(json), null);
        Assert.Contains(errors, error => error.Code == code);
    }

    [Theory]
    [InlineData("{\"typographyScale\":0.6}")]
    [InlineData("{\"typographyScale\":1.0}")]
    [InlineData("{\"typographyScale\":3.0}")]
    [InlineData("{\"typographyScale\":1.5,\"density\":\"compact\",\"colors\":{\"primary\":\"#0b5fff\",\"accent\":\"#22AA66\"}}")]
    public void Tenant_theme_overrides_accept_the_permitted_values(string json)
        => Assert.Empty(AdminExperienceOverrideRules.ValidateShape(Json(json), null));

    [Fact]
    public void Tenant_treatment_overrides_are_limited_to_mode_and_slot()
    {
        Assert.Empty(AdminExperienceOverrideRules.ValidateShape(null, Json("{\"mode\":\"dark\",\"activeSlot\":\"b\"}")));
        Assert.NotEmpty(AdminExperienceOverrideRules.ValidateShape(null, Json("{\"mode\":\"sepia\"}")));
        Assert.NotEmpty(AdminExperienceOverrideRules.ValidateShape(null, Json("{\"surface\":{\"kind\":\"glass\"}}")));
    }

    [Fact]
    public void Color_override_must_stay_readable_against_the_theme_foreground()
    {
        var theme = Theme(primaryForeground: "#ffffff");
        Assert.Empty(AdminExperienceOverrideRules.ValidateAgainstTheme(Json("{\"colors\":{\"primary\":\"#0b3d91\"}}"), theme));
        var errors = AdminExperienceOverrideRules.ValidateAgainstTheme(Json("{\"colors\":{\"primary\":\"#f5f5f5\"}}"), theme);
        Assert.Contains(errors, error => error.Code == "OVERRIDE_CONTRAST");
    }

    [Fact]
    public void Typography_scale_helper_matches_the_documented_contract()
    {
        Assert.Equal(1.0, AdminRuntimeContract.TypographyScaleDefault);
        Assert.Equal(0.6, AdminRuntimeContract.TypographyScaleMin);
        Assert.Equal(3.0, AdminRuntimeContract.TypographyScaleMax);
        Assert.Equal(0.1, AdminRuntimeContract.TypographyScaleStep);
        Assert.True(AdminRuntimeContract.IsTypographyScale(2.3));
        Assert.False(AdminRuntimeContract.IsTypographyScale(double.NaN));
        Assert.False(AdminRuntimeContract.IsTypographyScale(0.55));
    }
}
