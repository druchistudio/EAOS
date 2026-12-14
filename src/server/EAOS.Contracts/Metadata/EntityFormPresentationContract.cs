namespace EAOS.Contracts.Metadata;

/// <summary>
/// Optional entity form presentation. Schema version 1.
/// This object controls chrome and workspace layout only. It does not grant permissions.
/// </summary>
public sealed class EntityFormPresentationMetadata
{
    public const int SupportedSchemaVersion = 1;

    public int SchemaVersion { get; set; } = SupportedSchemaVersion;

    public OperationFormPresentation? Defaults { get; set; }

    public OperationFormPresentation? Create { get; set; }

    public OperationFormPresentation? Edit { get; set; }

    public OperationFormPresentation? View { get; set; }

    /// <summary>Additive extension bag. Security keys are rejected by the validator.</summary>
    public IReadOnlyDictionary<string, string>? Extensions { get; set; }
}

public sealed class OperationFormPresentation
{
    public FormPresentationMode? Mode { get; set; }

    public FormPresentationTarget? Target { get; set; }

    public WorkspaceReusePolicy? ReusePolicy { get; set; }

    public FormChromeMetadata? Chrome { get; set; }

    public WorkspaceWindowMetadata? Window { get; set; }

    public MobilePresentationMetadata? Mobile { get; set; }

    public PlatformPresentationOverrides? PlatformOverrides { get; set; }
}

public sealed class PlatformPresentationOverrides
{
    public OperationFormPresentation? Web { get; set; }

    public OperationFormPresentation? Desktop { get; set; }

    public OperationFormPresentation? Mobile { get; set; }
}

public sealed class FormChromeMetadata
{
    public SidebarChrome? Sidebar { get; set; }

    public ApplicationHeaderChrome? ApplicationHeader { get; set; }

    public InformationBarChrome? InformationBar { get; set; }

    public VisibilityChrome? Breadcrumb { get; set; }

    public VisibilityChrome? WorkspaceTabs { get; set; }
}

public sealed class WorkspaceWindowMetadata
{
    public WorkspaceWindowState? State { get; set; }

    public WorkspaceSizeProfile? SizeProfile { get; set; }

    public int? Width { get; set; }

    public int? Height { get; set; }

    public int? MinWidth { get; set; }

    public int? MinHeight { get; set; }

    /// <summary>Specified object with a null value means an explicit unlimited maximum.</summary>
    public SpecifiedInt? MaxWidth { get; set; }

    public SpecifiedInt? MaxHeight { get; set; }

    public bool? Resizable { get; set; }

    public bool? RememberState { get; set; }
}

public sealed class SpecifiedInt
{
    public int? Value { get; set; }
}

public sealed class MobilePresentationMetadata
{
    public MobileFormPresentation? Presentation { get; set; }

    public InformationBarChrome? InformationBar { get; set; }

    public MobileActionPlacement? Actions { get; set; }
}

public enum EntityFormOperation
{
    Create = 1,
    Edit = 2,
    View = 3,
}

public enum FormPresentationMode
{
    Popup = 1,
    Workspace = 2,
}

public enum FormPresentationTarget
{
    Auto = 1,
    NewTab = 2,
    Sdi = 3,
    CurrentWindow = 4,
}

public enum WorkspaceReusePolicy
{
    ReuseWorkspace = 1,
    CreateIfMissing = 2,
}

public enum SidebarChrome
{
    Hidden = 1,
    Compact = 2,
    Expanded = 3,
    Inherit = 4,
}

public enum ApplicationHeaderChrome
{
    Hidden = 1,
    Compact = 2,
    Full = 3,
}

public enum InformationBarChrome
{
    Hidden = 1,
    Compact = 2,
    Expanded = 3,
    Collapsible = 4,
}

public enum VisibilityChrome
{
    Visible = 1,
    Hidden = 2,
}

public enum WorkspaceWindowState
{
    Auto = 1,
    Normal = 2,
    Maximized = 3,
    Remember = 4,
}

public enum WorkspaceSizeProfile
{
    Compact = 1,
    Standard = 2,
    Large = 3,
    Auto = 4,
}

public enum MobileFormPresentation
{
    FullScreen = 1,
    BottomSheet = 2,
}

public enum MobileActionPlacement
{
    StickyBottom = 1,
    Inline = 2,
}

public enum PresentationPlatform
{
    Web = 1,
    Desktop = 2,
    Mobile = 3,
}

public sealed record DisplayWorkArea(int X, int Y, int Width, int Height);

public sealed record RememberedWindowState(bool Maximized, int X, int Y, int Width, int Height);

public sealed record FormComplexityHint(
    int VisibleFieldCount,
    int TabCount,
    int SectionCount,
    int ChildGridCount,
    bool TransactionLayout,
    int SimultaneousPanelCount)
{
    public static FormComplexityHint Simple { get; } = new(1, 1, 1, 0, false, 1);
}

public sealed class PresentationResolutionRequest
{
    public EntityFormOperation Operation { get; init; } = EntityFormOperation.Create;

    public PresentationPlatform Platform { get; init; } = PresentationPlatform.Web;

    public EntityFormPresentationMetadata? Entity { get; init; }

    public OperationFormPresentation? ApplicationDefaults { get; init; }

    public FormComplexityHint Complexity { get; init; } = FormComplexityHint.Simple;

    public DisplayWorkArea? WorkArea { get; init; }

    public RememberedWindowState? Remembered { get; init; }
}
