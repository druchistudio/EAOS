using System.Text.Json;
using EAOS.Contracts.AppConfiguration;
using EAOS.SaaSManagement.AppConfiguration;

namespace EAOS.AppConfiguration.UnitTests;

public class AppConfigurationValueRulesTests
{
    [Theory]
    [InlineData("String", "\"DruChi\"", "DruChi")]
    [InlineData("Boolean", "true", "true")]
    [InlineData("Boolean", "false", "false")]
    [InlineData("Integer", "\"30\"", "30")]
    [InlineData("Integer", "\"-9223372036854775808\"", "-9223372036854775808")]
    [InlineData("Decimal", "\"1.50\"", "1.50")]
    [InlineData("Decimal", "\"-0.10\"", "-0.10")]
    public void Accepts_canonical_typed_values(string valueType, string jsonValue, string expected)
    {
        var write = Validate($$"""
            {"scopeType":"Application","key":"app.displayName","valueType":"{{valueType}}","value":{{jsonValue}},"schemaVersion":1,"label":"Display name"}
            """);
        Assert.Equal(expected, write.CanonicalValue);
        Assert.Null(write.SecretReference);
        AppConfigurationValueRules.EnsurePersistable(write);
    }

    [Fact]
    public void Normalizes_date_time_to_utc()
    {
        var write = Validate("""
            {"scopeType":"Application","key":"app.opensAt","valueType":"DateTime","value":"2026-11-22T10:30:00+05:30","schemaVersion":1,"label":"Opens"}
            """);
        Assert.Equal("2026-11-22T05:00:00.0000000Z", write.CanonicalValue);
    }

    [Theory]
    [InlineData("Boolean", "\"true\"")]
    [InlineData("Integer", "1")]
    [InlineData("Integer", "\"01\"")]
    [InlineData("Integer", "\"9223372036854775808\"")]
    [InlineData("Decimal", "1.5")]
    [InlineData("Decimal", "\"1,000.00\"")]
    [InlineData("Decimal", "\"1e2\"")]
    [InlineData("DateTime", "\"2026-11-22T05:00:00\"")]
    [InlineData("Json", "1")]
    [InlineData("Json", "\"text\"")]
    [InlineData("Json", "true")]
    public void Rejects_mistyped_values(string valueType, string jsonValue)
    {
        var errors = Errors($$"""
            {"scopeType":"Application","key":"app.displayName","valueType":"{{valueType}}","value":{{jsonValue}},"schemaVersion":1,"label":"Display name"}
            """);
        Assert.Contains(errors, error => error.Field == "value");
    }

    [Fact]
    public void Rejects_polymorphic_json_and_excessive_depth()
    {
        var polymorphic = Errors("""
            {"scopeType":"Application","key":"app.flags","valueType":"Json","value":{"$type":"System.Exception"},"schemaVersion":2,"label":"Flags"}
            """);
        Assert.Contains(polymorphic, error => error.Code == "UNSAFE_POLYMORPHIC_JSON");

        var nested = "{\"n\":1}";
        for (var i = 0; i < 17; i++)
            nested = "{\"n\":" + nested + "}";
        var deep = Errors($$"""
            {"scopeType":"Application","key":"app.flags","valueType":"Json","value":{{nested}},"schemaVersion":2,"label":"Flags"}
            """);
        Assert.Contains(deep, error => error.Code == "JSON_DEPTH_EXCEEDED");
    }

    [Fact]
    public void Preserves_json_schema_version_and_rejects_invalid_versions()
    {
        var write = Validate("""
            {"scopeType":"Module","scopeId":"catalog","key":"catalog.enabled","valueType":"Json","value":{"enabled":true},"schemaVersion":4,"label":"Catalog"}
            """);
        Assert.Equal(4, write.SchemaVersion);
        Assert.Equal(AppConfigurationScopeType.Module, write.ScopeType);
        Assert.Equal("catalog", write.ScopeId);
        AppConfigurationValueRules.EnsurePersistable(write);

        Assert.Contains(Errors("""
            {"scopeType":"Application","key":"app.displayName","valueType":"String","value":"A","schemaVersion":0,"label":"Name"}
            """), error => error.Code == "SCHEMA_VERSION_INVALID");
        Assert.Contains(Errors("""
            {"scopeType":"Application","key":"app.displayName","valueType":"String","value":"A","schemaVersion":1.5,"label":"Name"}
            """), error => error.Code == "SCHEMA_VERSION_INVALID");
    }

