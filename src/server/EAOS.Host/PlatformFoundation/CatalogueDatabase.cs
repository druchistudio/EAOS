using System.Data;
using System.Text.Json;
using EAOS.Infrastructure.AppConfiguration;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Creates and loads the platform catalogue in SaaSManagementDB.
/// Seed runs only while control.Plugin is empty. A failed seed rolls back and leaves the table empty.
/// </summary>
internal static class CatalogueDatabase
{
    private static readonly object Gate = new();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    internal static JsonSerializerOptions SerializerOptions => JsonOptions;

    public static void EnsureLoaded()
    {
        lock (Gate)
        {
            using var connection = Open();
            EnsureCatalogueSchema(connection);
            if (Count(connection, "SELECT COUNT(*) FROM [control].[Plugin]") == 0)
                Seed(connection);
            EnsureGstCatalogue(connection);
            var snapshot = Load(connection);
            if (snapshot.Plugins.Count == 0 || snapshot.Contributions.Count == 0)
                throw new InvalidOperationException("The platform catalogue is empty. Refusing to fall back to a compiled catalogue.");
            PlatformCatalogue.Bind(snapshot);
            RuntimeMetadataCatalogue.Bind(snapshot.Contributions);
        }
    }

    /// <summary>
    /// Loads a catalogue from one named database and does not bind it as the process catalogue.
    /// </summary>
    internal static CatalogueSnapshot LoadDedicated(string databaseName)
    {
        var connectionString = DedicatedConnectionString(databaseName);
        new ControlPlaneDatabase(connectionString).EnsureSchema();
        using var connection = new SqlConnection(connectionString);
        connection.Open();
        EnsureCatalogueSchema(connection);
        if (Count(connection, "SELECT COUNT(*) FROM [control].[Plugin]") == 0)
            Seed(connection);
        EnsureGstCatalogue(connection);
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
            RuntimeMetadataCatalogue.Bind(snapshot.Contributions);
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

        foreach (var plugin in CatalogueSeed.Plugins)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[Plugin]
                    (Id, Name, Description, Publisher, Version, Applications, Mandatory, Price, IncludedFromLevel, RequiredConfigurationId, EntitlementId, MigrationId)
                VALUES
                    (@id, @name, @description, @publisher, @version, @applications, @mandatory, @price, @level, @configuration, @entitlement, @migration)
                """,
                Text("@id", plugin.Id, 64), Text("@name", plugin.Name, 200), Text("@description", plugin.Description, 2000),
                Text("@publisher", plugin.Publisher, 64), Text("@version", plugin.Version, 32), Text("@applications", plugin.Applications, 32),
                Bool("@mandatory", plugin.Mandatory), Money("@price", plugin.Price), IntNull("@level", plugin.IncludedFromLevel),
                Text("@configuration", plugin.RequiredConfigurationId, 80), Text("@entitlement", plugin.EntitlementId, 80), Text("@migration", plugin.MigrationId, 80));
            var position = 0;
            foreach (var label in plugin.Features)
            {
                Execute(connection, transaction, """
                    INSERT INTO [control].[PluginFeatureLabel] (PluginId, Position, Label) VALUES (@plugin, @position, @label)
                    """,
                    Text("@plugin", plugin.Id, 64), Int("@position", position), Text("@label", label, 200));
                position++;
            }

            foreach (var dependency in plugin.Dependencies)
            {
                Execute(connection, transaction, """
                    INSERT INTO [control].[PluginDependency] (PluginId, DependsOnPluginId) VALUES (@plugin, @depends)
                    """,
                    Text("@plugin", plugin.Id, 64), Text("@depends", dependency, 64));
            }

            foreach (var applicationCode in CatalogueSeed.ApplicationCodes(plugin))
            {
                Execute(connection, transaction, """
                    INSERT INTO [control].[PluginApplication] (PluginId, ApplicationCode) VALUES (@plugin, @application)
                    """,
                    Text("@plugin", plugin.Id, 64), Text("@application", applicationCode, 32));
            }
        }

        foreach (var feature in CatalogueSeed.Features)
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

            foreach (var plugin in CatalogueSeed.Plugins.Where(plugin => PlatformCatalogue.IncludedByLevel(plugin, plan.ApplicationCode, plan.NumericLevel)))
            {
                Execute(connection, transaction, """
                    INSERT INTO [control].[PlatformPlanPlugin] (PlanId, PluginId) VALUES (@plan, @plugin)
                    """,
                    Text("@plan", plan.Id, 64), Text("@plugin", plugin.Id, 64));
            }
        }

        foreach (var contribution in RuntimePluginMetadata.Create())
        {
            var document = JsonSerializer.Serialize(contribution, JsonOptions);
            Execute(connection, transaction, """
                INSERT INTO [control].[PluginMetadata] (PluginId, OwnershipNote, Document) VALUES (@plugin, @note, @document)
                """,
                Text("@plugin", contribution.PluginId, 64), Text("@note", contribution.OwnershipNote, 2000), Text("@document", document, -1));
            foreach (var entity in contribution.Entities)
            {
                Execute(connection, transaction, """
                    INSERT INTO [control].[PluginModel] (PluginId, EntityId, Name, RecordKind, Persistence, Completeness)
                    VALUES (@plugin, @entity, @name, @kind, @persistence, @completeness)
                    """,
                    Text("@plugin", contribution.PluginId, 64), Text("@entity", entity.Id, 128), Text("@name", entity.Name, 200),
                    Text("@kind", entity.RecordKind, 64), Text("@persistence", entity.Persistence, 32), Text("@completeness", entity.Completeness, 32));
                var position = 0;
                foreach (var field in entity.Fields)
                {
                    Execute(connection, transaction, """
                        INSERT INTO [control].[PluginField] (PluginId, EntityId, FieldId, Position, Label, Component, Required)
                        VALUES (@plugin, @entity, @field, @position, @label, @component, @required)
                        """,
                        Text("@plugin", contribution.PluginId, 64), Text("@entity", entity.Id, 128), Text("@field", field.Id, 128),
                        Int("@position", position), Text("@label", field.Label, 200), Text("@component", field.Component, 32), Bool("@required", field.Required));
                    position++;
                }
            }
        }

        transaction.Commit();
    }

    /// <summary>
    /// Inserts the GST catalogue rows when an existing catalogue was seeded before GST.
    /// Existing plugin, plan, feature, and tenant rows are left in place.
    /// </summary>
    private static void EnsureGstCatalogue(SqlConnection connection)
    {
        var plugin = CatalogueSeed.Plugins.Single(item => item.Id == "gst");
        var contribution = RuntimePluginMetadata.Create().Single(item => item.PluginId == plugin.Id);
        using var transaction = connection.BeginTransaction();
        Execute(connection, transaction, """
            IF NOT EXISTS (SELECT 1 FROM [control].[Plugin] WHERE Id = @id)
            INSERT INTO [control].[Plugin]
                (Id, Name, Description, Publisher, Version, Applications, Mandatory, Price, IncludedFromLevel, RequiredConfigurationId, EntitlementId, MigrationId)
            VALUES
                (@id, @name, @description, @publisher, @version, @applications, @mandatory, @price, @level, @configuration, @entitlement, @migration)
            """,
            Text("@id", plugin.Id, 64), Text("@name", plugin.Name, 200), Text("@description", plugin.Description, 2000),
            Text("@publisher", plugin.Publisher, 64), Text("@version", plugin.Version, 32), Text("@applications", plugin.Applications, 32),
            Bool("@mandatory", plugin.Mandatory), Money("@price", plugin.Price), IntNull("@level", plugin.IncludedFromLevel),
            Text("@configuration", plugin.RequiredConfigurationId, 80), Text("@entitlement", plugin.EntitlementId, 80), Text("@migration", plugin.MigrationId, 80));

        var position = 0;
        foreach (var label in plugin.Features)
        {
            Execute(connection, transaction, """
                IF NOT EXISTS (SELECT 1 FROM [control].[PluginFeatureLabel] WHERE PluginId = @plugin AND Position = @position)
                INSERT INTO [control].[PluginFeatureLabel] (PluginId, Position, Label) VALUES (@plugin, @position, @label)
                """,
                Text("@plugin", plugin.Id, 64), Int("@position", position), Text("@label", label, 200));
            position++;
        }

        foreach (var dependency in plugin.Dependencies)
        {
            Execute(connection, transaction, """
                IF NOT EXISTS (SELECT 1 FROM [control].[PluginDependency] WHERE PluginId = @plugin AND DependsOnPluginId = @depends)
                INSERT INTO [control].[PluginDependency] (PluginId, DependsOnPluginId) VALUES (@plugin, @depends)
                """,
                Text("@plugin", plugin.Id, 64), Text("@depends", dependency, 64));
        }

        foreach (var applicationCode in CatalogueSeed.ApplicationCodes(plugin))
        {
            Execute(connection, transaction, """
                IF NOT EXISTS (SELECT 1 FROM [control].[PluginApplication] WHERE PluginId = @plugin AND ApplicationCode = @application)
                INSERT INTO [control].[PluginApplication] (PluginId, ApplicationCode) VALUES (@plugin, @application)
                """,
                Text("@plugin", plugin.Id, 64), Text("@application", applicationCode, 32));
        }

        foreach (var plan in CatalogueSeed.Plans.Where(plan => PlatformCatalogue.IncludedByLevel(plugin, plan.ApplicationCode, plan.NumericLevel)))
        {
            Execute(connection, transaction, """
                IF NOT EXISTS (SELECT 1 FROM [control].[PlatformPlanPlugin] WHERE PlanId = @plan AND PluginId = @plugin)
                INSERT INTO [control].[PlatformPlanPlugin] (PlanId, PluginId) VALUES (@plan, @plugin)
                """,
                Text("@plan", plan.Id, 64), Text("@plugin", plugin.Id, 64));
        }

        var document = JsonSerializer.Serialize(contribution, JsonOptions);
        Execute(connection, transaction, """
            IF NOT EXISTS (SELECT 1 FROM [control].[PluginMetadata] WHERE PluginId = @plugin)
            INSERT INTO [control].[PluginMetadata] (PluginId, OwnershipNote, Document) VALUES (@plugin, @note, @document)
            """,
            Text("@plugin", contribution.PluginId, 64), Text("@note", contribution.OwnershipNote, 2000), Text("@document", document, -1));
        foreach (var entity in contribution.Entities)
        {
            Execute(connection, transaction, """
                IF NOT EXISTS (SELECT 1 FROM [control].[PluginModel] WHERE PluginId = @plugin AND EntityId = @entity)
                INSERT INTO [control].[PluginModel] (PluginId, EntityId, Name, RecordKind, Persistence, Completeness)
                VALUES (@plugin, @entity, @name, @kind, @persistence, @completeness)
                """,
                Text("@plugin", contribution.PluginId, 64), Text("@entity", entity.Id, 128), Text("@name", entity.Name, 200),
                Text("@kind", entity.RecordKind, 64), Text("@persistence", entity.Persistence, 32), Text("@completeness", entity.Completeness, 32));
            var fieldPosition = 0;
            foreach (var field in entity.Fields)
            {
                Execute(connection, transaction, """
                    IF NOT EXISTS (SELECT 1 FROM [control].[PluginField] WHERE PluginId = @plugin AND EntityId = @entity AND FieldId = @field)
                    INSERT INTO [control].[PluginField] (PluginId, EntityId, FieldId, Position, Label, Component, Required)
                    VALUES (@plugin, @entity, @field, @position, @label, @component, @required)
                    """,
                    Text("@plugin", contribution.PluginId, 64), Text("@entity", entity.Id, 128), Text("@field", field.Id, 128),
                    Int("@position", fieldPosition), Text("@label", field.Label, 200), Text("@component", field.Component, 32), Bool("@required", field.Required));
                fieldPosition++;
            }
        }

        Execute(connection, transaction, """
            UPDATE [control].[PluginMetadata]
            SET OwnershipNote = @note, Document = @document
            WHERE PluginId = @plugin
            """,
            Text("@plugin", contribution.PluginId, 64), Text("@note", contribution.OwnershipNote, 2000), Text("@document", document, -1));
        Execute(connection, transaction, """
            DELETE FROM [control].[PluginField] WHERE PluginId = @plugin AND EntityId = @entity
            """,
            Text("@plugin", contribution.PluginId, 64), Text("@entity", "gst.configuration", 128));
        Execute(connection, transaction, """
            DELETE FROM [control].[PluginModel] WHERE PluginId = @plugin AND EntityId = @entity
            """,
            Text("@plugin", contribution.PluginId, 64), Text("@entity", "gst.configuration", 128));

        transaction.Commit();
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

        var pluginApplications = new HashSet<(string PluginId, string ApplicationCode)>();
        foreach (var reader in Read(connection, "SELECT PluginId, ApplicationCode FROM [control].[PluginApplication]"))
            pluginApplications.Add((reader.GetString(0), reader.GetString(1)));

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

        return new CatalogueSnapshot
        {
            Applications = applications,
            Plans = plans,
            Plugins = plugins,
            Features = features,
            PluginApplications = pluginApplications,
            PlanPlugins = planPlugins,
            Contributions = contributions
        };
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

    private static void Execute(SqlConnection connection, SqlTransaction? transaction, string sql, params SqlParameter[] parameters)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandTimeout = 60;
        command.CommandText = sql;
        foreach (var parameter in parameters)
            command.Parameters.Add(parameter);
        command.ExecuteNonQuery();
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
