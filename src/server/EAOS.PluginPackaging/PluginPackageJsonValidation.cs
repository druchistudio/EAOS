using System.Text.Json;

namespace EAOS.PluginPackaging;

internal static class PluginPackageJsonValidation
{
    public static void EnsureNoDuplicateProperties(JsonElement element, string scope = "document")
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name))
                    throw new PluginPackageException($"Duplicate JSON property '{property.Name}' in {scope}.");
                EnsureNoDuplicateProperties(property.Value, scope);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
                EnsureNoDuplicateProperties(item, scope);
        }
    }

    public static void RequireObjectProperties(JsonElement element, string scope, params string[] names)
    {
        if (element.ValueKind != JsonValueKind.Object)
            throw new PluginPackageException($"{scope} must be a JSON object.");
        foreach (var name in names)
        {
            if (!element.TryGetProperty(name, out _))
                throw new PluginPackageException($"{scope} is missing required property '{name}'.");
        }
    }

    public static void RequireArray(JsonElement element, string scope)
    {
        if (element.ValueKind != JsonValueKind.Array)
            throw new PluginPackageException($"{scope} must be a JSON array.");
    }
}
