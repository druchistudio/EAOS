using ApplicationId = EAOS.Contracts.Identity.ApplicationId;
using EAOS.Contracts.AppConfiguration;
using EAOS.Contracts.Identity;
using EAOS.Contracts.Metadata;
using EAOS.Contracts.Plugins;
using EAOS.Host.PlatformFoundation;
using EAOS.Metadata;
using EAOS.PluginPlatform.Registration;

namespace EAOS.Host.PlatformAuthoring;

/// <summary>
/// Authoring commands for application drafts, the independent plugin catalogue, and application composition.
/// Trusted registration reuses <see cref="FirstPartyPluginRegistry"/> for one operation. The registry is not the catalogue.
/// Entity and field checks reuse <see cref="MetadataSchemaValidator"/>.
/// </summary>
public sealed partial class PlatformAuthoringService
{
    private readonly AuthoringDraftStore _store;
    private readonly PluginCatalogueStore _catalogue;
    private readonly PluginEntityStore _legacyEntities;
    private readonly IPluginMetadataRepository _metadata;
    private readonly Func<DateTimeOffset> _clock;

    public PlatformAuthoringService(AuthoringDraftStore store, PluginCatalogueStore catalogue)
        : this(store, catalogue, CreateMetadataRepository(catalogue), static () => DateTimeOffset.UtcNow)
    {
    }

    public PlatformAuthoringService(AuthoringDraftStore store, PluginCatalogueStore catalogue, Func<DateTimeOffset> clock)
        : this(store, catalogue, CreateMetadataRepository(catalogue), clock)
    {
    }

    public PlatformAuthoringService(AuthoringDraftStore store, PluginCatalogueStore catalogue, IPluginMetadataRepository metadata)
        : this(store, catalogue, metadata, static () => DateTimeOffset.UtcNow)
    {
    }