    [Fact]
    public void Secret_reference_rejects_plaintext_and_response_omits_the_reference()
    {
        const string password = "super-secret-password";
        var rejected = Errors($$"""
            {"scopeType":"Application","key":"security.sessionKey","valueType":"SecretReference","value":"{{password}}","secretReference":"secretref:platform.key1","schemaVersion":1,"label":"Session"}
            """);
        Assert.Contains(rejected, error => error.Code == "SECRET_VALUE_FORBIDDEN");

        var write = Validate("""
            {"scopeType":"Application","key":"security.sessionKey","valueType":"SecretReference","secretReference":"secretref:platform.key1","schemaVersion":1,"label":"Session"}
            """);
        Assert.Null(write.CanonicalValue);
        Assert.Equal("secretref:platform.key1", write.SecretReference);
        AppConfigurationValueRules.EnsurePersistable(write);

        var invalid = new AppConfigurationWrite
        {
            ScopeType = AppConfigurationScopeType.Application,
            Key = "security.sessionKey",
            ValueType = AppConfigurationValueType.SecretReference,
            CanonicalValue = password,
            SecretReference = "secretref:platform.key1",
            SchemaVersion = 1,
            Label = "Session"
        };
        var exception = Assert.Throws<ArgumentException>(() => AppConfigurationValueRules.EnsurePersistable(invalid));
        Assert.DoesNotContain(password, exception.Message);

        var response = AppConfigurationResponses.ToResponse(new AppConfigurationRecord
        {
            Id = Guid.NewGuid(),
            OwnerType = AppConfigurationOwnerType.Platform,
            OwnerId = "platform",
            ScopeType = write.ScopeType,
            Key = write.Key,
            ValueType = write.ValueType,
            CanonicalValue = null,
            SecretReference = write.SecretReference,
            SchemaVersion = 1,
            Status = AppConfigurationStatus.Active,
            RowVersion = [1, 2, 3, 4, 5, 6, 7, 8],
            Label = write.Label,
            UpdatedAtUtc = DateTimeOffset.UnixEpoch
        });
        var json = JsonSerializer.Serialize(response);
        Assert.True(response.SecretReferenceConfigured);
        Assert.Null(response.Value);
        Assert.DoesNotContain("secretref:", json, StringComparison.Ordinal);
        Assert.DoesNotContain(password, json, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("App.Name")]
    [InlineData("app..name")]
    [InlineData("app.name_extra")]
    [InlineData("app. name")]
    public void Rejects_ambiguous_keys(string key)
    {
        var errors = Errors($$"""
            {"scopeType":"Application","key":"{{key}}","valueType":"String","value":"A","schemaVersion":1,"label":"Name"}
            """);
        Assert.Contains(errors, error => error.Code == "KEY_INVALID");
    }

    [Fact]
    public void Accepts_an_application_admin_theme_for_one_feature_scope()
    {
        var write = Validate("""
            {"scopeType":"Feature","scopeId":"commerce","key":"theme.admin","valueType":"Json","schemaVersion":1,"label":"DruChi Commerce admin theme","category":"theme","value":{"schemaVersion":1,"context":"admin","elements":[],"customPresets":[],"admin":{"mode":"dark","activeSlot":"b","slots":{"a":{"presetId":"enterprise-minimal"},"b":{"presetId":"midnight-glow"}}}}}
            """);
        Assert.Equal("commerce", write.ScopeId);
        Assert.Equal(AppConfigurationValueType.Json, write.ValueType);
        Assert.Contains("midnight-glow", write.CanonicalValue, StringComparison.Ordinal);
        AppConfigurationValueRules.EnsurePersistable(write);
    }

    [Fact]
    public void Rejects_an_admin_theme_with_css_or_an_unapproved_preset()
    {
        var css = Errors("""
            {"scopeType":"Feature","scopeId":"commerce","key":"theme.admin","valueType":"Json","schemaVersion":1,"label":"Theme","value":{"schemaVersion":1,"context":"admin","elements":[],"admin":{"mode":"light","activeSlot":"a","slots":{"a":{"presetId":"enterprise-minimal"},"b":{"presetId":"midnight-glow"},"note":"url(https://evil.test)"}}}}
            """);
        Assert.Contains(css, error => error.Code == "THEME_INVALID");

        var preset = Errors("""
            {"scopeType":"Feature","scopeId":"academy","key":"theme.admin","valueType":"Json","schemaVersion":1,"label":"Theme","value":{"schemaVersion":1,"context":"admin","elements":[],"admin":{"mode":"light","activeSlot":"a","slots":{"a":{"presetId":"glass-neon"},"b":{"presetId":"midnight-glow"}}}}}
            """);
        Assert.Contains(preset, error => error.Code == "THEME_INVALID");
    }

    [Fact]
    public void Leaves_ordinary_json_configuration_outside_the_theme_rule()
    {
        var write = Validate("""
            {"scopeType":"Feature","scopeId":"commerce","key":"app.flags","valueType":"Json","schemaVersion":1,"label":"Flags","value":{"enabled":true}}
            """);
        Assert.Equal("app.flags", write.Key);
    }

    private static AppConfigurationWrite Validate(string json)
    {
        using var document = JsonDocument.Parse(json);
        var ok = AppConfigurationValueRules.TryValidateWrite(document.RootElement, true, out var write, out var errors);
        Assert.True(ok, string.Join("; ", errors.Select(error => error.Code + ":" + error.Message)));
        return write!;
    }

    private static IReadOnlyList<FieldError> Errors(string json)
    {
        using var document = JsonDocument.Parse(json);
        Assert.False(AppConfigurationValueRules.TryValidateWrite(document.RootElement, true, out _, out var errors));
        return errors;
    }
}
