using System.Data;
using System.Text.Json;
using EAOS.Infrastructure.AppConfiguration;
using EAOS.Contracts.AppConfiguration;
using EAOS.Contracts.Metadata;
using EAOS.Metadata;
using EAOS.PluginPlatform.Contributions;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Creates and loads the platform catalogue in SaaSManagementDB.
/// Seed runs only while control.Plugin is empty. A failed seed rolls back and leaves the table empty.
/// </summary>
internal static class CatalogueDatabase
{
    private static readonly object Gate = new();
    private static IPluginMetadataRepository? _metadataRepository;

    internal static void ConfigureMetadataRepository(IPluginMetadataRepository? repository)
    {
        if (_metadataRepository is not null)
            _metadataRepository.Changed -= RefreshCanonicalMetadata;
        _metadataRepository = repository;
        if (_metadataRepository is not null)
            _metadataRepository.Changed += RefreshCanonicalMetadata;
    }

    private static void RefreshCanonicalMetadata()
    {
        lock (Gate)
        {
            if (_metadataRepository is null)
                return;
            try
            {
                RuntimeMetadataCatalogue.SetCanonicalDefinitions(CanonicalMetadataDefinitions(PlatformCatalogue.Plugins));
            }
            catch (InvalidOperationException)
            {
                // Repository configuration can precede the initial platform catalogue bind.
            }
        }
    }
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    internal static JsonSerializerOptions SerializerOptions => JsonOptions;

    public static void EnsureLoaded()
    {
        lock (Gate)
        {
            HostPluginRegistration.RegisterContributions();
            using var connection = Open();
            EnsureCatalogueSchema(connection);
            if (Count(connection, "SELECT COUNT(*) FROM [control].[Plugin]") == 0)
                Seed(connection);
            EnsureRegisteredPluginCatalogue(connection);
            EnsurePluginRuntimeContributions(connection);
            var snapshot = Load(connection);
            if (snapshot.Plugins.Count == 0 || snapshot.Contributions.Count == 0)
                throw new InvalidOperationException("The platform catalogue is empty. Refusing to fall back to a compiled catalogue.");
            PlatformCatalogue.Bind(snapshot);
            RuntimeMetadataCatalogue.Bind(snapshot.Contributions, CanonicalMetadataDefinitions(snapshot.Plugins));
        }
    }

    /// <summary>
    /// Loads a catalogue from one named database and does not bind it as the process catalogue.
    /// </summary>
    internal static CatalogueSnapshot LoadDedicated(string databaseName)
    {
        var connectionString = DedicatedConnectionString(databaseName);
        new ControlPlaneDatabase(connectionString).EnsureSchema();
        HostPluginRegistration.RegisterContributions();
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        EnsureCatalogueSchema(connection);
        if (Count(connection, "SELECT COUNT(*) FROM [control].[Plugin]") == 0)
            Seed(connection);
        EnsureRegisteredPluginCatalogue(connection);
        EnsurePluginRuntimeContributions(connection);
        var snapshot = Load(connection);
        if (snapshot.Plugins.Count == 0 || snapshot.Contributions.Count == 0)
            throw new InvalidOperationException("The platform catalogue is empty. Refusing to fall back to a compiled catalogue.");
        return snapshot;
    }

    internal static string DedicatedConnection(string databaseName) => DedicatedConnectionString(databaseName);

    internal static CatalogueSnapshot Read(string connectionString)
    {
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        return Load(connection);
    }

    internal static void ReloadBound()
    {
        lock (Gate)
        {
            using var connection = Open();
            var snapshot = Load(connection);
            if (snapshot.Plugins.Count == 0 || snapshot.Contributions.Count == 0)
                throw new InvalidOperationException("The platform catalogue is empty. Refusing to fall back to a compiled catalogue.");
            PlatformCatalogue.Bind(snapshot);
            RuntimeMetadataCatalogue.Bind(snapshot.Contributions, CanonicalMetadataDefinitions(snapshot.Plugins));
        }
    }

    internal static void ExecuteDedicated(string databaseName, string sql, params SqlParameter[] parameters)
    {
        using var connection = new SqlConnection(DedicatedConnectionString(databaseName));
        connection.Open();
        Execute(connection, null, sql, parameters);
    }

    private static string DedicatedConnectionString(string databaseName)
    {
        IntegrationTestOwnership.RequireDedicatedCatalog(databaseName);
        using (var master = new SqlConnection(SaaSManagementConnection.Resolve("master")))
        {
            master.Open();
            using var command = master.CreateCommand();
            command.CommandTimeout = 60;
            command.CommandText = """
                IF DB_ID(@name) IS NULL
                BEGIN
                    DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@name);
                    EXEC(@sql);
                END
                """;
            command.Parameters.Add(new SqlParameter("@name", databaseName));
            command.ExecuteNonQuery();
        }

        var builder = new SqlConnectionStringBuilder(SaaSManagementConnection.Resolve())
        {
            InitialCatalog = databaseName
        };
        IntegrationTestOwnership.Note(builder.ConnectionString, databaseName);
        return builder.ConnectionString;
    }

    public static void IsolateControlDatabase(string databaseName)
    {
        IntegrationTestOwnership.RequireControlCatalog(databaseName);
        using (var master = new SqlConnection(SaaSManagementConnection.Resolve("master")))
        {
            master.Open();
            using var command = master.CreateCommand();
            command.CommandTimeout = 60;
            command.CommandText = """
                IF DB_ID(@name) IS NULL
                BEGIN
                    DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@name);
                    EXEC(@sql);
                END
                DECLARE @close nvarchar(max) = N'ALTER DATABASE ' + QUOTENAME(@name) + N' SET AUTO_CLOSE OFF';
                EXEC(@close);
                """;
            command.Parameters.Add(new SqlParameter("@name", databaseName));
            command.ExecuteNonQuery();
        }

        var builder = new SqlConnectionStringBuilder(SaaSManagementConnection.Resolve())
        {
            InitialCatalog = databaseName
        };
        IntegrationTestOwnership.Note(builder.ConnectionString, databaseName);
        Environment.SetEnvironmentVariable(SaaSManagementConnection.EnvironmentVariable, builder.ConnectionString);
        new ControlPlaneDatabase(builder.ConnectionString).EnsureSchema();
        EnsureLoaded();
    }

