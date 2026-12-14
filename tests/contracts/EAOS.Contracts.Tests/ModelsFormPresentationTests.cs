using EAOS.Contracts.Metadata;

namespace EAOS.Contracts.Tests;

public class ModelsFormPresentationTests
{
    [Fact]
    public void Models_create_and_edit_resolve_independently_and_do_not_replace_other_entities()
    {
        var metadata = ModelsFormPresentationPolicy.Create();
        var diagnostics = new List<MetadataDiagnostic>();
        EntityFormPresentationValidator.Validate(metadata, "models", diagnostics);
        Assert.Empty(diagnostics);
        Assert.Equal(FormPresentationMode.Workspace, metadata.Create!.Mode);
        Assert.Equal(FormPresentationMode.Workspace, metadata.Edit!.Mode);
        Assert.Equal(WorkspaceWindowState.Maximized, metadata.Create.Window!.State);
        Assert.Equal(WorkspaceWindowState.Maximized, metadata.Edit.Window!.State);
        Assert.Equal(WorkspaceSizeProfile.Large, metadata.Create.Window.SizeProfile);
        Assert.Equal(WorkspaceSizeProfile.Large, metadata.Edit.Window.SizeProfile);
        Assert.Equal(InformationBarChrome.Hidden, metadata.Create.Chrome!.InformationBar);
        Assert.Equal(InformationBarChrome.Compact, metadata.Edit.Chrome!.InformationBar);
        Assert.Equal(InformationBarChrome.Hidden, metadata.Create.Mobile!.InformationBar);
        Assert.Equal(InformationBarChrome.Collapsible, metadata.Edit.Mobile!.InformationBar);
        Assert.Equal(WorkspaceReusePolicy.ReuseWorkspace, metadata.Create.ReusePolicy);
        Assert.False(metadata.Create.Window.RememberState);
        Assert.False(metadata.Edit.Window.RememberState);

        AssertResolved(metadata, EntityFormOperation.Create, PresentationPlatform.Web, "fill", InformationBarChrome.Hidden, InformationBarChrome.Hidden, VisibilityChrome.Visible, VisibilityChrome.Visible, false, false);
        AssertResolved(metadata, EntityFormOperation.Edit, PresentationPlatform.Web, "fill", InformationBarChrome.Compact, InformationBarChrome.Collapsible, VisibilityChrome.Visible, VisibilityChrome.Visible, false, false);
        AssertResolved(metadata, EntityFormOperation.Create, PresentationPlatform.Desktop, "maximized", InformationBarChrome.Hidden, InformationBarChrome.Hidden, VisibilityChrome.Visible, VisibilityChrome.Visible, true, true);
        AssertResolved(metadata, EntityFormOperation.Edit, PresentationPlatform.Desktop, "maximized", InformationBarChrome.Compact, InformationBarChrome.Collapsible, VisibilityChrome.Visible, VisibilityChrome.Visible, true, true);
        AssertResolved(metadata, EntityFormOperation.Create, PresentationPlatform.Mobile, "fullscreen", InformationBarChrome.Hidden, InformationBarChrome.Hidden, VisibilityChrome.Hidden, VisibilityChrome.Hidden, false, false);
        AssertResolved(metadata, EntityFormOperation.Edit, PresentationPlatform.Mobile, "fullscreen", InformationBarChrome.Compact, InformationBarChrome.Collapsible, VisibilityChrome.Hidden, VisibilityChrome.Hidden, false, false);

        var remembered = EntityPresentationResolver.Resolve(new PresentationResolutionRequest
        {
            Operation = EntityFormOperation.Create,
            Platform = PresentationPlatform.Desktop,
            Entity = metadata,
            WorkArea = new DisplayWorkArea(0, 0, 1920, 1080),
            Remembered = new RememberedWindowState(false, 20, 20, 800, 600),
        });
        Assert.False(remembered.RememberedStateRestored);
        Assert.Equal(WorkspaceWindowState.Maximized, remembered.RequestedState);
        Assert.True(remembered.Maximized);

        var view = EntityPresentationResolver.Resolve(new PresentationResolutionRequest
        {
            Operation = EntityFormOperation.View,
            Platform = PresentationPlatform.Desktop,
            Entity = metadata,
        });
        Assert.Equal(FormPresentationMode.Popup, view.Mode);
        Assert.Equal(0, view.Width);
        Assert.False(view.WindowSizingApplied);

        var untouched = MetadataSamples.Invoice();
        Assert.Null(untouched.FormPresentation);
        Assert.Equal("invoice", untouched.Id.Value);
        var omitted = EntityPresentationResolver.Resolve(new PresentationResolutionRequest
        {
            Operation = EntityFormOperation.Create,
            Platform = PresentationPlatform.Web,
        });
        Assert.Equal(FormPresentationMode.Popup, omitted.Mode);
        Assert.False(ModelsFormPresentationPolicy.AppliesTo("invoice"));
        Assert.False(ModelsFormPresentationPolicy.AppliesTo("Customer"));
        Assert.False(ModelsFormPresentationPolicy.AppliesTo("MODELS"));
        Assert.True(ModelsFormPresentationPolicy.AppliesTo("Models"));
        Assert.True(ModelsFormPresentationPolicy.AppliesTo("models"));
        Assert.True(ModelsFormPresentationPolicy.AppliesTo(ModelsFormPresentationPolicy.StudioAuthoringEntityId));
        Assert.False(ModelsFormPresentationPolicy.AppliesTo("product"));
    }

