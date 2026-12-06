using EAOS.Host.PlatformAuthoring;

namespace EAOS.Host.Tests;

public sealed class PluginCatalogueTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-catalogue-" + Guid.NewGuid().ToString("N"));
    private readonly DateTimeOffset _clock = new(2026, 12, 3, 17, 15, 0, TimeSpan.Zero);

    [Fact]
    public void Catalogue_crud_works_without_an_application_and_survives_a_new_host()
    {
        var first = Service();
        Assert.Empty(first.ListPlugins());
        var created = first.CreatePlugin(Plugin("product-catalogue", "catalogue"));
        Assert.Equal(AuthoringOutcomeKind.Saved, created.Kind);
        Assert.Empty(first.List());
        Assert.Equal("product-catalogue", Assert.Single(first.ListPlugins()).PluginId);
        Assert.Equal("Product Catalogue", first.OpenPlugin("product-catalogue").Plugin!.Name);
        Assert.Equal("druchi", first.OpenPlugin("product-catalogue").Plugin!.PublisherId);
        Assert.Equal("Active", first.OpenPlugin("product-catalogue").Plugin!.Status);
        Assert.Equal(_clock, first.OpenPlugin("product-catalogue").Plugin!.SavedAtUtc);

        var edited = first.UpdatePlugin("product-catalogue", Plugin("product-catalogue", "catalogue", "Catalogue"));
        Assert.Equal(AuthoringOutcomeKind.Saved, edited.Kind);
        Assert.Equal("Catalogue", edited.Plugin!.Name);
        Assert.Equal("product-catalogue", edited.Plugin.PluginId);
        Assert.Equal(2, edited.Plugin.Revision);

        var second = Service();
        Assert.Equal("Catalogue", second.OpenPlugin("product-catalogue").Plugin!.Name);
        Assert.Equal(AuthoringOutcomeKind.Deleted, second.DeletePlugin("product-catalogue").Kind);
        Assert.Equal(AuthoringOutcomeKind.NotFound, second.OpenPlugin("product-catalogue").Kind);
        Assert.False(File.Exists(Path.Combine(_directory, "plugins", "product-catalogue.json")));
    }

    [Fact]
    public void Duplicate_invalid_and_failed_updates_do_not_mutate_the_catalogue()
    {
        var service = Service();
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreatePlugin(Plugin("product-catalogue", "catalogue")).Kind);
        var before = File.ReadAllText(Path.Combine(_directory, "plugins", "product-catalogue.json"));

        var duplicate = service.CreatePlugin(Plugin("product-catalogue", "other"));
        Assert.Equal("DUPLICATE_PLUGIN", duplicate.ProblemCode);
        Assert.Equal(before, File.ReadAllText(Path.Combine(_directory, "plugins", "product-catalogue.json")));

        var invalid = Plugin("inventory", "inventory");
        invalid.Version = "not-a-version";
        var rejected = service.CreatePlugin(invalid);
        Assert.Equal(AuthoringOutcomeKind.Rejected, rejected.Kind);
        Assert.Contains(rejected.Diagnostics, item => item.Code == "InvalidIdentifier" && item.Path == "version");
        Assert.False(File.Exists(Path.Combine(_directory, "plugins", "inventory.json")));

        var identity = Plugin("product-catalogue", "catalogue", "Renamed");
        identity.PublisherId = "other-publisher";
        var immutable = service.UpdatePlugin("product-catalogue", identity);
        Assert.Equal("IMMUTABLE_IDENTITY", immutable.ProblemCode);
        Assert.Equal(before, File.ReadAllText(Path.Combine(_directory, "plugins", "product-catalogue.json")));
    }

    [Fact]
    public void Delete_is_rejected_when_an_application_or_plugin_depends_on_the_record()
    {
        var service = Service();
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreateApplication(Commerce()).Kind);
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreateApplication(Academy()).Kind);
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreatePlugin(Plugin("product-catalogue", "catalogue")).Kind);
        var inventory = Plugin("inventory", "inventory");
        inventory.Dependencies = [new PluginDependencyRequest { PluginId = "product-catalogue", VersionRange = "^1.0.0" }];
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreatePlugin(inventory).Kind);
        Assert.Equal(AuthoringOutcomeKind.Saved, service.SaveComposition("druchi-commerce", Composition("product-catalogue")).Kind);
        Assert.Equal(AuthoringOutcomeKind.Saved, service.SaveComposition("druchi-academy", Composition("product-catalogue")).Kind);
        Assert.Equal("product-catalogue", service.Open("druchi-commerce").Draft!.Plugins[0].PluginId);
        Assert.Equal("product-catalogue", service.Open("druchi-academy").Draft!.Plugins[0].PluginId);
        Assert.Single(service.ListPlugins(), plugin => plugin.PluginId == "product-catalogue");

        var blocked = service.DeletePlugin("product-catalogue");
        Assert.Equal("PLUGIN_IN_USE", blocked.ProblemCode);
        Assert.Contains(blocked.Diagnostics, item => item.Code == "PLUGIN_IN_USE" && item.Path == "applications/druchi-academy");
        Assert.Contains(blocked.Diagnostics, item => item.Code == "PLUGIN_IN_USE" && item.Path == "applications/druchi-commerce");
        Assert.Contains(blocked.Diagnostics, item => item.Code == "PLUGIN_REQUIRED" && item.Path == "plugins/inventory");
        Assert.Equal("PLUGIN_IN_USE|PLUGIN_IN_USE|PLUGIN_REQUIRED", string.Join("|", blocked.Diagnostics.Select(item => item.Code)));
        Assert.NotNull(service.OpenPlugin("product-catalogue").Plugin);

        Assert.Equal(AuthoringOutcomeKind.Saved, service.SaveComposition("druchi-commerce", new SaveCompositionRequest { Items = [] }).Kind);
        Assert.Empty(service.Open("druchi-commerce").Draft!.Plugins);
        Assert.Equal("product-catalogue", service.Open("druchi-academy").Draft!.Plugins[0].PluginId);
        var stillBlocked = service.DeletePlugin("product-catalogue");
        Assert.Equal(AuthoringOutcomeKind.Rejected, stillBlocked.Kind);
        Assert.NotNull(service.OpenPlugin("product-catalogue").Plugin);

        Assert.Equal(AuthoringOutcomeKind.Saved, service.SaveComposition("druchi-academy", new SaveCompositionRequest { Items = [] }).Kind);
        var dependencyBlocked = service.DeletePlugin("product-catalogue");
        Assert.Equal("PLUGIN_REQUIRED", dependencyBlocked.ProblemCode);
        Assert.NotNull(service.OpenPlugin("product-catalogue").Plugin);
        Assert.Equal(AuthoringOutcomeKind.Deleted, service.DeletePlugin("inventory").Kind);
        Assert.Equal(AuthoringOutcomeKind.Deleted, service.DeletePlugin("product-catalogue").Kind);
    }

    [Fact]
    public void Composition_rejects_unknown_and_duplicate_plugins_without_a_partial_write()
    {
        var service = Service();
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreateApplication(Commerce()).Kind);
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreatePlugin(Plugin("product-catalogue", "catalogue")).Kind);
        Assert.Equal(AuthoringOutcomeKind.Saved, service.SaveComposition("druchi-commerce", Composition("product-catalogue")).Kind);
        var before = File.ReadAllText(Path.Combine(_directory, "druchi-commerce.json"));

        var missing = service.SaveComposition("druchi-commerce", Composition("inventory"));
        Assert.Contains(missing.Diagnostics, item => item.Code == "PLUGIN_NOT_IN_CATALOGUE");
        Assert.Equal(before, File.ReadAllText(Path.Combine(_directory, "druchi-commerce.json")));

        var duplicate = service.SaveComposition("druchi-commerce", new SaveCompositionRequest
        {
            Items =
            [
                new CompositionEntryRequest { PluginId = "product-catalogue", Requirement = "Mandatory", VersionRange = "^1.0.0" },
                new CompositionEntryRequest { PluginId = "product-catalogue", Requirement = "Optional", VersionRange = "^1.0.0" }
            ]
        });
        Assert.Contains(duplicate.Diagnostics, item => item.Code == "DUPLICATE_COMPOSITION");
        Assert.Equal(before, File.ReadAllText(Path.Combine(_directory, "druchi-commerce.json")));
        Assert.Equal("Mandatory", Assert.Single(service.GetComposition("druchi-commerce")!.Items).Requirement);
    }

    [Fact]
    public void Version_change_that_breaks_a_composition_is_reported_and_not_saved()
    {
        var service = Service();
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreateApplication(Commerce()).Kind);
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreatePlugin(Plugin("product-catalogue", "catalogue")).Kind);
        Assert.Equal(AuthoringOutcomeKind.Saved, service.SaveComposition("druchi-commerce", Composition("product-catalogue")).Kind);
        var before = File.ReadAllText(Path.Combine(_directory, "plugins", "product-catalogue.json"));
        var next = Plugin("product-catalogue", "catalogue");
        next.Version = "2.0.0";
        var impact = service.UpdatePlugin("product-catalogue", next);
        Assert.Equal("COMPOSITION_IMPACT", impact.ProblemCode);
        Assert.Contains("druchi-commerce", Assert.Single(impact.Diagnostics).Message, StringComparison.Ordinal);
        Assert.Equal(before, File.ReadAllText(Path.Combine(_directory, "plugins", "product-catalogue.json")));
        Assert.Equal("^1.0.0", service.GetComposition("druchi-commerce")!.Items[0].VersionRange);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, true);
    }

    private PlatformAuthoringService Service() => new(new AuthoringDraftStore(_directory), new PluginCatalogueStore(Path.Combine(_directory, "plugins")), () => _clock);

    private static CreateApplicationRequest Commerce() => Application("druchi-commerce", "commerce", "DruChi Commerce");

    private static CreateApplicationRequest Academy() => Application("druchi-academy", "academy", "DruChi Academy");

    private static CreateApplicationRequest Application(string id, string code, string name) => new()
    {
        ApplicationId = id,
        ApplicationCode = code,
        Name = name,
        Description = "Authoring draft",
        Version = "1.0.0",
        MetadataNamespace = id
    };

    private static UpsertPluginRequest Plugin(string id, string code, string? name = null) => new()
    {
        PluginId = id,
        PluginCode = code,
        Name = name ?? "Product Catalogue",
        Description = "Catalogue plugin",
        PublisherId = "druchi",
        Version = "1.0.0",
        ContractCompatibility = "^1.0.0",
        SchemaCompatibility = "^1.0.0",
        SupportedApplications =
        [
            new SupportedApplicationRequest { ApplicationId = "druchi-commerce", VersionRange = "^1.0.0" },
            new SupportedApplicationRequest { ApplicationId = "druchi-academy", VersionRange = "^1.0.0" }
        ]
    };

    private static SaveCompositionRequest Composition(string pluginId) => new()
    {
        Items = [new CompositionEntryRequest { PluginId = pluginId, Requirement = "Mandatory", VersionRange = "^1.0.0" }]
    };
}