    public static void DropControlDatabase(string databaseName)
    {
        if (IntegrationTestOwnership.IsProtected(databaseName) || !IntegrationTestOwnership.IsDedicatedCatalog(databaseName))
            throw new InvalidOperationException("Refusing to drop a database that is not an isolated integration-test catalog.");
        var suffix = databaseName.EndsWith("Catalogue", StringComparison.Ordinal) ? "Catalogue"
            : databaseName.EndsWith("Models", StringComparison.Ordinal) ? "Models"
            : "Control";
        var sql = new TenantSqlDatabase(new TenantDatabaseOptions { NamePrefix = databaseName[..^suffix.Length] });
        sql.DropOwnedIntegrationDatabase(databaseName);
    }

    private static void EnsureCatalogueSchema(SqlConnection connection)
    {
        Execute(connection, null, """
            IF COL_LENGTH(N'control.Application', N'PublicDomain') IS NULL
                ALTER TABLE [control].[Application] ADD PublicDomain nvarchar(253) NULL;
            IF COL_LENGTH(N'control.Application', N'CustomerOnboarding') IS NULL
                ALTER TABLE [control].[Application] ADD CustomerOnboarding bit NOT NULL CONSTRAINT DF_control_Application_CustomerOnboarding DEFAULT 0;
            IF COL_LENGTH(N'control.Tenant', N'MobileNumber') IS NULL
                ALTER TABLE [control].[Tenant] ADD MobileNumber nvarchar(20) NULL;
            IF OBJECT_ID(N'[control].[Plugin]', N'U') IS NULL
            CREATE TABLE [control].[Plugin] (
                Id nvarchar(64) NOT NULL CONSTRAINT PK_control_Plugin PRIMARY KEY,
                Name nvarchar(200) NOT NULL,
                Description nvarchar(2000) NOT NULL,
                Publisher nvarchar(64) NOT NULL,
                Version nvarchar(32) NOT NULL,
                Applications nvarchar(32) NOT NULL,
                Mandatory bit NOT NULL,
                Price decimal(18, 2) NULL,
                IncludedFromLevel int NULL,
                RequiredConfigurationId nvarchar(80) NULL,
                EntitlementId nvarchar(80) NOT NULL,
                MigrationId nvarchar(80) NOT NULL
            );
            IF OBJECT_ID(N'[control].[PluginDependency]', N'U') IS NULL
            CREATE TABLE [control].[PluginDependency] (
                PluginId nvarchar(64) NOT NULL,
                DependsOnPluginId nvarchar(64) NOT NULL,
                CONSTRAINT PK_control_PluginDependency PRIMARY KEY (PluginId, DependsOnPluginId),
                CONSTRAINT FK_control_PluginDependency_Plugin FOREIGN KEY (PluginId) REFERENCES [control].[Plugin] (Id),
                CONSTRAINT FK_control_PluginDependency_Depends FOREIGN KEY (DependsOnPluginId) REFERENCES [control].[Plugin] (Id)
            );
            IF OBJECT_ID(N'[control].[PluginApplication]', N'U') IS NULL
            CREATE TABLE [control].[PluginApplication] (
                PluginId nvarchar(64) NOT NULL,
                ApplicationCode nvarchar(32) NOT NULL,
                Requirement nvarchar(16) NOT NULL CONSTRAINT DF_control_PluginApplication_Requirement DEFAULT N'Optional',
                CONSTRAINT PK_control_PluginApplication PRIMARY KEY (PluginId, ApplicationCode),
                CONSTRAINT FK_control_PluginApplication_Plugin FOREIGN KEY (PluginId) REFERENCES [control].[Plugin] (Id),
                CONSTRAINT FK_control_PluginApplication_Application FOREIGN KEY (ApplicationCode) REFERENCES [control].[Application] (Code)
            );
            IF OBJECT_ID(N'[control].[PluginFeatureLabel]', N'U') IS NULL
            CREATE TABLE [control].[PluginFeatureLabel] (
                PluginId nvarchar(64) NOT NULL,
                Position int NOT NULL,
                Label nvarchar(200) NOT NULL,
                CONSTRAINT PK_control_PluginFeatureLabel PRIMARY KEY (PluginId, Position),
                CONSTRAINT FK_control_PluginFeatureLabel_Plugin FOREIGN KEY (PluginId) REFERENCES [control].[Plugin] (Id)
            );
            IF OBJECT_ID(N'[control].[PlatformFeature]', N'U') IS NULL
            CREATE TABLE [control].[PlatformFeature] (
                ApplicationCode nvarchar(32) NOT NULL,
                FeatureId nvarchar(80) NOT NULL,
                Name nvarchar(200) NOT NULL,
                PluginId nvarchar(64) NOT NULL,
                MinimumLevel int NULL,
                Scope nvarchar(32) NOT NULL,
                CONSTRAINT PK_control_PlatformFeature PRIMARY KEY (ApplicationCode, FeatureId),
                CONSTRAINT FK_control_PlatformFeature_Plugin FOREIGN KEY (PluginId) REFERENCES [control].[Plugin] (Id)
            );
            IF OBJECT_ID(N'[control].[PlatformPlan]', N'U') IS NULL
            CREATE TABLE [control].[PlatformPlan] (
                Id nvarchar(64) NOT NULL CONSTRAINT PK_control_PlatformPlan PRIMARY KEY,
                ApplicationCode nvarchar(32) NOT NULL,
                DisplayName nvarchar(200) NOT NULL,
                Description nvarchar(2000) NOT NULL,
                NumericLevel int NOT NULL,
                Price decimal(18, 2) NULL,
                CONSTRAINT UQ_control_PlatformPlan_Level UNIQUE (ApplicationCode, NumericLevel),
                CONSTRAINT FK_control_PlatformPlan_Application FOREIGN KEY (ApplicationCode) REFERENCES [control].[Application] (Code)
            );
            IF OBJECT_ID(N'[control].[PlatformPlanBenefit]', N'U') IS NULL
            CREATE TABLE [control].[PlatformPlanBenefit] (
                PlanId nvarchar(64) NOT NULL,
                Position int NOT NULL,
                Benefit nvarchar(400) NOT NULL,
                CONSTRAINT PK_control_PlatformPlanBenefit PRIMARY KEY (PlanId, Position),
                CONSTRAINT FK_control_PlatformPlanBenefit_Plan FOREIGN KEY (PlanId) REFERENCES [control].[PlatformPlan] (Id)
            );
            IF OBJECT_ID(N'[control].[PlatformPlanPlugin]', N'U') IS NULL
            CREATE TABLE [control].[PlatformPlanPlugin] (
                PlanId nvarchar(64) NOT NULL,
                PluginId nvarchar(64) NOT NULL,
                CONSTRAINT PK_control_PlatformPlanPlugin PRIMARY KEY (PlanId, PluginId),
                CONSTRAINT FK_control_PlatformPlanPlugin_Plan FOREIGN KEY (PlanId) REFERENCES [control].[PlatformPlan] (Id),
                CONSTRAINT FK_control_PlatformPlanPlugin_Plugin FOREIGN KEY (PluginId) REFERENCES [control].[Plugin] (Id)
            );
            IF OBJECT_ID(N'[control].[PluginModel]', N'U') IS NULL
            CREATE TABLE [control].[PluginModel] (
                PluginId nvarchar(64) NOT NULL,
                EntityId nvarchar(128) NOT NULL,
                Name nvarchar(200) NOT NULL,
                RecordKind nvarchar(64) NULL,
                Persistence nvarchar(32) NOT NULL,
                Completeness nvarchar(32) NOT NULL,
                CONSTRAINT PK_control_PluginModel PRIMARY KEY (PluginId, EntityId),
                CONSTRAINT FK_control_PluginModel_Plugin FOREIGN KEY (PluginId) REFERENCES [control].[Plugin] (Id)
            );
            IF OBJECT_ID(N'[control].[PluginField]', N'U') IS NULL
            CREATE TABLE [control].[PluginField] (
                PluginId nvarchar(64) NOT NULL,
                EntityId nvarchar(128) NOT NULL,
                FieldId nvarchar(128) NOT NULL,
                Position int NOT NULL,
                Label nvarchar(200) NOT NULL,
                Component nvarchar(32) NOT NULL,
                Required bit NOT NULL,
                CONSTRAINT PK_control_PluginField PRIMARY KEY (PluginId, EntityId, FieldId),
                CONSTRAINT FK_control_PluginField_Model FOREIGN KEY (PluginId, EntityId) REFERENCES [control].[PluginModel] (PluginId, EntityId)
            );
            IF OBJECT_ID(N'[control].[PluginMetadata]', N'U') IS NULL
            CREATE TABLE [control].[PluginMetadata] (
                PluginId nvarchar(64) NOT NULL CONSTRAINT PK_control_PluginMetadata PRIMARY KEY,
                OwnershipNote nvarchar(2000) NULL,
                Document nvarchar(max) NOT NULL,
                CONSTRAINT FK_control_PluginMetadata_Plugin FOREIGN KEY (PluginId) REFERENCES [control].[Plugin] (Id)
            );
            -- Canonical authoring metadata schema is owned by the platform catalogue. The
            -- SQL repository is a persistence adapter and must never create platform tables.
            IF OBJECT_ID(N'[control].[PluginMetadataDefinition]', N'U') IS NULL
            CREATE TABLE [control].[PluginMetadataDefinition] (
                PluginId nvarchar(64) NOT NULL CONSTRAINT PK_control_PluginMetadataDefinition PRIMARY KEY,
                DocumentKind nvarchar(80) NOT NULL,
                DocumentSchema int NOT NULL,
                Document nvarchar(max) NOT NULL,
                UpdatedAtUtc datetime2(7) NOT NULL CONSTRAINT DF_control_PluginMetadataDefinition_UpdatedAtUtc DEFAULT SYSUTCDATETIME(),
                CONSTRAINT FK_control_PluginMetadataDefinition_Plugin FOREIGN KEY (PluginId) REFERENCES [control].[Plugin] (Id)
            );
            """);
        Execute(connection, null, """
            IF COL_LENGTH(N'control.PluginApplication', N'Requirement') IS NULL
                ALTER TABLE [control].[PluginApplication] ADD Requirement nvarchar(16) NOT NULL CONSTRAINT DF_control_PluginApplication_Requirement DEFAULT N'Optional';
            """);
    }