    [Fact]
    public void Models_policy_validates_on_an_existing_entity_contract_without_changing_that_entity()
    {
        var carrier = MetadataSamples.Invoice();
        carrier.FormPresentation = ModelsFormPresentationPolicy.Create();
        var result = MetadataSchemaValidator.Validate(MetadataSamples.PluginSet(MetadataSamples.EntityRecord("invoice-definition", carrier)));
        Assert.True(result.IsValid);
        var stored = result.NormalizedSet!.Definitions[0].Entity!;
        Assert.Equal("invoice", stored.Id.Value);
        Assert.Equal(FormPresentationMode.Workspace, stored.FormPresentation!.Create!.Mode);
        Assert.Equal(WorkspaceWindowState.Maximized, stored.FormPresentation.Edit!.Window!.State);
        Assert.Null(MetadataSamples.Invoice().FormPresentation);
    }

    [Fact]
    public void Models_policy_rejects_unsupported_values_and_does_not_grant_permission()
    {
        var broken = ModelsFormPresentationPolicy.Create();
        broken.Create!.Window!.State = (WorkspaceWindowState)99;
        broken.Edit!.Mobile!.InformationBar = InformationBarChrome.Expanded;
        var diagnostics = new List<MetadataDiagnostic>();
        EntityFormPresentationValidator.Validate(broken, "models", diagnostics);
        Assert.Contains(diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidCategory && item.Path.EndsWith(".state", StringComparison.Ordinal));
        Assert.Contains(diagnostics, item => item.Code == MetadataDiagnosticCode.InvalidCombination && item.Path.EndsWith("mobile.informationBar", StringComparison.Ordinal));

        var resolved = EntityPresentationResolver.Resolve(new PresentationResolutionRequest
        {
            Operation = EntityFormOperation.Edit,
            Platform = PresentationPlatform.Web,
            Entity = ModelsFormPresentationPolicy.Create(),
        });
        Assert.False(resolved.MetadataGrantsPermission);

        var trusted = new TrustedServerContext("tenant-a", "druchi-commerce", "instance-a", "user-a");
        var denied = EntityOperationAuthorizer.Authorize(
            trusted,
            null,
            new EntityOperationAuthorizationRequest(ModelsFormPresentationPolicy.WorkspaceEntityId, EntityFormOperation.Create, null),
            new HashSet<string>());
        Assert.False(denied.Allowed);

        var allowed = EntityOperationAuthorizer.Authorize(
            trusted,
            new ClientSuppliedContext("browser-tenant", null, null),
            new EntityOperationAuthorizationRequest(ModelsFormPresentationPolicy.WorkspaceEntityId, EntityFormOperation.Create, null),
            new HashSet<string> { "Models:create" });
        Assert.False(allowed.Allowed);

        var trustedGrant = EntityOperationAuthorizer.Authorize(
            trusted,
            null,
            new EntityOperationAuthorizationRequest(ModelsFormPresentationPolicy.StableEntityId, EntityFormOperation.Edit, "model-1"),
            new HashSet<string> { "models:edit" });
        Assert.True(trustedGrant.Allowed);
        Assert.Equal("tenant-a", trustedGrant.TenantId);
    }

