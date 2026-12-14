using EAOS.Host.PlatformFoundation;

namespace EAOS.Host.Tests;

public sealed class ListViewEngineTests
{
    [Fact]
    public void Product_list_metadata_declares_default_and_hidden_columns()
    {
        var product = RuntimeMetadataCatalogue.Contributions.SelectMany(item => item.Entities).Single(item => item.Id == "product-catalogue.product");
        Assert.Equal(["name", "sku", "categoryId", "brandId", "mrp", "status"], product.List.Columns);
        Assert.Contains("description", product.List.AvailableColumns);
        Assert.DoesNotContain("description", product.List.Columns);
        Assert.Equal("name", product.List.PrimaryField);
        Assert.Equal(["sku", "categoryId"], product.List.MobileSecondary);
        Assert.Equal("mrp", product.List.MobileValue);
        Assert.True(product.List.AllowClone);
        Assert.True(product.List.AllowDelete);
        Assert.Contains("sku", product.List.CloneOmit);
        Assert.Equal("product.archive", product.List.DeletePermission);

        var readOnly = RuntimeMetadataResolver.Resolve("commerce", ["product-catalogue"], new HashSet<string>(["product.read"], StringComparer.Ordinal), new HashSet<string>(StringComparer.Ordinal));
        var projected = readOnly.Entities.Single(item => item.Id == "product-catalogue.product");
        Assert.False(projected.List.AllowCreate);
        Assert.False(projected.List.AllowClone);
        Assert.False(projected.List.AllowDelete);
        Assert.DoesNotContain(projected.Fields, field => field.Id == "costPrice");

        var academic = RuntimeMetadataResolver.Resolve("academy", ["academic-structure"], new HashSet<string>(["class.read", "class.create"], StringComparer.Ordinal), new HashSet<string>(StringComparer.Ordinal));
        Assert.True(academic.Entities.Single(item => item.Id == "academic-structure.class").List.AllowClone);
        Assert.False(academic.Entities.Single(item => item.Id == "academic-structure.class").List.AllowDelete);
    }

    [Fact]
    public void List_query_combines_filters_sorts_numbers_and_grouping()
    {
        var entity = RuntimeMetadataCatalogue.Contributions.SelectMany(item => item.Entities).Single(item => item.Id == "product-catalogue.product");
        var rows = new[]
        {
            Row("1", ("name", "B"), ("sku", "B"), ("categoryId", "cloth"), ("mrp", "2.00"), ("status", "active")),
            Row("2", ("name", "A"), ("sku", "A"), ("categoryId", "cloth"), ("mrp", "10.00"), ("status", "active")),
            Row("3", ("name", "C"), ("sku", "C"), ("categoryId", "food"), ("mrp", ""), ("status", "archived"))
        };
        var page = RuntimeListEngine.Apply(entity, rows, new RuntimeListRequest
        {
            Filters = new Dictionary<string, string?> { ["status"] = "active", ["categoryId"] = "cloth" },
            Sorts = [new RuntimeSort("mrp", "asc")],
            Group = "categoryId"
        });
        Assert.Equal(["1", "2"], page.Items.Select(item => item.Id));
        var numbers = RuntimeListEngine.Apply(entity, rows, new RuntimeListRequest { Sorts = [new RuntimeSort("mrp", "desc")] });
        Assert.Equal("2", numbers.Items[0].Id);
        Assert.Equal("3", numbers.Items[^1].Id);
        Assert.Throws<RuntimeValidationException>(() => RuntimeListEngine.Apply(entity, rows, new RuntimeListRequest { Group = "description" }));
        Assert.Throws<RuntimeValidationException>(() => RuntimeListEngine.Apply(entity, rows, new RuntimeListRequest { Sort = "secret" }));
    }

    [Fact]
    public void Preference_validation_rejects_unknown_columns_and_accepts_a_user_scope_document()
    {
        var entity = RuntimeMetadataCatalogue.Contributions.SelectMany(item => item.Entities).Single(item => item.Id == "product-catalogue.product");
        Assert.Throws<RuntimeValidationException>(() => ListPreferenceStore.Validate(entity, new ListViewPreference { VisibleColumns = ["secret"], PageSize = 25 }));
        Assert.Throws<RuntimeValidationException>(() => ListPreferenceStore.Validate(entity, new ListViewPreference { Grouping = ["description"], PageSize = 25 }));
        var valid = new ListViewPreference { VisibleColumns = ["name", "sku"], ColumnOrder = ["name", "sku", "description"], Sorts = [new ListSortPreference { Id = "name", Direction = "asc" }], PageSize = 10 };
        ListPreferenceStore.Validate(entity, valid);
        var directory = Path.Combine(Path.GetTempPath(), "eaos-list-pref-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var store = new ListPreferenceStore(Path.Combine(directory, "list-preferences.json"));
            store.Write("user-a", "instance-a", entity.Id, valid);
            store.Write("user-b", "instance-a", entity.Id, new ListViewPreference { VisibleColumns = ["mrp"], PageSize = 50 });
            Assert.Equal(10, store.Read("user-a", "instance-a", entity.Id)!.PageSize);
            Assert.Equal(50, store.Read("user-b", "instance-a", entity.Id)!.PageSize);
            Assert.Null(store.Read("user-a", "instance-b", entity.Id));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void Management_list_preferences_stay_on_the_platform_actor_and_reject_secret_columns()
    {
        var databases = ManagementListCatalogue.Entity("smp.databases");
        Assert.DoesNotContain(databases.Fields, field => field.Id is "connectionString" or "password" or "connectionProfileId" or "configurationReference" or "namePrefix");
        Assert.Throws<OnboardingException>(() => ManagementListCatalogue.Require("smp.unknown"));
        var directory = Path.Combine(Path.GetTempPath(), "eaos-smp-list-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var service = new OnboardingService(directory, payments: new PaymentVerificationOptions { Administrators = ["eaos-admin", "other-admin"] });
            Assert.Throws<OnboardingException>(() => service.ReadManagementListPreference("eaos-admin", "payment-verification", "smp.plugins"));
            Assert.Throws<OnboardingException>(() => service.SaveManagementListPreference("eaos-admin", "platform-management", "smp.databases", new ListViewPreference { VisibleColumns = ["connectionString"], PageSize = 25 }));
            var saved = service.SaveManagementListPreference("eaos-admin", "platform-management", "smp.plugins", new ListViewPreference { VisibleColumns = ["name", "status"], PageSize = 10 });
            Assert.Equal(10, saved.PageSize);
            Assert.Equal(10, service.ReadManagementListPreference("eaos-admin", "platform-management", "smp.plugins")!.PageSize);
            Assert.Null(service.ReadManagementListPreference("other-admin", "platform-management", "smp.plugins"));
            var payment = service.SaveManagementListPreference("eaos-admin", "payment-verification", "smp.payments", new ListViewPreference { VisibleColumns = ["paymentId", "state"], PageSize = 25 });
            Assert.Contains("paymentId", payment.VisibleColumns);
            Assert.Null(service.ReadManagementListPreference("other-admin", "payment-verification", "smp.payments"));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    private static RuntimeRecord Row(string id, params (string Key, string Value)[] pairs) => new()
    {
        Id = id,
        Values = pairs.ToDictionary(pair => pair.Key, pair => (string?)pair.Value)
    };
}
