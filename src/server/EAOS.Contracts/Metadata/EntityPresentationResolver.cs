namespace EAOS.Contracts.Metadata;

/// <summary>
/// Resolves effective entity form presentation. Popup mode never applies workspace window sizing.
/// </summary>
public static class EntityPresentationResolver
{
    public const int CompactWidth = 750;
    public const int CompactHeight = 550;
    public const int StandardWidth = 1000;
    public const int StandardHeight = 700;
    public const int LargeWidth = 1200;
    public const int LargeHeight = 850;

    public static ResolvedEntityPresentation Resolve(PresentationResolutionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var diagnostics = new List<MetadataDiagnostic>();
        EntityFormPresentationValidator.Validate(request.Entity, "entity", diagnostics);
        if (diagnostics.Count > 0)
            throw new PresentationMetadataException(diagnostics);

        var platform = request.Platform;
        var operation = request.Operation;
        var entityLayer = OperationLayer(request.Entity, operation);
        var merged = Builtin(operation, platform);
        Overlay(merged, request.ApplicationDefaults, "application");
        Overlay(merged, request.Entity?.Defaults, "entity");
        Overlay(merged, PlatformLayer(request.ApplicationDefaults, platform), "platform");
        Overlay(merged, PlatformLayer(request.Entity?.Defaults, platform), "platform");
        Overlay(merged, entityLayer, "operation");
        Overlay(merged, PlatformLayer(entityLayer, platform), "platform");

        if (merged.Sidebar == SidebarChrome.Inherit)
        {
            var applicationSidebar = request.ApplicationDefaults?.Chrome?.Sidebar;
            merged.Sidebar = applicationSidebar is { } value && value != SidebarChrome.Inherit ? value : SidebarChrome.Hidden;
            merged.SidebarSource = applicationSidebar is { } configured && configured != SidebarChrome.Inherit ? "application" : "builtin";
            merged.SidebarInherited = true;
        }

        var work = request.WorkArea ?? new DisplayWorkArea(0, 0, 1280, 800);
        var profile = ResolveProfile(merged.SizeProfile, request.Complexity);
        var box = ProfileBox(profile);
        var width = merged.Width ?? box.Width;
        var height = merged.Height ?? box.Height;
        var minWidth = merged.MinWidth ?? box.MinWidth;
        var minHeight = merged.MinHeight ?? box.MinHeight;
        var remembered = false;
        var maximized = false;
        var state = merged.State;
        if (state == WorkspaceWindowState.Remember && !merged.RememberState)
            state = WorkspaceWindowState.Auto;

        var canRemember = merged.RememberState && state is WorkspaceWindowState.Remember or WorkspaceWindowState.Auto;
        if (canRemember && request.Remembered is { } saved && IsRememberedValid(saved, work, minWidth, minHeight))
        {
            remembered = true;
            maximized = saved.Maximized;
            width = saved.Width;
            height = saved.Height;
            merged.WindowStateSource = "remembered";
        }
        else if (state == WorkspaceWindowState.Remember)
        {
            state = WorkspaceWindowState.Auto;
            merged.WindowStateSource = "capability-fallback";
        }

        var fillViewport = false;
        if (!remembered && state == WorkspaceWindowState.Maximized)
        {
            maximized = platform == PresentationPlatform.Desktop;
            fillViewport = platform == PresentationPlatform.Web;
        }

        if (!remembered && state == WorkspaceWindowState.Auto && profile == WorkspaceSizeProfile.Large && (width > work.Width || height > work.Height))
        {
            maximized = platform == PresentationPlatform.Desktop;
            fillViewport = platform == PresentationPlatform.Web;
        }

        width = Math.Clamp(width, minWidth, merged.MaxWidth ?? int.MaxValue);
        height = Math.Clamp(height, minHeight, merged.MaxHeight ?? int.MaxValue);
        if (width > work.Width || height > work.Height)
        {
            if (state == WorkspaceWindowState.Normal || (state == WorkspaceWindowState.Auto && profile != WorkspaceSizeProfile.Large))
            {
                width = Math.Min(width, Math.Max(minWidth, work.Width));
                height = Math.Min(height, Math.Max(minHeight, work.Height));
                maximized = false;
                fillViewport = false;
            }
            else if (platform == PresentationPlatform.Desktop)
            {
                maximized = true;
            }
            else if (platform == PresentationPlatform.Web)
            {
                fillViewport = true;
            }
        }

        if (remembered && request.Remembered is { } restored)
            fillViewport = restored.Maximized && platform == PresentationPlatform.Web;

        var mode = merged.Mode;
        var windowApplied = mode == FormPresentationMode.Workspace && platform == PresentationPlatform.Desktop;
        var layout = LayoutFor(mode, platform, merged.MobilePresentation, request.Complexity, maximized || fillViewport, state);
        if (!windowApplied)
            maximized = false;

        if (layout == "fullscreen")
            merged.MobilePresentation = MobileFormPresentation.FullScreen;

        return new ResolvedEntityPresentation
        {
            Mode = mode,
            ModeSource = merged.ModeSource,
            Target = ResolveTarget(merged.Target, platform),
            TargetSource = merged.Target == FormPresentationTarget.Auto ? "capability-fallback" : merged.TargetSource,
            Sidebar = merged.Sidebar,
            SidebarSource = merged.SidebarSource,
            SidebarInherited = merged.SidebarInherited,
            ApplicationHeader = merged.ApplicationHeader,
            InformationBar = merged.InformationBar,
            InformationBarSource = merged.InformationBarSource,
            InformationBarExplicitlyHidden = merged.InformationBar == InformationBarChrome.Hidden && merged.InformationBarSource is "operation" or "entity" or "platform" or "application",
            Breadcrumb = merged.Breadcrumb,
            WorkspaceTabs = merged.WorkspaceTabs,
            WindowSizingApplied = windowApplied,
            AttemptsBrowserResize = false,
            Layout = layout,
            RequestedState = state,
            SizeProfile = profile,
            Maximized = maximized && windowApplied,
            Width = windowApplied ? width : 0,
            Height = windowApplied ? height : 0,
            ContentWidth = mode == FormPresentationMode.Workspace && platform != PresentationPlatform.Mobile ? width : 0,
            ContentHeight = mode == FormPresentationMode.Workspace && platform != PresentationPlatform.Mobile ? height : 0,
            MinWidth = windowApplied ? minWidth : 0,
            MinHeight = windowApplied ? minHeight : 0,
            MaxWidth = windowApplied ? merged.MaxWidth : null,
            MaxHeight = windowApplied ? merged.MaxHeight : null,
            Resizable = platform == PresentationPlatform.Desktop && merged.Resizable,
            RememberState = merged.RememberState,
            RememberedStateRestored = remembered && mode == FormPresentationMode.Workspace && platform != PresentationPlatform.Mobile,
            MobilePresentation = merged.MobilePresentation,
            MobileInformationBar = merged.MobileInformationBar,
            MobileActions = merged.MobileActions,
            MetadataGrantsPermission = false,
            WindowStateSource = merged.WindowStateSource,
        };
    }

