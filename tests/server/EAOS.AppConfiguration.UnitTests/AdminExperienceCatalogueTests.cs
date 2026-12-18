using EAOS.SaaSManagement.AdminExperience;
using EAOS.SaaSManagement.AppConfiguration;
using static EAOS.AppConfiguration.UnitTests.AdminExperienceFixtures;

namespace EAOS.AppConfiguration.UnitTests;

public sealed class AdminExperienceCatalogueTests
{
    private const string Template = AdminExperienceAssetTypes.Template;
    private const string Theme = AdminExperienceAssetTypes.Theme;
    private const string Treatment = AdminExperienceAssetTypes.VisualTreatment;
    private static CancellationToken Ct => CancellationToken.None;

    // -- Lifecycle ----------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Version_moves_through_every_lifecycle_state_in_order()
    {
        var h = new AdminExperienceHarness();
        var created = await h.CreateAsync(Template, "finance-classic", Template());
        Assert.Equal(201, created.Status);
        Assert.Equal("Draft", created.Body!.Value.GetProperty("status").GetString());
        var id = VersionId(created);

        var submitted = await h.Service.SubmitAsync(h.Author, Template, "finance-classic", id, Token(created), Ct);
        Assert.Equal("Submitted", submitted.Body!.Value.GetProperty("status").GetString());
        var validated = await h.Service.ValidateAsync(h.Reviewer, Template, "finance-classic", id, Token(submitted), Ct);
        Assert.Equal("Validated", validated.Body!.Value.GetProperty("version").GetProperty("status").GetString());
        var published = await h.Service.PublishAsync(h.Publisher, Template, "finance-classic", id, Token(validated), new PublishRequest("Platform", null), Ct);
        Assert.Equal("Published", published.Body!.Value.GetProperty("status").GetString());
        var deprecated = await h.Service.DeprecateAsync(h.Publisher, Template, "finance-classic", id, Token(published), new LifecycleRequest(null, "superseded"), Ct);
        Assert.Equal("Deprecated", deprecated.Body!.Value.GetProperty("status").GetString());
        var retired = await h.Service.RetireAsync(h.Publisher, Template, "finance-classic", id, Token(deprecated), new LifecycleRequest(null, null), Ct);
        Assert.Equal("Retired", retired.Body!.Value.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Cannot_skip_validation_before_publish()
    {
        var h = new AdminExperienceHarness();
        var created = await h.CreateAsync(Template, "finance-classic", Template());
        var id = VersionId(created);
        var submitted = await h.Service.SubmitAsync(h.Author, Template, "finance-classic", id, Token(created), Ct);
        var result = await h.Service.PublishAsync(h.Publisher, Template, "finance-classic", id, Token(submitted), new PublishRequest("Platform", null), Ct);
        Assert.Equal(409, result.Status);
        Assert.Equal("INVALID_TRANSITION", result.Code);
    }

    [Fact]
    public async Task Invalid_document_fails_validation_and_cannot_publish()
    {
        var h = new AdminExperienceHarness();
        var created = await h.CreateAsync(Template, "bad-template", Json("{\"schemaVersion\":1,\"layoutTemplateId\":\"nope\"}"));
        var id = VersionId(created);
        var submitted = await h.Service.SubmitAsync(h.Author, Template, "bad-template", id, Token(created), Ct);
        var validated = await h.Service.ValidateAsync(h.Reviewer, Template, "bad-template", id, Token(submitted), Ct);
        Assert.False(validated.Body!.Value.GetProperty("ok").GetBoolean());
        Assert.Equal("ValidationFailed", validated.Body!.Value.GetProperty("version").GetProperty("status").GetString());
        Assert.Contains(validated.Body!.Value.GetProperty("issues").EnumerateArray(), issue => issue.GetProperty("code").GetString() == "LAYOUT_UNREGISTERED");

        var publish = await h.Service.PublishAsync(h.Publisher, Template, "bad-template", id, Token(validated), new PublishRequest("Platform", null), Ct);
        Assert.Equal(409, publish.Status);
    }

    [Fact]
    public async Task Author_can_preview_diagnostics_on_a_draft_without_changing_status()
    {
        var h = new AdminExperienceHarness();
        var created = await h.CreateAsync(Template, "preview-me", Json("{\"schemaVersion\":1,\"layoutTemplateId\":\"nope\"}"));
        var check = await h.Service.ValidateAsync(h.Author, Template, "preview-me", VersionId(created), Token(created), Ct);
        Assert.False(check.Body!.Value.GetProperty("persisted").GetBoolean());
        Assert.Equal("Draft", check.Body!.Value.GetProperty("version").GetProperty("status").GetString());
    }

    [Fact]
    public async Task Published_version_is_immutable()
    {
        var h = new AdminExperienceHarness();
        var id = await h.PublishNewAsync(Template, "finance-classic", Template());
        var read = await h.Service.GetVersionAsync(h.Author, Template, "finance-classic", id, null, null, Ct);
        var update = await h.Service.UpdateDraftAsync(h.Author, Template, "finance-classic", id, Token(read), new UpdateDraftRequest("Changed", null, Template("compact-sidebar"), null, null), Ct);
        Assert.Equal(409, update.Status);
        Assert.Equal("IMMUTABLE", update.Code);
        var delete = await h.Service.DeleteDraftAsync(h.Author, Template, "finance-classic", id, Token(read), Ct);
        Assert.Equal(409, delete.Status);
        var after = await h.Service.GetVersionAsync(h.Author, Template, "finance-classic", id, null, null, Ct);
        Assert.Equal(read.Body!.Value.GetProperty("checksum").GetString(), after.Body!.Value.GetProperty("checksum").GetString());
    }

    [Fact]
    public async Task The_store_rejects_a_change_to_a_published_document()
    {
        var h = new AdminExperienceHarness();
        var id = await h.PublishNewAsync(Template, "finance-classic", Template());
        var row = await h.Store.FindVersionAsync(Owner, id, Ct);
        row!.Document = "{\"tampered\":true}";
        var change = new AdminExperienceChange();
        change.VersionsUpdated.Add(row);
        await Assert.ThrowsAsync<InvalidOperationException>(() => h.Store.CommitAsync(Owner, change, Ct));
    }

    [Fact]
    public async Task Changes_are_made_in_a_new_version_that_leaves_the_published_one_untouched()
    {
        var h = new AdminExperienceHarness();
        var first = await h.PublishNewAsync(Template, "finance-classic", Template());
        var draft = await h.NewVersionAsync(Template, "finance-classic", "minor");
        Assert.Equal("1.1.0", draft.Body!.Value.GetProperty("version").GetString());
        var second = await h.AdvanceAsync(Template, "finance-classic", draft);
        Assert.NotEqual(first, second);

        var asset = await h.Service.GetAssetAsync(h.Author, Template, "finance-classic", Ct);
        var versions = asset.Body!.Value.GetProperty("versions").EnumerateArray().Select(item => item.GetProperty("version").GetString()!).ToArray();
        Assert.Equal(["1.1.0", "1.0.0"], versions);
    }

    [Fact]
    public async Task Only_one_draft_can_be_open_per_asset()
    {
        var h = new AdminExperienceHarness();
        await h.PublishNewAsync(Template, "finance-classic", Template());
        Assert.True((await h.NewVersionAsync(Template, "finance-classic")).Ok);
        var second = await h.NewVersionAsync(Template, "finance-classic");
        Assert.Equal(409, second.Status);
        Assert.Equal("DRAFT_EXISTS", second.Code);
    }

    [Fact]
    public async Task Duplicate_asset_key_is_rejected()
    {
        var h = new AdminExperienceHarness();
        await h.CreateAsync(Template, "finance-classic", Template());
        var again = await h.CreateAsync(Template, "finance-classic", Template());
        Assert.Equal(409, again.Status);
    }

    [Fact]
    public async Task Draft_edit_resets_validation_and_requires_the_current_etag()
    {
        var h = new AdminExperienceHarness();
        var created = await h.CreateAsync(Template, "finance-classic", Template());
        var id = VersionId(created);
        var missing = await h.Service.UpdateDraftAsync(h.Author, Template, "finance-classic", id, null, new UpdateDraftRequest("New name", null, null, null, null), Ct);
        Assert.Equal(428, missing.Status);
        var updated = await h.Service.UpdateDraftAsync(h.Author, Template, "finance-classic", id, Token(created), new UpdateDraftRequest("New name", null, Template("compact-sidebar"), null, null), Ct);
        Assert.True(updated.Ok);
        var stale = await h.Service.UpdateDraftAsync(h.Author, Template, "finance-classic", id, Token(created), new UpdateDraftRequest("Stale", null, null, null, null), Ct);
        Assert.Equal(412, stale.Status);
    }

    [Fact]
    public async Task Server_owns_theme_identity_fields()
    {
        var h = new AdminExperienceHarness();
        var created = await h.CreateAsync(Theme, "harbor", Json(Theme().GetRawText().Replace("\"ownerId\":\"platform\"", "\"ownerId\":\"someone-else\"").Replace("\"themeId\":\"harbor\"", "\"themeId\":\"other\"")));
        var document = created.Body!.Value.GetProperty("document");
        Assert.Equal("harbor", document.GetProperty("themeId").GetString());
        Assert.Equal("platform", document.GetProperty("ownerId").GetString());
        Assert.Equal(1, document.GetProperty("themeVersion").GetInt32());
    }

    [Fact]
    public async Task Theme_can_only_reference_a_published_treatment()
    {
        var h = new AdminExperienceHarness();
        var treatment = await h.CreateAsync(Treatment, "calm-treatment", Treatment());
        var draftId = VersionId(treatment);
        var reference = new[] { new AdminAssetReference(Treatment, "calm-treatment", draftId) };
        var created = await h.CreateAsync(Theme, "harbor", Theme(), references: reference);
        var submitted = await h.Service.SubmitAsync(h.Author, Theme, "harbor", VersionId(created), Token(created), Ct);
        var validated = await h.Service.ValidateAsync(h.Reviewer, Theme, "harbor", VersionId(created), Token(submitted), Ct);
        Assert.Contains(validated.Body!.Value.GetProperty("issues").EnumerateArray(), issue => issue.GetProperty("code").GetString() == "REFERENCE_NOT_PUBLISHED");

        var wrongType = await h.CreateAsync(Template, "finance-classic", Template(), references: [new AdminAssetReference(Treatment, "calm-treatment", draftId)]);
        var wrongSubmitted = await h.Service.SubmitAsync(h.Author, Template, "finance-classic", VersionId(wrongType), Token(wrongType), Ct);
        var wrongValidated = await h.Service.ValidateAsync(h.Reviewer, Template, "finance-classic", VersionId(wrongType), Token(wrongSubmitted), Ct);
        Assert.Contains(wrongValidated.Body!.Value.GetProperty("issues").EnumerateArray(), issue => issue.GetProperty("code").GetString() == "REFERENCE_TYPE");
    }

    [Fact]
    public async Task Runtime_incompatible_version_cannot_be_validated()
    {
        var h = new AdminExperienceHarness();
        var created = await h.Service.CreateAssetAsync(h.Author, new CreateAssetRequest(Template, "future-layout", "Future", "Needs a newer shell", Template(), new AdminCompatibility("9.0.0", null), null), Ct);
        var submitted = await h.Service.SubmitAsync(h.Author, Template, "future-layout", VersionId(created), Token(created), Ct);
        var validated = await h.Service.ValidateAsync(h.Reviewer, Template, "future-layout", VersionId(created), Token(submitted), Ct);
        Assert.Contains(validated.Body!.Value.GetProperty("issues").EnumerateArray(), issue => issue.GetProperty("code").GetString() == "RUNTIME_INCOMPATIBLE");
    }

    [Fact]
    public async Task Publication_scope_must_be_explicit()
    {
        var h = new AdminExperienceHarness();
        var created = await h.CreateAsync(Template, "finance-classic", Template());
        var id = VersionId(created);
        var submitted = await h.Service.SubmitAsync(h.Author, Template, "finance-classic", id, Token(created), Ct);
        var validated = await h.Service.ValidateAsync(h.Reviewer, Template, "finance-classic", id, Token(submitted), Ct);
        foreach (var request in new[] { new PublishRequest(null, null), new PublishRequest("Applications", []), new PublishRequest("Restricted", []), new PublishRequest("Platform", ["commerce"]), new PublishRequest("Everything", null) })
        {
            var result = await h.Service.PublishAsync(h.Publisher, Template, "finance-classic", id, Token(validated), request, Ct);
            Assert.Equal(400, result.Status);
        }
    }

    [Fact]
    public async Task Separation_of_duties_can_be_enforced()
    {
        var h = new AdminExperienceHarness(new AdminExperienceOptions(RequireSeparationOfDuties: true));
        var author = Actor("both", AdminExperienceRoles.Author, AdminExperienceRoles.Publisher);
        var created = await h.Service.CreateAssetAsync(author, new CreateAssetRequest(Template, "finance-classic", "Finance", "Finance layout", Template(), null, null), Ct);
        var submitted = await h.Service.SubmitAsync(author, Template, "finance-classic", VersionId(created), Token(created), Ct);
        var validated = await h.Service.ValidateAsync(author, Template, "finance-classic", VersionId(created), Token(submitted), Ct);
        var publish = await h.Service.PublishAsync(author, Template, "finance-classic", VersionId(created), Token(validated), new PublishRequest("Platform", null), Ct);
        Assert.Equal(403, publish.Status);
        Assert.Equal("SEPARATION_OF_DUTIES", publish.Code);
    }

    // -- Authorization ------------------------------------------------------------------------------------------------

    [Fact]
    public async Task Each_action_is_denied_without_its_permission_and_the_denial_is_audited()
    {
        var h = new AdminExperienceHarness();
        var created = await h.CreateAsync(Template, "finance-classic", Template());
        var id = VersionId(created);

        Assert.Equal(403, (await h.CreateAsync(Template, "other-one", Template(), h.Reviewer)).Status);
        Assert.Equal(403, (await h.CreateAsync(Template, "other-two", Template(), h.Consumer)).Status);
        Assert.Equal(403, (await h.Service.SubmitAsync(h.Reviewer, Template, "finance-classic", id, Token(created), Ct)).Status);
        Assert.Equal(403, (await h.Service.PublishAsync(h.Author, Template, "finance-classic", id, Token(created), new PublishRequest("Platform", null), Ct)).Status);
        Assert.Equal(403, (await h.Service.DeprecateAsync(h.Author, Template, "finance-classic", id, Token(created), new LifecycleRequest(null, null), Ct)).Status);
        Assert.Equal(403, (await h.Service.RetireAsync(h.Reviewer, Template, "finance-classic", id, Token(created), new LifecycleRequest(null, null), Ct)).Status);
        Assert.Equal(403, (await h.Service.ReadAuditAsync(h.Author, new AdminExperienceAuditQuery(null, null, null, null, 1, 20), Ct)).Status);
        Assert.Equal(403, (await h.Service.ListAssetsAsync(h.Nobody, null, Ct)).Status);
        Assert.Equal(403, (await h.Service.GetImmutableDocumentAsync(h.Nobody, id, null, null, Ct)).Status);

        var audit = await h.Service.ReadAuditAsync(h.Auditor, new AdminExperienceAuditQuery(null, null, null, null, 1, 50), Ct);
        var denied = audit.Body!.Value.GetProperty("items").EnumerateArray().Count(item => item.GetProperty("outcome").GetString() == "Denied");
        Assert.True(denied >= 8);
    }

    [Fact]
    public async Task Policy_changes_need_the_matching_permission()
    {
        var h = new AdminExperienceHarness();
        var templateId = await h.PublishNewAsync(Template, "finance-classic", Template(), "Applications", ["commerce"]);
        var request = new PolicyRequest(new AdminAssetRef("finance-classic", templateId), null, null, null, null, false, false, false, false);
        Assert.Equal(403, (await h.SetPolicyAsync("commerce", request, actor: h.Publisher)).Status);
        Assert.Equal(403, (await h.SetPolicyAsync("commerce", request, actor: h.Author)).Status);
        Assert.True((await h.SetPolicyAsync("commerce", request, actor: h.Administrator)).Ok);

        var availability = request with { AllowedTemplates = [new AdminAssetRef("finance-classic", null)], AllowTenantTemplateSelection = true };
        var policy = await h.ReloadPolicyAsync("commerce");
        var defaultsOnly = Actor("defaults", AdminExperienceRoles.Consumer, "AdminExperienceDefaultsOnly");
        Assert.Equal(403, (await h.SetPolicyAsync("commerce", availability, Token(policy), defaultsOnly)).Status);
    }

    [Fact]
    public async Task Drafts_are_visible_to_their_author_and_to_reviewers_only()
    {
        var h = new AdminExperienceHarness();
        var created = await h.CreateAsync(Template, "finance-classic", Template());
        var id = VersionId(created);
        Assert.True((await h.Service.GetVersionAsync(h.Author, Template, "finance-classic", id, null, null, Ct)).Ok);
        Assert.True((await h.Service.GetVersionAsync(h.Reviewer, Template, "finance-classic", id, null, null, Ct)).Ok);
        Assert.Equal(404, (await h.Service.GetVersionAsync(h.Consumer, Template, "finance-classic", id, null, null, Ct)).Status);
        Assert.Equal(404, (await h.Service.GetVersionAsync(h.Auditor, Template, "finance-classic", id, null, null, Ct)).Status);
        var listed = await h.Service.ListDraftsAsync(h.Consumer, Ct);
        Assert.Equal(0, listed.Body!.Value.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Another_author_cannot_change_a_draft()
    {
        var h = new AdminExperienceHarness();
        var created = await h.CreateAsync(Template, "finance-classic", Template());
        var other = Actor("author-two", AdminExperienceRoles.Author, AdminExperienceRoles.Reviewer);
        var result = await h.Service.UpdateDraftAsync(other, Template, "finance-classic", VersionId(created), Token(created), new UpdateDraftRequest("Taken over", null, null, null, null), Ct);
        Assert.Equal(403, result.Status);
    }

    [Fact]
    public async Task Catalogue_is_isolated_by_owner()
    {
        var h = new AdminExperienceHarness();
        await h.PublishNewAsync(Template, "finance-classic", Template());
        var stranger = new AdminExperienceActor("author", "another-owner", new HashSet<string>(AdminExperienceRoles.Permissions[AdminExperienceRoles.Administrator]));
        var list = await h.Service.ListAssetsAsync(stranger, null, Ct);
        Assert.Equal(0, list.Body!.Value.GetProperty("total").GetInt32());
        Assert.Equal(404, (await h.Service.GetAssetAsync(stranger, Template, "finance-classic", Ct)).Status);
    }

    // -- Publication scope --------------------------------------------------------------------------------------------

    [Fact]
    public async Task Application_catalogue_contains_only_what_policy_and_scope_allow()
    {
        var h = new AdminExperienceHarness();
        var commerce = await h.PublishNewAsync(Template, "commerce-only", Template(), "Applications", ["commerce"]);
        var academy = await h.PublishNewAsync(Template, "academy-only", Template("compact-sidebar"), "Applications", ["academy"]);
        var everywhere = await h.PublishNewAsync(Template, "everywhere", Template("workspace-layout"));
        await h.PublishNewAsync(Template, "unlisted", Template("horizontal-navigation"));
        var policy = await h.SetPolicyAsync("commerce", new PolicyRequest(new AdminAssetRef("everywhere", everywhere), null, [new AdminAssetRef("commerce-only", null)], null, null, true, false, false, false));
        Assert.True(policy.Ok, string.Join(';', policy.Errors.Select(item => item.Message)));

        var (_, catalogue) = await h.Service.GetApplicationCatalogueAsync(h.Consumer, "commerce", null, Ct);
        var keys = catalogue!.Items.Select(item => item.AssetKey).Order().ToArray();
        Assert.Equal(["commerce-only", "everywhere"], keys);

        // academy-only is not published to commerce, so even an explicit policy entry is refused.
        var refused = await h.SetPolicyAsync("commerce", new PolicyRequest(new AdminAssetRef("everywhere", everywhere), null, [new AdminAssetRef("academy-only", academy)], null, null, true, false, false, false), Token(policy));
        Assert.Equal(422, refused.Status);
        Assert.Contains(refused.Errors, error => error.Code == "NOT_PUBLISHED");
        Assert.NotEqual(commerce, academy);
    }

    [Fact]
    public async Task Restricted_versions_reach_only_the_named_tenants()
    {
        var h = new AdminExperienceHarness();
        var id = await h.PublishNewAsync(Template, "private-layout", Template(), "Restricted", ["tenant-1"]);
        Assert.True((await h.Service.GetVersionAsync(h.Consumer, Template, "private-layout", id, "commerce", "tenant-1", Ct)).Ok);
        Assert.Equal(404, (await h.Service.GetVersionAsync(h.Consumer, Template, "private-layout", id, "commerce", "tenant-2", Ct)).Status);
        Assert.Equal(404, (await h.Service.GetImmutableDocumentAsync(h.Consumer, id, "commerce", "tenant-2", Ct)).Status);
    }

    [Fact]
    public async Task Published_document_endpoint_is_marked_immutable_and_never_serves_drafts()
    {
        var h = new AdminExperienceHarness();
        var draft = await h.CreateAsync(Template, "finance-classic", Template());
        Assert.Equal(404, (await h.Service.GetImmutableDocumentAsync(h.Author, VersionId(draft), null, null, Ct)).Status);
        var id = await h.AdvanceAsync(Template, "finance-classic", draft);
        var document = await h.Service.GetImmutableDocumentAsync(h.Consumer, id, null, null, Ct);
        Assert.True(document.Immutable);
        Assert.NotNull(document.ETag);
    }

    // -- Defaults and availability ------------------------------------------------------------------------------------

    [Fact]
    public async Task Publishing_a_new_version_does_not_change_application_defaults()
    {
        var h = new AdminExperienceHarness();
        var v1 = await h.PublishNewAsync(Template, "finance-classic", Template());
        var policy = await h.SetPolicyAsync("commerce", new PolicyRequest(new AdminAssetRef("finance-classic", v1), null, null, null, null, false, false, false, false));
        Assert.True(policy.Ok);

        var draft = await h.NewVersionAsync(Template, "finance-classic", "major");
        var v2 = await h.AdvanceAsync(Template, "finance-classic", draft);
        Assert.NotEqual(v1, v2);

        var after = await h.ReloadPolicyAsync("commerce");
        Assert.Equal(v1, after.Body!.Value.GetProperty("defaultTemplate").GetProperty("versionId").GetGuid());
        Assert.Equal(policy.ETag, after.ETag);
    }

    [Fact]
    public async Task A_default_must_be_one_exact_published_version()
    {
        var h = new AdminExperienceHarness();
        var draft = await h.CreateAsync(Template, "finance-classic", Template());
        var noVersion = await h.SetPolicyAsync("commerce", new PolicyRequest(new AdminAssetRef("finance-classic", null), null, null, null, null, false, false, false, false));
        Assert.Contains(noVersion.Errors, error => error.Code == "VERSION_REQUIRED");
        var unpublished = await h.SetPolicyAsync("commerce", new PolicyRequest(new AdminAssetRef("finance-classic", VersionId(draft)), null, null, null, null, false, false, false, false));
        Assert.Equal(422, unpublished.Status);
        Assert.Contains(unpublished.Errors, error => error.Code == "NOT_PUBLISHED");
        var restricted = await h.PublishNewAsync(Template, "private-layout", Template("compact-sidebar"), "Restricted", ["tenant-1"]);
        var scoped = await h.SetPolicyAsync("commerce", new PolicyRequest(new AdminAssetRef("private-layout", restricted), null, null, null, null, false, false, false, false));
        Assert.Contains(scoped.Errors, error => error.Code == "SCOPE_EXCLUDED");
    }

    [Fact]
    public async Task Policy_cannot_enable_a_capability_the_assets_do_not_support()
    {
        var h = new AdminExperienceHarness();
        var theme = await h.PublishNewAsync(Theme, "harbor", Theme());
        var result = await h.SetPolicyAsync("commerce", new PolicyRequest(null, new AdminAssetRef("harbor", theme), null, null, null, false, false, true, false));
        Assert.Equal(422, result.Status);
        Assert.Contains(result.Errors, error => error.Code == "CAPABILITY_UNSUPPORTED" && error.Field == "allowTenantTreatmentCustomization");
        var user = await h.SetPolicyAsync("commerce", new PolicyRequest(null, null, null, null, null, false, false, false, true));
        Assert.Contains(user.Errors, error => error.Field == "allowUserOverride");
    }

    [Fact]
    public async Task Deprecating_or_retiring_a_default_requires_a_replacement_and_repoints_the_policy()
    {
        var h = new AdminExperienceHarness();
        var v1 = await h.PublishNewAsync(Template, "finance-classic", Template());
        var draft = await h.NewVersionAsync(Template, "finance-classic", "minor");
        var v2 = await h.AdvanceAsync(Template, "finance-classic", draft);
        Assert.True((await h.SetPolicyAsync("commerce", new PolicyRequest(new AdminAssetRef("finance-classic", v1), null, null, null, null, false, false, false, false))).Ok);

        var current = await h.Service.GetVersionAsync(h.Publisher, Template, "finance-classic", v1, null, null, Ct);
        var blocked = await h.Service.DeprecateAsync(h.Publisher, Template, "finance-classic", v1, Token(current), new LifecycleRequest(null, null), Ct);
        Assert.Equal(409, blocked.Status);
        Assert.Equal("DEFAULT_IN_USE", blocked.Code);

        var ok = await h.Service.DeprecateAsync(h.Publisher, Template, "finance-classic", v1, Token(current), new LifecycleRequest(v2, "superseded"), Ct);
        Assert.True(ok.Ok, ok.Detail);
        var policy = await h.ReloadPolicyAsync("commerce");
        Assert.Equal(v2, policy.Body!.Value.GetProperty("defaultTemplate").GetProperty("versionId").GetGuid());
    }

    [Fact]
    public async Task Lifecycle_actions_are_audited_with_actor_and_scope()
    {
        var h = new AdminExperienceHarness();
        await h.PublishNewAsync(Template, "finance-classic", Template(), "Applications", ["commerce", "academy"]);
        var audit = await h.Service.ReadAuditAsync(h.Auditor, new AdminExperienceAuditQuery(Template, "finance-classic", null, null, 1, 50), Ct);
        var actions = audit.Body!.Value.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("action").GetString()).ToArray();
        Assert.Contains("draft.created", actions);
        Assert.Contains("version.submitted", actions);
        Assert.Contains("version.validated", actions);
        Assert.Contains("version.published", actions);
        var published = audit.Body!.Value.GetProperty("items").EnumerateArray().First(item => item.GetProperty("action").GetString() == "version.published");
        Assert.Equal("publisher", published.GetProperty("actorId").GetString());
        Assert.Equal("Applications: academy, commerce", published.GetProperty("scope").GetString());
    }

    // -- Seeding ------------------------------------------------------------------------------------------------------

    [Fact]
    public async Task System_templates_are_seeded_once_and_never_overwritten()
    {
        var h = new AdminExperienceHarness();
        Assert.Equal(4, await h.Service.SeedSystemTemplatesAsync(Owner, Ct));
        Assert.Equal(0, await h.Service.SeedSystemTemplatesAsync(Owner, Ct));
        var list = await h.Service.ListAssetsAsync(h.Consumer, Template, Ct);
        Assert.Equal(4, list.Body!.Value.GetProperty("total").GetInt32());
        var keys = list.Body!.Value.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("assetKey").GetString()!).Order().ToArray();
        Assert.Equal(["classic-sidebar", "compact-sidebar", "horizontal-navigation", "workspace-layout"], keys);
    }

    [Fact]
    public async Task Seeded_templates_match_the_registered_layouts()
    {
        var h = new AdminExperienceHarness();
        await h.Service.SeedSystemTemplatesAsync(Owner, Ct);
        var (_, catalogue) = await h.Service.GetApplicationCatalogueAsync(h.Consumer, "commerce", null, Ct);
        Assert.Empty(catalogue!.Items); // Nothing is offered to an application until its policy says so.
        var item = await h.Service.GetAssetAsync(h.Consumer, Template, "compact-sidebar", Ct);
        var latest = item.Body!.Value.GetProperty("versions")[0];
        Assert.Equal("Published", latest.GetProperty("status").GetString());
        Assert.Equal("Platform", latest.GetProperty("scope").GetProperty("kind").GetString());
    }
}