    private static void AssertResolved(
        EntityFormPresentationMetadata metadata,
        EntityFormOperation operation,
        PresentationPlatform platform,
        string layout,
        InformationBarChrome informationBar,
        InformationBarChrome mobileInformationBar,
        VisibilityChrome breadcrumb,
        VisibilityChrome workspaceTabs,
        bool maximized,
        bool windowSizingApplied)
    {
        var resolved = EntityPresentationResolver.Resolve(new PresentationResolutionRequest
        {
            Operation = operation,
            Platform = platform,
            Entity = metadata,
            WorkArea = new DisplayWorkArea(0, 0, 1920, 1080),
        });
        Assert.Equal(FormPresentationMode.Workspace, resolved.Mode);
        Assert.Equal("operation", resolved.ModeSource);
        Assert.Equal(WorkspaceWindowState.Maximized, resolved.RequestedState);
        Assert.Equal(WorkspaceSizeProfile.Large, resolved.SizeProfile);
        Assert.Equal(layout, resolved.Layout);
        Assert.Equal(SidebarChrome.Hidden, resolved.Sidebar);
        Assert.Equal(ApplicationHeaderChrome.Compact, resolved.ApplicationHeader);
        Assert.Equal(informationBar, resolved.InformationBar);
        Assert.Equal(mobileInformationBar, resolved.MobileInformationBar);
        Assert.Equal(breadcrumb, resolved.Breadcrumb);
        Assert.Equal(workspaceTabs, resolved.WorkspaceTabs);
        Assert.Equal(maximized, resolved.Maximized);
        Assert.Equal(windowSizingApplied, resolved.WindowSizingApplied);
        Assert.False(resolved.AttemptsBrowserResize);
        Assert.False(resolved.RememberState);
        Assert.False(resolved.MetadataGrantsPermission);
        Assert.Equal(MobileFormPresentation.FullScreen, resolved.MobilePresentation);
        Assert.Equal(MobileActionPlacement.StickyBottom, resolved.MobileActions);
        if (operation == EntityFormOperation.Create && informationBar == InformationBarChrome.Hidden)
            Assert.True(resolved.InformationBarExplicitlyHidden);
        if (platform == PresentationPlatform.Desktop)
        {
            Assert.Equal(FormPresentationTarget.Sdi, resolved.Target);
            Assert.Equal(EntityPresentationResolver.LargeWidth, resolved.Width);
            Assert.Equal(EntityPresentationResolver.LargeHeight, resolved.Height);
            Assert.True(resolved.Resizable);
        }
        else if (platform == PresentationPlatform.Web)
        {
            Assert.Equal(FormPresentationTarget.NewTab, resolved.Target);
            Assert.Equal(0, resolved.Width);
            Assert.Equal(EntityPresentationResolver.LargeWidth, resolved.ContentWidth);
            Assert.Equal(EntityPresentationResolver.LargeHeight, resolved.ContentHeight);
        }
        else
        {
            Assert.Equal(FormPresentationTarget.CurrentWindow, resolved.Target);
            Assert.Equal(0, resolved.Width);
            Assert.Equal(0, resolved.ContentWidth);
            Assert.False(resolved.Resizable);
        }
    }
}
