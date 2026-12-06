using EAOS.Host.PlatformAuthoring;

namespace EAOS.Host.Tests;

public sealed class PlatformAuthoringServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "eaos-authoring-" + Guid.NewGuid().ToString("N"));
    private readonly DateTimeOffset _clock = new(2026, 12, 3, 16, 30, 0, TimeSpan.Zero);

    [Fact]
    public void Create_register_entity_reopen_and_preview_preserve_identity()
    {
        var first = Service();
        var created = first.CreateApplication(Application());
        Assert.Equal(AuthoringOutcomeKind.Saved, first.CreatePlugin(Plugin()).Kind);
        var registered = first.SaveComposition(created.Draft!.ApplicationId, Composition());
        Assert.Equal(AuthoringOutcomeKind.Saved, registered.Kind);
        var defined = first.DefineEntity(created.Draft.ApplicationId, Entity());

        Assert.Equal(AuthoringOutcomeKind.Saved, defined.Kind);
        var draft = defined.Draft!;
        Assert.Equal("druchi-commerce", draft.ApplicationId);
        Assert.Equal("commerce", draft.ApplicationCode);
        Assert.Equal("1.0.0", draft.Version);
        Assert.Equal("Draft", draft.Lifecycle);
        Assert.Equal(2, draft.Revision);
        Assert.Equal(_clock, draft.SavedAtUtc);
        Assert.Equal("product-catalogue", Assert.Single(draft.Plugins).PluginId);
        var entity = Assert.Single(draft.Entities);
        Assert.Equal("product-definition", entity.DefinitionId);
        Assert.Equal("product", entity.EntityId);
        Assert.Equal("product-catalogue", entity.PluginId);
        Assert.Equal("product-catalogue", entity.Namespace);
        Assert.Equal(["name", "price"], entity.Fields.Select(field => field.FieldId).ToArray());
        Assert.Equal(38, entity.Fields[1].Precision);
        Assert.Equal(6, entity.Fields[1].Scale);
        Assert.Equal("AwayFromZero", entity.Fields[1].RoundingPolicy);

        var reopened = Service().Open(draft.ApplicationId);
        Assert.Equal(AuthoringOutcomeKind.Opened, reopened.Kind);
        Assert.Equal(draft.ApplicationId, reopened.Draft!.ApplicationId);
        Assert.Equal(draft.Revision, reopened.Draft.Revision);
        Assert.Equal(entity.EntityId, Assert.Single(reopened.Draft.Entities).EntityId);
        Assert.Equal(entity.Fields.Select(field => field.FieldId), reopened.Draft.Entities[0].Fields.Select(field => field.FieldId));

        var preview = Service().Preview(draft.ApplicationId);
        Assert.NotNull(preview);
        Assert.False(preview.MetadataExecution);
        Assert.Equal("Design-time preview", preview.Label);
        Assert.Contains("does not execute", preview.Notice, StringComparison.Ordinal);
        Assert.Equal("product", preview.Definition!.Entities[0].EntityId);
        Assert.Equal("Name", preview.Definition.Entities[0].Fields[0].DisplayLabel);
        Assert.DoesNotContain("Server=", File.ReadAllText(Path.Combine(_directory, "druchi-commerce.json")), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("product-definition", File.ReadAllText(Path.Combine(_directory, "druchi-commerce.json")), StringComparison.Ordinal);
        Assert.Equal("product", Assert.Single(Service().ListPluginEntities("product-catalogue").Entities).EntityId);
    }

    [Fact]
    public void Entity_is_stored_on_the_plugin_without_application_composition()
    {
        var service = Service();
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreatePlugin(Plugin()).Kind);
        var saved = service.SavePluginEntity("product-catalogue", Entity());
        Assert.Equal(AuthoringOutcomeKind.Saved, saved.Kind);
        Assert.Equal(["name", "price"], Assert.Single(saved.Entities).Fields.Select(field => field.FieldId).ToArray());
        Assert.False(File.Exists(Path.Combine(_directory, "druchi-commerce.json")));

        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreateApplication(Application()).Kind);
        Assert.Empty(service.Open("druchi-commerce").Draft!.Entities);
        Assert.DoesNotContain("product-definition", File.ReadAllText(Path.Combine(_directory, "druchi-commerce.json")), StringComparison.Ordinal);

        Assert.Equal(AuthoringOutcomeKind.Saved, service.SaveComposition("druchi-commerce", Composition()).Kind);
        var commerce = service.Open("druchi-commerce").Draft!;
        Assert.Equal("product", Assert.Single(commerce.Entities).EntityId);

        var academy = Application();
        academy.ApplicationId = "druchi-academy";
        academy.ApplicationCode = "academy";
        academy.Name = "DruChi Academy";
        academy.MetadataNamespace = "druchi-academy";
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreateApplication(academy).Kind);
        var plugin = Plugin();
        plugin.SupportedApplications =
        [
            new SupportedApplicationRequest { ApplicationId = "druchi-commerce", VersionRange = "^1.0.0" },
            new SupportedApplicationRequest { ApplicationId = "druchi-academy", VersionRange = "^1.0.0" }
        ];
        Assert.Equal(AuthoringOutcomeKind.Saved, service.UpdatePlugin("product-catalogue", plugin).Kind);
        Assert.Equal(AuthoringOutcomeKind.Saved, service.SaveComposition("druchi-academy", Composition()).Kind);
        Assert.Equal("product", Assert.Single(service.Open("druchi-academy").Draft!.Entities).EntityId);
        Assert.Equal("product", Assert.Single(service.Open("druchi-commerce").Draft!.Entities).EntityId);
        Assert.DoesNotContain("product-definition", File.ReadAllText(Path.Combine(_directory, "druchi-academy.json")), StringComparison.Ordinal);

        var edited = Entity();
        edited.Fields![0].DisplayLabel = "Product name";
        Assert.Equal(AuthoringOutcomeKind.Saved, service.SavePluginEntity("product-catalogue", edited).Kind);
        Assert.Equal("Product name", service.ListPluginEntities("product-catalogue").Entities[0].Fields[0].DisplayLabel);
        Assert.Equal("Product name", service.Open("druchi-academy").Draft!.Entities[0].Fields[0].DisplayLabel);

        Assert.Equal(AuthoringOutcomeKind.Deleted, service.DeletePluginEntity("product-catalogue", "product").Kind);
        Assert.Empty(service.ListPluginEntities("product-catalogue").Entities);
        Assert.Empty(service.Open("druchi-commerce").Draft!.Entities);
    }

    [Fact]
    public void Entity_name_is_saved_apart_from_the_code_and_survives_projection()
    {
        var service = Service();
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreatePlugin(Plugin()).Kind);
        var missing = Entity();
        missing.Name = "   ";
        var rejected = service.SavePluginEntity("product-catalogue", missing);
        Assert.Contains(rejected.Diagnostics, item => item.Path == "name" && item.Code == "MissingMember");
        Assert.False(File.Exists(Path.Combine(_directory, "plugin-entities", "product-catalogue.json")));

        var created = service.SavePluginEntity("product-catalogue", Entity());
        var entity = Assert.Single(created.Entities);
        Assert.Equal("Product", entity.Name);
        Assert.Equal("Product master data", entity.Description);
        Assert.Equal("product", entity.EntityId);
        Assert.Equal("product-definition", entity.DefinitionId);
        var stored = File.ReadAllText(Path.Combine(_directory, "plugin-entities", "product-catalogue.json"));
        Assert.Contains("\"name\": \"Product\"", stored, StringComparison.Ordinal);
        Assert.DoesNotContain("\"name\": \"product\"", stored, StringComparison.Ordinal);

        var renamed = Entity();
        renamed.Name = " Inventory Product ";
        renamed.Description = " Stock record ";
        var edited = service.SavePluginEntity("product-catalogue", renamed);
        var updated = Assert.Single(edited.Entities);
        Assert.Equal("Inventory Product", updated.Name);
        Assert.Equal("Stock record", updated.Description);
        Assert.Equal("product", updated.EntityId);
        Assert.Equal("product-definition", updated.DefinitionId);
        Assert.Equal(["name", "price"], updated.Fields.Select(field => field.FieldId).ToArray());
        Assert.Equal("product-name", updated.Fields[0].DeclarationId);

        var reopened = Service().ListPluginEntities("product-catalogue");
        Assert.Equal("Inventory Product", Assert.Single(reopened.Entities).Name);
        Assert.Equal("product", reopened.Entities[0].EntityId);

        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreateApplication(Application()).Kind);
        Assert.Equal(AuthoringOutcomeKind.Saved, service.SaveComposition("druchi-commerce", Composition()).Kind);
        var projected = Assert.Single(service.Open("druchi-commerce").Draft!.Entities);
        Assert.Equal("Inventory Product", projected.Name);
        Assert.Equal("product", projected.EntityId);
        Assert.Equal("product-definition", projected.DefinitionId);
    }

    [Fact]
    public void Legacy_entity_without_a_name_loads_and_is_not_renamed_to_its_code()
    {
        var service = Service();
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreatePlugin(Plugin()).Kind);
        var directory = Path.Combine(_directory, "plugin-entities");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "product-catalogue.json");
        File.WriteAllText(path, """
        {
          "documentKind": "eaos.platform.plugin.entities",
          "documentSchema": 1,
          "pluginId": "product-catalogue",
          "entities": [
            {
              "definitionId": "legacy-definition",
              "entityId": "legacy-item",
              "pluginId": "product-catalogue",
              "namespace": "product-catalogue",
              "schemaVersion": "1.0.0",
              "definitionVersion": "1.0.0",
              "fields": []
            }
          ]
        }
        """);
        var before = File.ReadAllText(path);
        var listed = service.ListPluginEntities("product-catalogue");
        var loaded = Assert.Single(listed.Entities);
        Assert.Equal("legacy-item", loaded.EntityId);
        Assert.Equal("legacy-definition", loaded.DefinitionId);
        Assert.True(string.IsNullOrEmpty(loaded.Name));
        Assert.Equal(before, File.ReadAllText(path));

        var unnamed = Entity();
        unnamed.DefinitionId = "legacy-definition";
        unnamed.EntityId = "legacy-item";
        unnamed.Name = null;
        var stillMissing = service.SavePluginEntity("product-catalogue", unnamed);
        Assert.Equal(AuthoringOutcomeKind.Rejected, stillMissing.Kind);
        Assert.Contains(stillMissing.Diagnostics, item => item.Path == "name");
        Assert.Equal(before, File.ReadAllText(path));
        Assert.DoesNotContain("\"name\": \"legacy-item\"", File.ReadAllText(path), StringComparison.Ordinal);

        unnamed.Name = "Legacy Item";
        var named = service.SavePluginEntity("product-catalogue", unnamed);
        var saved = Assert.Single(named.Entities);
        Assert.Equal("Legacy Item", saved.Name);
        Assert.Equal("legacy-item", saved.EntityId);
        Assert.Equal("legacy-definition", saved.DefinitionId);
    }

    [Fact]
    public void Browser_supplied_plugin_is_rejected_when_it_matches_the_owner()
    {
        var service = Prepared();
        var request = Entity();
        request.BrowserSuppliedPluginId = "product-catalogue";
        var rejected = service.DefineEntity("druchi-commerce", request);

        Assert.Equal(AuthoringOutcomeKind.Rejected, rejected.Kind);
        var diagnostic = Assert.Single(rejected.Diagnostics);
        Assert.Equal("InvalidOwnership", diagnostic.Code);
        Assert.Equal("browserPlugin", diagnostic.Path);
        Assert.Contains("browser-supplied", diagnostic.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(service.Open("druchi-commerce").Draft!.Entities);
        Assert.Equal(2, service.Open("druchi-commerce").Draft!.Revision);
    }

    [Fact]
    public void Foreign_namespace_is_rejected_and_is_not_saved()
    {
        var service = Prepared();
        var request = Entity();
        request.Namespace = "inventory";
        var rejected = service.DefineEntity("druchi-commerce", request);

        Assert.Equal("InvalidReference", Assert.Single(rejected.Diagnostics).Code);
        Assert.Equal("namespace", rejected.Diagnostics[0].Path);
        Assert.Empty(service.Open("druchi-commerce").Draft!.Entities);
    }

    [Fact]
    public void Unregistered_and_foreign_owners_are_rejected()
    {
        var service = Prepared();
        var unregistered = Entity();
        unregistered.PluginId = "inventory";
        var missing = service.DefineEntity("druchi-commerce", unregistered);
        Assert.Contains(missing.Diagnostics, item => item.Code == "InvalidOwnership" && item.Path == "pluginId");

        var foreign = Entity();
        foreign.OwningPluginId = "inventory";
        var owned = service.DefineEntity("druchi-commerce", foreign);
        Assert.All(owned.Diagnostics, item => Assert.Equal("InvalidOwnership", item.Code));
        Assert.Contains(owned.Diagnostics, item => item.Path == "entity.owningPlugin");
        Assert.Empty(service.Open("druchi-commerce").Draft!.Entities);
    }

    [Fact]
    public void Financial_float_and_read_only_calculation_are_rejected()
    {
        var service = Prepared();
        var financial = Entity();
        financial.Fields![1].DataType = "Float";
        var floatRejected = service.DefineEntity("druchi-commerce", financial);
        Assert.Contains(floatRejected.Diagnostics, item => item.Code == "InvalidCombination" && item.Path.EndsWith(".financial", StringComparison.Ordinal));

        var locked = Entity();
        locked.Fields![0].Calculated = true;
        locked.Fields[0].ReadOnly = true;
        var lockedRejected = service.DefineEntity("druchi-commerce", locked);
        Assert.Contains(lockedRejected.Diagnostics, item => item.Code == "InvalidCombination" && item.Path.EndsWith(".calculated", StringComparison.Ordinal));
        Assert.Empty(service.Open("druchi-commerce").Draft!.Entities);
    }

    [Fact]
    public void Duplicate_application_unsupported_plugin_and_connection_material_are_rejected()
    {
        var service = Service();
        var created = service.CreateApplication(Application());
        Assert.Equal(AuthoringOutcomeKind.Saved, created.Kind);

        var duplicate = service.CreateApplication(Application());
        Assert.Equal("applicationId", Assert.Single(duplicate.Diagnostics).Path);

        var secret = Application();
        secret.ApplicationId = "other-commerce";
        secret.ApplicationCode = "other";
        secret.Description = "Server=secret";
        var unsafeDraft = service.CreateApplication(secret);
        Assert.Equal("InvalidCombination", Assert.Single(unsafeDraft.Diagnostics).Code);
        Assert.False(File.Exists(Path.Combine(_directory, "other-commerce.json")));

        var range = Plugin();
        range.SupportedApplications = [new SupportedApplicationRequest { ApplicationId = "druchi-commerce", VersionRange = ">=2.0.0" }];
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreatePlugin(range).Kind);
        var unsupported = service.SaveComposition("druchi-commerce", Composition());
        Assert.Contains(unsupported.Diagnostics, item => item.Path.EndsWith("supportedApplications", StringComparison.Ordinal));
        Assert.Empty(service.Open("druchi-commerce").Draft!.Plugins);
        Assert.Equal("product-catalogue", service.OpenPlugin("product-catalogue").Plugin!.PluginId);
    }

    [Fact]
    public void Update_revises_the_same_draft_and_rejects_identity_and_code_collisions()
    {
        var service = Prepared();
        var academy = Application();
        academy.ApplicationId = "druchi-academy";
        academy.ApplicationCode = "academy";
        academy.Name = "DruChi Academy";
        academy.MetadataNamespace = "druchi-academy";
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreateApplication(academy).Kind);

        var renamedId = Update();
        renamedId.ApplicationId = "other-commerce";
        var identity = service.UpdateApplication("druchi-commerce", renamedId);
        Assert.Equal("applicationId", Assert.Single(identity.Diagnostics).Path);
        Assert.Equal("DruChi Commerce", service.Open("druchi-commerce").Draft!.Name);
        Assert.False(File.Exists(Path.Combine(_directory, "other-commerce.json")));

        var collision = Update();
        collision.ApplicationCode = "academy";
        var rejected = service.UpdateApplication("druchi-commerce", collision);
        Assert.Equal(AuthoringOutcomeKind.Rejected, rejected.Kind);
        Assert.Equal("commerce", service.Open("druchi-commerce").Draft!.ApplicationCode);

        var unsupported = Update();
        unsupported.Version = "2.0.0";
        var blocked = service.UpdateApplication("druchi-commerce", unsupported);
        Assert.Contains(blocked.Diagnostics, item => item.Path == "version");
        Assert.Equal("1.0.0", service.Open("druchi-commerce").Draft!.Version);
        Assert.Equal("product-catalogue", Assert.Single(service.Open("druchi-commerce").Draft!.Plugins).PluginId);

        var update = Update();
        update.Name = "Commerce Draft";
        update.Description = "Updated description";
        var saved = service.UpdateApplication("druchi-commerce", update);
        Assert.Equal(AuthoringOutcomeKind.Saved, saved.Kind);
        Assert.Equal("druchi-commerce", saved.Draft!.ApplicationId);
        Assert.Equal("Commerce Draft", saved.Draft.Name);
        Assert.Equal("Updated description", saved.Draft.Description);
        Assert.Equal("product-catalogue", Assert.Single(saved.Draft.Plugins).PluginId);
        Assert.Equal(3, saved.Draft.Revision);
        Assert.True(File.Exists(Path.Combine(_directory, "druchi-commerce.json")));
        Assert.False(Directory.EnumerateFiles(_directory, "other-*.json").Any());
    }

    [Fact]
    public void Delete_removes_only_the_named_draft_and_rejects_a_path()
    {
        var service = Service();
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreateApplication(Application()).Kind);
        var academy = Application();
        academy.ApplicationId = "druchi-academy";
        academy.ApplicationCode = "academy";
        academy.Name = "DruChi Academy";
        academy.MetadataNamespace = "druchi-academy";
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreateApplication(academy).Kind);
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreatePlugin(Plugin()).Kind);

        var store = new AuthoringDraftStore(_directory);
        Assert.Throws<ArgumentException>(() => store.Delete("../druchi-academy"));
        Assert.Equal(AuthoringOutcomeKind.Rejected, service.DeleteApplication("../druchi-academy").Kind);
        Assert.Equal(AuthoringOutcomeKind.NotFound, service.DeleteApplication("missing-application").Kind);
        Assert.True(File.Exists(Path.Combine(_directory, "druchi-commerce.json")));
        Assert.True(File.Exists(Path.Combine(_directory, "druchi-academy.json")));

        var deleted = service.DeleteApplication("druchi-academy");
        Assert.Equal(AuthoringOutcomeKind.Deleted, deleted.Kind);
        Assert.False(File.Exists(Path.Combine(_directory, "druchi-academy.json")));
        Assert.True(File.Exists(Path.Combine(_directory, "druchi-commerce.json")));
        Assert.True(File.Exists(Path.Combine(_directory, "plugins", "product-catalogue.json")));
        Assert.Equal(AuthoringOutcomeKind.NotFound, service.DeleteApplication("druchi-academy").Kind);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, true);
    }

    private PlatformAuthoringService Service() => new(new AuthoringDraftStore(_directory), new PluginCatalogueStore(Path.Combine(_directory, "plugins")), () => _clock);

    private PlatformAuthoringService Prepared()
    {
        var service = Service();
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreateApplication(Application()).Kind);
        Assert.Equal(AuthoringOutcomeKind.Saved, service.CreatePlugin(Plugin()).Kind);
        Assert.Equal(AuthoringOutcomeKind.Saved, service.SaveComposition("druchi-commerce", Composition()).Kind);
        return service;
    }

    private static UpdateApplicationRequest Update() => new()
    {
        ApplicationId = "druchi-commerce",
        ApplicationCode = "commerce",
        Name = "DruChi Commerce",
        Description = "Authoring draft",
        Version = "1.0.0",
        MetadataNamespace = "druchi-commerce"
    };

    private static CreateApplicationRequest Application() => new()
    {
        ApplicationId = "druchi-commerce",
        ApplicationCode = "commerce",
        Name = "DruChi Commerce",
        Description = "Authoring draft",
        Version = "1.0.0",
        MetadataNamespace = "druchi-commerce"
    };

    private static UpsertPluginRequest Plugin() => new()
    {
        PluginId = "product-catalogue",
        PluginCode = "catalogue",
        Name = "Product Catalogue",
        Description = "Owns the product entity",
        PublisherId = "druchi",
        Version = "1.0.0",
        ContractCompatibility = "^1.0.0",
        SchemaCompatibility = "^1.0.0",
        SupportedApplications = [new SupportedApplicationRequest { ApplicationId = "druchi-commerce", VersionRange = "^1.0.0" }]
    };

    private static SaveCompositionRequest Composition() => new()
    {
        Items = [new CompositionEntryRequest { PluginId = "product-catalogue", Requirement = "Mandatory", VersionRange = "^1.0.0" }]
    };

    private static DefineEntityRequest Entity() => new()
    {
        DefinitionId = "product-definition",
        EntityId = "product",
        Name = "Product",
        Description = "Product master data",
        PluginId = "product-catalogue",
        SchemaVersion = "1.0.0",
        DefinitionVersion = "1.0.0",
        Fields =
        [
            new AuthoringFieldRequest
            {
                DeclarationId = "product-name",
                FieldId = "name",
                DisplayLabel = "Name",
                DataType = "Text",
                Required = true,
                Nullable = false
            },
            new AuthoringFieldRequest
            {
                DeclarationId = "product-price",
                FieldId = "price",
                DisplayLabel = "Price",
                DataType = "Decimal",
                Required = true,
                Nullable = false,
                Financial = true
            }
        ]
    };
}
