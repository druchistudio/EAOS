using System.Text.RegularExpressions;

namespace EAOS.Contracts.AppConfiguration;

public enum AppConfigurationOwnerType
{
    Platform,
    Product,
    Tenant
}

public enum AppConfigurationScopeType
{
    Application,
    Module,
    Feature,
    Plugin
}

public enum AppConfigurationValueType
{
    String,
    Boolean,
    Integer,
    Decimal,
    DateTime,
    Json,
    SecretReference
}

public enum AppConfigurationStatus
{
    Active,
    Deprecated
}

public enum AppConfigurationHistoryOperation
{
    Created,
    Updated,
    Deprecated
}

public static class AppConfigurationLimits
{
    public const int KeyMaxLength = 200;
    public const int OwnerIdMaxLength = 64;
    public const int ScopeIdMaxLength = 64;
    public const int EnvironmentKeyMaxLength = 64;
    public const int StringValueMaxLength = 4000;
    public const int JsonMaxBytes = 16 * 1024;
    public const int JsonMaxDepth = 16;
    public const int SecretReferenceMaxLength = 128;
    public const int LabelMaxLength = 200;
    public const int DescriptionMaxLength = 1000;
    public const int CategoryMaxLength = 100;
    public const int ActorMaxLength = 64;
    public const int CorrelationMaxLength = 64;
    public const int SchemaVersionMax = 1_000_000;
    public const int ListMaxResults = 500;
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 100;
    public const int SearchMaxLength = 100;
    public const string EnvironmentNotSpecific = "";
}

public static class AppConfigurationErrorCodes
{
    public const string RequestValidationFailed = "REQUEST_VALIDATION_FAILED";
    public const string InvalidJson = "INVALID_JSON";
    public const string ConfigurationKeyConflict = "CONFIGURATION_KEY_CONFLICT";
    public const string StaleRowVersion = "STALE_ROW_VERSION";
    public const string PreconditionRequired = "PRECONDITION_REQUIRED";
    public const string InvalidPrecondition = "INVALID_PRECONDITION";
    public const string ConfigurationNotFound = "CONFIGURATION_NOT_FOUND";
    public const string AuthenticationRequired = "AUTHENTICATION_REQUIRED";
    public const string FeatureNotEnabled = "FEATURE_NOT_ENABLED";
    public const string AlreadyDeprecated = "ALREADY_DEPRECATED";
    public const string UnexpectedFailure = "UNEXPECTED_FAILURE";
}

public sealed record FieldError(string Field, string Code, string Message);

public sealed record OwnerScopeCapability(string OwnerType, bool Enabled, string? UnavailableReason);

public sealed record AppConfigurationResponse
{
    public required Guid Id { get; init; }
    public required string OwnerType { get; init; }
    public required string ScopeType { get; init; }
    public string? ScopeId { get; init; }
    public required string Key { get; init; }
    public required string ValueType { get; init; }
    public System.Text.Json.JsonElement? Value { get; init; }
    public required bool SecretReferenceConfigured { get; init; }
    public required int SchemaVersion { get; init; }
    public required string Status { get; init; }
    public required string ETag { get; init; }
    public required string Label { get; init; }
    public string? Description { get; init; }
    public string? Category { get; init; }
    public required DateTimeOffset UpdatedAtUtc { get; init; }
}

public sealed record AppConfigurationListResponse(
    IReadOnlyList<AppConfigurationResponse> Items,
    IReadOnlyList<OwnerScopeCapability> OwnerScopes,
    int Page,
    int PageSize,
    int TotalCount);

public static class ProblemDetailsDocument
{
    public static Dictionary<string, object?> Create(int status, string code, string title, string detail, string instance, string traceId, string? correlationId = null, IReadOnlyList<FieldError>? errors = null)
    {
        var body = new Dictionary<string, object?>
        {
            ["type"] = "urn:eaos:problem:" + code,
            ["title"] = title,
            ["status"] = status,
            ["detail"] = detail,
            ["instance"] = instance,
            ["code"] = code,
            ["traceId"] = traceId,
            ["correlationId"] = correlationId
        };
        if (errors is { Count: > 0 })
            body["errors"] = errors;
        return body;
    }
}

public static partial class CorrelationIds
{
    private static readonly Regex Pattern = new("^[A-Za-z0-9._-]{1,64}$", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static string Resolve(string? incoming)
    {
        if (!string.IsNullOrWhiteSpace(incoming) && Pattern.IsMatch(incoming))
            return incoming;
        return Guid.NewGuid().ToString("N");
    }
}

public static partial class DevelopmentIdentityPolicy
{
    public const string SectionName = "DevelopmentIdentity";

    public static void EnsureSafe(bool isDevelopmentEnvironment, bool developmentIdentityEnabled)
    {
        if (developmentIdentityEnabled && !isDevelopmentEnvironment)
        {
            throw new InvalidOperationException(
                "Development identity provider cannot be enabled outside the Development environment.");
        }
    }

    public static bool IsStableIdentifier(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length is < 3 or > AppConfigurationLimits.ActorMaxLength)
            return false;
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            var allowed = (c is >= 'a' and <= 'z') || (c is >= '0' and <= '9') || c == '-';
            if (!allowed || (i == 0 && c == '-'))
                return false;
        }
        return true;
    }
}