    public static WorkspaceSizeProfile ResolveProfile(WorkspaceSizeProfile requested, FormComplexityHint complexity)
    {
        if (requested != WorkspaceSizeProfile.Auto)
            return requested;
        if (complexity.TransactionLayout || complexity.ChildGridCount > 0 || complexity.SimultaneousPanelCount >= 2 || complexity.TabCount >= 3)
            return WorkspaceSizeProfile.Large;
        if (complexity.TabCount >= 2 || complexity.SectionCount >= 3 || complexity.VisibleFieldCount >= 12)
            return WorkspaceSizeProfile.Standard;
        return WorkspaceSizeProfile.Compact;
    }

    private static string LayoutFor(
        FormPresentationMode mode,
        PresentationPlatform platform,
        MobileFormPresentation mobile,
        FormComplexityHint complexity,
        bool maximized,
        WorkspaceWindowState state)
    {
        if (mode == FormPresentationMode.Popup)
            return "popup";
        if (platform == PresentationPlatform.Mobile)
        {
            var simple = !complexity.TransactionLayout && complexity.ChildGridCount == 0 && complexity.TabCount <= 1 && complexity.SectionCount <= 1 && complexity.VisibleFieldCount <= 8 && complexity.SimultaneousPanelCount < 2;
            return mobile == MobileFormPresentation.BottomSheet && simple ? "bottom-sheet" : "fullscreen";
        }

        if (platform == PresentationPlatform.Web)
            return state == WorkspaceWindowState.Maximized || maximized ? "fill" : "constrained";
        return maximized ? "maximized" : "normal";
    }

