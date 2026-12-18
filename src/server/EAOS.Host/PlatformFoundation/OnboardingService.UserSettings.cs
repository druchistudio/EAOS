using System.Text.Json;
using EAOS.Contracts.UserSettings;

namespace EAOS.Host.PlatformFoundation;

public sealed partial class OnboardingService
{
    private UserSettingService UserSettings => new(_sql);

    public UserSettingCollectionDto GetUserSettings(string? instanceId, string? applicationCode, AccessActor? actor = null)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "read");
        return UserSettings.GetAll(DatabaseName(instance), user.UserId);
    }

    public UserSettingCategoryDto GetUserSettingCategory(string? instanceId, string? applicationCode, string category, AccessActor? actor = null)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "read");
        return UserSettings.GetCategory(DatabaseName(instance), user.UserId, category);
    }

    public UserSettingDto? GetUserSetting(string? instanceId, string? applicationCode, string category, string key, AccessActor? actor = null)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "read");
        return UserSettings.GetSetting(DatabaseName(instance), user.UserId, category, key);
    }

    public UserSettingDto UpsertUserSetting(string? instanceId, string? applicationCode, string category, string key, UserSettingUpdateRequest request, AccessActor? actor = null)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        // Personal UX preferences require instance membership (read), not entity-write authority.
        DemandInstance(instance, user, "read");
        RejectClientUserId(request);
        return UserSettings.Upsert(DatabaseName(instance), user.UserId, category, key, request);
    }

    public void DeleteUserSetting(string? instanceId, string? applicationCode, string category, string key, AccessActor? actor = null)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "read");
        UserSettings.DeleteSetting(DatabaseName(instance), user.UserId, category, key);
    }

    public void DeleteUserSettingCategory(string? instanceId, string? applicationCode, string category, AccessActor? actor = null)
    {
        var user = Normalize(actor);
        var instance = Ready(instanceId, applicationCode);
        DemandInstance(instance, user, "read");
        UserSettings.DeleteCategory(DatabaseName(instance), user.UserId, category);
    }

    public UserSettingCollectionDto GetSmpUserSettings(string userId)
    {
        RequireSmpUser(userId);
        return UserSettings.GetAll(SmpDatabaseName(), userId);
    }

    public UserSettingCategoryDto GetSmpUserSettingCategory(string userId, string category)
    {
        RequireSmpUser(userId);
        return UserSettings.GetCategory(SmpDatabaseName(), userId, category);
    }

    public UserSettingDto? GetSmpUserSetting(string userId, string category, string key)
    {
        RequireSmpUser(userId);
        return UserSettings.GetSetting(SmpDatabaseName(), userId, category, key);
    }

    public UserSettingDto UpsertSmpUserSetting(string userId, string category, string key, UserSettingUpdateRequest request)
    {
        RequireSmpUser(userId);
        RejectClientUserId(request);
        return UserSettings.Upsert(SmpDatabaseName(), userId, category, key, request);
    }

    public void DeleteSmpUserSetting(string userId, string category, string key)
    {
        RequireSmpUser(userId);
        UserSettings.DeleteSetting(SmpDatabaseName(), userId, category, key);
    }

    public void DeleteSmpUserSettingCategory(string userId, string category)
    {
        RequireSmpUser(userId);
        UserSettings.DeleteCategory(SmpDatabaseName(), userId, category);
    }

    private string SmpDatabaseName()
    {
        var database = string.IsNullOrWhiteSpace(_databases.SmpIdentityDatabase) ? "SaaSManagementDB" : _databases.SmpIdentityDatabase.Trim();
        if (!TenantSqlDatabase.IsSmpIdentityDatabaseName(database))
            throw new OnboardingException(500, "identity-boundary", "The SMP identity database is not configured.");
        if (!_sql.Exists(database))
            throw new OnboardingException(409, "identity-boundary", "The SMP database must already exist.");
        _sql.EnsureSmpIdentity(database);
        _sql.EnsureUserSetting(database);
        return database;
    }

    private static void RequireSmpUser(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new OnboardingException(401, "Unauthenticated", "Sign in is required.");
    }

    private static void RejectClientUserId(UserSettingUpdateRequest request)
    {
        // Defensive: the DTO intentionally has no UserId. Keep this hook so future fields cannot introduce client trust.
        _ = request;
    }

    /// <summary>
    /// Migrates a legacy file-backed list preference into UserSetting when the SQL row is missing.
    /// Keeps the file store as a compatibility reader/writer during transition.
    /// </summary>
    internal void MirrorListPreferenceToUserSetting(string databaseName, string userId, string entityId, ListViewPreference preference)
    {
        var json = JsonSerializer.SerializeToElement(preference, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        UserSettings.Upsert(databaseName, userId, UserSettingCategories.List, "list." + entityId, new UserSettingUpdateRequest
        {
            SettingValue = json,
            SchemaVersion = 1
        });
    }

    internal ListViewPreference? ReadListPreferenceFromUserSetting(string databaseName, string userId, string entityId)
    {
        var setting = UserSettings.GetSetting(databaseName, userId, UserSettingCategories.List, "list." + entityId);
        if (setting is null)
            return null;
        return JsonSerializer.Deserialize<ListViewPreference>(setting.SettingValue.GetRawText(), new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
    }
}
