using ApplicationId = EAOS.Contracts.Identity.ApplicationId;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;
using EAOS.Contracts.Plugins;
using EAOS.PluginPlatform.Registration;

namespace EAOS.Host.PlatformAuthoring;

public sealed partial class PlatformAuthoringService
{
    public IReadOnlyList<PluginCatalogueDocument> ListPlugins() => _catalogue.List();

    public CatalogueOutcome OpenPlugin(string? pluginId)
    {
        var found = FindPlugin(pluginId);
        return found is null ? CatalogueOutcome.NotFound() : CatalogueOutcome.Opened(found);
    }

    public CatalogueOutcome CreatePlugin(UpsertPluginRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!TryManifest(request, out var manifest, out var diagnostics))
            return CatalogueOutcome.Rejected("AUTHORING_REJECTED", diagnostics);
        if (_catalogue.Find(manifest.Identity.Id.Value) is not null)
            return CatalogueOutcome.Rejected("DUPLICATE_PLUGIN", [Diagnostic("DUPLICATE_PLUGIN", "plugin", "pluginId", "A plugin with this id is already in the catalogue.")]);

        try
        {
            new FirstPartyPluginRegistry().Register(manifest);
        }
        catch (ArgumentException exception)
        {
            return CatalogueOutcome.Rejected("AUTHORING_REJECTED", [ContractDiagnostic(exception, "plugin")]);
        }

