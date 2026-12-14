namespace EAOS.Contracts.Metadata;

/// <summary>
/// Structural validation for form presentation metadata.
/// Shared by the metadata schema validator. It does not authorize and does not persist.
/// </summary>
public static class EntityFormPresentationValidator
{
    private static readonly HashSet<string> ForbiddenExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        "tenantId",
        "accessToken",
        "refreshToken",
        "connectionString",
        "password",
        "authorization",
    };

    public static void Validate(EntityFormPresentationMetadata? presentation, string scope, List<MetadataDiagnostic> diagnostics)
    {
        if (presentation is null)
            return;

        if (presentation.SchemaVersion != EntityFormPresentationMetadata.SupportedSchemaVersion)
        {
            Add(diagnostics, MetadataDiagnosticCode.UnsupportedSchema, scope, "formPresentation.schemaVersion", "Form presentation schema version 1 is the supported version.");
        }

        if (presentation.Extensions is not null)
        {
            foreach (var key in presentation.Extensions.Keys)
            {
                if (ForbiddenExtensions.Contains(key))
                    Add(diagnostics, MetadataDiagnosticCode.ProhibitedOverride, scope, "formPresentation.extensions." + key, "Presentation metadata cannot carry tenant, token, or connection secrets.");
            }
        }

        ValidateOperation(presentation.Defaults, scope, "formPresentation.defaults", allowOverrides: true, diagnostics);
        ValidateOperation(presentation.Create, scope, "formPresentation.create", allowOverrides: true, diagnostics);
        ValidateOperation(presentation.Edit, scope, "formPresentation.edit", allowOverrides: true, diagnostics);
        ValidateOperation(presentation.View, scope, "formPresentation.view", allowOverrides: true, diagnostics);
    }

    private static void ValidateOperation(
        OperationFormPresentation? operation,
        string scope,
        string path,
        bool allowOverrides,
        List<MetadataDiagnostic> diagnostics)
    {
        if (operation is null)
            return;

        RequireDefined(diagnostics, scope, path + ".mode", operation.Mode);
        RequireDefined(diagnostics, scope, path + ".target", operation.Target);
        RequireDefined(diagnostics, scope, path + ".reusePolicy", operation.ReusePolicy);
        if (operation.Chrome is { } chrome)
        {
            RequireDefined(diagnostics, scope, path + ".chrome.sidebar", chrome.Sidebar);
            RequireDefined(diagnostics, scope, path + ".chrome.applicationHeader", chrome.ApplicationHeader);
            RequireDefined(diagnostics, scope, path + ".chrome.informationBar", chrome.InformationBar);
            RequireDefined(diagnostics, scope, path + ".chrome.breadcrumb", chrome.Breadcrumb);
            RequireDefined(diagnostics, scope, path + ".chrome.workspaceTabs", chrome.WorkspaceTabs);
        }

        if (operation.Window is { } window)
            ValidateWindow(window, scope, path + ".window", diagnostics);
        if (operation.Mobile is { } mobile)
            ValidateMobile(mobile, scope, path + ".mobile", diagnostics);

        if (operation.PlatformOverrides is null)
            return;

        if (!allowOverrides)
        {
            Add(diagnostics, MetadataDiagnosticCode.ProhibitedOverride, scope, path + ".platformOverrides", "A platform override cannot contain another platform override.");
            return;
        }

        ValidatePlatform(operation.PlatformOverrides.Web, PresentationPlatform.Web, scope, path + ".platformOverrides.web", diagnostics);
        ValidatePlatform(operation.PlatformOverrides.Desktop, PresentationPlatform.Desktop, scope, path + ".platformOverrides.desktop", diagnostics);
        ValidatePlatform(operation.PlatformOverrides.Mobile, PresentationPlatform.Mobile, scope, path + ".platformOverrides.mobile", diagnostics);
    }

    private static void ValidatePlatform(
        OperationFormPresentation? operation,
        PresentationPlatform platform,
        string scope,
        string path,
        List<MetadataDiagnostic> diagnostics)
    {
        ValidateOperation(operation, scope, path, allowOverrides: false, diagnostics);
        if (operation?.Target is not { } target || !Enum.IsDefined(target))
            return;

        var allowed = platform switch
        {
            PresentationPlatform.Web => target is FormPresentationTarget.Auto or FormPresentationTarget.NewTab,
            PresentationPlatform.Desktop => target is FormPresentationTarget.Auto or FormPresentationTarget.Sdi,
            _ => target is FormPresentationTarget.Auto or FormPresentationTarget.CurrentWindow,
        };
        if (!allowed)
            Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, path + ".target", "The platform override target is not valid for that platform.");
    }

    private static void ValidateWindow(WorkspaceWindowMetadata window, string scope, string path, List<MetadataDiagnostic> diagnostics)
    {
        RequireDefined(diagnostics, scope, path + ".state", window.State);
        RequireDefined(diagnostics, scope, path + ".sizeProfile", window.SizeProfile);
        RequirePositive(diagnostics, scope, path + ".width", window.Width);
        RequirePositive(diagnostics, scope, path + ".height", window.Height);
        RequirePositive(diagnostics, scope, path + ".minWidth", window.MinWidth);
        RequirePositive(diagnostics, scope, path + ".minHeight", window.MinHeight);
        if (window.MaxWidth is { Value: <= 0 })
            Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, path + ".maxWidth", "A maximum width must be positive when it is set.");
        if (window.MaxHeight is { Value: <= 0 })
            Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, path + ".maxHeight", "A maximum height must be positive when it is set.");
        if (window.Width is int width && window.MinWidth is int minWidth && width < minWidth)
            Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, path + ".width", "Width cannot be smaller than the minimum width.");
        if (window.Height is int height && window.MinHeight is int minHeight && height < minHeight)
            Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, path + ".height", "Height cannot be smaller than the minimum height.");
        if (window.MinWidth is int minimumWidth && window.MaxWidth is { Value: int maximumWidth } && minimumWidth > maximumWidth)
            Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, path + ".minWidth", "Minimum width cannot exceed maximum width.");
        if (window.MinHeight is int minimumHeight && window.MaxHeight is { Value: int maximumHeight } && minimumHeight > maximumHeight)
            Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, path + ".minHeight", "Minimum height cannot exceed maximum height.");
    }

    private static void ValidateMobile(MobilePresentationMetadata mobile, string scope, string path, List<MetadataDiagnostic> diagnostics)
    {
        RequireDefined(diagnostics, scope, path + ".presentation", mobile.Presentation);
        RequireDefined(diagnostics, scope, path + ".informationBar", mobile.InformationBar);
        RequireDefined(diagnostics, scope, path + ".actions", mobile.Actions);
        if (mobile.InformationBar == InformationBarChrome.Expanded)
            Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, path + ".informationBar", "Mobile information bar does not support expanded.");
    }

    private static void RequireDefined<TEnum>(List<MetadataDiagnostic> diagnostics, string scope, string path, TEnum? value)
        where TEnum : struct, Enum
    {
        if (value is { } set && !Enum.IsDefined(set))
            Add(diagnostics, MetadataDiagnosticCode.InvalidCategory, scope, path, "The presentation value is not in the approved set.");
    }

    private static void RequirePositive(List<MetadataDiagnostic> diagnostics, string scope, string path, int? value)
    {
        if (value is <= 0)
            Add(diagnostics, MetadataDiagnosticCode.InvalidCombination, scope, path, "A presentation dimension must be positive.");
    }

    private static void Add(List<MetadataDiagnostic> diagnostics, MetadataDiagnosticCode code, string scope, string path, string message) =>
        diagnostics.Add(new MetadataDiagnostic(code, scope, path, message));
}
