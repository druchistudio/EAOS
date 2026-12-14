using EAOS.Contracts.Metadata;

namespace EAOS.Contracts.Tests;

public class EntityFormPresentationTests
{
    [Fact]
    public void Omitted_presentation_keeps_existing_entity_validation()
    {
        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", MetadataSamples.Invoice())));
        Assert.True(result.IsValid);
        Assert.Null(result.NormalizedSet!.Definitions[0].Entity!.FormPresentation);
    }

    [Fact]
    public void Rejects_invalid_dimensions_secrets_and_unsupported_versions()
    {
        var entity = MetadataSamples.Invoice();
        entity.FormPresentation = new EntityFormPresentationMetadata
        {
            SchemaVersion = 2,
            Extensions = new Dictionary<string, string> { ["accessToken"] = "secret" },
            Create = new OperationFormPresentation
            {
                Window = new WorkspaceWindowMetadata { Width = 100, MinWidth = 600 },
                PlatformOverrides = new PlatformPresentationOverrides
                {
                    Web = new OperationFormPresentation
                    {
                        Target = FormPresentationTarget.Sdi,
                        PlatformOverrides = new PlatformPresentationOverrides(),
                    },
                },
                Mobile = new MobilePresentationMetadata { InformationBar = InformationBarChrome.Expanded },
            },
        };

        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", entity)));
        Assert.False(result.IsValid);
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.UnsupportedSchema);
        Assert.Contains(result.Diagnostics, item => item.Code == MetadataDiagnosticCode.ProhibitedOverride && item.Path.Contains("accessToken", StringComparison.Ordinal));
        Assert.Contains(result.Diagnostics, item => item.Path.EndsWith(".width", StringComparison.Ordinal));
        Assert.Contains(result.Diagnostics, item => item.Path.Contains("platformOverrides.web.target", StringComparison.Ordinal));
        Assert.Contains(result.Diagnostics, item => item.Path.EndsWith("mobile.informationBar", StringComparison.Ordinal));
    }

    [Fact]
    public void Operation_settings_override_entity_defaults_and_hidden_is_explicit()
    {
        var resolved = EntityPresentationResolver.Resolve(new PresentationResolutionRequest
        {
            Operation = EntityFormOperation.Create,
            Platform = PresentationPlatform.Web,
            Entity = new EntityFormPresentationMetadata
            {
                Defaults = new OperationFormPresentation
                {
                    Mode = FormPresentationMode.Workspace,
                    Chrome = new FormChromeMetadata { InformationBar = InformationBarChrome.Compact, Sidebar = SidebarChrome.Expanded },
                },
                Create = new OperationFormPresentation
                {
                    Chrome = new FormChromeMetadata { InformationBar = InformationBarChrome.Hidden },
                },
            },
        });

        Assert.Equal(InformationBarChrome.Hidden, resolved.InformationBar);
        Assert.Equal("operation", resolved.InformationBarSource);
        Assert.True(resolved.InformationBarExplicitlyHidden);
        Assert.Equal(SidebarChrome.Expanded, resolved.Sidebar);
        Assert.Equal("entity", resolved.SidebarSource);
        Assert.False(resolved.MetadataGrantsPermission);
        Assert.False(resolved.WindowSizingApplied);
        Assert.False(resolved.AttemptsBrowserResize);
    }

    [Fact]
    public void Platform_override_wins_and_popup_does_not_apply_window_size()
    {
        var window = new WorkspaceWindowMetadata
        {
            State = WorkspaceWindowState.Normal,
            SizeProfile = WorkspaceSizeProfile.Compact,
            Width = 750,
            Height = 550,
        };
        var metadata = new EntityFormPresentationMetadata
        {
            Defaults = new OperationFormPresentation
            {
                Mode = FormPresentationMode.Workspace,
                Window = window,
                PlatformOverrides = new PlatformPresentationOverrides
                {
                    Web = new OperationFormPresentation { Window = new WorkspaceWindowMetadata { State = WorkspaceWindowState.Maximized } },
                    Desktop = new OperationFormPresentation { Window = new WorkspaceWindowMetadata { State = WorkspaceWindowState.Normal, SizeProfile = WorkspaceSizeProfile.Compact, Width = 750, Height = 550 } },
                },
            },
        };

        var web = EntityPresentationResolver.Resolve(new PresentationResolutionRequest
        {
            Platform = PresentationPlatform.Web,
            Entity = metadata,
            WorkArea = new DisplayWorkArea(0, 0, 1440, 900),
        });
        Assert.Equal("fill", web.Layout);
        Assert.Equal(0, web.Width);
        Assert.False(web.AttemptsBrowserResize);

        var desktop = EntityPresentationResolver.Resolve(new PresentationResolutionRequest
        {
            Platform = PresentationPlatform.Desktop,
            Entity = metadata,
            WorkArea = new DisplayWorkArea(0, 0, 1920, 1080),
        });
        Assert.Equal(750, desktop.Width);
        Assert.Equal(550, desktop.Height);
        Assert.False(desktop.Maximized);
        Assert.True(desktop.WindowSizingApplied);

        var popup = EntityPresentationResolver.Resolve(new PresentationResolutionRequest
        {
            Platform = PresentationPlatform.Desktop,
            Entity = new EntityFormPresentationMetadata
            {
                Create = new OperationFormPresentation { Mode = FormPresentationMode.Popup, Window = window },
            },
            WorkArea = new DisplayWorkArea(0, 0, 1920, 1080),
        });
        Assert.Equal(FormPresentationMode.Popup, popup.Mode);
        Assert.Equal("popup", popup.Layout);
        Assert.False(popup.WindowSizingApplied);
        Assert.Equal(0, popup.Width);
        Assert.Equal(0, popup.ContentWidth);
    }

    [Fact]
    public void Auto_profile_uses_more_than_field_count_and_remember_rejects_offscreen_state()
    {
        var manyFields = EntityPresentationResolver.ResolveProfile(WorkspaceSizeProfile.Auto, new FormComplexityHint(40, 1, 1, 0, false, 1));
        var grid = EntityPresentationResolver.ResolveProfile(WorkspaceSizeProfile.Auto, new FormComplexityHint(2, 1, 1, 1, false, 1));
        Assert.Equal(WorkspaceSizeProfile.Standard, manyFields);
        Assert.Equal(WorkspaceSizeProfile.Large, grid);

        var work = new DisplayWorkArea(0, 0, 1600, 1000);
        var restored = EntityPresentationResolver.Resolve(new PresentationResolutionRequest
        {
            Platform = PresentationPlatform.Desktop,
            Entity = WorkspaceEntity(remember: true, state: WorkspaceWindowState.Remember),
            WorkArea = work,
            Remembered = new RememberedWindowState(false, 40, 40, 800, 600),
        });
        Assert.True(restored.RememberedStateRestored);
        Assert.Equal(800, restored.Width);

        var offscreen = EntityPresentationResolver.Resolve(new PresentationResolutionRequest
        {
            Platform = PresentationPlatform.Desktop,
            Entity = WorkspaceEntity(remember: true, state: WorkspaceWindowState.Remember),
            WorkArea = work,
            Remembered = new RememberedWindowState(false, 2000, 40, 800, 600),
            Complexity = FormComplexityHint.Simple,
        });
        Assert.False(offscreen.RememberedStateRestored);
        Assert.Equal(WorkspaceSizeProfile.Compact, offscreen.SizeProfile);
        Assert.Equal(750, offscreen.Width);
    }

    [Fact]
    public void Authorization_ignores_browser_tenant_and_presentation_and_isolates_drafts()
    {
        var trusted = new TrustedServerContext("tenant-a", "druchi-commerce", "instance-a", "user-a");
        var granted = new HashSet<string> { "Customer:edit" };
        var denied = EntityOperationAuthorizer.Authorize(
            trusted,
            new ClientSuppliedContext("tenant-b", "druchi-commerce", null),
            new EntityOperationAuthorizationRequest("Customer", EntityFormOperation.Edit, "c-1"),
            granted);
        Assert.False(denied.Allowed);

        var allowed = EntityOperationAuthorizer.AuthorizeRestore(
            trusted,
            new ClientSuppliedContext(null, null, null),
            new EntityOperationAuthorizationRequest("Customer", EntityFormOperation.Edit, "c-1"),
            granted);
        Assert.True(allowed.Allowed);
        Assert.Equal("tenant-a", allowed.TenantId);

        var token = EntityOperationAuthorizer.Authorize(
            trusted,
            new ClientSuppliedContext(null, null, "header.payload.sig"),
            new EntityOperationAuthorizationRequest("Customer", EntityFormOperation.Edit, "c-1"),
            granted);
        Assert.False(token.Allowed);

        var missing = EntityOperationAuthorizer.Authorize(
            trusted,
            null,
            new EntityOperationAuthorizationRequest("Customer", EntityFormOperation.View, null),
            new HashSet<string> { "*" });
        Assert.False(missing.Allowed);

        var ours = EntityOperationAuthorizer.DraftStorageKey("tenant-a", "user-a", "instance-a", "form-1");
        var theirs = EntityOperationAuthorizer.DraftStorageKey("tenant-b", "user-a", "instance-a", "form-1");
        Assert.True(EntityOperationAuthorizer.DraftKeyBelongsToTenant(ours, "tenant-a"));
        Assert.False(EntityOperationAuthorizer.DraftKeyBelongsToTenant(theirs, "tenant-a"));
    }

    private static EntityFormPresentationMetadata WorkspaceEntity(bool remember, WorkspaceWindowState state) => new()
    {
        Create = new OperationFormPresentation
        {
            Mode = FormPresentationMode.Workspace,
            Window = new WorkspaceWindowMetadata
            {
                State = state,
                SizeProfile = WorkspaceSizeProfile.Auto,
                RememberState = remember,
            },
        },
    };
}