    private static void Seed(SqlConnection connection)
    {
        using var transaction = connection.BeginTransaction();
        foreach (var application in CatalogueSeed.Applications)
        {
            Execute(connection, transaction, """
                UPDATE [control].[Application]
                SET Name = @name, Summary = @summary, CustomerOnboarding = @onboarding, Status = @status
                WHERE Code = @code
                """,
                Text("@code", application.Code, 32), Text("@name", application.Name, 200), Text("@summary", application.Summary, 400),
                Bool("@onboarding", application.CustomerOnboarding), Text("@status", application.Status, 32));
        }

        var plugins = ContributedPlugins();
        foreach (var plugin in plugins)
            InsertPlugin(connection, transaction, plugin, insertOnly: false);

        foreach (var feature in ContributedFeatures())
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[PlatformFeature] (ApplicationCode, FeatureId, Name, PluginId, MinimumLevel, Scope)
                VALUES (@application, @id, @name, @plugin, @level, @scope)
                """,
                Text("@application", feature.ApplicationCode, 32), Text("@id", feature.Id, 80), Text("@name", feature.Name, 200),
                Text("@plugin", feature.PluginId, 64), IntNull("@level", feature.MinimumLevel), Text("@scope", feature.Scope, 32));
        }

        foreach (var plan in CatalogueSeed.Plans)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[PlatformPlan] (Id, ApplicationCode, DisplayName, Description, NumericLevel, Price)
                VALUES (@id, @application, @name, @description, @level, @price)
                """,
                Text("@id", plan.Id, 64), Text("@application", plan.ApplicationCode, 32), Text("@name", plan.DisplayName, 200),
                Text("@description", plan.Description, 2000), Int("@level", plan.NumericLevel), Money("@price", plan.Price));
            var position = 0;
            foreach (var benefit in plan.Benefits)
            {
                Execute(connection, transaction, """
                    INSERT INTO [control].[PlatformPlanBenefit] (PlanId, Position, Benefit) VALUES (@plan, @position, @benefit)
                    """,
                    Text("@plan", plan.Id, 64), Int("@position", position), Text("@benefit", benefit, 400));
                position++;
            }

