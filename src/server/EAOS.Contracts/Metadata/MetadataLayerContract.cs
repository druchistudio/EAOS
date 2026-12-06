namespace EAOS.Contracts.Metadata;

/// <summary>
/// The four layer records stay separate. This contract does not merge them and does not choose a same-layer winner.
/// D8 remains deferred.
/// </summary>
public enum MetadataLayer
{
    PluginBase = 1,
    ApplicationDefaults = 2,
    InstanceCustomization = 3,
    UserPresentation = 4,
}

/// <summary>D9 presentation allow-list. Any other carried override is protected.</summary>
public enum PresentationProperty
{
    DisplayLabel = 1,
    FormatHint = 2,
    DisplayHint = 3,
    Visibility = 4,
    PresentationHint = 5,
}

/// <summary>One property carried by one layer. Plugin base is not an override of another layer.</summary>
public sealed class MetadataLayerRecord
{
    public MetadataLayer Layer { get; set; }

    public string PropertyName { get; set; } = "";

    public string? Value { get; set; }

    public bool IsPresentation => MetadataLayerRules.IsPresentationProperty(PropertyName);
}

/// <summary>Same-layer input with no selected winner. D8 is not resolved here.</summary>
public sealed record MetadataLayerConflict(MetadataLayer Layer, bool Deferred, string? Winner);

public static class MetadataLayerRules
{
    public static bool IsPresentationProperty(string? propertyName) => propertyName switch
    {
        "Display label" => true,
        "Format hint" => true,
        "Display hint" => true,
        "Visibility" => true,
        "Presentation hint" => true,
        _ => false,
    };

    public static bool TryPresentationProperty(string? propertyName, out PresentationProperty property)
    {
        property = propertyName switch
        {
            "Display label" => PresentationProperty.DisplayLabel,
            "Format hint" => PresentationProperty.FormatHint,
            "Display hint" => PresentationProperty.DisplayHint,
            "Visibility" => PresentationProperty.Visibility,
            "Presentation hint" => PresentationProperty.PresentationHint,
            _ => default,
        };
        return property != default;
    }

    public static bool OverrideIsAllowed(MetadataLayer layer, string? propertyName)
    {
        if (!Enum.IsDefined(layer))
            return false;
        if (layer == MetadataLayer.PluginBase)
            return true;
        return IsPresentationProperty(propertyName);
    }

    /// <summary>
    /// Reports a same-layer conflict without choosing a winner and without using registration order.
    /// </summary>
    public static MetadataLayerConflict DescribeSameLayer(MetadataLayerRecord left, MetadataLayerRecord right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        if (left.Layer != right.Layer)
            throw new ArgumentException("Same-layer comparison requires both records to name the same layer.");
        return new MetadataLayerConflict(left.Layer, Deferred: true, Winner: null);
    }
}
