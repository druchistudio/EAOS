namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Product apex domains are routing keys. They never select a tenant database.
/// </summary>
internal static class ProductDomains
{
    public static readonly IReadOnlyList<(string Code, string Name, string Root)> Products =
    [
        ("commerce", "DruChi Commerce", "commerce.localhost"),
        ("academy", "DruChi Academy", "academy.localhost"),
        ("studio", "DruChi Studio", "studio.localhost"),
        ("resort", "DruChi Resort", "resort.localhost"),
        ("crm", "DruChi CRM", "crm.localhost")
    ];

    public static string Root(string applicationCode)
    {
        foreach (var product in Products)
        {
            if (string.Equals(product.Code, applicationCode, StringComparison.Ordinal))
                return product.Root;
        }

        throw new OnboardingException(404, "application-not-found", "This application has no root domain.");
    }

    public static int? ReadPort(string? host)
    {
        var value = (host ?? "").Trim().TrimEnd('.').ToLowerInvariant();
        var colon = value.LastIndexOf(':');
        if (colon <= 0 || !value[(colon + 1)..].All(char.IsDigit) || !int.TryParse(value[(colon + 1)..], out var port))
            return null;
        return port;
    }

    /// <summary>
    /// Local listeners select the product. The hostname still selects the instance.
    /// These ports are the documented development map; they do not start a process.
    /// </summary>
    public static string? DeploymentApplication(int? port) => port switch
    {
        5174 => "commerce",
        5175 => "academy",
        5176 => "resort",
        5177 => "crm",
        _ => null
    };

    public static string? ApplicationForRoot(string host)
    {
        foreach (var product in Products)
        {
            if (string.Equals(product.Root, host, StringComparison.Ordinal))
                return product.Code;
        }

        return null;
    }

    public static string Normalize(string? host)
    {
        var value = (host ?? "").Trim().TrimEnd('.').ToLowerInvariant();
        var colon = value.LastIndexOf(':');
        if (colon > 0 && value[(colon + 1)..].All(char.IsDigit))
            value = value[..colon];
        if (value.Length is < 1 or > 253 || value.Contains('/') || value.Contains('\\') || value.Contains(' ') || value.Contains(".."))
            throw new OnboardingException(400, "invalid-host", "The host name is not valid.");
        foreach (var label in value.Split('.'))
        {
            if (label.Length is < 1 or > 63 || label.StartsWith('-') || label.EndsWith('-'))
                throw new OnboardingException(400, "invalid-host", "The host name is not valid.");
            if (!label.All(character => char.IsAsciiLetterOrDigit(character) || character == '-'))
                throw new OnboardingException(400, "invalid-host", "The host name is not valid.");
        }

        return value;
    }
}
