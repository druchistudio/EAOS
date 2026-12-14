namespace EAOS.Contracts.Metadata;

/// <summary>
/// Presentation policy for Models Create and Edit.
/// This is not an <see cref="EntityPayload"/>. It defines no fields, permissions, validation, or persistence.
/// When a Models entity definition is registered, assign <see cref="Create"/> to <see cref="EntityPayload.FormPresentation"/>.
/// Workspace lookup may use <see cref="AppliesTo"/> until that definition exists.
/// The matching client policy is <c>formPresentationForEntity</c> in <c>@eaos/entity-workspace</c>.
/// </summary>
public static class ModelsFormPresentationPolicy
{
    /// <summary>Identifier used by <c>EntityFormService.open</c>. Display text, not a stable <see cref="EntityId"/>.</summary>
    public const string WorkspaceEntityId = "Models";

    /// <summary>Stable identifier required by <see cref="EntityId"/> when a production entity definition is registered.</summary>
    public const string StableEntityId = "models";

    /// <summary>
    /// Workspace identity for DruChi Studio entity authoring.
    /// This is not a production Models entity id.
    /// </summary>
    public const string StudioAuthoringEntityId = "studio-entity-authoring";

    public static bool AppliesTo(string? entityId) =>
        string.Equals(entityId, WorkspaceEntityId, StringComparison.Ordinal)
        || string.Equals(entityId, StableEntityId, StringComparison.Ordinal)
        || string.Equals(entityId, StudioAuthoringEntityId, StringComparison.Ordinal);

    public static EntityFormPresentationMetadata Create() => new()
    {
        SchemaVersion = EntityFormPresentationMetadata.SupportedSchemaVersion,
        Create = Operation(InformationBarChrome.Hidden, InformationBarChrome.Hidden),
        Edit = Operation(InformationBarChrome.Compact, InformationBarChrome.Collapsible),
    };

    private static OperationFormPresentation Operation(InformationBarChrome informationBar, InformationBarChrome mobileInformationBar) => new()
    {
        Mode = FormPresentationMode.Workspace,
        Target = FormPresentationTarget.Auto,
        ReusePolicy = WorkspaceReusePolicy.ReuseWorkspace,
        Chrome = new FormChromeMetadata
        {
            Sidebar = SidebarChrome.Hidden,
            ApplicationHeader = ApplicationHeaderChrome.Compact,
            InformationBar = informationBar,
            Breadcrumb = VisibilityChrome.Visible,
            WorkspaceTabs = VisibilityChrome.Visible,
        },
        Window = new WorkspaceWindowMetadata
        {
            State = WorkspaceWindowState.Maximized,
            SizeProfile = WorkspaceSizeProfile.Large,
            Resizable = true,
            RememberState = false,
        },
        Mobile = new MobilePresentationMetadata
        {
            Presentation = MobileFormPresentation.FullScreen,
            InformationBar = mobileInformationBar,
            Actions = MobileActionPlacement.StickyBottom,
        },
        PlatformOverrides = new PlatformPresentationOverrides
        {
            Mobile = new OperationFormPresentation
            {
                Chrome = new FormChromeMetadata
                {
                    Breadcrumb = VisibilityChrome.Hidden,
                    WorkspaceTabs = VisibilityChrome.Hidden,
                },
            },
        },
    };
}
