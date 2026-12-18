using System.Text.Json;
using EAOS.Contracts.UserSettings;
using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class UserSettingTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-user-setting-" + Guid.NewGuid().ToString("N"));
    private readonly string _prefix = IntegrationTestDatabases.NewPrefix();
    private TenantDatabaseOptions Options => new() { NamePrefix = _prefix };
    private OnboardingService Create() => new(_directory, Options, authorization: new AuthorizationOptions { DevelopmentIdentity = true });

    public void Dispose()
    {
        new TenantSqlDatabase(Options).DropIntegrationDatabases(_prefix);
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void Provisioning_creates_UserSetting_table_and_migration_history()
    {
        var service = Create();
        var tenant = service.RegisterTenant("Settings Co", "settings@example.com", "+919800000101");
        var launch = service.Provision(Pay(service, tenant.Id, "commerce-silver"));
        var database = service.RegisteredDatabaseName(launch.InstanceId);
        var sql = new TenantSqlDatabase(Options);
        Assert.True(sql.ObjectExists(database, "platform", "UserSetting"));
        Assert.Contains(sql.History(database), item => item.MigrationId == TenantSqlDatabase.UserSettingMigrationId && item.Status == "Succeeded");
        sql.EnsureUserSetting(database);
        Assert.Single(sql.History(database), item => item.MigrationId == TenantSqlDatabase.UserSettingMigrationId);
    }

    [Fact]
    public void Settings_are_isolated_by_user_and_support_upsert_delete_and_concurrency()
    {
        var service = Create();
        var tenant = service.RegisterTenant("Isolation Co", "iso@example.com", "+919800000102");
        var launch = service.Provision(Pay(service, tenant.Id, "commerce-silver"));
        service.AssignAccess("user-alice", launch.InstanceId, ["product.read"]);
        service.AssignAccess("user-bob", launch.InstanceId, ["product.read"]);
        var alice = new AccessActor("user-alice", true) { Subject = "user-alice", Issuer = "development", ProviderId = "development" };
        var bob = new AccessActor("user-bob", true) { Subject = "user-bob", Issuer = "development", ProviderId = "development" };

        var created = service.UpsertUserSetting(launch.InstanceId, "commerce", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, Value(90), alice);
        Assert.Equal(90, created.SettingValue.GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(created.RowVersion));

        service.UpsertUserSetting(launch.InstanceId, "commerce", UserSettingCategories.Appearance, AppearanceSettingKeys.ThemeMode, Value("dark"), alice);
        service.UpsertUserSetting(launch.InstanceId, "commerce", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, Value(150), bob);
        var advanced = service.UpsertUserSetting(launch.InstanceId, "commerce", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, Value(95), alice);

        var aliceAll = service.GetUserSettings(launch.InstanceId, "commerce", alice);
        Assert.Equal(2, aliceAll.Settings.Count);
        Assert.All(aliceAll.Settings, item => Assert.Equal("user-alice", item.UserId));
        Assert.Equal(95, service.GetUserSetting(launch.InstanceId, "commerce", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, alice)!.SettingValue.GetInt32());
        Assert.Equal(150, service.GetUserSetting(launch.InstanceId, "commerce", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, bob)!.SettingValue.GetInt32());

        var stale = Assert.Throws<OnboardingException>(() => service.UpsertUserSetting(
            launch.InstanceId,
            "commerce",
            UserSettingCategories.Appearance,
            AppearanceSettingKeys.InterfaceZoom,
            new UserSettingUpdateRequest { SettingValue = JsonSerializer.SerializeToElement(100), SchemaVersion = 1, ExpectedRowVersion = created.RowVersion },
            alice));
        Assert.Equal("concurrency-conflict", stale.Code);

        var updated = service.UpsertUserSetting(
            launch.InstanceId,
            "commerce",
            UserSettingCategories.Appearance,
            AppearanceSettingKeys.InterfaceZoom,
            new UserSettingUpdateRequest { SettingValue = JsonSerializer.SerializeToElement(100), SchemaVersion = 1, ExpectedRowVersion = advanced.RowVersion },
            alice);
        Assert.Equal(100, updated.SettingValue.GetInt32());

        service.DeleteUserSetting(launch.InstanceId, "commerce", UserSettingCategories.Appearance, AppearanceSettingKeys.ThemeMode, alice);
        Assert.Null(service.GetUserSetting(launch.InstanceId, "commerce", UserSettingCategories.Appearance, AppearanceSettingKeys.ThemeMode, alice));
        service.DeleteUserSettingCategory(launch.InstanceId, "commerce", UserSettingCategories.Appearance, alice);
        Assert.Empty(service.GetUserSettingCategory(launch.InstanceId, "commerce", UserSettingCategories.Appearance, alice).Settings);
        Assert.Equal(150, service.GetUserSetting(launch.InstanceId, "commerce", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, bob)!.SettingValue.GetInt32());
    }

    [Fact]
    public void Invalid_zoom_values_are_rejected()
    {
        var service = Create();
        var tenant = service.RegisterTenant("Zoom Co", "zoom@example.com", "+919800000103");
        var launch = service.Provision(Pay(service, tenant.Id, "commerce-silver"));
        service.AssignAccess("user-zoom", launch.InstanceId, ["product.read"]);
        var actor = new AccessActor("user-zoom", true) { Subject = "user-zoom", Issuer = "development", ProviderId = "development" };
        foreach (var zoom in new[] { 45, 49, 51, 92, 127, 201, 205 })
        {
            var error = Assert.Throws<OnboardingException>(() => service.UpsertUserSetting(
                launch.InstanceId,
                "commerce",
                UserSettingCategories.Appearance,
                AppearanceSettingKeys.InterfaceZoom,
                Value(zoom),
                actor));
            Assert.Equal("invalid-user-setting", error.Code);
        }
    }

    [Fact]
    public void Valid_zoom_values_are_accepted()
    {
        var service = Create();
        var tenant = service.RegisterTenant("Zoom Ok", "zoomok@example.com", "+919800000104");
        var launch = service.Provision(Pay(service, tenant.Id, "commerce-silver"));
        service.AssignAccess("user-zoom-ok", launch.InstanceId, ["product.read"]);
        var actor = new AccessActor("user-zoom-ok", true) { Subject = "user-zoom-ok", Issuer = "development", ProviderId = "development" };
        foreach (var zoom in new[] { 50, 55, 75, 90, 95, 100, 125, 150, 175, 195, 200 })
        {
            var saved = service.UpsertUserSetting(
                launch.InstanceId,
                "commerce",
                UserSettingCategories.Appearance,
                AppearanceSettingKeys.InterfaceZoom,
                Value(zoom),
                actor);
            Assert.Equal(zoom, saved.SettingValue.GetInt32());
        }
    }

    [Fact]
    public void Missing_zoom_returns_null_and_unauthenticated_requests_are_rejected()
    {
        var service = Create();
        var tenant = service.RegisterTenant("Zoom Default", "zoomdefault@example.com", "+919800000106");
        var launch = service.Provision(Pay(service, tenant.Id, "commerce-silver"));
        service.AssignAccess("user-zoom-default", launch.InstanceId, ["product.read"]);
        var actor = new AccessActor("user-zoom-default", true) { Subject = "user-zoom-default", Issuer = "development", ProviderId = "development" };

        Assert.Null(service.GetUserSetting(launch.InstanceId, "commerce", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, actor));

        var unauthenticated = Assert.Throws<OnboardingException>(() => service.UpsertUserSetting(
            launch.InstanceId,
            "commerce",
            UserSettingCategories.Appearance,
            AppearanceSettingKeys.InterfaceZoom,
            Value(100),
            new AccessActor("anonymous", false)));
        Assert.Equal(401, unauthenticated.Status);
        Assert.Equal("Unauthenticated", unauthenticated.Code);
    }

    [Fact]
    public void Zoom_is_isolated_across_commerce_and_academy_application_instances()
    {
        var service = Create();
        var tenant = service.RegisterTenant("Multi App Zoom", "multizoom@example.com", "+919800000107");
        var commerce = service.Provision(Pay(service, tenant.Id, "commerce-silver"));
        var academy = service.Provision(Pay(service, tenant.Id, "academy-basic"));
        service.AssignAccess("user-a", commerce.InstanceId, ["product.read"]);
        service.AssignAccess("user-a", academy.InstanceId, ["product.read"]);
        service.AssignAccess("user-b", commerce.InstanceId, ["product.read"]);
        service.AssignAccess("user-b", academy.InstanceId, ["product.read"]);
        var alice = new AccessActor("user-a", true) { Subject = "user-a", Issuer = "development", ProviderId = "development" };
        var bob = new AccessActor("user-b", true) { Subject = "user-b", Issuer = "development", ProviderId = "development" };

        service.UpsertUserSetting(commerce.InstanceId, "commerce", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, Value(90), alice);
        service.UpsertUserSetting(academy.InstanceId, "academy", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, Value(125), alice);
        service.UpsertUserSetting(commerce.InstanceId, "commerce", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, Value(150), bob);
        service.UpsertUserSetting(academy.InstanceId, "academy", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, Value(100), bob);

        Assert.Equal(90, service.GetUserSetting(commerce.InstanceId, "commerce", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, alice)!.SettingValue.GetInt32());
        Assert.Equal(125, service.GetUserSetting(academy.InstanceId, "academy", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, alice)!.SettingValue.GetInt32());
        Assert.Equal(150, service.GetUserSetting(commerce.InstanceId, "commerce", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, bob)!.SettingValue.GetInt32());
        Assert.Equal(100, service.GetUserSetting(academy.InstanceId, "academy", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, bob)!.SettingValue.GetInt32());

        service.AssignAccess("user-c", commerce.InstanceId, ["product.read"]);
        var charlie = new AccessActor("user-c", true) { Subject = "user-c", Issuer = "development", ProviderId = "development" };
        Assert.Null(service.GetUserSetting(commerce.InstanceId, "commerce", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, charlie));
        Assert.Equal(90, service.GetUserSetting(commerce.InstanceId, "commerce", UserSettingCategories.Appearance, AppearanceSettingKeys.InterfaceZoom, alice)!.SettingValue.GetInt32());
    }

    [Fact]
    public void Favourites_reject_duplicates_and_list_preferences_mirror_into_UserSetting()
    {
        var service = Create();
        var tenant = service.RegisterTenant("Fav Co", "fav@example.com", "+919800000105");
        var launch = service.Provision(Pay(service, tenant.Id, "commerce-silver"));
        service.AssignAccess("user-fav", launch.InstanceId, ["product.read"]);
        var actor = new AccessActor("user-fav", true) { Subject = "user-fav", Issuer = "development", ProviderId = "development" };

        var duplicate = Assert.Throws<OnboardingException>(() => service.UpsertUserSetting(
            launch.InstanceId,
            "commerce",
            UserSettingCategories.Favourites,
            "shortcuts",
            Value(new
            {
                items = new[]
                {
                    new { type = "task", reference = "sales.create-invoice" },
                    new { type = "task", reference = "sales.create-invoice" }
                }
            }),
            actor));
        Assert.Equal("invalid-user-setting", duplicate.Code);

        service.UpsertUserSetting(
            launch.InstanceId,
            "commerce",
            UserSettingCategories.Favourites,
            "shortcuts",
            Value(new
            {
                items = new[]
                {
                    new { type = "task", reference = "sales.create-invoice" },
                    new { type = "report", reference = "inventory.stock-summary" }
                }
            }),
            actor);

        var preference = new ListViewPreference
        {
            VisibleColumns = ["name", "sku"],
            ColumnOrder = ["name", "sku"],
            PageSize = 25
        };
        service.SaveListPreference(launch.InstanceId, "commerce", "products", preference, actor);
        var mirrored = service.GetUserSetting(launch.InstanceId, "commerce", UserSettingCategories.List, "list.product-catalogue.product", actor);
        Assert.NotNull(mirrored);
        Assert.Equal(25, mirrored!.SettingValue.GetProperty("pageSize").GetInt32());
    }

    [Fact]
    public void Validator_rejects_invalid_theme_mode_and_accepts_import_category_shape()
    {
        Assert.Throws<OnboardingException>(() => UserSettingValidator.NormalizeAndValidate(
            UserSettingCategories.Appearance,
            AppearanceSettingKeys.ThemeMode,
            JsonSerializer.SerializeToElement("neon"),
            1));

        var importJson = UserSettingValidator.NormalizeAndValidate(
            UserSettingCategories.Import,
            "sales-invoice.csv",
            JsonSerializer.SerializeToElement(new { profiles = Array.Empty<object>() }),
            1);
        Assert.Contains("profiles", importJson, StringComparison.Ordinal);
    }

    private static UserSettingUpdateRequest Value(object value) => new()
    {
        SettingValue = JsonSerializer.SerializeToElement(value),
        SchemaVersion = 1
    };

    private static string Pay(OnboardingService service, string tenantId, string planId, string[]? selected = null)
    {
        var application = planId.StartsWith("academy", StringComparison.Ordinal) ? "academy" : "commerce";
        var quote = service.Quote(new QuoteRequest
        {
            TenantId = tenantId,
            ApplicationCode = application,
            PlanId = planId,
            SelectedPluginIds = selected ?? []
        });
        Assert.True(quote.Payable);
        var payment = service.Pay(quote.CheckoutId, new PayRequest
        {
            TenantId = tenantId,
            MethodId = "cash",
            PaymentDate = "2026-12-01",
            Amount = quote.AmountDue
        });
        service.VerifyPayment(payment.PaymentId, "eaos-admin", "Receipt matches the server invoice.");
        return quote.CheckoutId;
    }
}
