namespace EAOS.PluginPlatform.Contributions;

/// <summary>
/// Permissions a plugin contributes. The host unions these with platform permits.
/// </summary>
public interface IPluginPermissionContribution
{
    string PluginId { get; }

    IReadOnlyList<PluginPermissionDescriptor> Permissions { get; }
}

public sealed record PluginPermissionDescriptor(string Id, string Description, string Resource, string Action, string? Field = null);