        var document = Project(manifest, 1);
        if (!_catalogue.TryCreate(document))
            return CatalogueOutcome.Rejected("DUPLICATE_PLUGIN", [Diagnostic("DUPLICATE_PLUGIN", "plugin", "pluginId", "A plugin with this id is already in the catalogue.")]);
        return CatalogueOutcome.Saved(document);
    }

    public CatalogueOutcome UpdatePlugin(string? pluginId, UpsertPluginRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var existing = FindPlugin(pluginId);
        if (existing is null)
            return CatalogueOutcome.NotFound();

        var diagnostics = new List<AuthoringDiagnostic>();
        if (!string.IsNullOrWhiteSpace(request.PluginId) && !string.Equals(request.PluginId.Trim(), existing.PluginId, StringComparison.Ordinal))
            diagnostics.Add(Diagnostic("IMMUTABLE_IDENTITY", "plugin", "pluginId", "A plugin id cannot be changed."));
        if (!string.IsNullOrWhiteSpace(request.PluginCode) && !string.Equals(request.PluginCode.Trim(), existing.PluginCode, StringComparison.Ordinal))
            diagnostics.Add(Diagnostic("IMMUTABLE_IDENTITY", "plugin", "pluginCode", "A plugin code cannot be changed."));
        if (!string.IsNullOrWhiteSpace(request.PublisherId) && !string.Equals(request.PublisherId.Trim(), existing.PublisherId, StringComparison.Ordinal))
            diagnostics.Add(Diagnostic("IMMUTABLE_IDENTITY", "plugin", "publisherId", "A publisher id cannot be changed."));
        if (diagnostics.Count > 0)
            return CatalogueOutcome.Rejected("IMMUTABLE_IDENTITY", diagnostics);

        request.PluginId = existing.PluginId;
        request.PluginCode = existing.PluginCode;
        request.PublisherId = existing.PublisherId;
        if (!TryManifest(request, out var manifest, out diagnostics))
            return CatalogueOutcome.Rejected("AUTHORING_REJECTED", diagnostics);

        var impact = CompositionImpact(manifest);
        if (impact.Count > 0)
            return CatalogueOutcome.Rejected("COMPOSITION_IMPACT", impact);

        try
        {
            new FirstPartyPluginRegistry().Register(manifest);
        }
        catch (ArgumentException exception)
        {
            return CatalogueOutcome.Rejected("AUTHORING_REJECTED", [ContractDiagnostic(exception, "plugin")]);
        }

        var document = Project(manifest, existing.Revision + 1);
        document.Status = existing.Status;
        _catalogue.Replace(document);
        return CatalogueOutcome.Saved(document);
    }

    public CatalogueOutcome DeletePlugin(string? pluginId)
    {
        var existing = FindPlugin(pluginId);
        if (existing is null)
            return CatalogueOutcome.NotFound();

        var diagnostics = new List<AuthoringDiagnostic>();
        foreach (var draft in List())
        {
            if (draft.Plugins.Any(item => item.PluginId == existing.PluginId))
                diagnostics.Add(Diagnostic("PLUGIN_IN_USE", draft.ApplicationId, "applications/" + draft.ApplicationId, "Application " + draft.ApplicationId + " composes this plugin."));
        }

        foreach (var other in _catalogue.List())
        {
            if (other.PluginId != existing.PluginId && other.Dependencies.Any(item => item.PluginId == existing.PluginId))
                diagnostics.Add(Diagnostic("PLUGIN_REQUIRED", other.PluginId, "plugins/" + other.PluginId, "Plugin " + other.PluginId + " declares a dependency on this plugin."));
        }

        if (diagnostics.Count > 0)
        {
            var code = diagnostics.Any(item => item.Code == "PLUGIN_IN_USE") ? "PLUGIN_IN_USE" : "PLUGIN_REQUIRED";
            return CatalogueOutcome.Rejected(code, diagnostics);
        }

        _catalogue.Delete(existing.PluginId);
        _entities.Delete(existing.PluginId);
        return CatalogueOutcome.Deleted();
    }

    public CompositionDocument? GetComposition(string? applicationId)
    {
        if (!TryFind(applicationId, out var draft, out _))
            return null;
        return new CompositionDocument
        {
            ApplicationId = draft.ApplicationId,
            Items = draft.Plugins.Select(CopyPlugin).ToList()
        };
    }

    public AuthoringOutcome SaveComposition(string? applicationId, SaveCompositionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!TryFind(applicationId, out var draft, out var missing))
            return missing;
        if (draft.LegacyPlugins.Count > 0)
            return AuthoringOutcome.Rejected([Diagnostic("InvalidCombination", "composition", "plugins", "The embedded plugin definition could not be imported into the catalogue.")]);

        var diagnostics = new List<AuthoringDiagnostic>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var entries = new List<AuthoringPluginDocument>();
        var manifests = new List<PluginManifest>();
        var items = request.Items ?? [];
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            var path = "items[" + index + "]";
            var pluginId = ParseId(item.PluginId, path + ".pluginId", "Plugin id", PluginId.Parse, diagnostics);
            var range = ParseRange(item.VersionRange, path + ".versionRange", diagnostics);
            var requirement = item.Requirement?.Trim() ?? "";
            if (requirement is not ("Mandatory" or "Optional"))
                diagnostics.Add(Diagnostic("InvalidCombination", "composition", path + ".requirement", "Plugin requirement must be Mandatory or Optional."));
            if (pluginId is { } id && !seen.Add(id.Value))
                diagnostics.Add(Diagnostic("DUPLICATE_COMPOSITION", "composition", path + ".pluginId", "This application composes each plugin id once."));
            if (pluginId is null || range is null || requirement is not ("Mandatory" or "Optional"))
                continue;

            var catalogue = _catalogue.Find(pluginId.Value.Value);
            if (catalogue is null)
            {
                diagnostics.Add(Diagnostic("PLUGIN_NOT_IN_CATALOGUE", "composition", path + ".pluginId", "Plugin " + pluginId.Value.Value + " is not in the catalogue."));
                continue;
            }

            PluginManifest manifest;
            try
            {
                manifest = BuildManifest(catalogue);
            }
            catch (ArgumentException exception)
            {
                diagnostics.Add(ContractDiagnostic(exception, path + ".pluginId"));
                continue;
            }

            if (!range.IsSatisfiedBy(manifest.Identity.Version.Value))
                diagnostics.Add(Diagnostic("InvalidCombination", "composition", path + ".versionRange", "Plugin " + pluginId.Value.Value + " version " + manifest.Identity.Version.Value + " is outside " + range.DeclaredText + "."));
            var applicationIdValue = ApplicationId.Parse(draft.ApplicationId);
            var applicationVersion = ApplicationDefinitionVersion.Parse(draft.Version);
            if (!manifest.Identity.SupportedApplications.Any(supported => supported.IsSatisfiedBy(applicationIdValue, applicationVersion)))
                diagnostics.Add(Diagnostic("InvalidCombination", "composition", path + ".supportedApplications", "Plugin " + pluginId.Value.Value + " does not declare support for " + draft.ApplicationId + " " + draft.Version + "."));
            manifests.Add(manifest);
            entries.Add(new AuthoringPluginDocument
            {
                PluginId = pluginId.Value.Value,
                Requirement = requirement,
                VersionRange = range.DeclaredText
            });
        }

        if (diagnostics.Count > 0)
            return AuthoringOutcome.Rejected(diagnostics);

        var updated = Copy(draft);
        updated.Plugins = entries;
        try
        {
            BuildApplication(updated);
            var registry = new FirstPartyPluginRegistry();
            foreach (var manifest in manifests)
                registry.Register(manifest);
        }
        catch (ArgumentException exception)
        {
            return AuthoringOutcome.Rejected([ContractDiagnostic(exception, "composition")]);
        }

        Touch(updated);
        _store.Save(updated);
        return AuthoringOutcome.Saved(Present(updated));
    }

    private AuthoringDraftDocument Materialize(AuthoringDraftDocument draft)
    {
        if (draft.LegacyPlugins.Count == 0)
            return draft;

        var pending = new List<PluginCatalogueDocument>();
        foreach (var legacy in draft.LegacyPlugins)
        {
            if (_catalogue.Find(legacy.PluginId) is not null)
                continue;
            if (!TryProjectLegacy(draft, legacy, out var document))
                return draft;
            pending.Add(document);
        }

        foreach (var document in pending)
        {
            if (!_catalogue.TryCreate(document))
                return draft;
        }

        draft.LegacyPlugins.Clear();
        draft.DocumentSchema = 2;
        _store.Save(draft);
        return draft;
    }

    private bool TryProjectLegacy(AuthoringDraftDocument draft, LegacyPluginCapture legacy, out PluginCatalogueDocument document)
    {
        document = null!;
        var request = new UpsertPluginRequest
        {
            PluginId = legacy.PluginId,
            PluginCode = legacy.PluginCode,
            Name = legacy.Name,
            Description = legacy.Description,
            PublisherId = legacy.PublisherId,
            Version = legacy.Version,
            ContractCompatibility = legacy.ContractCompatibility,
            SchemaCompatibility = legacy.SchemaCompatibility,
            SupportedApplications = [new SupportedApplicationRequest { ApplicationId = draft.ApplicationId, VersionRange = legacy.SupportedApplicationVersionRange }],
            Dependencies = [],
            DeclaredCapabilities = [],
            RequiredCapabilities = [],
            DatabaseRequirements = []
        };
        if (!TryManifest(request, out var manifest, out _))
            return false;
        document = Project(manifest, 1);
        return true;
    }

    private PluginCatalogueDocument? FindPlugin(string? pluginId)
    {
        if (string.IsNullOrWhiteSpace(pluginId))
            return null;
        var trimmed = pluginId.Trim();
        if (trimmed.IndexOfAny(['\\', '/', ':']) >= 0)
            return null;
        try
        {
            PluginId.Parse(trimmed);
        }
        catch (ArgumentException)
        {
            return null;
        }

        return _catalogue.Find(trimmed);
    }

    private bool TryManifest(UpsertPluginRequest request, out PluginManifest manifest, out List<AuthoringDiagnostic> diagnostics)
    {
        manifest = null!;
        diagnostics = [];
        var pluginId = ParseId(request.PluginId, "pluginId", "Plugin id", PluginId.Parse, diagnostics);
        var pluginCode = ParseId(request.PluginCode, "pluginCode", "Plugin code", PluginCode.Parse, diagnostics);
        var publisher = ParseId(request.PublisherId, "publisherId", "Publisher id", PublisherId.Parse, diagnostics);
        var version = ParseVersion(request.Version, "version", "Plugin version", PluginVersion.Parse, diagnostics);
        var contractRange = ParseRange(request.ContractCompatibility, "contractCompatibility", diagnostics);
        var schemaRange = ParseRange(request.SchemaCompatibility, "schemaCompatibility", diagnostics);
        RequireText(request.Name, "name", diagnostics);
        RejectUnsafe(request.Name, "name", diagnostics);
        RejectUnsafe(request.Description, "description", diagnostics);
        var supported = ParseSupported(request.SupportedApplications, diagnostics);
        var dependencies = ParseDependencies(request.Dependencies, pluginId, diagnostics);
        var declared = ParseCapabilities(request.DeclaredCapabilities, "declaredCapabilities", diagnostics);
        var required = ParseCapabilities(request.RequiredCapabilities, "requiredCapabilities", diagnostics);
        var migrations = ParseMigrations(request.DatabaseRequirements, diagnostics);
        if (diagnostics.Count > 0 || pluginId is null || pluginCode is null || publisher is null || version is null || contractRange is null || schemaRange is null)
            return false;

        try
        {
            var identity = PluginIdentity.Create(
                pluginId.Value,
                pluginCode.Value,
                request.Name,
                request.Description,
                publisher.Value,
                version.Value,
                supported,
                new EaosContractCompatibility(contractRange),
                new MetadataSchemaCompatibility(schemaRange));
            manifest = PluginManifest.Create(identity, dependencies, declared, required, migrations);
            return true;
        }
        catch (ArgumentException exception)
        {
            diagnostics.Add(ContractDiagnostic(exception, "plugin"));
            return false;
        }
    }

    private List<AuthoringDiagnostic> CompositionImpact(PluginManifest candidate)
    {
        var diagnostics = new List<AuthoringDiagnostic>();
        foreach (var draft in _store.List().Select(Materialize))
        {
            foreach (var entry in draft.Plugins.Where(item => item.PluginId == candidate.Identity.Id.Value))
            {
                var range = SemanticVersionRange.Parse(entry.VersionRange);
                if (!range.IsSatisfiedBy(candidate.Identity.Version.Value))
                    diagnostics.Add(Diagnostic("COMPOSITION_IMPACT", draft.ApplicationId, "version", "Application " + draft.ApplicationId + " accepts " + entry.VersionRange + ", which does not include plugin version " + candidate.Identity.Version.Value + "."));
                if (!candidate.Identity.SupportedApplications.Any(item => item.IsSatisfiedBy(ApplicationId.Parse(draft.ApplicationId), ApplicationDefinitionVersion.Parse(draft.Version))))
                    diagnostics.Add(Diagnostic("COMPOSITION_IMPACT", draft.ApplicationId, "supportedApplications", "Application " + draft.ApplicationId + " " + draft.Version + " would no longer be a supported application for this plugin."));
            }
        }

        return diagnostics;
    }

    private PluginCatalogueDocument Project(PluginManifest manifest, int revision)
    {
        var identity = manifest.Identity;
        return new PluginCatalogueDocument
        {
            Revision = revision,
            SavedAtUtc = _clock(),
            Status = "Active",
            PluginId = identity.Id.Value,
            PluginCode = identity.PluginCode.Value,
            Name = identity.Name,
            Description = identity.Description,
            PublisherId = identity.Publisher.Value,
            Version = identity.Version.Value.ToString(),
            ContractCompatibility = identity.ContractCompatibility.Versions.DeclaredText,
            SchemaCompatibility = identity.MetadataSchemaCompatibility.Versions.DeclaredText,
            SupportedApplications = identity.SupportedApplications
                .OrderBy(static item => item.ApplicationId.Value, StringComparer.Ordinal)
                .Select(static item => new SupportedApplicationRecord { ApplicationId = item.ApplicationId.Value, VersionRange = item.Versions.DeclaredText })
                .ToList(),
            Dependencies = manifest.Dependencies
                .OrderBy(static item => item.PluginId.Value, StringComparer.Ordinal)
                .Select(static item => new PluginDependencyRecord { PluginId = item.PluginId.Value, VersionRange = item.VersionRange.DeclaredText })
                .ToList(),
            DeclaredCapabilities = manifest.DeclaredCapabilities.Select(static item => item.Value).Order(StringComparer.Ordinal).ToList(),
            RequiredCapabilities = manifest.RequiredCapabilities.Select(static item => item.Value).Order(StringComparer.Ordinal).ToList(),
            DatabaseRequirements = manifest.DatabaseRequirements.Select(static item => item.Value).Order(StringComparer.Ordinal).ToList()
        };
    }

    private List<SupportedApplicationDeclaration> ParseSupported(IReadOnlyList<SupportedApplicationRequest>? items, List<AuthoringDiagnostic> diagnostics)
    {
        if (items is null || items.Count == 0)
        {
            diagnostics.Add(Diagnostic("MissingMember", "plugin", "supportedApplications", "A plugin identity declares at least one supported application. The application draft does not have to exist."));
            return [];
        }

        var parsed = new List<SupportedApplicationDeclaration>();
        for (var index = 0; index < items.Count; index++)
        {
            var id = ParseId(items[index].ApplicationId, "supportedApplications[" + index + "].applicationId", "Application id", ApplicationId.Parse, diagnostics);
            var range = ParseRange(items[index].VersionRange, "supportedApplications[" + index + "].versionRange", diagnostics);
            if (id is not null && range is not null)
                parsed.Add(new SupportedApplicationDeclaration(id.Value, range));
        }

        return parsed.OrderBy(static item => item.ApplicationId.Value, StringComparer.Ordinal).ToList();
    }

    private List<PluginDependencyDeclaration> ParseDependencies(IReadOnlyList<PluginDependencyRequest>? items, PluginId? owner, List<AuthoringDiagnostic> diagnostics)
    {
        var parsed = new List<PluginDependencyDeclaration>();
        if (items is null)
            return parsed;
        for (var index = 0; index < items.Count; index++)
        {
            var id = ParseId(items[index].PluginId, "dependencies[" + index + "].pluginId", "Plugin id", PluginId.Parse, diagnostics);
            var range = ParseRange(items[index].VersionRange, "dependencies[" + index + "].versionRange", diagnostics);
            if (id is null || range is null)
                continue;
            if (_catalogue.Find(id.Value.Value) is null)
                diagnostics.Add(Diagnostic("PLUGIN_NOT_FOUND", "plugin", "dependencies[" + index + "].pluginId", "Plugin " + id.Value.Value + " is not in the catalogue."));
            else if (owner is { } ownerId && id.Value == ownerId)
                diagnostics.Add(Diagnostic("InvalidCombination", "plugin", "dependencies[" + index + "].pluginId", "A plugin cannot declare a dependency on itself."));
            else
                parsed.Add(new PluginDependencyDeclaration(id.Value, range));
        }

        return parsed.OrderBy(static item => item.PluginId.Value, StringComparer.Ordinal).ToList();
    }

    private static List<CapabilityId> ParseCapabilities(IReadOnlyList<string>? values, string path, List<AuthoringDiagnostic> diagnostics)
    {
        var parsed = new List<CapabilityId>();
        if (values is null)
            return parsed;
        for (var index = 0; index < values.Count; index++)
        {
            var id = ParseId(values[index], path + "[" + index + "]", "Capability id", CapabilityId.Parse, diagnostics);
            if (id is not null)
                parsed.Add(id.Value);
        }

        return parsed.OrderBy(static item => item.Value, StringComparer.Ordinal).ToList();
    }

    private static List<DatabaseMigrationVersion> ParseMigrations(IReadOnlyList<string>? values, List<AuthoringDiagnostic> diagnostics)
    {
        var parsed = new List<DatabaseMigrationVersion>();
        if (values is null)
            return parsed;
        for (var index = 0; index < values.Count; index++)
        {
            if (string.IsNullOrWhiteSpace(values[index]))
            {
                diagnostics.Add(Diagnostic("MissingMember", "plugin", "databaseRequirements[" + index + "]", "Database migration version is required."));
                continue;
            }

            try
            {
                parsed.Add(DatabaseMigrationVersion.Parse(values[index]));
            }
            catch (ArgumentException exception)
            {
                diagnostics.Add(new AuthoringDiagnostic("InvalidIdentifier", "plugin", "databaseRequirements[" + index + "]", exception.Message));
            }
        }

        return parsed.OrderBy(static item => item.Value, StringComparer.Ordinal).ToList();
    }
}
