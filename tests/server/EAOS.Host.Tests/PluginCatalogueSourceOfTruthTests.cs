using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EAOS.Host.PlatformAuthoring;
using EAOS.Host.PlatformFoundation;
using EAOS.PluginPlatform.Contributions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.Tests;

public sealed class PluginCatalogueSourceOfTruthTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-plugin-catalogue-" + Guid.NewGuid().ToString("N"));

    public PluginCatalogueSourceOfTruthTests()
    {
        Directory.CreateDirectory(_directory);
        Directory.CreateDirectory(Path.Combine(_directory, "plugins"));
        Directory.CreateDirectory(Path.Combine(_directory, "plugin-entities"));
    }

    [Fact]
    public async Task Available_catalogue_contains_only_registered_plugins()
    {
        WriteStalePlugin("unregistered-sample");
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var plugins = await ReadItems(client, "/api/v1/platform/authoring/plugins");
        Assert.Equal(RegisteredPluginCatalogue.Ids().Order(StringComparer.Ordinal), plugins.Select(item => item.GetProperty("pluginId").GetString()).Order(StringComparer.Ordinal));
        Assert.DoesNotContain(plugins, item => item.GetProperty("pluginId").GetString() == "unregistered-sample");
        Assert.Contains(plugins, item => item.GetProperty("pluginId").GetString() == "gst");
    }

    [Fact]
    public async Task Stale_json_cannot_make_an_unregistered_plugin_available()
    {
        WriteStalePlugin("unregistered-sample");
        WriteDraft("druchi-commerce", "commerce", "DruChi Commerce", """[{ "pluginId": "unregistered-sample", "requirement": "Mandatory", "versionRange": "^1.0.0" }]""");
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var plugins = await ReadItems(client, "/api/v1/platform/authoring/plugins");
        Assert.DoesNotContain(plugins, item => item.GetProperty("pluginId").GetString() == "unregistered-sample");

        var composition = await client.GetFromJsonAsync<JsonElement>("/api/v1/platform/authoring/applications/druchi-commerce/composition");
        Assert.Empty(composition.GetProperty("items").EnumerateArray());

        var available = await ReadItems(client, "/api/v1/platform/authoring/applications/druchi-commerce/available-plugins");
        Assert.DoesNotContain(available, item => item.GetProperty("pluginId").GetString() == "unregistered-sample");
    }

    [Fact]
    public async Task Application_composition_routes_are_registered_on_the_host_startup_path()
    {
        WriteDraft("druchi-commerce", "commerce", "DruChi Commerce", "[]");
        WriteDraft("druchi-academy", "academy", "DruChi Academy", "[]");
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var applications = await client.GetAsync("/api/v1/platform/authoring/applications");
        Assert.Equal(HttpStatusCode.OK, applications.StatusCode);

        var commerce = await client.GetAsync("/api/v1/platform/authoring/applications/druchi-commerce");
        Assert.Equal(HttpStatusCode.OK, commerce.StatusCode);
        var academy = await client.GetAsync("/api/v1/platform/authoring/applications/druchi-academy");
        Assert.Equal(HttpStatusCode.OK, academy.StatusCode);

        var commerceComposition = await client.GetAsync("/api/v1/platform/authoring/applications/druchi-commerce/composition");
        Assert.Equal(HttpStatusCode.OK, commerceComposition.StatusCode);
        var academyComposition = await client.GetAsync("/api/v1/platform/authoring/applications/druchi-academy/composition");
        Assert.Equal(HttpStatusCode.OK, academyComposition.StatusCode);

        var commerceAvailable = await client.GetAsync("/api/v1/platform/authoring/applications/druchi-commerce/available-plugins");
        Assert.Equal(HttpStatusCode.OK, commerceAvailable.StatusCode);
        var academyAvailable = await client.GetAsync("/api/v1/platform/authoring/applications/druchi-academy/available-plugins");
        Assert.Equal(HttpStatusCode.OK, academyAvailable.StatusCode);

        var plugins = await client.GetAsync("/api/v1/platform/authoring/plugins");
        Assert.Equal(HttpStatusCode.OK, plugins.StatusCode);
        var preview = await client.GetAsync("/api/v1/platform/authoring/applications/druchi-commerce/preview");
        Assert.Equal(HttpStatusCode.OK, preview.StatusCode);

        var save = await client.PutAsJsonAsync("/api/v1/platform/authoring/applications/druchi-commerce/composition", new { items = Array.Empty<object>() });
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);
    }

    [Fact]
    public async Task Application_compatibility_is_respected_and_gst_appears_only_where_declared()
    {
        WriteDraft("druchi-commerce", "commerce", "DruChi Commerce", "[]");
        WriteDraft("druchi-academy", "academy", "DruChi Academy", "[]");
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var commerce = await ReadItems(client, "/api/v1/platform/authoring/applications/druchi-commerce/available-plugins");
        var academy = await ReadItems(client, "/api/v1/platform/authoring/applications/druchi-academy/available-plugins");
        var gst = RegisteredPluginCatalogue.Find("gst");
        Assert.NotNull(gst);
        Assert.True(RegisteredPluginCatalogue.SupportsApplication(gst, "druchi-commerce", "commerce"));
        Assert.False(RegisteredPluginCatalogue.SupportsApplication(gst, "druchi-academy", "academy"));
        Assert.Contains(commerce, item => item.GetProperty("pluginId").GetString() == "gst");
        Assert.DoesNotContain(academy, item => item.GetProperty("pluginId").GetString() == "gst");
    }

    [Fact]
    public async Task Incompatible_plugin_cannot_be_added_to_an_application()
    {
        WriteDraft("druchi-academy", "academy", "DruChi Academy", "[]");
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var response = await client.PutAsJsonAsync("/api/v1/platform/authoring/applications/druchi-academy/composition", new
        {
            items = new[] { new { pluginId = "gst", requirement = "Optional", versionRange = "^1.0.0" } }
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var composition = await client.GetFromJsonAsync<JsonElement>("/api/v1/platform/authoring/applications/druchi-academy/composition");
        Assert.Empty(composition.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Already_composed_plugin_is_excluded_from_add_plugin_lookup()
    {
        WriteDraft("druchi-commerce", "commerce", "DruChi Commerce", "[]");
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var save = await client.PutAsJsonAsync("/api/v1/platform/authoring/applications/druchi-commerce/composition", new
        {
            items = new[] { new { pluginId = "gst", requirement = "Optional", versionRange = "^1.0.0" } }
        });
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);

        var available = await ReadItems(client, "/api/v1/platform/authoring/applications/druchi-commerce/available-plugins");
        Assert.DoesNotContain(available, item => item.GetProperty("pluginId").GetString() == "gst");

        var composition = await client.GetFromJsonAsync<JsonElement>("/api/v1/platform/authoring/applications/druchi-commerce/composition");
        var item = Assert.Single(composition.GetProperty("items").EnumerateArray());
        Assert.Equal("gst", item.GetProperty("pluginId").GetString());
        Assert.Equal("Optional", item.GetProperty("requirement").GetString());
    }

    [Fact]
    public async Task Application_composition_uses_plugin_application_requirement()
    {
        WriteDraft("druchi-commerce", "commerce", "DruChi Commerce", "[]");
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var save = await client.PutAsJsonAsync("/api/v1/platform/authoring/applications/druchi-commerce/composition", new
        {
            items = new[] { new { pluginId = "gst", requirement = "Mandatory", versionRange = "^1.0.0" } }
        });
        Assert.Equal(HttpStatusCode.OK, save.StatusCode);

        CatalogueDatabase.EnsureLoaded();
        Assert.Equal("Mandatory", PlatformCatalogue.Requirement("gst", "commerce"));
        Assert.True(PlatformCatalogue.IsMandatory("gst", "commerce"));

        var restore = await client.PutAsJsonAsync("/api/v1/platform/authoring/applications/druchi-commerce/composition", new
        {
            items = new[] { new { pluginId = "gst", requirement = "Optional", versionRange = "^1.0.0" } }
        });
        Assert.Equal(HttpStatusCode.OK, restore.StatusCode);
        CatalogueDatabase.ReloadBound();
        Assert.Equal("Optional", PlatformCatalogue.Requirement("gst", "commerce"));
        Assert.False(PlatformCatalogue.IsMandatory("gst", "commerce"));
    }

    [Fact]
    public void Mandatory_plugin_configuration_is_not_hard_coded()
    {
        CatalogueDatabase.EnsureLoaded();
        CatalogueDatabase.RestoreOptionalRequirements();
        Assert.DoesNotContain("unregistered-sample", PlatformCatalogue.Mandatory("commerce").Select(item => item.Value));
        Assert.False(PlatformCatalogue.IsMandatory("gst", "commerce"));
        Assert.Empty(PlatformCatalogue.Mandatory("academy"));
    }

    [Fact]
    public async Task Academy_remains_empty_when_no_composition_is_configured()
    {
        WriteDraft("druchi-academy", "academy", "DruChi Academy", "[]");
        using var factory = CreateFactory();
        using var client = factory.CreateClient();

        var composition = await client.GetFromJsonAsync<JsonElement>("/api/v1/platform/authoring/applications/druchi-academy/composition");
        Assert.Empty(composition.GetProperty("items").EnumerateArray());
        var draft = await client.GetFromJsonAsync<JsonElement>("/api/v1/platform/authoring/applications/druchi-academy");
        Assert.Empty(draft.GetProperty("plugins").EnumerateArray());
    }

    [Fact]
    public void Stale_sql_plugin_rows_are_not_part_of_the_available_catalogue()
    {
        CatalogueDatabase.EnsureLoaded();
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__SaaSManagementDB");
        Assert.False(string.IsNullOrWhiteSpace(connectionString));
        using (var connection = new SqlConnection(connectionString))
        {
            connection.Open();
            Assert.NotEqual("SaaSManagementDB", connection.Database);
            using var command = connection.CreateCommand();
            command.CommandText = """
                IF NOT EXISTS (SELECT 1 FROM [control].[Plugin] WHERE Id = N'unregistered-sample')
                INSERT INTO [control].[Plugin]
                    (Id, Name, Description, Publisher, Version, Applications, Mandatory, Price, IncludedFromLevel, RequiredConfigurationId, EntitlementId, MigrationId)
                VALUES
                    (N'unregistered-sample', N'Unregistered Sample Plugin', N'Stale row', N'druchi', N'1.0.0', N'commerce', 1, NULL, NULL, NULL, N'unregistered-sample-use', N'stale');
                IF NOT EXISTS (SELECT 1 FROM [control].[PluginApplication] WHERE PluginId = N'unregistered-sample' AND ApplicationCode = N'commerce')
                INSERT INTO [control].[PluginApplication] (PluginId, ApplicationCode, Requirement)
                VALUES (N'unregistered-sample', N'commerce', N'Mandatory');
                """;
            command.ExecuteNonQuery();
        }

        CatalogueDatabase.ReloadBound();
        Assert.DoesNotContain(PlatformCatalogue.Plugins, plugin => plugin.Id == "unregistered-sample");
        Assert.False(PlatformCatalogue.IsMandatory("unregistered-sample", "commerce"));
        Assert.Contains(PlatformCatalogue.Plugins, plugin => plugin.Id == "gst");
        Assert.DoesNotContain(CatalogueModelStore.ListPlugins(connectionString!), plugin => plugin.PluginId == "unregistered-sample");
    }

    [Fact]
    public void Generic_plugin_platform_still_resolves_registered_contributions_and_entitlements()
    {
        HostPluginRegistration.RegisterContributions();
        Assert.Contains(PluginContributionRegistry.CatalogueContributions(), contribution => contribution.Descriptor.Id == "gst");
        CatalogueDatabase.EnsureLoaded();
        var gst = Assert.Single(PlatformCatalogue.Plugins);
        Assert.Equal("gst", gst.Id);
        Assert.True(PlatformCatalogue.Supports(gst, "commerce"));
        var silver = PlatformCatalogue.FindPlan("commerce-silver");
        Assert.NotNull(silver);
        Assert.False(PlatformCatalogue.IsMandatory("gst", "commerce"));
        _ = PlatformCatalogue.IsIncluded(gst, "commerce", silver!.NumericLevel);
    }

    [Fact]
    public async Task Unregistered_plugin_cannot_be_created_from_authoring()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/platform/authoring/plugins", new
        {
            pluginId = "unregistered-sample",
            pluginCode = "catalogue",
            name = "Unregistered Sample Plugin",
            description = "Owns product",
            publisherId = "druchi",
            version = "1.0.0",
            contractCompatibility = "^1.0.0",
            schemaCompatibility = "^1.0.0",
            supportedApplications = new[] { new { applicationId = "druchi-commerce", versionRange = "^1.0.0" } },
            dependencies = Array.Empty<object>(),
            declaredCapabilities = Array.Empty<string>(),
            requiredCapabilities = Array.Empty<string>(),
            databaseRequirements = Array.Empty<string>()
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var plugins = await ReadItems(client, "/api/v1/platform/authoring/plugins");
        Assert.DoesNotContain(plugins, item => item.GetProperty("pluginId").GetString() == "unregistered-sample");
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, true);
        try
        {
            CatalogueDatabase.EnsureLoaded();
            CatalogueDatabase.RestoreOptionalRequirements();
        }
        catch (InvalidOperationException)
        {
        }
    }

    private WebApplicationFactory<Program> CreateFactory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("PlatformAuthoring:Directory", _directory));

    private void WriteStalePlugin(string pluginId)
    {
        var json = $$"""
            {
              "documentKind": "eaos.platform.plugin.catalogue",
              "documentSchema": 1,
              "revision": 1,
              "savedAtUtc": "2026-12-03T18:02:23.7880614+00:00",
              "status": "Active",
              "pluginId": "{{pluginId}}",
              "pluginCode": "catalogue",
              "name": "Unregistered Sample Plugin",
              "description": "Owns product",
              "publisherId": "druchi",
              "version": "1.0.0",
              "contractCompatibility": "^1.0.0",
              "schemaCompatibility": "^1.0.0",
              "supportedApplications": [
                { "applicationId": "druchi-commerce", "versionRange": "^1.0.0" }
              ],
              "dependencies": [],
              "declaredCapabilities": [],
              "requiredCapabilities": [],
              "databaseRequirements": []
            }
            """;
        File.WriteAllText(Path.Combine(_directory, "plugins", pluginId + ".json"), json);
    }

    private void WriteDraft(string applicationId, string applicationCode, string name, string pluginsJson)
    {
        var json = $$"""
            {
              "documentKind": "eaos.platform.authoring.draft",
              "documentSchema": 2,
              "lifecycle": "Draft",
              "revision": 1,
              "savedAtUtc": "2026-12-19T00:00:00+00:00",
              "applicationId": "{{applicationId}}",
              "applicationCode": "{{applicationCode}}",
              "name": "{{name}}",
              "description": "",
              "version": "1.0.0",
              "status": "Active",
              "metadataNamespace": "{{applicationId}}",
              "plugins": {{pluginsJson}},
              "entities": []
            }
            """;
        File.WriteAllText(Path.Combine(_directory, applicationId + ".json"), json);
    }

    private static async Task<JsonElement[]> ReadItems(HttpClient client, string path)
    {
        var document = await client.GetFromJsonAsync<JsonElement>(path);
        return document.GetProperty("items").EnumerateArray().Select(item => item.Clone()).ToArray();
    }
}