            foreach (var plugin in plugins.Where(plugin => LevelIncludes(plugin, plan.ApplicationCode, plan.NumericLevel)))
            {
                Execute(connection, transaction, """
                    INSERT INTO [control].[PlatformPlanPlugin] (PlanId, PluginId) VALUES (@plan, @plugin)
                    """,
                    Text("@plan", plan.Id, 64), Text("@plugin", plugin.Id, 64));
            }
        }

        foreach (var contribution in CatalogueRuntimeContributions())
            InsertRuntimeContribution(connection, transaction, contribution);

        transaction.Commit();
    }

    /// <summary>
    /// Inserts catalogue rows for registered plugins that are missing from an existing catalogue.
    /// Existing plugin, plan, feature, and tenant rows are left in place.
    /// </summary>
    private static void EnsureRegisteredPluginCatalogue(SqlConnection connection)
    {
        using var transaction = connection.BeginTransaction();
        foreach (var plugin in ContributedPlugins())
        {
            var missing = Scalar(connection, transaction, "SELECT COUNT(*) FROM [control].[Plugin] WHERE Id = @id", Text("@id", plugin.Id, 64)) == 0;
            if (missing)
            {
                InsertPlugin(connection, transaction, plugin, insertOnly: true);
                foreach (var plan in CatalogueSeed.Plans.Where(plan => LevelIncludes(plugin, plan.ApplicationCode, plan.NumericLevel)))
                {
                    Execute(connection, transaction, """
                        IF NOT EXISTS (SELECT 1 FROM [control].[PlatformPlanPlugin] WHERE PlanId = @plan AND PluginId = @plugin)
                        INSERT INTO [control].[PlatformPlanPlugin] (PlanId, PluginId) VALUES (@plan, @plugin)
                        """,
                        Text("@plan", plan.Id, 64), Text("@plugin", plugin.Id, 64));
                }
            }

            foreach (var feature in ContributedFeatures().Where(item => item.PluginId == plugin.Id))
            {
                Execute(connection, transaction, """
                    IF NOT EXISTS (SELECT 1 FROM [control].[PlatformFeature] WHERE ApplicationCode = @application AND FeatureId = @id)
                    INSERT INTO [control].[PlatformFeature] (ApplicationCode, FeatureId, Name, PluginId, MinimumLevel, Scope)
                    VALUES (@application, @id, @name, @plugin, @level, @scope)
                    """,
                    Text("@application", feature.ApplicationCode, 32), Text("@id", feature.Id, 80), Text("@name", feature.Name, 200),
                    Text("@plugin", feature.PluginId, 64), IntNull("@level", feature.MinimumLevel), Text("@scope", feature.Scope, 32));
            }
        }

        transaction.Commit();
    }

    private static void InsertPlugin(SqlConnection connection, SqlTransaction transaction, PluginSeed plugin, bool insertOnly)
    {
        Execute(connection, transaction, insertOnly
            ? """
                IF NOT EXISTS (SELECT 1 FROM [control].[Plugin] WHERE Id = @id)
                INSERT INTO [control].[Plugin]
                    (Id, Name, Description, Publisher, Version, Applications, Mandatory, Price, IncludedFromLevel, RequiredConfigurationId, EntitlementId, MigrationId)
                VALUES
                    (@id, @name, @description, @publisher, @version, @applications, @mandatory, @price, @level, @configuration, @entitlement, @migration)
                """
            : """
                INSERT INTO [control].[Plugin]
                    (Id, Name, Description, Publisher, Version, Applications, Mandatory, Price, IncludedFromLevel, RequiredConfigurationId, EntitlementId, MigrationId)
                VALUES
                    (@id, @name, @description, @publisher, @version, @applications, @mandatory, @price, @level, @configuration, @entitlement, @migration)
                """,
            Text("@id", plugin.Id, 64), Text("@name", plugin.Name, 200), Text("@description", plugin.Description, 2000),
            Text("@publisher", plugin.Publisher, 64), Text("@version", plugin.Version, 32), Text("@applications", plugin.Applications, 32),
            Bool("@mandatory", false), Money("@price", plugin.Price), IntNull("@level", plugin.IncludedFromLevel),
            Text("@configuration", plugin.RequiredConfigurationId, 80), Text("@entitlement", plugin.EntitlementId, 80), Text("@migration", plugin.MigrationId, 80));

        var position = 0;
        foreach (var label in plugin.Features)
        {
            Execute(connection, transaction, insertOnly
                ? """
                    IF NOT EXISTS (SELECT 1 FROM [control].[PluginFeatureLabel] WHERE PluginId = @plugin AND Position = @position)
                    INSERT INTO [control].[PluginFeatureLabel] (PluginId, Position, Label) VALUES (@plugin, @position, @label)
                    """
                : """
                    INSERT INTO [control].[PluginFeatureLabel] (PluginId, Position, Label) VALUES (@plugin, @position, @label)
                    """,
                Text("@plugin", plugin.Id, 64), Int("@position", position), Text("@label", label, 200));
            position++;
        }

        foreach (var dependency in plugin.Dependencies)
        {
            Execute(connection, transaction, insertOnly
                ? """
                    IF NOT EXISTS (SELECT 1 FROM [control].[PluginDependency] WHERE PluginId = @plugin AND DependsOnPluginId = @depends)
                    INSERT INTO [control].[PluginDependency] (PluginId, DependsOnPluginId) VALUES (@plugin, @depends)
                    """
                : """
                    INSERT INTO [control].[PluginDependency] (PluginId, DependsOnPluginId) VALUES (@plugin, @depends)
                    """,
                Text("@plugin", plugin.Id, 64), Text("@depends", dependency, 64));
        }

        foreach (var applicationCode in ApplicationCodes(plugin))
        {
            Execute(connection, transaction, insertOnly
                ? """
                    IF NOT EXISTS (SELECT 1 FROM [control].[PluginApplication] WHERE PluginId = @plugin AND ApplicationCode = @application)
                    INSERT INTO [control].[PluginApplication] (PluginId, ApplicationCode, Requirement) VALUES (@plugin, @application, N'Optional')
                    """
                : """
                    INSERT INTO [control].[PluginApplication] (PluginId, ApplicationCode, Requirement) VALUES (@plugin, @application, N'Optional')
                    """,
                Text("@plugin", plugin.Id, 64), Text("@application", applicationCode, 32));
        }
    }

    private static CatalogueSnapshot Load(SqlConnection connection)
    {
        var applications = new List<ApplicationSeed>();
        foreach (var reader in Read(connection, """
            SELECT Code, Name, Summary, PublicDomain, CustomerOnboarding, Status
            FROM [control].[Application] ORDER BY Code
            """))
        {
            applications.Add(new ApplicationSeed(
                reader.GetString(0), reader.GetString(1), reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3), reader.GetBoolean(4), reader.GetString(5)));
        }

        var labels = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var reader in Read(connection, "SELECT PluginId, Label FROM [control].[PluginFeatureLabel] ORDER BY PluginId, Position"))
            Add(labels, reader.GetString(0), reader.GetString(1));
        var dependencies = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var reader in Read(connection, "SELECT PluginId, DependsOnPluginId FROM [control].[PluginDependency] ORDER BY PluginId, DependsOnPluginId"))
            Add(dependencies, reader.GetString(0), reader.GetString(1));

        var pluginApplications = new List<PluginApplicationSeed>();
        foreach (var reader in Read(connection, "SELECT PluginId, ApplicationCode, Requirement FROM [control].[PluginApplication]"))
            pluginApplications.Add(new PluginApplicationSeed(reader.GetString(0), reader.GetString(1), reader.GetString(2)));

        var plugins = new List<PluginSeed>();
        foreach (var reader in Read(connection, """
            SELECT Id, Name, Description, Applications, Mandatory, Price, IncludedFromLevel, RequiredConfigurationId, EntitlementId, MigrationId, Version, Publisher
            FROM [control].[Plugin] ORDER BY Id
            """))
        {
            var id = reader.GetString(0);
            plugins.Add(new PluginSeed(
                id, reader.GetString(1), reader.GetString(2),
                labels.TryGetValue(id, out var pluginLabels) ? pluginLabels.ToArray() : [],
                reader.GetString(3), reader.GetBoolean(4),
                reader.IsDBNull(5) ? null : reader.GetDecimal(5),
                reader.IsDBNull(6) ? null : reader.GetInt32(6),
                dependencies.TryGetValue(id, out var pluginDependencies) ? pluginDependencies.ToArray() : [],
                reader.IsDBNull(7) ? null : reader.GetString(7),
                reader.GetString(8), reader.GetString(9), reader.GetString(10), reader.GetString(11)));
        }

        var benefits = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var reader in Read(connection, "SELECT PlanId, Benefit FROM [control].[PlatformPlanBenefit] ORDER BY PlanId, Position"))
            Add(benefits, reader.GetString(0), reader.GetString(1));
        var plans = new List<PlanSeed>();
        var planPlugins = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (var reader in Read(connection, """
            SELECT Id, ApplicationCode, DisplayName, Description, NumericLevel, Price
            FROM [control].[PlatformPlan] ORDER BY ApplicationCode, NumericLevel
            """))
        {
            var id = reader.GetString(0);
            var price = reader.IsDBNull(5) ? (decimal?)null : reader.GetDecimal(5);
            planPlugins[id] = [];
            if (price is null)
                continue;
            plans.Add(new PlanSeed(
                id, reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetInt32(4), price,
                benefits.TryGetValue(id, out var planBenefits) ? planBenefits.ToArray() : []));
        }

        foreach (var reader in Read(connection, "SELECT PlanId, PluginId FROM [control].[PlatformPlanPlugin]"))
        {
            var planId = reader.GetString(0);
            if (planPlugins.ContainsKey(planId) && plans.Any(plan => plan.Id == planId))
                planPlugins[planId].Add(reader.GetString(1));
        }

        var features = new List<FeatureSeed>();
        foreach (var reader in Read(connection, """
            SELECT FeatureId, Name, ApplicationCode, PluginId, MinimumLevel, Scope
            FROM [control].[PlatformFeature] ORDER BY ApplicationCode, FeatureId
            """))
        {
            features.Add(new FeatureSeed(
                reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetInt32(4), reader.GetString(5)));
        }

        var contributions = new List<RuntimeContribution>();
        foreach (var reader in Read(connection, "SELECT Document FROM [control].[PluginMetadata] ORDER BY PluginId"))
        {
            var contribution = JsonSerializer.Deserialize<RuntimeContribution>(reader.GetString(0), JsonOptions)
                ?? throw new InvalidOperationException("Stored plugin metadata could not be read.");
            contributions.Add(contribution);
        }

        return RetainRegisteredPlugins(new CatalogueSnapshot
        {
            Applications = applications,
            Plans = plans,
            Plugins = plugins,
            Features = features,
            PluginApplications = pluginApplications,
            PlanPlugins = planPlugins,
            Contributions = contributions
        });
    }

    /// <summary>
    /// SQL rows for plugins whose implementations are no longer registered stay in the database.
    /// They are not part of the available catalogue.
    /// </summary>
    private static CatalogueSnapshot RetainRegisteredPlugins(CatalogueSnapshot snapshot)
    {
        var registered = RegisteredPluginCatalogue.Ids();
        var plugins = snapshot.Plugins.Where(plugin => registered.Contains(plugin.Id)).ToList();
        var planPlugins = snapshot.PlanPlugins.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.Where(registered.Contains).ToHashSet(StringComparer.Ordinal),
            StringComparer.Ordinal);
        return new CatalogueSnapshot
        {
            Applications = snapshot.Applications,
            Plans = snapshot.Plans,
            Plugins = plugins,
            Features = snapshot.Features.Where(feature => registered.Contains(feature.PluginId)).ToList(),
            PluginApplications = snapshot.PluginApplications.Where(item => registered.Contains(item.PluginId)).ToList(),
            PlanPlugins = planPlugins,
            Contributions = snapshot.Contributions.Where(contribution => registered.Contains(contribution.PluginId)).ToList()
        };
    }

    private static IReadOnlyList<MetadataDefinitionRecord> CanonicalMetadataDefinitions(IReadOnlyList<PluginSeed> plugins)
    {
        var repository = _metadataRepository;
        if (repository is null)
            return [];

        return plugins
            .Select(plugin => plugin.Id)
            .Distinct(StringComparer.Ordinal)
            .Where(repository.Exists)
            .SelectMany(repository.List)
            .ToArray();
    }
    private static IReadOnlyList<RuntimeContribution> CatalogueRuntimeContributions() =>
        PluginContributionRegistry.RuntimeContributions()
            .Select(source => PluginRuntimeContributionMapper.Map(source.Contribution))
            .ToArray();

    private static PluginSeed[] ContributedPlugins()
    {
        var plugins = PluginContributionRegistry.CatalogueContributions().Select(ToPluginSeed).ToArray();
        if (plugins.Length == 0)
            throw new InvalidOperationException("No plugin catalogue contributions are registered.");
        return OrderByDependencies(plugins);
    }

    private static PluginSeed[] OrderByDependencies(PluginSeed[] plugins)
    {
        var remaining = plugins.ToDictionary(plugin => plugin.Id, StringComparer.Ordinal);
        var ordered = new List<PluginSeed>(plugins.Length);
        while (remaining.Count > 0)
        {
            var ready = remaining.Values
                .Where(plugin => plugin.Dependencies.All(dependency => !remaining.ContainsKey(dependency)))
                .OrderBy(plugin => plugin.Id, StringComparer.Ordinal)
                .ToArray();
            if (ready.Length == 0)
                throw new InvalidOperationException("Plugin catalogue contributions contain a dependency cycle or a missing dependency.");
            foreach (var plugin in ready)
            {
                ordered.Add(plugin);
                remaining.Remove(plugin.Id);
            }
        }

        return ordered.ToArray();
    }

    private static PluginSeed ToPluginSeed(IPluginCatalogueContribution contribution)
    {
        var descriptor = contribution.Descriptor;
        if (descriptor.Applications.Count == 0)
            throw new InvalidOperationException($"Plugin '{descriptor.Id}' catalogue contribution names no application.");
        if (string.IsNullOrWhiteSpace(descriptor.EntitlementId) || !DevelopmentIdentityPolicy.IsStableIdentifier(descriptor.EntitlementId))
            throw new InvalidOperationException($"Plugin '{descriptor.Id}' catalogue contribution requires a stable entitlement id before it can be stored.");
        var applications = descriptor.Applications.Count == 1
            ? descriptor.Applications[0]
            : string.Join(",", descriptor.Applications);
        return new PluginSeed(
            descriptor.Id,
            descriptor.Name,
            string.IsNullOrWhiteSpace(descriptor.Description) ? $"{descriptor.Name} plugin." : descriptor.Description,
            descriptor.FeatureLabels.ToArray(),
            applications,
            false,
            descriptor.Price,
            descriptor.IncludedFromLevel,
            descriptor.Dependencies.ToArray(),
            descriptor.RequiredConfigurationId,
            descriptor.EntitlementId,
            descriptor.MigrationId,
            descriptor.Version,
            descriptor.Publisher);
    }

    private static IEnumerable<FeatureSeed> ContributedFeatures() =>
        PluginContributionRegistry.CatalogueContributions()
            .SelectMany(contribution => contribution.Descriptor.Features)
            .Select(feature => new FeatureSeed(feature.Id, feature.Name, feature.ApplicationCode, feature.PluginId, feature.MinimumLevel, feature.Scope));

    private static IEnumerable<string> ApplicationCodes(PluginSeed plugin) =>
        plugin.Applications.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static void InsertRuntimeContribution(SqlConnection connection, SqlTransaction transaction, RuntimeContribution contribution)
    {
        var document = JsonSerializer.Serialize(contribution, JsonOptions);
        Execute(connection, transaction, """
            INSERT INTO [control].[PluginMetadata] (PluginId, OwnershipNote, Document) VALUES (@plugin, @note, @document)
            """,
            Text("@plugin", contribution.PluginId, 64), Text("@note", contribution.OwnershipNote, 2000), Text("@document", document, -1));
        foreach (var entity in contribution.Entities)
            InsertModel(connection, transaction, contribution.PluginId, entity);
    }

    private static void InsertModel(SqlConnection connection, SqlTransaction transaction, string pluginId, RuntimeEntity entity)
    {
        Execute(connection, transaction, """
            INSERT INTO [control].[PluginModel] (PluginId, EntityId, Name, RecordKind, Persistence, Completeness)
            VALUES (@plugin, @entity, @name, @kind, @persistence, @completeness)
            """,
            Text("@plugin", pluginId, 64), Text("@entity", entity.Id, 128), Text("@name", entity.Name, 200),
            Text("@kind", entity.RecordKind, 64), Text("@persistence", entity.Persistence, 32), Text("@completeness", entity.Completeness, 32));
        var position = 0;
        foreach (var field in entity.Fields)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[PluginField] (PluginId, EntityId, FieldId, Position, Label, Component, Required)
                VALUES (@plugin, @entity, @field, @position, @label, @component, @required)
                """,
                Text("@plugin", pluginId, 64), Text("@entity", entity.Id, 128), Text("@field", field.Id, 128),
                Int("@position", position), Text("@label", field.Label, 200), Text("@component", field.Component, 32), Bool("@required", field.Required));
            position++;
        }
    }

    /// <summary>
    /// Writes runtime metadata contributed by registered plugins.
    /// Existing stored documents that already cover the contribution are left in place.
    /// Incomplete or extra stored entities are replaced from the contribution.
    /// </summary>
    private static void EnsurePluginRuntimeContributions(SqlConnection connection)
    {
        using var transaction = connection.BeginTransaction();
        foreach (var source in PluginContributionRegistry.RuntimeContributions())
        {
            if (Scalar(connection, transaction, "SELECT COUNT(*) FROM [control].[Plugin] WHERE Id = @id", Text("@id", source.PluginId, 64)) == 0)
                continue;

            var desired = PluginRuntimeContributionMapper.Map(source.Contribution);
            var stored = ReadStoredContribution(connection, transaction, source.PluginId);
            if (!stored.Exists)
            {
                InsertRuntimeContribution(connection, transaction, desired);
                continue;
            }

            if (stored.Contribution is not null && StoredCoversContribution(stored.Contribution, desired))
                continue;

            ReplaceRuntimeContribution(connection, transaction, desired);
        }

        transaction.Commit();
    }

    private static bool StoredCoversContribution(RuntimeContribution stored, RuntimeContribution desired)
    {
        var desiredIds = desired.Entities.Select(entity => entity.Id).ToHashSet(StringComparer.Ordinal);
        var storedIds = stored.Entities.Select(entity => entity.Id).ToHashSet(StringComparer.Ordinal);
        if (!storedIds.SetEquals(desiredIds))
            return false;

        var storedById = stored.Entities.ToDictionary(entity => entity.Id, StringComparer.Ordinal);
        foreach (var entity in desired.Entities)
        {
            var storedEntity = storedById[entity.Id];
            if (!string.Equals(storedEntity.MetadataEntityId, entity.MetadataEntityId, StringComparison.Ordinal))
                return false;
            var storedFields = storedEntity.Fields.Select(field => field.Id).ToHashSet(StringComparer.Ordinal);
            if (entity.Fields.Any(field => !storedFields.Contains(field.Id)))
                return false;
        }

        return true;
    }

    private static void ReplaceRuntimeContribution(SqlConnection connection, SqlTransaction transaction, RuntimeContribution desired)
    {
        Execute(connection, transaction, """
            UPDATE [control].[PluginMetadata]
            SET OwnershipNote = @note, Document = @document
            WHERE PluginId = @plugin
            """,
            Text("@plugin", desired.PluginId, 64), Text("@note", desired.OwnershipNote, 2000), Text("@document", JsonSerializer.Serialize(desired, JsonOptions), -1));
        Execute(connection, transaction, """
            DELETE FROM [control].[PluginField] WHERE PluginId = @plugin
            """,
            Text("@plugin", desired.PluginId, 64));
        Execute(connection, transaction, """
            DELETE FROM [control].[PluginModel] WHERE PluginId = @plugin
            """,
            Text("@plugin", desired.PluginId, 64));
        foreach (var entity in desired.Entities)
            InsertModel(connection, transaction, desired.PluginId, entity);
    }

    private static (bool Exists, RuntimeContribution? Contribution) ReadStoredContribution(SqlConnection connection, SqlTransaction transaction, string pluginId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT Document FROM [control].[PluginMetadata] WHERE PluginId = @plugin";
        command.Parameters.Add(Text("@plugin", pluginId, 64));
        var value = command.ExecuteScalar();
        if (value is null or DBNull)
            return (false, null);
        try
        {
            return (true, JsonSerializer.Deserialize<RuntimeContribution>((string)value, JsonOptions));
        }
        catch (JsonException)
        {
            return (true, null);
        }
    }

    private static int Scalar(SqlConnection connection, SqlTransaction transaction, string sql, params SqlParameter[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var parameter in parameters)
            command.Parameters.Add(parameter);
        return (int)command.ExecuteScalar()!;
    }

    /// <summary>
    /// Plan rows written by the seed. Requirements are Optional, so only IncludedFromLevel selects a plugin.
    /// </summary>
    private static bool LevelIncludes(PluginSeed plugin, string applicationCode, int numericLevel) =>
        (plugin.Applications == "both" || plugin.Applications == applicationCode)
        && plugin.IncludedFromLevel is int level
        && numericLevel >= level;

    internal static void SetPluginRequirement(string connectionString, string applicationCode, string pluginId, string requirement)
    {
        if (requirement is not ("Mandatory" or "Optional"))
            throw new ArgumentException("Requirement must be Mandatory or Optional.", nameof(requirement));
        RequireIsolatedPluginSetupCatalog(new SqlConnectionStringBuilder(connectionString).InitialCatalog);
        lock (Gate)
        {
            using var connection = new SqlConnection(connectionString);
            connection.Open();
            RequireIsolatedPluginSetupCatalog(connection.Database);
            EnsureCatalogueSchema(connection);
            var updated = Execute(connection, null, """
                UPDATE [control].[PluginApplication]
                SET Requirement = @requirement
                WHERE PluginId = @plugin AND ApplicationCode = @application
                """,
                Text("@requirement", requirement, 16),
                Text("@plugin", pluginId, 64),
                Text("@application", applicationCode, 32));
            if (updated < 1)
            {
                updated = Execute(connection, null, """
                    IF EXISTS (SELECT 1 FROM [control].[Plugin] WHERE Id = @plugin)
                       AND EXISTS (SELECT 1 FROM [control].[Application] WHERE Code = @application)
                    INSERT INTO [control].[PluginApplication] (PluginId, ApplicationCode, Requirement)
                    VALUES (@plugin, @application, @requirement)
                    """,
                    Text("@requirement", requirement, 16),
                    Text("@plugin", pluginId, 64),
                    Text("@application", applicationCode, 32));
            }

            if (updated < 1)
                throw new InvalidOperationException($"Plugin '{pluginId}' is not linked to application '{applicationCode}'.");
            ReloadBound();
        }
    }

    /// <summary>
    /// Studio composition is the write path for application plugin setup.
    /// Rows for the application that are absent from the composition become Optional.
    /// </summary>
    internal static void PublishPluginRequirements(string applicationCode, IReadOnlyList<(string PluginId, string Requirement)> items)
    {
        var code = (applicationCode ?? "").Trim();
        if (code.Length == 0)
            return;
        lock (Gate)
        {
            using var connection = Open();
            EnsureCatalogueSchema(connection);
            using var transaction = connection.BeginTransaction();
            Execute(connection, transaction, """
                UPDATE [control].[PluginApplication]
                SET Requirement = N'Optional'
                WHERE ApplicationCode = @application
                """,
                Text("@application", code, 32));
            foreach (var item in items)
            {
                if (item.Requirement is not ("Mandatory" or "Optional"))
                    throw new ArgumentException("Requirement must be Mandatory or Optional.");
                Execute(connection, transaction, """
                    IF EXISTS (SELECT 1 FROM [control].[PluginApplication] WHERE PluginId = @plugin AND ApplicationCode = @application)
                        UPDATE [control].[PluginApplication]
                        SET Requirement = @requirement
                        WHERE PluginId = @plugin AND ApplicationCode = @application;
                    ELSE IF EXISTS (SELECT 1 FROM [control].[Plugin] WHERE Id = @plugin)
                        AND EXISTS (SELECT 1 FROM [control].[Application] WHERE Code = @application)
                        INSERT INTO [control].[PluginApplication] (PluginId, ApplicationCode, Requirement)
                        VALUES (@plugin, @application, @requirement);
                    """,
                    Text("@plugin", item.PluginId, 64),
                    Text("@application", code, 32),
                    Text("@requirement", item.Requirement, 16));
            }

            transaction.Commit();
            var snapshot = Load(connection);
            if (snapshot.Plugins.Count == 0 || snapshot.Contributions.Count == 0)
                return;
            PlatformCatalogue.Bind(snapshot);
            RuntimeMetadataCatalogue.Bind(snapshot.Contributions, CanonicalMetadataDefinitions(snapshot.Plugins));
        }
    }

    internal static void RestoreOptionalRequirements()
    {
        lock (Gate)
        {
            using var connection = Open();
            RequireIsolatedPluginSetupCatalog(connection.Database);
            Execute(connection, null, """
                DELETE FROM [control].[PluginApplication] WHERE ApplicationCode <> N'commerce';
                UPDATE [control].[PluginApplication] SET Requirement = N'Optional';
                """);
            var snapshot = Load(connection);
            if (snapshot.Plugins.Count == 0 || snapshot.Contributions.Count == 0)
                return;
            PlatformCatalogue.Bind(snapshot);
            RuntimeMetadataCatalogue.Bind(snapshot.Contributions, CanonicalMetadataDefinitions(snapshot.Plugins));
        }
    }

    private static void Add(Dictionary<string, List<string>> map, string key, string value)
    {
        if (!map.TryGetValue(key, out var list))
        {
            list = [];
            map[key] = list;
        }

        list.Add(value);
    }

    private static void RequireIsolatedPluginSetupCatalog(string? catalog)
    {
        var databaseName = catalog ?? "";
        if (IntegrationTestOwnership.IsProtected(databaseName) || !IntegrationTestOwnership.IsDedicatedCatalog(databaseName))
            throw new InvalidOperationException("Application Plugin Setup test mutations are allowed only on an isolated integration-test catalogue.");
    }

    private static SqlConnection Open()
    {
        var connection = new SqlConnection(SaaSManagementConnection.Resolve());
        connection.Open();
        return connection;
    }

    private static int Count(SqlConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return (int)command.ExecuteScalar()!;
    }

    private static int Execute(SqlConnection connection, SqlTransaction? transaction, string sql, params SqlParameter[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandTimeout = 60;
        command.CommandText = sql;
        foreach (var parameter in parameters)
            command.Parameters.Add(parameter);
        return command.ExecuteNonQuery();
    }

    private static IEnumerable<SqlDataReader> Read(SqlConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        using var reader = command.ExecuteReader();
        while (reader.Read())
            yield return reader;
    }

    private static SqlParameter Text(string name, string? value, int size)
    {
        var parameter = new SqlParameter(name, SqlDbType.NVarChar, size);
        parameter.Value = string.IsNullOrEmpty(value) ? DBNull.Value : value;
        return parameter;
    }

    private static SqlParameter Int(string name, int value) => new(name, SqlDbType.Int) { Value = value };

    private static SqlParameter IntNull(string name, int? value) => new(name, SqlDbType.Int) { Value = value is null ? DBNull.Value : value.Value };

    private static SqlParameter Bool(string name, bool value) => new(name, SqlDbType.Bit) { Value = value };

    private static SqlParameter Money(string name, decimal? value) => new(name, SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = value is null ? DBNull.Value : value.Value };
}