    public PlatformAuthoringService(AuthoringDraftStore store, PluginCatalogueStore catalogue, IPluginMetadataRepository metadata, Func<DateTimeOffset> clock)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        _store = store;
        _catalogue = catalogue;
        var authoringDirectory = Directory.GetParent(catalogue.DirectoryPath)?.FullName
            ?? throw new ArgumentException("Plugin catalogue directory must live under the authoring directory.", nameof(catalogue));
        _legacyEntities = new PluginEntityStore(Path.Combine(authoringDirectory, "plugin-entities"));
        _metadata = metadata;
        _clock = clock;
    }

    private static IPluginMetadataRepository CreateMetadataRepository(PluginCatalogueStore catalogue)
    {
        var authoringDirectory = Directory.GetParent(catalogue.DirectoryPath)?.FullName
            ?? throw new ArgumentException("Plugin catalogue directory must live under the authoring directory.", nameof(catalogue));
        return new FilePluginMetadataRepository(Path.Combine(authoringDirectory, "metadata-definitions"));
    }

    public IReadOnlyList<AuthoringDraftDocument> List() => _store.List().Select(item => Present(Materialize(item))).ToArray();

    public AuthoringOutcome Open(string? applicationId)
    {
        if (!TryFind(applicationId, out var draft, out var missing))
            return missing;
        return AuthoringOutcome.Opened(Present(draft));
    }

    public AuthoringPreviewDocument? Preview(string? applicationId)
    {
        if (!TryFind(applicationId, out var draft, out _))
            return null;
        return new AuthoringPreviewDocument
        {
            MetadataExecution = false,
            Definition = Present(draft)
        };
    }

    public AuthoringOutcome CreateApplication(CreateApplicationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var diagnostics = new List<AuthoringDiagnostic>();
        var id = ParseId(request.ApplicationId, "applicationId", "Application id", ApplicationId.Parse, diagnostics);
        var code = ParseId(request.ApplicationCode, "applicationCode", "Application code", ApplicationCode.Parse, diagnostics);
        var version = ParseVersion(request.Version, "version", "Application definition version", ApplicationDefinitionVersion.Parse, diagnostics);
        var ns = ParseId(request.MetadataNamespace, "metadataNamespace", "Metadata namespace", MetadataNamespace.Parse, diagnostics);
        RequireText(request.Name, "name", diagnostics);
        RejectUnsafe(request.Name, "name", diagnostics);
        RejectUnsafe(request.Description, "description", diagnostics);
        if (diagnostics.Count > 0 || id is null || code is null || version is null || ns is null)
            return AuthoringOutcome.Rejected(diagnostics);

        ApplicationDefinition created;
        try
        {
            created = ApplicationDefinition.Create(id.Value, code.Value, request.Name, request.Description, version.Value, ApplicationDefinitionStatus.Active, [], [], [], ns.Value);
        }
        catch (ArgumentException exception)
        {
            return AuthoringOutcome.Rejected([ContractDiagnostic(exception, "application")]);
        }

        var existing = _store.List().Select(Materialize).ToArray();
        if (existing.Any(item => item.ApplicationId == created.Id.Value))
        {
            return AuthoringOutcome.Rejected([Diagnostic("InvalidCombination", "application", "applicationId", "An application draft with this id is already saved. Open it instead of creating another.")]);
        }

        try
        {
            var definitions = existing.Select(BuildApplication).Append(created).ToArray();
            ApplicationDefinitionRules.EnsureDistinctDeclarations(definitions);
        }
        catch (ArgumentException exception)
        {
            return AuthoringOutcome.Rejected([ContractDiagnostic(exception, "applicationCode")]);
        }

        var draft = new AuthoringDraftDocument
        {
            DocumentSchema = 2,
            Revision = 1,
            SavedAtUtc = _clock(),
            ApplicationId = created.Id.Value,
            ApplicationCode = created.ApplicationCode.Value,
            Name = created.Name,
            Description = created.Description,
            Version = created.Version.Value.ToString(),
            Status = created.Status.ToString(),
            MetadataNamespace = created.MetadataNamespace.Value
        };
        _store.Save(draft);
        return AuthoringOutcome.Saved(Present(draft));
    }

    public AuthoringOutcome UpdateApplication(string? applicationId, UpdateApplicationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!TryFind(applicationId, out var draft, out var missing))
            return missing;
        if (!string.IsNullOrWhiteSpace(request.ApplicationId) && !string.Equals(request.ApplicationId.Trim(), draft.ApplicationId, StringComparison.Ordinal))
            return AuthoringOutcome.Rejected([Diagnostic("InvalidCombination", "application", "applicationId", "Application id is the draft key and cannot be changed.")]);

        var diagnostics = new List<AuthoringDiagnostic>();
        var code = ParseId(request.ApplicationCode, "applicationCode", "Application code", ApplicationCode.Parse, diagnostics);
        var version = ParseVersion(request.Version, "version", "Application definition version", ApplicationDefinitionVersion.Parse, diagnostics);
        var ns = ParseId(request.MetadataNamespace, "metadataNamespace", "Metadata namespace", MetadataNamespace.Parse, diagnostics);
        RequireText(request.Name, "name", diagnostics);
        RejectUnsafe(request.Name, "name", diagnostics);
        RejectUnsafe(request.Description, "description", diagnostics);
        if (diagnostics.Count > 0 || code is null || version is null || ns is null)
            return AuthoringOutcome.Rejected(diagnostics);

        var updated = Copy(draft);
        updated.ApplicationId = draft.ApplicationId;
        updated.ApplicationCode = code.Value.Value;
        updated.Name = request.Name ?? "";
        updated.Description = request.Description ?? "";
        updated.Version = version.Value.Value.ToString();
        updated.MetadataNamespace = ns.Value.Value;

        ApplicationDefinition defined;
        try
        {
            defined = BuildApplication(updated);
            var others = _store.List().Select(Materialize).Where(item => item.ApplicationId != draft.ApplicationId).Select(BuildApplication);
            ApplicationDefinitionRules.EnsureDistinctDeclarations(others.Append(defined).ToArray());
        }
        catch (ArgumentException exception)
        {
            return AuthoringOutcome.Rejected([ContractDiagnostic(exception, exception.Message.Contains("code", StringComparison.OrdinalIgnoreCase) ? "applicationCode" : "application")]);
        }

        updated.ApplicationCode = defined.ApplicationCode.Value;
        updated.Name = defined.Name;
        updated.Description = defined.Description;
        updated.Version = defined.Version.Value.ToString();
        updated.MetadataNamespace = defined.MetadataNamespace.Value;

        var composition = RejectIncompatibleComposition(updated);
        if (composition is not null)
            return composition;

        Touch(updated);
        _store.Save(updated);
        return AuthoringOutcome.Saved(Present(updated));
    }

    public AuthoringOutcome DeleteApplication(string? applicationId)
    {
        var diagnostics = new List<AuthoringDiagnostic>();
        var id = ParseId(applicationId, "applicationId", "Application id", ApplicationId.Parse, diagnostics);
        if (diagnostics.Count > 0 || id is null)
            return AuthoringOutcome.Rejected(diagnostics);
        if (_store.Find(id.Value.Value) is null || !_store.Delete(id.Value.Value))
            return AuthoringOutcome.NotFound();
        return AuthoringOutcome.Deleted();
    }

    public AuthoringOutcome DefineEntity(string? applicationId, DefineEntityRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!TryFind(applicationId, out var draft, out var missing))
            return missing;

        var saved = SavePluginEntity(request.PluginId, request);
        if (saved.Kind != AuthoringOutcomeKind.Saved)
            return saved.Kind == AuthoringOutcomeKind.NotFound
                ? AuthoringOutcome.NotFound()
                : AuthoringOutcome.Rejected(saved.Diagnostics);
        return AuthoringOutcome.Saved(Present(draft));
    }

    public PluginEntityOutcome ListPluginEntities(string? pluginId)
    {
        var found = FindPlugin(pluginId);
        if (found is null)
            return PluginEntityOutcome.NotFound("PLUGIN_NOT_FOUND");
        return PluginEntityOutcome.Opened(ListPluginDefinitions(found.PluginId).Where(item => item.Category == MetadataCategory.Entity && item.Entity is not null).Select(Project).ToArray());
    }

    public PluginEntityOutcome DeletePluginEntity(string? pluginId, string? entityId)
    {
        var found = FindPlugin(pluginId);
        if (found is null)
            return PluginEntityOutcome.NotFound("PLUGIN_NOT_FOUND");
        var id = entityId?.Trim() ?? "";
        var current = ListPluginDefinitions(found.PluginId).ToList();
        if (current.RemoveAll(item => item.Entity?.Id.Value == id) == 0)
            return PluginEntityOutcome.NotFound("ENTITY_NOT_FOUND");
        _metadata.Save(found.PluginId, current);
        return PluginEntityOutcome.Deleted();
    }

    public PluginEntityOutcome SavePluginEntity(string? pluginId, DefineEntityRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!string.IsNullOrWhiteSpace(pluginId))
            request.PluginId = pluginId.Trim();

        var diagnostics = new List<AuthoringDiagnostic>();
        var definitionId = ParseId(request.DefinitionId, "definitionId", "Metadata definition id", MetadataDefinitionId.Parse, diagnostics);
        var entityId = ParseId(request.EntityId, "entityId", "Entity id", EntityId.Parse, diagnostics);
        var parsedPluginId = ParseId(request.PluginId, "pluginId", "Plugin id", PluginId.Parse, diagnostics);
        var schemaVersion = ParseVersion(request.SchemaVersion, "schemaVersion", "Metadata schema version", MetadataSchemaVersion.Parse, diagnostics);
        var definitionVersion = ParseVersion(request.DefinitionVersion, "definitionVersion", "Metadata definition version", MetadataDefinitionVersion.Parse, diagnostics);
        MetadataNamespace? requestedNamespace = null;
        if (!string.IsNullOrWhiteSpace(request.Namespace))
            requestedNamespace = ParseId(request.Namespace, "namespace", "Metadata namespace", MetadataNamespace.Parse, diagnostics);
        PluginId? owningOverride = null;
        if (!string.IsNullOrWhiteSpace(request.OwningPluginId))
            owningOverride = ParseId(request.OwningPluginId, "owningPluginId", "Plugin id", PluginId.Parse, diagnostics);
        PluginId? browserPlugin = null;
        if (!string.IsNullOrWhiteSpace(request.BrowserSuppliedPluginId))
            browserPlugin = ParseId(request.BrowserSuppliedPluginId, "browserPlugin", "Plugin id", PluginId.Parse, diagnostics);

        var name = request.Name?.Trim() ?? "";
        if (name.Length == 0)
            diagnostics.Add(Diagnostic("MissingMember", "entity", "name", "Name is required."));
        else if (name.Length > AppConfigurationLimits.LabelMaxLength || Unsafe(name))
            diagnostics.Add(Diagnostic("InvalidCombination", "entity", "name", "Name is required and must not contain control characters or connection material."));
        var description = request.Description?.Trim() ?? "";
        if (description.Length > AppConfigurationLimits.DescriptionMaxLength || Unsafe(description))
            diagnostics.Add(Diagnostic("InvalidCombination", "entity", "description", "Description must be 1000 characters or fewer and must not contain control characters or connection material."));

        if (request.Fields is null || request.Fields.Count == 0)
            diagnostics.Add(Diagnostic("MissingMember", "entity", "entity.fields", "An authored entity requires at least one field."));
        RejectUnsafe(request.Fields?.Select(field => field.DisplayLabel), "displayLabel", diagnostics);
        RejectUnsafe(request.Fields?.Select(field => field.DefaultDeclaration), "defaultDeclaration", diagnostics);

        PluginCatalogueDocument? cataloguePlugin = null;
        if (parsedPluginId is { } trustedId)
        {
            cataloguePlugin = FindPlugin(trustedId.Value);
            if (cataloguePlugin is null)
                diagnostics.Add(Diagnostic("InvalidOwnership", "entity", "pluginId", "The entity owner must be an independent catalogue plugin."));
        }

        var fields = BuildFields(request.Fields, diagnostics);
        if (diagnostics.Count > 0 || definitionId is null || entityId is null || parsedPluginId is null || schemaVersion is null || definitionVersion is null || cataloguePlugin is null)
            return PluginEntityOutcome.Rejected(diagnostics);

        var trusted = parsedPluginId.Value;
        var derived = PluginMetadataNamespace.Derive(trusted);
        var record = new MetadataDefinitionRecord
        {
            Id = definitionId.Value,
            Owner = DefinitionOwner.ForPlugin(trusted),
            Scope = MetadataScope.PluginBase,
            Namespace = requestedNamespace ?? derived,
            OwningPlugin = owningOverride ?? trusted,
            SchemaVersion = schemaVersion.Value,
            DefinitionVersion = definitionVersion.Value,
            Category = MetadataCategory.Entity,
            BrowserSuppliedPlugin = browserPlugin ?? default,
            Entity = new EntityPayload
            {
                Id = entityId.Value,
                Name = name,
                Description = description.Length == 0 ? null : description,
                OwningPlugin = owningOverride ?? trusted,
                SchemaVersion = schemaVersion.Value,
                DefinitionVersion = definitionVersion.Value,
                Fields = fields,
                Relationships = [],
                Lookups = [],
                Validations = [],
                Calculations = [],
                Permissions = [],
                PresentationDeclarations = []
            }
        };

        var siblings = ListPluginDefinitions(trusted.Value).ToList();
        if (siblings.Any(item => item.Id.Value == definitionId.Value.Value && item.Entity?.Id.Value != entityId.Value.Value))
            return PluginEntityOutcome.Rejected([Diagnostic("InvalidCombination", "entity", "definitionId", "A definition id already belongs to another entity of this plugin.")]);
        siblings.RemoveAll(item => item.Entity?.Id.Value == entityId.Value.Value);
        siblings.Add(record);
        MetadataSchemaCompatibility compatibility;
        try
        {
            new FirstPartyPluginRegistry().Register(BuildManifest(cataloguePlugin));
            compatibility = new MetadataSchemaCompatibility(SemanticVersionRange.Parse(cataloguePlugin.SchemaCompatibility));
        }
        catch (ArgumentException exception)
        {
            return PluginEntityOutcome.Rejected([ContractDiagnostic(exception, "schemaCompatibility")]);
        }

        var set = new MetadataDefinitionSet
        {
            Scope = MetadataScope.PluginBase,
            PluginSetOwner = trusted,
            DeclaredNamespaces = [derived, record.Namespace],
            Definitions = siblings,
            PluginSchemaCompatibility = compatibility
        };
        if (record.Namespace == derived)
            set.DeclaredNamespaces = [derived];

        var result = MetadataSchemaValidator.Validate(set);
        if (!result.IsValid || result.NormalizedSet is null)
        {
            return PluginEntityOutcome.Rejected(result.Diagnostics.Select(static item =>
                new AuthoringDiagnostic(item.Code.ToString(), item.ScopeIdentity, item.Path, item.Message)).ToArray());
        }

        var definitions = result.NormalizedSet.Definitions.ToArray();
        _metadata.Save(trusted.Value, definitions);
        return PluginEntityOutcome.Saved(definitions.Select(Project).ToArray());
    }

    private IReadOnlyList<MetadataDefinitionRecord> ListPluginDefinitions(string pluginId)
    {
        if (_metadata.Exists(pluginId))
            return _metadata.List(pluginId);

        // Import schema-1 plugin entity files once. Retain the source file as a recovery copy.
        var legacy = _legacyEntities.List(pluginId);
        if (legacy.Count == 0)
            return [];

        var plugin = FindPlugin(pluginId)
            ?? throw new InvalidDataException($"Plugin '{pluginId}' is not present in the trusted plugin catalogue.");
        try
        {
            new FirstPartyPluginRegistry().Register(BuildManifest(plugin));
            var compatibility = new MetadataSchemaCompatibility(SemanticVersionRange.Parse(plugin.SchemaCompatibility));
            var trustedPlugin = PluginId.Parse(pluginId);
            var definitions = legacy.Select(RebuildEntity).ToArray();
            var set = new MetadataDefinitionSet
            {
                Scope = MetadataScope.PluginBase,
                PluginSetOwner = trustedPlugin,
                DeclaredNamespaces = [PluginMetadataNamespace.Derive(trustedPlugin)],
                Definitions = definitions,
                PluginSchemaCompatibility = compatibility
            };
            var validation = MetadataSchemaValidator.Validate(set);
            if (!validation.IsValid || validation.NormalizedSet is null)
                throw new InvalidDataException("Legacy plugin metadata failed canonical validation: " +
                    string.Join("; ", validation.Diagnostics.Select(item => item.Code + ": " + item.Message)));

            var normalized = validation.NormalizedSet.Definitions.ToArray();
            _metadata.Save(pluginId, normalized);
            return normalized;
        }
        catch (ArgumentException exception)
        {
            throw new InvalidDataException($"Legacy metadata for plugin '{pluginId}' could not be migrated safely.", exception);
        }
    }

    private AuthoringDraftDocument Present(AuthoringDraftDocument draft)
    {
        var presented = Copy(draft);
        var projected = new List<AuthoringEntityDocument>();
        var covered = new HashSet<string>(StringComparer.Ordinal);
        foreach (var plugin in draft.Plugins)
        {
            var owned = ListPluginDefinitions(plugin.PluginId).Where(item => item.Category == MetadataCategory.Entity && item.Entity is not null).Select(Project).ToArray();
            if (owned.Length == 0)
                continue;
            covered.Add(plugin.PluginId);
            projected.AddRange(owned.Select(CopyEntity));
        }

        foreach (var legacy in draft.Entities)
        {
            if (!covered.Contains(legacy.PluginId) && draft.Plugins.Any(plugin => plugin.PluginId == legacy.PluginId))
                projected.Add(CopyEntity(legacy));
        }

        presented.Entities = projected.Where(entity => RegisteredPluginCatalogue.IsRegistered(entity.PluginId)).ToList();
        presented.Plugins = draft.Plugins
            .Where(plugin =>
            {
                var descriptor = RegisteredPluginCatalogue.Find(plugin.PluginId);
                return descriptor is not null && RegisteredPluginCatalogue.SupportsApplication(descriptor, draft.ApplicationId, draft.ApplicationCode);
            })
            .Select(plugin =>
            {
                var copy = CopyPlugin(plugin);
                copy.Requirement = AuthoritativeRequirement(plugin.PluginId, draft.ApplicationCode, plugin.Requirement);
                return copy;
            })
            .ToList();
        return presented;
    }

    private static string AuthoritativeRequirement(string pluginId, string applicationCode, string fallback)
    {
        try
        {
            CatalogueDatabase.EnsureLoaded();
            return PlatformCatalogue.Requirement(pluginId, applicationCode);
        }
        catch (InvalidOperationException)
        {
            return fallback is "Mandatory" or "Optional" ? fallback : "Optional";
        }
    }

    private bool TryFind(string? applicationId, out AuthoringDraftDocument draft, out AuthoringOutcome missing)
    {
        draft = null!;
        missing = AuthoringOutcome.NotFound();
        if (string.IsNullOrWhiteSpace(applicationId))
            return false;
        var found = _store.Find(applicationId.Trim());
        if (found is null)
            return false;
        draft = Materialize(found);
        return true;
    }

    private AuthoringOutcome? RejectIncompatibleComposition(AuthoringDraftDocument draft)
    {
        if (draft.Plugins.Count == 0)
            return null;
        var diagnostics = new List<AuthoringDiagnostic>();
        try
        {
            ApplicationId.Parse(draft.ApplicationId);
            ApplicationDefinitionVersion.Parse(draft.Version);
        }
        catch (ArgumentException exception)
        {
            return AuthoringOutcome.Rejected([ContractDiagnostic(exception, "version")]);
        }

        for (var index = 0; index < draft.Plugins.Count; index++)
        {
            var entry = draft.Plugins[index];
            var descriptor = RegisteredPluginCatalogue.Find(entry.PluginId);
            if (descriptor is null)
            {
                diagnostics.Add(Diagnostic("PLUGIN_NOT_IN_CATALOGUE", "composition", "plugins[" + index + "].pluginId", "Plugin " + entry.PluginId + " is not in the catalogue."));
                continue;
            }

            if (!RegisteredPluginCatalogue.SupportsApplication(descriptor, draft.ApplicationId, draft.ApplicationCode))
                diagnostics.Add(Diagnostic("InvalidCombination", "composition", "version", "Plugin " + entry.PluginId + " does not declare support for " + draft.ApplicationId + " " + draft.Version + "."));
        }

        return diagnostics.Count == 0 ? null : AuthoringOutcome.Rejected(diagnostics);
    }

    private void Touch(AuthoringDraftDocument draft)
    {
        draft.Revision += 1;
        draft.SavedAtUtc = _clock();
    }

    private static AuthoringDraftDocument Copy(AuthoringDraftDocument source)
    {
        var copy = new AuthoringDraftDocument
        {
            DocumentKind = source.DocumentKind,
            DocumentSchema = source.DocumentSchema,
            Lifecycle = source.Lifecycle,
            Revision = source.Revision,
            SavedAtUtc = source.SavedAtUtc,
            ApplicationId = source.ApplicationId,
            ApplicationCode = source.ApplicationCode,
            Name = source.Name,
            Description = source.Description,
            Version = source.Version,
            Status = source.Status,
            MetadataNamespace = source.MetadataNamespace,
            Plugins = source.Plugins.Select(CopyPlugin).ToList(),
            Entities = source.Entities.Select(CopyEntity).ToList()
        };
        return copy;
    }

    private static AuthoringPluginDocument CopyPlugin(AuthoringPluginDocument source) => new()
    {
        PluginId = source.PluginId,
        Requirement = source.Requirement,
        VersionRange = source.VersionRange
    };

    private static AuthoringEntityDocument CopyEntity(AuthoringEntityDocument source) => new()
    {
        DefinitionId = source.DefinitionId,
        EntityId = source.EntityId,
        Name = source.Name,
        Description = source.Description,
        PluginId = source.PluginId,
        Namespace = source.Namespace,
        SchemaVersion = source.SchemaVersion,
        DefinitionVersion = source.DefinitionVersion,
        Fields = source.Fields.Select(CopyField).ToList()
    };

    private static AuthoringFieldDocument CopyField(AuthoringFieldDocument source) => new()
    {
        DeclarationId = source.DeclarationId,
        FieldId = source.FieldId,
        DisplayLabel = source.DisplayLabel,
        DataType = source.DataType,
        Required = source.Required,
        Nullable = source.Nullable,
        DefaultDeclaration = source.DefaultDeclaration,
        Calculated = source.Calculated,
        ReadOnly = source.ReadOnly,
        Financial = source.Financial,
        Precision = source.Precision,
        Scale = source.Scale,
        RoundingPolicy = source.RoundingPolicy
    };

    private static ApplicationDefinition BuildApplication(AuthoringDraftDocument draft)
    {
        var mandatory = new List<PluginReference>();
        var optional = new List<PluginReference>();
        foreach (var plugin in draft.Plugins)
        {
            var reference = new PluginReference(PluginId.Parse(plugin.PluginId), SemanticVersionRange.Parse(plugin.VersionRange));
            if (plugin.Requirement == "Mandatory")
                mandatory.Add(reference);
            else
                optional.Add(reference);
        }

        return ApplicationDefinition.Create(
            ApplicationId.Parse(draft.ApplicationId),
            ApplicationCode.Parse(draft.ApplicationCode),
            draft.Name,
            draft.Description,
            ApplicationDefinitionVersion.Parse(draft.Version),
            Enum.Parse<ApplicationDefinitionStatus>(draft.Status),
            mandatory,
            optional,
            [],
            MetadataNamespace.Parse(draft.MetadataNamespace));
    }

    private static PluginManifest BuildManifest(PluginCatalogueDocument plugin)
    {
        var supported = plugin.SupportedApplications
            .Select(item => new SupportedApplicationDeclaration(ApplicationId.Parse(item.ApplicationId), SemanticVersionRange.Parse(item.VersionRange)))
            .ToArray();
        var dependencies = plugin.Dependencies
            .Select(item => new PluginDependencyDeclaration(PluginId.Parse(item.PluginId), SemanticVersionRange.Parse(item.VersionRange)))
            .ToArray();
        var identity = PluginIdentity.Create(
            PluginId.Parse(plugin.PluginId),
            PluginCode.Parse(plugin.PluginCode),
            plugin.Name,
            plugin.Description,
            PublisherId.Parse(plugin.PublisherId),
            PluginVersion.Parse(plugin.Version),
            supported,
            new EaosContractCompatibility(SemanticVersionRange.Parse(plugin.ContractCompatibility)),
            new MetadataSchemaCompatibility(SemanticVersionRange.Parse(plugin.SchemaCompatibility)));
        return PluginManifest.Create(
            identity,
            dependencies,
            plugin.DeclaredCapabilities.Select(CapabilityId.Parse).ToArray(),
            plugin.RequiredCapabilities.Select(CapabilityId.Parse).ToArray(),
            plugin.DatabaseRequirements.Select(DatabaseMigrationVersion.Parse).ToArray());
    }

    private static MetadataDefinitionRecord RebuildEntity(AuthoringEntityDocument entity)
    {
        var plugin = PluginId.Parse(entity.PluginId);
        return new MetadataDefinitionRecord
        {
            Id = MetadataDefinitionId.Parse(entity.DefinitionId),
            Owner = DefinitionOwner.ForPlugin(plugin),
            Scope = MetadataScope.PluginBase,
            Namespace = MetadataNamespace.Parse(entity.Namespace),
            OwningPlugin = plugin,
            SchemaVersion = MetadataSchemaVersion.Parse(entity.SchemaVersion),
            DefinitionVersion = MetadataDefinitionVersion.Parse(entity.DefinitionVersion),
            Category = MetadataCategory.Entity,
            Entity = new EntityPayload
            {
                Id = EntityId.Parse(entity.EntityId),
                Name = string.IsNullOrWhiteSpace(entity.Name) ? null : entity.Name,
                Description = string.IsNullOrWhiteSpace(entity.Description) ? null : entity.Description,
                OwningPlugin = plugin,
                SchemaVersion = MetadataSchemaVersion.Parse(entity.SchemaVersion),
                DefinitionVersion = MetadataDefinitionVersion.Parse(entity.DefinitionVersion),
                Fields = entity.Fields.Select(RebuildField).ToArray(),
                Relationships = [],
                Lookups = [],
                Validations = [],
                Calculations = [],
                Permissions = [],
                PresentationDeclarations = []
            }
        };
    }

    private static FieldPayload RebuildField(AuthoringFieldDocument field)
    {
        var dataType = Enum.Parse<MetadataFieldType>(field.DataType);
        NumericFieldDeclaration? numeric = null;
        if (dataType is MetadataFieldType.Decimal or MetadataFieldType.Float or MetadataFieldType.Double)
        {
            MetadataRoundingPolicy? policy = field.RoundingPolicy is null ? null : Enum.Parse<MetadataRoundingPolicy>(field.RoundingPolicy);
            numeric = NumericFieldDeclaration.Create(dataType, field.Precision, field.Scale, policy);
        }

        return new FieldPayload
        {
            DeclarationId = MetadataDefinitionId.Parse(field.DeclarationId),
            Id = FieldId.Parse(field.FieldId),
            DisplayLabel = field.DisplayLabel,
            DataType = dataType,
            Required = field.Required,
            Nullable = field.Nullable,
            DefaultDeclaration = field.DefaultDeclaration,
            Calculated = field.Calculated,
            ReadOnly = field.ReadOnly,
            Financial = field.Financial,
            Numeric = numeric,
            ValidationReferences = [],
            CalculationReferences = [],
            PermissionReferences = []
        };
    }

    private static List<FieldPayload> BuildFields(IReadOnlyList<AuthoringFieldRequest>? fields, List<AuthoringDiagnostic> diagnostics)
    {
        var built = new List<FieldPayload>();
        if (fields is null)
            return built;
        for (var index = 0; index < fields.Count; index++)
        {
            var field = fields[index];
            var path = "entity.fields." + (string.IsNullOrWhiteSpace(field.FieldId) ? index.ToString() : field.FieldId.Trim());
            var declarationId = ParseId(field.DeclarationId, path + ".declarationId", "Metadata definition id", MetadataDefinitionId.Parse, diagnostics);
            var fieldId = ParseId(field.FieldId, path + ".id", "Field id", FieldId.Parse, diagnostics);
            if (string.IsNullOrWhiteSpace(field.DisplayLabel))
                diagnostics.Add(Diagnostic("MissingMember", "entity", path + ".displayLabel", "A field payload requires a display label, and the label is not the field identity."));
            if (!Enum.TryParse<MetadataFieldType>(field.DataType, out var dataType) || !Enum.IsDefined(dataType))
            {
                diagnostics.Add(Diagnostic("InvalidCategory", "entity", path + ".dataType", "The field data type is outside the closed catalog."));
                continue;
            }

            NumericFieldDeclaration? numeric = null;
            if (dataType is MetadataFieldType.Decimal or MetadataFieldType.Float or MetadataFieldType.Double)
            {
                MetadataRoundingPolicy? policy = null;
                if (!string.IsNullOrWhiteSpace(field.RoundingPolicy))
                {
                    if (!Enum.TryParse(field.RoundingPolicy, out MetadataRoundingPolicy parsed) || !Enum.IsDefined(parsed))
                        diagnostics.Add(Diagnostic("InvalidCombination", "entity", path + ".numeric", "The rounding policy is not one of the five approved policies."));
                    else
                        policy = parsed;
                }

                try
                {
                    numeric = NumericFieldDeclaration.Create(dataType, field.Precision, field.Scale, policy);
                }
                catch (ArgumentException exception)
                {
                    diagnostics.Add(ContractDiagnostic(exception, path + ".numeric"));
                }
            }

            if (declarationId is null || fieldId is null)
                continue;
            built.Add(new FieldPayload
            {
                DeclarationId = declarationId.Value,
                Id = fieldId.Value,
                DisplayLabel = field.DisplayLabel?.Trim(),
                DataType = dataType,
                Required = field.Required,
                Nullable = field.Nullable,
                DefaultDeclaration = string.IsNullOrWhiteSpace(field.DefaultDeclaration) ? null : field.DefaultDeclaration.Trim(),
                Calculated = field.Calculated,
                ReadOnly = field.ReadOnly,
                Financial = field.Financial,
                Numeric = numeric,
                ValidationReferences = [],
                CalculationReferences = [],
                PermissionReferences = []
            });
        }

        return built;
    }

    private static AuthoringEntityDocument Project(MetadataDefinitionRecord definition)
    {
        var entity = definition.Entity ?? throw new InvalidOperationException("A valid entity definition has a payload.");
        return new AuthoringEntityDocument
        {
            DefinitionId = definition.Id.Value,
            EntityId = entity.Id.Value,
            Name = string.IsNullOrWhiteSpace(entity.Name) ? null : entity.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(entity.Description) ? null : entity.Description.Trim(),
            PluginId = definition.Owner.Plugin.Value,
            Namespace = definition.Namespace.Value,
            SchemaVersion = definition.SchemaVersion.Value.ToString(),
            DefinitionVersion = definition.DefinitionVersion.Value.ToString(),
            Fields = (entity.Fields ?? []).Select(ProjectField).ToList()
        };
    }

    private static AuthoringFieldDocument ProjectField(FieldPayload field) => new()
    {
        DeclarationId = field.DeclarationId.Value,
        FieldId = field.Id.Value,
        DisplayLabel = field.DisplayLabel ?? "",
        DataType = field.DataType.ToString(),
        Required = field.Required,
        Nullable = field.Nullable,
        DefaultDeclaration = field.DefaultDeclaration,
        Calculated = field.Calculated,
        ReadOnly = field.ReadOnly,
        Financial = field.Financial,
        Precision = field.Numeric?.Precision,
        Scale = field.Numeric?.Scale,
        RoundingPolicy = field.Numeric?.RoundingPolicy.ToString()
    };

    private static T? ParseId<T>(string? value, string path, string concept, Func<string?, T> parse, List<AuthoringDiagnostic> diagnostics)
        where T : struct
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            diagnostics.Add(Diagnostic("MissingMember", "authoring", path, concept + " is required."));
            return null;
        }

        try
        {
            return parse(value);
        }
        catch (ArgumentException exception)
        {
            diagnostics.Add(new AuthoringDiagnostic("InvalidIdentifier", "authoring", path, exception.Message));
            return null;
        }
    }

    private static T? ParseVersion<T>(string? value, string path, string concept, Func<string?, T> parse, List<AuthoringDiagnostic> diagnostics)
        where T : struct
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            diagnostics.Add(Diagnostic("MissingMember", "authoring", path, concept + " is required."));
            return null;
        }

        try
        {
            return parse(value);
        }
        catch (ArgumentException exception)
        {
            diagnostics.Add(new AuthoringDiagnostic("InvalidIdentifier", "authoring", path, exception.Message));
            return null;
        }
    }

    private static SemanticVersionRange? ParseRange(string? value, string path, List<AuthoringDiagnostic> diagnostics)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            diagnostics.Add(Diagnostic("MissingMember", "authoring", path, "Version range is required."));
            return null;
        }

        try
        {
            return SemanticVersionRange.Parse(value);
        }
        catch (ArgumentException exception)
        {
            diagnostics.Add(new AuthoringDiagnostic("InvalidIdentifier", "authoring", path, exception.Message));
            return null;
        }
    }

    private static void RequireText(string? value, string path, List<AuthoringDiagnostic> diagnostics)
    {
        if (string.IsNullOrWhiteSpace(value))
            diagnostics.Add(Diagnostic("MissingMember", "authoring", path, "Name is required."));
    }

    private static void RejectUnsafe(string? value, string path, List<AuthoringDiagnostic> diagnostics)
    {
        if (Unsafe(value))
            diagnostics.Add(Diagnostic("InvalidCombination", "authoring", path, "Connection material and control characters are not stored."));
    }

    private static void RejectUnsafe(IEnumerable<string?>? values, string path, List<AuthoringDiagnostic> diagnostics)
    {
        if (values is null)
            return;
        if (values.Any(Unsafe))
            diagnostics.Add(Diagnostic("InvalidCombination", "authoring", path, "Connection material and control characters are not stored."));
    }

    private static bool Unsafe(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return false;
        foreach (var character in value)
        {
            if (char.IsControl(character))
                return true;
        }

        return value.Contains("Server=", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Password=", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Data Source=", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Initial Catalog=", StringComparison.OrdinalIgnoreCase)
            || value.Contains("User ID=", StringComparison.OrdinalIgnoreCase)
            || value.Contains("Pwd=", StringComparison.OrdinalIgnoreCase);
    }

    private static AuthoringDiagnostic ContractDiagnostic(ArgumentException exception, string path) =>
        new("InvalidCombination", "authoring", path, exception.Message);

    private static AuthoringDiagnostic Diagnostic(string code, string scope, string path, string message) =>
        new(code, scope, path, message);
}
