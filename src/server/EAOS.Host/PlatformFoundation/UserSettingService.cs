using System.Text.Json;
using EAOS.Contracts.UserSettings;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Shared User Settings engine for SMP and application-instance hosts.
/// UserId is always taken from the authenticated actor — never from the request body.
/// </summary>
internal sealed class UserSettingService
{
    private readonly TenantSqlDatabase _sql;

    public UserSettingService(TenantSqlDatabase sql) => _sql = sql;

    public UserSettingCollectionDto GetAll(string databaseName, string userId)
    {
        var rows = _sql.ListUserSettings(databaseName, userId);
        return new UserSettingCollectionDto { Settings = rows.Select(row => row.ToDto()).ToArray() };
    }

    public UserSettingCategoryDto GetCategory(string databaseName, string userId, string category)
    {
        UserSettingValidator.ValidateCategory(category);
        var rows = _sql.ListUserSettings(databaseName, userId, category);
        return new UserSettingCategoryDto
        {
            Category = category,
            Settings = rows.Select(row => row.ToDto()).ToArray()
        };
    }

    public UserSettingDto? GetSetting(string databaseName, string userId, string category, string key)
    {
        UserSettingValidator.ValidateCategory(category);
        UserSettingValidator.ValidateKey(key);
        return _sql.ReadUserSetting(databaseName, userId, category, key)?.ToDto();
    }

    public UserSettingDto Upsert(string databaseName, string userId, string category, string key, UserSettingUpdateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        UserSettingValidator.ValidateCategory(category);
        UserSettingValidator.ValidateKey(key);
        if (request.SettingValue is null || request.SettingValue.Value.ValueKind is JsonValueKind.Undefined)
            throw new OnboardingException(400, "invalid-user-setting", "A setting value is required.");

        var json = UserSettingValidator.NormalizeAndValidate(category, key, request.SettingValue.Value, request.SchemaVersion);
        byte[]? expected = null;
        if (!string.IsNullOrWhiteSpace(request.ExpectedRowVersion))
        {
            try
            {
                expected = Convert.FromBase64String(request.ExpectedRowVersion);
            }
            catch (FormatException)
            {
                throw new OnboardingException(400, "invalid-user-setting", "The expected row version is not valid.");
            }
        }

        return _sql.UpsertUserSetting(databaseName, userId, category, key, json, request.SchemaVersion, expected).ToDto();
    }

    public void DeleteSetting(string databaseName, string userId, string category, string key)
    {
        UserSettingValidator.ValidateCategory(category);
        UserSettingValidator.ValidateKey(key);
        if (!_sql.DeleteUserSetting(databaseName, userId, category, key))
            throw new OnboardingException(404, "user-setting-missing", "The user setting was not found.");
    }

    public void DeleteCategory(string databaseName, string userId, string category)
    {
        UserSettingValidator.ValidateCategory(category);
        _sql.DeleteUserSettingCategory(databaseName, userId, category);
    }

    public UserSettingDto? ResetSetting(string databaseName, string userId, string category, string key)
    {
        UserSettingValidator.ValidateCategory(category);
        UserSettingValidator.ValidateKey(key);
        _sql.DeleteUserSetting(databaseName, userId, category, key);
        return null;
    }
}