    private static bool IsRememberedValid(RememberedWindowState saved, DisplayWorkArea work, int minWidth, int minHeight)
    {
        if (saved.Maximized)
            return work.Width >= minWidth && work.Height >= minHeight;
        if (saved.Width < minWidth || saved.Height < minHeight)
            return false;
        if (saved.Width > work.Width || saved.Height > work.Height)
            return false;
        return saved.X >= work.X
            && saved.Y >= work.Y
            && saved.X + saved.Width <= work.X + work.Width
            && saved.Y + saved.Height <= work.Y + work.Height;
    }

    private static FormPresentationTarget ResolveTarget(FormPresentationTarget target, PresentationPlatform platform)
    {
        if (target != FormPresentationTarget.Auto)
            return target;
        return platform switch
        {
            PresentationPlatform.Desktop => FormPresentationTarget.Sdi,
            PresentationPlatform.Mobile => FormPresentationTarget.CurrentWindow,
            _ => FormPresentationTarget.NewTab,
        };
    }

    private static (int Width, int Height, int MinWidth, int MinHeight) ProfileBox(WorkspaceSizeProfile profile) => profile switch
    {
        WorkspaceSizeProfile.Compact => (CompactWidth, CompactHeight, 600, 450),
        WorkspaceSizeProfile.Large => (LargeWidth, LargeHeight, 1000, 700),
        _ => (StandardWidth, StandardHeight, 700, 500),
    };

    private static OperationFormPresentation? OperationLayer(EntityFormPresentationMetadata? metadata, EntityFormOperation operation) =>
        operation switch
        {
            EntityFormOperation.Edit => metadata?.Edit,
            EntityFormOperation.View => metadata?.View,
            _ => metadata?.Create,
        };

    private static OperationFormPresentation? PlatformLayer(OperationFormPresentation? layer, PresentationPlatform platform) =>
        platform switch
        {
            PresentationPlatform.Desktop => layer?.PlatformOverrides?.Desktop,
            PresentationPlatform.Mobile => layer?.PlatformOverrides?.Mobile,
            _ => layer?.PlatformOverrides?.Web,
        };

    private static MutablePresentation Builtin(EntityFormOperation operation, PresentationPlatform platform) => new()
    {
        Mode = FormPresentationMode.Popup,
        ModeSource = "builtin",
        Target = FormPresentationTarget.Auto,
        TargetSource = "builtin",
        Sidebar = SidebarChrome.Hidden,
        SidebarSource = "builtin",
        ApplicationHeader = ApplicationHeaderChrome.Compact,
        InformationBar = operation == EntityFormOperation.Create ? InformationBarChrome.Hidden : InformationBarChrome.Compact,
        InformationBarSource = "builtin",
        Breadcrumb = platform == PresentationPlatform.Mobile ? VisibilityChrome.Hidden : VisibilityChrome.Visible,
        WorkspaceTabs = platform == PresentationPlatform.Mobile ? VisibilityChrome.Hidden : VisibilityChrome.Visible,
        State = WorkspaceWindowState.Auto,
        WindowStateSource = "builtin",
        SizeProfile = WorkspaceSizeProfile.Auto,
        Resizable = platform == PresentationPlatform.Desktop,
        RememberState = false,
        MobilePresentation = MobileFormPresentation.FullScreen,
        MobileInformationBar = InformationBarChrome.Collapsible,
        MobileActions = MobileActionPlacement.StickyBottom,
    };

    private static void Overlay(MutablePresentation target, OperationFormPresentation? layer, string source)
    {
        if (layer is null)
            return;
        if (layer.Mode is { } mode)
        {
            target.Mode = mode;
            target.ModeSource = source;
        }

        if (layer.Target is { } targetValue)
        {
            target.Target = targetValue;
            target.TargetSource = source;
        }

        if (layer.Chrome is { } chrome)
        {
            if (chrome.Sidebar is { } sidebar)
            {
                target.Sidebar = sidebar;
                target.SidebarSource = source;
                target.SidebarInherited = false;
            }

            if (chrome.ApplicationHeader is { } header)
                target.ApplicationHeader = header;
            if (chrome.InformationBar is { } bar)
            {
                target.InformationBar = bar;
                target.InformationBarSource = source;
            }

            if (chrome.Breadcrumb is { } breadcrumb)
                target.Breadcrumb = breadcrumb;
            if (chrome.WorkspaceTabs is { } tabs)
                target.WorkspaceTabs = tabs;
        }

        if (layer.Window is { } window)
        {
            if (window.State is { } state)
            {
                target.State = state;
                target.WindowStateSource = source;
            }

            if (window.SizeProfile is { } profile)
                target.SizeProfile = profile;
            if (window.Width is { } width)
                target.Width = width;
            if (window.Height is { } height)
                target.Height = height;
            if (window.MinWidth is { } minWidth)
                target.MinWidth = minWidth;
            if (window.MinHeight is { } minHeight)
                target.MinHeight = minHeight;
            if (window.MaxWidth is not null)
                target.MaxWidth = window.MaxWidth.Value;
            if (window.MaxHeight is not null)
                target.MaxHeight = window.MaxHeight.Value;
            if (window.Resizable is { } resizable)
                target.Resizable = resizable;
            if (window.RememberState is { } remember)
                target.RememberState = remember;
        }

        if (layer.Mobile is { } mobile)
        {
            if (mobile.Presentation is { } presentation)
                target.MobilePresentation = presentation;
            if (mobile.InformationBar is { } bar)
                target.MobileInformationBar = bar;
            if (mobile.Actions is { } actions)
                target.MobileActions = actions;
        }
    }

    private sealed class MutablePresentation
    {
        public FormPresentationMode Mode { get; set; }
        public string ModeSource { get; set; } = "builtin";
        public FormPresentationTarget Target { get; set; }
        public string TargetSource { get; set; } = "builtin";
        public SidebarChrome Sidebar { get; set; }
        public string SidebarSource { get; set; } = "builtin";
        public bool SidebarInherited { get; set; }
        public ApplicationHeaderChrome ApplicationHeader { get; set; }
        public InformationBarChrome InformationBar { get; set; }
        public string InformationBarSource { get; set; } = "builtin";
        public VisibilityChrome Breadcrumb { get; set; }
        public VisibilityChrome WorkspaceTabs { get; set; }
        public WorkspaceWindowState State { get; set; }
        public string WindowStateSource { get; set; } = "builtin";
        public WorkspaceSizeProfile SizeProfile { get; set; }
        public int? Width { get; set; }
        public int? Height { get; set; }
        public int? MinWidth { get; set; }
        public int? MinHeight { get; set; }
        public int? MaxWidth { get; set; }
        public int? MaxHeight { get; set; }
        public bool Resizable { get; set; }
        public bool RememberState { get; set; }
        public MobileFormPresentation MobilePresentation { get; set; }
        public InformationBarChrome MobileInformationBar { get; set; }
        public MobileActionPlacement MobileActions { get; set; }
    }
}

public sealed class ResolvedEntityPresentation
{
    public required FormPresentationMode Mode { get; init; }
    public required string ModeSource { get; init; }
    public required FormPresentationTarget Target { get; init; }
    public required string TargetSource { get; init; }
    public required SidebarChrome Sidebar { get; init; }
    public required string SidebarSource { get; init; }
    public required bool SidebarInherited { get; init; }
    public required ApplicationHeaderChrome ApplicationHeader { get; init; }
    public required InformationBarChrome InformationBar { get; init; }
    public required string InformationBarSource { get; init; }
    public required bool InformationBarExplicitlyHidden { get; init; }
    public required VisibilityChrome Breadcrumb { get; init; }
    public required VisibilityChrome WorkspaceTabs { get; init; }
    public required bool WindowSizingApplied { get; init; }
    public required bool AttemptsBrowserResize { get; init; }
    public required string Layout { get; init; }
    public required WorkspaceWindowState RequestedState { get; init; }
    public required WorkspaceSizeProfile SizeProfile { get; init; }
    public required bool Maximized { get; init; }
    public required int Width { get; init; }
    public required int Height { get; init; }
    public required int ContentWidth { get; init; }
    public required int ContentHeight { get; init; }
    public required int MinWidth { get; init; }
    public required int MinHeight { get; init; }
    public int? MaxWidth { get; init; }
    public int? MaxHeight { get; init; }
    public required bool Resizable { get; init; }
    public required bool RememberState { get; init; }
    public required bool RememberedStateRestored { get; init; }
    public required MobileFormPresentation MobilePresentation { get; init; }
    public required InformationBarChrome MobileInformationBar { get; init; }
    public required MobileActionPlacement MobileActions { get; init; }
    public required bool MetadataGrantsPermission { get; init; }
    public required string WindowStateSource { get; init; }
}

public sealed class PresentationMetadataException : Exception
{
    public PresentationMetadataException(IReadOnlyList<MetadataDiagnostic> diagnostics)
        : base("Form presentation metadata is invalid.")
    {
        Diagnostics = diagnostics;
    }

    public IReadOnlyList<MetadataDiagnostic> Diagnostics { get; }
}
