using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EAOS.Infrastructure.AppConfiguration;
using Microsoft.Data.SqlClient;

namespace EAOS.Host.PlatformFoundation;

/// <summary>
/// Authoritative SaaSManagementDB persistence for the control plane.
/// One store id isolates a host directory. Rows are relational, not a JSON document.
/// </summary>
internal sealed class ControlPlaneDatabase
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly string _connectionString;

    public ControlPlaneDatabase(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Control plane connection is required.", nameof(connectionString));
        _connectionString = connectionString;
    }

    public static string StoreIdFor(string directory)
    {
        var canonical = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).ToLowerInvariant();
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(canonical));
        return "cp" + Convert.ToHexString(hash)[..20].ToLowerInvariant();
    }

    public void EnsureSchema()
    {
        var catalog = new SqlConnectionStringBuilder(_connectionString).InitialCatalog;
        if (string.IsNullOrWhiteSpace(catalog))
            throw new InvalidOperationException("Control plane connection has no database.");
        lock (SchemaInitializationGate.For(catalog))
            EnsureSchemaHoldingGate();
    }

    private void EnsureSchemaHoldingGate()
    {
        using var connection = Open();
        Hold(connection, "eaos-control-schema");
        Execute(connection, null, "IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'control') EXEC(N'CREATE SCHEMA [control]');");
        foreach (var statement in SchemaSql.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            Execute(connection, null, statement);
        Execute(connection, null, """
            IF OBJECT_ID(N'[saas].[__SaaSManagementMigrations]', N'U') IS NOT NULL
                EXEC(N'
                    IF NOT EXISTS (SELECT 1 FROM [saas].[__SaaSManagementMigrations] WHERE MigrationId = N''20261208193000_ControlPlane'')
                        INSERT INTO [saas].[__SaaSManagementMigrations] (MigrationId, ProductVersion)
                        VALUES (N''20261208193000_ControlPlane'', N''10.0.15'');
                    IF NOT EXISTS (SELECT 1 FROM [saas].[__SaaSManagementMigrations] WHERE MigrationId = N''20261210120000_PlatformCatalogue'')
                        INSERT INTO [saas].[__SaaSManagementMigrations] (MigrationId, ProductVersion)
                        VALUES (N''20261210120000_PlatformCatalogue'', N''10.0.15'');
                ');
            """);
        foreach (var product in ProductDomains.Products)
        {
            var customerOnboarding = product.Code == "commerce";
            var status = customerOnboarding ? "active" : "registered";
            Execute(connection, null, """
                IF NOT EXISTS (SELECT 1 FROM [control].[Application] WHERE Code = @code)
                    INSERT INTO [control].[Application] (Code, Name, Summary, Status, RootDomain, CustomerOnboarding)
                    VALUES (@code, @name, @summary, @status, @root, @onboarding);
                ELSE
                    UPDATE [control].[Application]
                    SET CustomerOnboarding = @onboarding, Status = @status
                    WHERE Code = @code;
                IF NOT EXISTS (SELECT 1 FROM [control].[ApplicationDomain] WHERE Hostname = @root)
                    INSERT INTO [control].[ApplicationDomain] (Hostname, ApplicationCode, DomainType, VerificationState)
                    VALUES (@root, @code, N'root', N'verified');
                """,
                Text("@code", product.Code, 32),
                Text("@name", product.Name, 200),
                Text("@summary", product.Name + " product root", 400),
                Text("@status", status, 32),
                Text("@root", product.Root, 253),
                Bool("@onboarding", customerOnboarding));
        }
    }

    public void ImportIfEmpty(string storeId, string jsonPath)
    {
        if (Count(storeId, "[control].[Tenant]") > 0 || !File.Exists(jsonPath))
            return;
        var state = JsonSerializer.Deserialize<FoundationState>(File.ReadAllText(jsonPath), Json) ?? new FoundationState();
        Save(storeId, state);
        File.Move(jsonPath, jsonPath + ".imported", overwrite: true);
    }

    public FoundationState Load(string storeId)
    {
        using var connection = Open();
        var state = new FoundationState
        {
            DefaultProvisioningMode = Scalar(connection, "SELECT DefaultMode FROM [control].[Setting] WHERE StoreId = @store", storeId) ?? ""
        };
        foreach (var reader in Read(connection, "SELECT Id, OrganizationName, AdminEmail, Status, RegisteredAtUtc, MobileNumber FROM [control].[Tenant] WHERE StoreId = @store ORDER BY Id", storeId))
        {
            state.Tenants.Add(new StoredTenant
            {
                Id = reader.GetString(0),
                OrganizationName = reader.GetString(1),
                AdminEmail = reader.GetString(2),
                Status = reader.GetString(3),
                RegisteredAtUtc = reader.IsDBNull(4) ? null : reader.GetFieldValue<DateTimeOffset>(4),
                MobileNumber = reader.IsDBNull(5) ? null : reader.GetString(5)
            });
        }

        var checkouts = new Dictionary<string, StoredCheckout>(StringComparer.Ordinal);
        foreach (var reader in Read(connection, """
            SELECT Id, TenantId, ApplicationCode, PlanId, Paid, PaymentId, PaidAmount, InstanceId, FirmId, PaymentState, InvoiceNumber, QuotedPrice, PriceRevision
            FROM [control].[Checkout] WHERE StoreId = @store ORDER BY Id
            """, storeId))
        {
            var checkout = new StoredCheckout
            {
                Id = reader.GetString(0),
                TenantId = reader.GetString(1),
                ApplicationCode = reader.GetString(2),
                PlanId = reader.GetString(3),
                Paid = reader.GetBoolean(4),
                PaymentId = Nullable(reader, 5),
                PaidAmount = reader.IsDBNull(6) ? null : reader.GetDecimal(6),
                InstanceId = Nullable(reader, 7),
                FirmId = Nullable(reader, 8),
                PaymentState = reader.GetString(9),
                InvoiceNumber = Nullable(reader, 10),
                QuotedPrice = reader.IsDBNull(11) ? null : reader.GetDecimal(11),
                PriceRevision = reader.GetInt32(12)
            };
            checkouts[checkout.Id] = checkout;
            state.Checkouts.Add(checkout);
        }

        foreach (var reader in Read(connection, "SELECT CheckoutId, Kind, PluginId FROM [control].[CheckoutPlugin] WHERE StoreId = @store ORDER BY CheckoutId, Kind, Position", storeId))
        {
            if (!checkouts.TryGetValue(reader.GetString(0), out var checkout))
                continue;
            var list = reader.GetString(1) == "approved" ? checkout.ApprovedDependencyIds : checkout.SelectedPluginIds;
            list.Add(reader.GetString(2));
        }

        var instances = new Dictionary<string, StoredInstance>(StringComparer.Ordinal);
        foreach (var reader in Read(connection, """
            SELECT Id, TenantId, FirmId, ApplicationCode, PlanId, NumericLevel, CheckoutId, Status, DatabaseName, ProvisioningState,
                   ProvisioningError, ProvisioningOwner, ProvisioningStartedAtUtc, PlanRevision, ProvisioningMode, DatabaseAvailability, InstanceCode, ConnectionProfileId
            FROM [control].[Instance] WHERE StoreId = @store ORDER BY Id
            """, storeId))
        {
            var instance = new StoredInstance
            {
                Id = reader.GetString(0),
                TenantId = reader.GetString(1),
                FirmId = reader.GetString(2),
                ApplicationCode = reader.GetString(3),
                PlanId = reader.GetString(4),
                NumericLevel = reader.GetInt32(5),
                CheckoutId = reader.GetString(6),
                Status = reader.GetString(7),
                DatabaseName = Nullable(reader, 8),
                ProvisioningState = reader.GetString(9),
                ProvisioningError = Nullable(reader, 10),
                ProvisioningOwner = Nullable(reader, 11),
                ProvisioningStartedAtUtc = reader.IsDBNull(12) ? null : reader.GetFieldValue<DateTimeOffset>(12),
                PlanRevision = reader.GetInt32(13),
                ProvisioningMode = reader.GetString(14),
                DatabaseAvailability = reader.GetString(15),
                InstanceCode = reader.GetString(16),
                ConnectionProfileId = Nullable(reader, 17)
            };
            instances[instance.Id] = instance;
            state.Instances.Add(instance);
        }

        foreach (var reader in Read(connection, "SELECT InstanceId, PluginId FROM [control].[InstancePlugin] WHERE StoreId = @store ORDER BY InstanceId, Position", storeId))
        {
            if (instances.TryGetValue(reader.GetString(0), out var instance))
                instance.PluginIds.Add(reader.GetString(1));
        }

        foreach (var reader in Read(connection, """
            SELECT Hostname, InstanceId, ApplicationCode, DomainType, VerificationState, VerificationToken
            FROM [control].[InstanceDomain] WHERE StoreId = @store ORDER BY Hostname
            """, storeId))
        {
            state.Domains.Add(new StoredInstanceDomain
            {
                Hostname = reader.GetString(0),
                InstanceId = reader.GetString(1),
                ApplicationCode = reader.GetString(2),
                DomainType = reader.GetString(3),
                VerificationState = reader.GetString(4),
                VerificationToken = Nullable(reader, 5)
            });
        }

        foreach (var reader in Read(connection, "SELECT Id, Name, Instructions, RequiresReference, Enabled FROM [control].[PaymentMethod] WHERE StoreId = @store ORDER BY Id", storeId))
        {
            state.PaymentMethods.Add(new StoredPaymentMethod
            {
                Id = reader.GetString(0),
                Name = reader.GetString(1),
                Instructions = reader.GetString(2),
                RequiresReference = reader.GetBoolean(3),
                Enabled = reader.GetBoolean(4)
            });
        }

        var invoices = new Dictionary<string, StoredInvoice>(StringComparer.Ordinal);
        foreach (var reader in Read(connection, """
            SELECT Number, CheckoutId, TenantId, AmountDue, CurrencyCode, Status, SettledPaymentId, SettledAmount
            FROM [control].[Invoice] WHERE StoreId = @store ORDER BY Number
            """, storeId))
        {
            var invoice = new StoredInvoice
            {
                Number = reader.GetString(0),
                CheckoutId = reader.GetString(1),
                TenantId = reader.GetString(2),
                AmountDue = reader.GetDecimal(3),
                CurrencyCode = reader.GetString(4),
                Status = reader.GetString(5),
                SettledPaymentId = Nullable(reader, 6),
                SettledAmount = reader.IsDBNull(7) ? null : reader.GetDecimal(7)
            };
            invoices[invoice.Number] = invoice;
            state.Invoices.Add(invoice);
        }

        foreach (var reader in Read(connection, "SELECT InvoiceNumber, Kind, PluginId, Description, Amount FROM [control].[InvoiceLine] WHERE StoreId = @store ORDER BY InvoiceNumber, [LineNo]", storeId))
        {
            if (!invoices.TryGetValue(reader.GetString(0), out var invoice))
                continue;
            invoice.Lines.Add(new StoredInvoiceLine
            {
                Kind = reader.GetString(1),
                PluginId = Nullable(reader, 2),
                Description = reader.GetString(3),
                Amount = reader.GetDecimal(4)
            });
        }

        var payments = new Dictionary<string, StoredPayment>(StringComparer.Ordinal);
        foreach (var reader in Read(connection, """
            SELECT Id, CheckoutId, TenantId, InvoiceNumber, MethodId, Reference, PaymentDate, SubmittedAmount, ExpectedAmount, Notes,
                   ProofId, ProofExtension, ProofContentType, State, CustomerMessage, ProvisioningError, SubmittedAtUtc
            FROM [control].[Payment] WHERE StoreId = @store ORDER BY Id
            """, storeId))
        {
            var payment = new StoredPayment
            {
                Id = reader.GetString(0),
                CheckoutId = reader.GetString(1),
                TenantId = reader.GetString(2),
                InvoiceNumber = reader.GetString(3),
                MethodId = reader.GetString(4),
                Reference = Nullable(reader, 5),
                PaymentDate = reader.GetString(6),
                SubmittedAmount = reader.GetDecimal(7),
                ExpectedAmount = reader.GetDecimal(8),
                Notes = Nullable(reader, 9),
                ProofId = Nullable(reader, 10),
                ProofExtension = Nullable(reader, 11),
                ProofContentType = Nullable(reader, 12),
                State = reader.GetString(13),
                CustomerMessage = Nullable(reader, 14),
                ProvisioningError = Nullable(reader, 15),
                SubmittedAtUtc = reader.GetFieldValue<DateTimeOffset>(16)
            };
            payments[payment.Id] = payment;
            state.Payments.Add(payment);
        }

        foreach (var reader in Read(connection, """
            SELECT PaymentId, MethodId, Reference, PaymentDate, Amount, Notes, ProofId, ProofExtension, SubmittedAtUtc
            FROM [control].[PaymentSubmission] WHERE StoreId = @store ORDER BY PaymentId, Sequence
            """, storeId))
        {
            if (!payments.TryGetValue(reader.GetString(0), out var payment))
                continue;
            payment.Submissions.Add(new StoredPaymentSubmission
            {
                MethodId = reader.GetString(1),
                Reference = Nullable(reader, 2),
                PaymentDate = reader.GetString(3),
                Amount = reader.GetDecimal(4),
                Notes = Nullable(reader, 5),
                ProofId = Nullable(reader, 6),
                ProofExtension = Nullable(reader, 7),
                SubmittedAtUtc = reader.GetFieldValue<DateTimeOffset>(8)
            });
        }

        foreach (var reader in Read(connection, """
            SELECT Id, PaymentId, ActorId, ActorRole, PreviousState, NewState, Action, Reason, AtUtc
            FROM [control].[PaymentAudit] WHERE StoreId = @store ORDER BY AtUtc, Id
            """, storeId))
        {
            state.PaymentAudits.Add(new StoredPaymentAudit
            {
                Id = reader.GetString(0),
                PaymentId = reader.GetString(1),
                ActorId = reader.GetString(2),
                ActorRole = reader.GetString(3),
                PreviousState = reader.GetString(4),
                NewState = reader.GetString(5),
                Action = reader.GetString(6),
                Reason = reader.GetString(7),
                AtUtc = reader.GetFieldValue<DateTimeOffset>(8)
            });
        }

        var revisions = new Dictionary<(string Plan, int Revision), StoredPlanRevision>();
        foreach (var reader in Read(connection, """
            SELECT PlanId, Revision, DisplayName, Description, Price, BillingPeriod, Status, ActorId, AtUtc
            FROM [control].[PlanRevision] WHERE StoreId = @store ORDER BY PlanId, Revision
            """, storeId))
        {
            var revision = new StoredPlanRevision
            {
                PlanId = reader.GetString(0),
                Revision = reader.GetInt32(1),
                DisplayName = reader.GetString(2),
                Description = reader.GetString(3),
                Price = reader.GetDecimal(4),
                BillingPeriod = reader.GetString(5),
                Status = reader.GetString(6),
                ActorId = reader.GetString(7),
                AtUtc = reader.GetFieldValue<DateTimeOffset>(8)
            };
            revisions[(revision.PlanId, revision.Revision)] = revision;
            state.PlanRevisions.Add(revision);
        }

        foreach (var reader in Read(connection, "SELECT PlanId, Revision, Benefit FROM [control].[PlanBenefit] WHERE StoreId = @store ORDER BY PlanId, Revision, Position", storeId))
        {
            if (revisions.TryGetValue((reader.GetString(0), reader.GetInt32(1)), out var revision))
                revision.Benefits.Add(reader.GetString(2));
        }

        foreach (var reader in Read(connection, "SELECT PlanId, Revision, FeatureId, MinimumLevel, Enabled FROM [control].[PlanFeature] WHERE StoreId = @store ORDER BY PlanId, Revision, FeatureId", storeId))
        {
            if (!revisions.TryGetValue((reader.GetString(0), reader.GetInt32(1)), out var revision))
                continue;
            revision.Features.Add(new StoredFeatureOverride
            {
                FeatureId = reader.GetString(2),
                MinimumLevel = reader.IsDBNull(3) ? null : reader.GetInt32(3),
                Enabled = reader.GetBoolean(4)
            });
        }

        var custom = new Dictionary<string, StoredCustomPlan>(StringComparer.Ordinal);
        foreach (var reader in Read(connection, "SELECT Id, ApplicationCode, DisplayName, Description, NumericLevel, Price, ActorId, AtUtc FROM [control].[CustomPlan] WHERE StoreId = @store ORDER BY Id", storeId))
        {
            var plan = new StoredCustomPlan
            {
                Id = reader.GetString(0),
                ApplicationCode = reader.GetString(1),
                DisplayName = reader.GetString(2),
                Description = reader.GetString(3),
                NumericLevel = reader.GetInt32(4),
                Price = reader.GetDecimal(5),
                ActorId = reader.GetString(6),
                AtUtc = reader.GetFieldValue<DateTimeOffset>(7)
            };
            custom[plan.Id] = plan;
            state.CustomPlans.Add(plan);
        }

        foreach (var reader in Read(connection, "SELECT PlanId, Benefit FROM [control].[CustomPlanBenefit] WHERE StoreId = @store ORDER BY PlanId, Position", storeId))
        {
            if (custom.TryGetValue(reader.GetString(0), out var plan))
                plan.Benefits.Add(reader.GetString(1));
        }

        foreach (var reader in Read(connection, "SELECT ActorId, Action, Resource, Detail, AtUtc FROM [control].[ManagementAudit] WHERE StoreId = @store ORDER BY Id", storeId))
        {
            state.ManagementAudits.Add(new StoredManagementAudit
            {
                ActorId = reader.GetString(0),
                Action = reader.GetString(1),
                Resource = reader.GetString(2),
                Detail = reader.GetString(3),
                AtUtc = reader.GetFieldValue<DateTimeOffset>(4)
            });
        }

        return state;
    }

    public void Save(string storeId, FoundationState state)
    {
        var mode = state.DefaultProvisioningMode is "PreCreatedDatabase" or "AutomaticDatabase"
            ? state.DefaultProvisioningMode
            : "AutomaticDatabase";
        state.DefaultProvisioningMode = mode;
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        HoldTransaction(connection, transaction);
        DeleteStore(connection, transaction, storeId);
        Execute(connection, transaction, "INSERT INTO [control].[Setting] (StoreId, DefaultMode) VALUES (@store, @mode)",
            Text("@store", storeId, 40), Text("@mode", mode, 40));
        foreach (var tenant in state.Tenants)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[Tenant] (StoreId, Id, OrganizationName, AdminEmail, Status, RegisteredAtUtc, MobileNumber)
                VALUES (@store, @id, @name, @email, @status, @at, @mobile)
                """,
                Text("@store", storeId, 40), Text("@id", tenant.Id, 64), Text("@name", tenant.OrganizationName, 200),
                Text("@email", tenant.AdminEmail, 200), Text("@status", tenant.Status, 32), Time("@at", tenant.RegisteredAtUtc),
                Text("@mobile", tenant.MobileNumber, 20));
        }

        var applications = state.Checkouts.Select(item => (item.TenantId, item.ApplicationCode))
            .Concat(state.Instances.Select(item => (item.TenantId, item.ApplicationCode)))
            .Where(item => item.Item1.Length > 0 && item.Item2.Length > 0)
            .Distinct();
        foreach (var pair in applications)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[TenantApplication] (StoreId, TenantId, ApplicationCode, Status)
                VALUES (@store, @tenant, @application, N'registered')
                """,
                Text("@store", storeId, 40), Text("@tenant", pair.TenantId, 64), Text("@application", pair.ApplicationCode, 32));
        }

        foreach (var checkout in state.Checkouts)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[Checkout]
                    (StoreId, Id, TenantId, ApplicationCode, PlanId, Paid, PaymentId, PaidAmount, InstanceId, FirmId, PaymentState, InvoiceNumber, QuotedPrice, PriceRevision)
                VALUES
                    (@store, @id, @tenant, @application, @plan, @paid, @payment, @paidAmount, @instance, @firm, @paymentState, @invoice, @quoted, @revision)
                """,
                Text("@store", storeId, 40), Text("@id", checkout.Id, 64), Text("@tenant", checkout.TenantId, 64),
                Text("@application", checkout.ApplicationCode, 32), Text("@plan", checkout.PlanId, 64),
                Bool("@paid", checkout.Paid), Text("@payment", checkout.PaymentId, 64), Money("@paidAmount", checkout.PaidAmount),
                Text("@instance", checkout.InstanceId, 64), Text("@firm", checkout.FirmId, 64), Text("@paymentState", checkout.PaymentState, 32),
                Text("@invoice", checkout.InvoiceNumber, 64), Money("@quoted", checkout.QuotedPrice), Int("@revision", checkout.PriceRevision));
            WritePlugins(connection, transaction, storeId, checkout.Id, "selected", checkout.SelectedPluginIds);
            WritePlugins(connection, transaction, storeId, checkout.Id, "approved", checkout.ApprovedDependencyIds);
        }

        foreach (var instance in state.Instances)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[Instance]
                    (StoreId, Id, TenantId, FirmId, ApplicationCode, PlanId, NumericLevel, CheckoutId, Status, DatabaseName, ProvisioningState,
                     ProvisioningError, ProvisioningOwner, ProvisioningStartedAtUtc, PlanRevision, ProvisioningMode, DatabaseAvailability, InstanceCode, ConnectionProfileId)
                VALUES
                    (@store, @id, @tenant, @firm, @application, @plan, @level, @checkout, @status, @database, @provisioning,
                     @error, @owner, @started, @revision, @mode, @availability, @code, @profile)
                """,
                Text("@store", storeId, 40), Text("@id", instance.Id, 64), Text("@tenant", instance.TenantId, 64), Text("@firm", instance.FirmId, 64),
                Text("@application", instance.ApplicationCode, 32), Text("@plan", instance.PlanId, 64), Int("@level", instance.NumericLevel),
                Text("@checkout", instance.CheckoutId, 64), Text("@status", instance.Status, 32), Text("@database", instance.DatabaseName, 128),
                Text("@provisioning", instance.ProvisioningState, 32), Text("@error", instance.ProvisioningError, 500),
                Text("@owner", instance.ProvisioningOwner, 64), Time("@started", instance.ProvisioningStartedAtUtc), Int("@revision", instance.PlanRevision),
                Text("@mode", string.IsNullOrWhiteSpace(instance.ProvisioningMode) ? "AutomaticDatabase" : instance.ProvisioningMode, 40),
                Text("@availability", string.IsNullOrWhiteSpace(instance.DatabaseAvailability) ? "NameAssigned" : instance.DatabaseAvailability, 32),
                Text("@code", string.IsNullOrWhiteSpace(instance.InstanceCode) ? instance.Id : instance.InstanceCode, 64), Text("@profile", instance.ConnectionProfileId, 64));
            var position = 0;
            foreach (var pluginId in instance.PluginIds)
            {
                Execute(connection, transaction, """
                    INSERT INTO [control].[InstancePlugin] (StoreId, InstanceId, Position, PluginId)
                    VALUES (@store, @instance, @position, @plugin)
                    """,
                    Text("@store", storeId, 40), Text("@instance", instance.Id, 64), Int("@position", position), Text("@plugin", pluginId, 64));
                position++;
            }
        }

        foreach (var domain in state.Domains)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[InstanceDomain] (StoreId, Hostname, InstanceId, ApplicationCode, DomainType, VerificationState, VerificationToken)
                VALUES (@store, @host, @instance, @application, @type, @verification, @token)
                """,
                Text("@store", storeId, 40), Text("@host", domain.Hostname, 253), Text("@instance", domain.InstanceId, 64),
                Text("@application", domain.ApplicationCode, 32), Text("@type", domain.DomainType, 32),
                Text("@verification", domain.VerificationState, 32), Text("@token", domain.VerificationToken, 80));
        }

        foreach (var method in state.PaymentMethods)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[PaymentMethod] (StoreId, Id, Name, Instructions, RequiresReference, Enabled)
                VALUES (@store, @id, @name, @instructions, @requires, @enabled)
                """,
                Text("@store", storeId, 40), Text("@id", method.Id, 64), Text("@name", method.Name, 200),
                Text("@instructions", method.Instructions, 2000), Bool("@requires", method.RequiresReference), Bool("@enabled", method.Enabled));
        }

        foreach (var invoice in state.Invoices)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[Invoice] (StoreId, Number, CheckoutId, TenantId, AmountDue, CurrencyCode, Status, SettledPaymentId, SettledAmount)
                VALUES (@store, @number, @checkout, @tenant, @due, @currency, @status, @settled, @settledAmount)
                """,
                Text("@store", storeId, 40), Text("@number", invoice.Number, 64), Text("@checkout", invoice.CheckoutId, 64),
                Text("@tenant", invoice.TenantId, 64), Money("@due", invoice.AmountDue), Text("@currency", invoice.CurrencyCode, 8),
                Text("@status", invoice.Status, 32), Text("@settled", invoice.SettledPaymentId, 64), Money("@settledAmount", invoice.SettledAmount));
            var lineNo = 0;
            foreach (var line in invoice.Lines)
            {
                Execute(connection, transaction, """
                    INSERT INTO [control].[InvoiceLine] (StoreId, InvoiceNumber, [LineNo], Kind, PluginId, Description, Amount)
                    VALUES (@store, @number, @line, @kind, @plugin, @description, @amount)
                    """,
                    Text("@store", storeId, 40), Text("@number", invoice.Number, 64), Int("@line", lineNo),
                    Text("@kind", line.Kind, 32), Text("@plugin", line.PluginId, 64), Text("@description", line.Description, 400), Money("@amount", line.Amount));
                lineNo++;
            }
        }

        foreach (var payment in state.Payments)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[Payment]
                    (StoreId, Id, CheckoutId, TenantId, InvoiceNumber, MethodId, Reference, PaymentDate, SubmittedAmount, ExpectedAmount, Notes,
                     ProofId, ProofExtension, ProofContentType, State, CustomerMessage, ProvisioningError, SubmittedAtUtc)
                VALUES
                    (@store, @id, @checkout, @tenant, @invoice, @method, @reference, @paidOn, @submitted, @expected, @notes,
                     @proof, @extension, @contentType, @state, @message, @error, @at)
                """,
                Text("@store", storeId, 40), Text("@id", payment.Id, 64), Text("@checkout", payment.CheckoutId, 64), Text("@tenant", payment.TenantId, 64),
                Text("@invoice", payment.InvoiceNumber, 64), Text("@method", payment.MethodId, 64), Text("@reference", payment.Reference, 200),
                Text("@paidOn", payment.PaymentDate, 32), Money("@submitted", payment.SubmittedAmount), Money("@expected", payment.ExpectedAmount),
                Text("@notes", payment.Notes, 2000), Text("@proof", payment.ProofId, 64), Text("@extension", payment.ProofExtension, 8),
                Text("@contentType", payment.ProofContentType, 80), Text("@state", payment.State, 32), Text("@message", payment.CustomerMessage, 500),
                Text("@error", payment.ProvisioningError, 500), Time("@at", payment.SubmittedAtUtc));
            var sequence = 0;
            foreach (var submission in payment.Submissions)
            {
                Execute(connection, transaction, """
                    INSERT INTO [control].[PaymentSubmission]
                        (StoreId, PaymentId, Sequence, MethodId, Reference, PaymentDate, Amount, Notes, ProofId, ProofExtension, SubmittedAtUtc)
                    VALUES
                        (@store, @payment, @sequence, @method, @reference, @paidOn, @amount, @notes, @proof, @extension, @at)
                    """,
                    Text("@store", storeId, 40), Text("@payment", payment.Id, 64), Int("@sequence", sequence), Text("@method", submission.MethodId, 64),
                    Text("@reference", submission.Reference, 200), Text("@paidOn", submission.PaymentDate, 32), Money("@amount", submission.Amount),
                    Text("@notes", submission.Notes, 2000), Text("@proof", submission.ProofId, 64), Text("@extension", submission.ProofExtension, 8),
                    Time("@at", submission.SubmittedAtUtc));
                sequence++;
            }
        }

        foreach (var audit in state.PaymentAudits)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[PaymentAudit] (StoreId, Id, PaymentId, ActorId, ActorRole, PreviousState, NewState, Action, Reason, AtUtc)
                VALUES (@store, @id, @payment, @actor, @role, @previous, @next, @action, @reason, @at)
                """,
                Text("@store", storeId, 40), Text("@id", audit.Id, 64), Text("@payment", audit.PaymentId, 64), Text("@actor", audit.ActorId, 200),
                Text("@role", audit.ActorRole, 64), Text("@previous", audit.PreviousState, 32), Text("@next", audit.NewState, 32),
                Text("@action", audit.Action, 64), Text("@reason", audit.Reason, 2000), Time("@at", audit.AtUtc));
        }

        foreach (var revision in state.PlanRevisions)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[PlanRevision] (StoreId, PlanId, Revision, DisplayName, Description, Price, BillingPeriod, Status, ActorId, AtUtc)
                VALUES (@store, @plan, @revision, @name, @description, @price, @period, @status, @actor, @at)
                """,
                Text("@store", storeId, 40), Text("@plan", revision.PlanId, 64), Int("@revision", revision.Revision),
                Text("@name", revision.DisplayName, 200), Text("@description", revision.Description, 2000), Money("@price", revision.Price),
                Text("@period", revision.BillingPeriod, 32), Text("@status", revision.Status, 32), Text("@actor", revision.ActorId, 64), Time("@at", revision.AtUtc));
            var position = 0;
            foreach (var benefit in revision.Benefits)
            {
                Execute(connection, transaction, "INSERT INTO [control].[PlanBenefit] (StoreId, PlanId, Revision, Position, Benefit) VALUES (@store, @plan, @revision, @position, @benefit)",
                    Text("@store", storeId, 40), Text("@plan", revision.PlanId, 64), Int("@revision", revision.Revision), Int("@position", position), Text("@benefit", benefit, 400));
                position++;
            }

            foreach (var feature in revision.Features)
            {
                Execute(connection, transaction, """
                    INSERT INTO [control].[PlanFeature] (StoreId, PlanId, Revision, FeatureId, MinimumLevel, Enabled)
                    VALUES (@store, @plan, @revision, @feature, @minimum, @enabled)
                    """,
                    Text("@store", storeId, 40), Text("@plan", revision.PlanId, 64), Int("@revision", revision.Revision),
                    Text("@feature", feature.FeatureId, 80), feature.MinimumLevel is null ? IntNull("@minimum") : Int("@minimum", feature.MinimumLevel.Value),
                    Bool("@enabled", feature.Enabled));
            }
        }

        foreach (var plan in state.CustomPlans)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[CustomPlan] (StoreId, Id, ApplicationCode, DisplayName, Description, NumericLevel, Price, ActorId, AtUtc)
                VALUES (@store, @id, @application, @name, @description, @level, @price, @actor, @at)
                """,
                Text("@store", storeId, 40), Text("@id", plan.Id, 64), Text("@application", plan.ApplicationCode, 32),
                Text("@name", plan.DisplayName, 200), Text("@description", plan.Description, 2000), Int("@level", plan.NumericLevel),
                Money("@price", plan.Price), Text("@actor", plan.ActorId, 64), Time("@at", plan.AtUtc));
            var position = 0;
            foreach (var benefit in plan.Benefits)
            {
                Execute(connection, transaction, "INSERT INTO [control].[CustomPlanBenefit] (StoreId, PlanId, Position, Benefit) VALUES (@store, @plan, @position, @benefit)",
                    Text("@store", storeId, 40), Text("@plan", plan.Id, 64), Int("@position", position), Text("@benefit", benefit, 400));
                position++;
            }
        }

        foreach (var audit in state.ManagementAudits)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[ManagementAudit] (StoreId, ActorId, Action, Resource, Detail, AtUtc)
                VALUES (@store, @actor, @action, @resource, @detail, @at)
                """,
                Text("@store", storeId, 40), Text("@actor", audit.ActorId, 64), Text("@action", audit.Action, 64),
                Text("@resource", audit.Resource, 200), Text("@detail", audit.Detail, 2000), Time("@at", audit.AtUtc));
        }

        transaction.Commit();
    }

    public void DeleteStore(string storeId)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        HoldTransaction(connection, transaction);
        DeleteStore(connection, transaction, storeId);
        transaction.Commit();
    }

    public void ResetDevelopmentStore(string storeId, string confirmation, string backupPath)
    {
        if (confirmation != "RESET-DEVELOPMENT-CONTROL-PLANE")
            throw new InvalidOperationException("Development control-plane reset requires the explicit confirmation phrase.");
        var catalog = new SqlConnectionStringBuilder(_connectionString).InitialCatalog;
        var isolatedTestCatalog = System.Text.RegularExpressions.Regex.IsMatch(catalog, "^EAOSIT[A-Za-z0-9]+Control$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
        if (!string.Equals(catalog, "SaaSManagementDB", StringComparison.OrdinalIgnoreCase) && !isolatedTestCatalog)
            throw new InvalidOperationException("Refusing to reset a database that is not the development SaaSManagementDB.");
        if (!string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Development", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Refusing to reset the control plane outside Development.");
        var backup = Load(storeId);
        var directory = Path.GetDirectoryName(backupPath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
        File.WriteAllText(backupPath, JsonSerializer.Serialize(backup, Json));
        DeleteStore(storeId);
    }

    public IDisposable AcquireLock(string storeId)
    {
        var connection = Open();
        try
        {
            Hold(connection, "eaos-control-" + storeId);
            return new Lock(connection, "eaos-control-" + storeId);
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public string RegisterConnectionProfile(string storeId, string name, string secretReference)
    {
        if (secretReference.Contains('=') || secretReference.Contains(';') || secretReference.Contains("Password", StringComparison.OrdinalIgnoreCase))
            throw new OnboardingException(400, "invalid-profile", "A connection profile stores a secret reference, not a connection string.");
        var id = "profile-" + Guid.NewGuid().ToString("N")[..8];
        using var connection = Open();
        Execute(connection, null, """
            INSERT INTO [control].[ConnectionProfile] (StoreId, Id, Name, SecretReference, Purpose)
            VALUES (@store, @id, @name, @reference, N'tenant-runtime')
            """,
            Text("@store", storeId, 40), Text("@id", id, 64), Text("@name", name, 200), Text("@reference", secretReference, 200));
        return id;
    }

    private void DeleteStore(SqlConnection connection, SqlTransaction transaction, string storeId)
    {
        foreach (var table in new[]
        {
            "PaymentSubmission", "PaymentAudit", "Payment", "InvoiceLine", "Invoice", "CheckoutPlugin", "Checkout",
            "InstancePlugin", "InstanceDomain", "Instance", "TenantApplication", "Tenant", "PaymentMethod",
            "PlanFeature", "PlanBenefit", "PlanRevision", "CustomPlanBenefit", "CustomPlan", "ManagementAudit", "ConnectionProfile", "Setting"
        })
        {
            Execute(connection, transaction, $"DELETE FROM [control].[{table}] WHERE StoreId = @store", Text("@store", storeId, 40));
        }
    }

    private void WritePlugins(SqlConnection connection, SqlTransaction transaction, string storeId, string checkoutId, string kind, IReadOnlyList<string> pluginIds)
    {
        var position = 0;
        foreach (var pluginId in pluginIds)
        {
            Execute(connection, transaction, """
                INSERT INTO [control].[CheckoutPlugin] (StoreId, CheckoutId, Kind, Position, PluginId)
                VALUES (@store, @checkout, @kind, @position, @plugin)
                """,
                Text("@store", storeId, 40), Text("@checkout", checkoutId, 64), Text("@kind", kind, 32), Int("@position", position), Text("@plugin", pluginId, 64));
            position++;
        }
    }

    private int Count(string storeId, string table)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {table} WHERE StoreId = @store";
        command.Parameters.Add(Text("@store", storeId, 40));
        return (int)command.ExecuteScalar()!;
    }

    private static string? Scalar(SqlConnection connection, string sql, string storeId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(Text("@store", storeId, 40));
        var value = command.ExecuteScalar();
        return value is null or DBNull ? null : (string)value;
    }

    private static IEnumerable<SqlDataReader> Read(SqlConnection connection, string sql, string storeId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.Add(Text("@store", storeId, 40));
        using var reader = command.ExecuteReader();
        while (reader.Read())
            yield return reader;
    }

    private SqlConnection Open()
    {
        var connection = new SqlConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private static void HoldTransaction(SqlConnection connection, SqlTransaction transaction)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "EXEC @result = sp_getapplock @Resource = N'eaos-control-write', @LockMode = N'Exclusive', @LockOwner = N'Transaction', @LockTimeout = 30000";
        var result = command.Parameters.Add("@result", SqlDbType.Int);
        result.Direction = ParameterDirection.Output;
        command.ExecuteNonQuery();
        if ((int)result.Value < 0)
            throw new OnboardingException(409, "control-plane-busy", "The control plane is busy.");
    }

    private static void Hold(SqlConnection connection, string resource)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            DECLARE @lockResult int;
            EXEC @lockResult = sp_getapplock @Resource = @resource, @LockMode = N'Exclusive', @LockOwner = N'Session', @LockTimeout = 20000;
            SELECT @lockResult;
            """;
        command.Parameters.Add(Text("@resource", resource, 255));
        var result = command.ExecuteScalar();
        if (result is not int code || code < 0)
            throw new OnboardingException(409, "control-plane-busy", "The control plane is busy.");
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

    private static string? Nullable(SqlDataReader reader, int ordinal) => reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);

    private static SqlParameter Text(string name, string? value, int size)
    {
        var parameter = new SqlParameter(name, SqlDbType.NVarChar, size);
        parameter.Value = string.IsNullOrEmpty(value) ? DBNull.Value : value.Length <= size ? value : value[..size];
        return parameter;
    }

    private static SqlParameter Int(string name, int value) => new(name, SqlDbType.Int) { Value = value };

    private static SqlParameter IntNull(string name) => new(name, SqlDbType.Int) { Value = DBNull.Value };

    private static SqlParameter Bool(string name, bool value) => new(name, SqlDbType.Bit) { Value = value };

    private static SqlParameter Money(string name, decimal? value) =>
        new(name, SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = value.HasValue ? value.Value : DBNull.Value };

    private static SqlParameter Time(string name, DateTimeOffset? value) =>
        new(name, SqlDbType.DateTimeOffset) { Value = value.HasValue ? value.Value : DBNull.Value };

    private static SqlParameter Time(string name, DateTimeOffset value) =>
        new(name, SqlDbType.DateTimeOffset) { Value = value };

    private sealed class Lock(SqlConnection connection, string resource) : IDisposable
    {
        public void Dispose()
        {
            try
            {
                using var command = connection.CreateCommand();
                command.CommandText = "EXEC sp_releaseapplock @Resource = @resource, @LockOwner = N'Session'";
                command.Parameters.Add(Text("@resource", resource, 255));
                command.ExecuteNonQuery();
            }
            catch (SqlException)
            {
                // Closing the connection releases the session lock.
            }
            finally
            {
                connection.Dispose();
            }
        }
    }

    private const string SchemaSql = """
        IF OBJECT_ID(N'[control].[Application]', N'U') IS NULL
        CREATE TABLE [control].[Application] (
            Code nvarchar(32) NOT NULL CONSTRAINT PK_control_Application PRIMARY KEY,
            Name nvarchar(200) NOT NULL,
            Summary nvarchar(400) NOT NULL,
            Status nvarchar(32) NOT NULL,
            RootDomain nvarchar(253) NOT NULL,
            PublicDomain nvarchar(253) NULL,
            CustomerOnboarding bit NOT NULL CONSTRAINT DF_control_Application_CustomerOnboarding DEFAULT 0,
            CONSTRAINT UQ_control_Application_Root UNIQUE (RootDomain)
        );
        IF OBJECT_ID(N'[control].[ApplicationDomain]', N'U') IS NULL
        CREATE TABLE [control].[ApplicationDomain] (
            Hostname nvarchar(253) NOT NULL CONSTRAINT PK_control_ApplicationDomain PRIMARY KEY,
            ApplicationCode nvarchar(32) NOT NULL,
            DomainType nvarchar(32) NOT NULL,
            VerificationState nvarchar(32) NOT NULL,
            CONSTRAINT FK_control_ApplicationDomain_Application FOREIGN KEY (ApplicationCode) REFERENCES [control].[Application] (Code)
        );
        IF OBJECT_ID(N'[control].[Setting]', N'U') IS NULL
        CREATE TABLE [control].[Setting] (
            StoreId nvarchar(40) NOT NULL CONSTRAINT PK_control_Setting PRIMARY KEY,
            DefaultMode nvarchar(40) NOT NULL
        );
        IF OBJECT_ID(N'[control].[Tenant]', N'U') IS NULL
        CREATE TABLE [control].[Tenant] (
            StoreId nvarchar(40) NOT NULL,
            Id nvarchar(64) NOT NULL,
            OrganizationName nvarchar(200) NOT NULL,
            AdminEmail nvarchar(200) NOT NULL,
            Status nvarchar(32) NOT NULL,
            RegisteredAtUtc datetimeoffset NULL,
            MobileNumber nvarchar(20) NULL,
            CONSTRAINT PK_control_Tenant PRIMARY KEY (StoreId, Id)
        );
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_control_Tenant_Email' AND object_id = OBJECT_ID(N'[control].[Tenant]'))
            CREATE UNIQUE INDEX UQ_control_Tenant_Email ON [control].[Tenant] (StoreId, AdminEmail);
        IF OBJECT_ID(N'[control].[TenantApplication]', N'U') IS NULL
        CREATE TABLE [control].[TenantApplication] (
            StoreId nvarchar(40) NOT NULL,
            TenantId nvarchar(64) NOT NULL,
            ApplicationCode nvarchar(32) NOT NULL,
            Status nvarchar(32) NOT NULL,
            CONSTRAINT PK_control_TenantApplication PRIMARY KEY (StoreId, TenantId, ApplicationCode),
            CONSTRAINT FK_control_TenantApplication_Tenant FOREIGN KEY (StoreId, TenantId) REFERENCES [control].[Tenant] (StoreId, Id)
        );
        IF OBJECT_ID(N'[control].[Checkout]', N'U') IS NULL
        CREATE TABLE [control].[Checkout] (
            StoreId nvarchar(40) NOT NULL,
            Id nvarchar(64) NOT NULL,
            TenantId nvarchar(64) NOT NULL,
            ApplicationCode nvarchar(32) NOT NULL,
            PlanId nvarchar(64) NOT NULL,
            Paid bit NOT NULL,
            PaymentId nvarchar(64) NULL,
            PaidAmount decimal(18, 2) NULL,
            InstanceId nvarchar(64) NULL,
            FirmId nvarchar(64) NULL,
            PaymentState nvarchar(32) NOT NULL,
            InvoiceNumber nvarchar(64) NULL,
            QuotedPrice decimal(18, 2) NULL,
            PriceRevision int NOT NULL,
            CONSTRAINT PK_control_Checkout PRIMARY KEY (StoreId, Id),
            CONSTRAINT FK_control_Checkout_Tenant FOREIGN KEY (StoreId, TenantId) REFERENCES [control].[Tenant] (StoreId, Id)
        );
        IF OBJECT_ID(N'[control].[CheckoutPlugin]', N'U') IS NULL
        CREATE TABLE [control].[CheckoutPlugin] (
            StoreId nvarchar(40) NOT NULL,
            CheckoutId nvarchar(64) NOT NULL,
            Kind nvarchar(32) NOT NULL,
            Position int NOT NULL,
            PluginId nvarchar(64) NOT NULL,
            CONSTRAINT PK_control_CheckoutPlugin PRIMARY KEY (StoreId, CheckoutId, Kind, PluginId),
            CONSTRAINT FK_control_CheckoutPlugin_Checkout FOREIGN KEY (StoreId, CheckoutId) REFERENCES [control].[Checkout] (StoreId, Id)
        );
        IF OBJECT_ID(N'[control].[Instance]', N'U') IS NULL
        CREATE TABLE [control].[Instance] (
            StoreId nvarchar(40) NOT NULL,
            Id nvarchar(64) NOT NULL,
            TenantId nvarchar(64) NOT NULL,
            FirmId nvarchar(64) NOT NULL,
            ApplicationCode nvarchar(32) NOT NULL,
            PlanId nvarchar(64) NOT NULL,
            NumericLevel int NOT NULL,
            CheckoutId nvarchar(64) NOT NULL,
            Status nvarchar(32) NOT NULL,
            DatabaseName nvarchar(128) NULL,
            ProvisioningState nvarchar(32) NOT NULL,
            ProvisioningError nvarchar(500) NULL,
            ProvisioningOwner nvarchar(64) NULL,
            ProvisioningStartedAtUtc datetimeoffset NULL,
            PlanRevision int NOT NULL,
            ProvisioningMode nvarchar(40) NOT NULL,
            DatabaseAvailability nvarchar(32) NOT NULL,
            InstanceCode nvarchar(64) NOT NULL,
            ConnectionProfileId nvarchar(64) NULL,
            CONSTRAINT PK_control_Instance PRIMARY KEY (StoreId, Id),
            CONSTRAINT FK_control_Instance_TenantApplication FOREIGN KEY (StoreId, TenantId, ApplicationCode) REFERENCES [control].[TenantApplication] (StoreId, TenantId, ApplicationCode)
        );
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_control_Instance_Database' AND object_id = OBJECT_ID(N'[control].[Instance]'))
            CREATE UNIQUE INDEX UQ_control_Instance_Database ON [control].[Instance] (StoreId, DatabaseName) WHERE DatabaseName IS NOT NULL;
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UQ_control_Instance_Code' AND object_id = OBJECT_ID(N'[control].[Instance]'))
            CREATE UNIQUE INDEX UQ_control_Instance_Code ON [control].[Instance] (StoreId, ApplicationCode, InstanceCode) WHERE InstanceCode <> N'';
        IF OBJECT_ID(N'[control].[InstancePlugin]', N'U') IS NULL
        CREATE TABLE [control].[InstancePlugin] (
            StoreId nvarchar(40) NOT NULL,
            InstanceId nvarchar(64) NOT NULL,
            Position int NOT NULL,
            PluginId nvarchar(64) NOT NULL,
            CONSTRAINT PK_control_InstancePlugin PRIMARY KEY (StoreId, InstanceId, PluginId),
            CONSTRAINT FK_control_InstancePlugin_Instance FOREIGN KEY (StoreId, InstanceId) REFERENCES [control].[Instance] (StoreId, Id)
        );
        IF OBJECT_ID(N'[control].[InstanceDomain]', N'U') IS NULL
        CREATE TABLE [control].[InstanceDomain] (
            StoreId nvarchar(40) NOT NULL,
            Hostname nvarchar(253) NOT NULL,
            InstanceId nvarchar(64) NOT NULL,
            ApplicationCode nvarchar(32) NOT NULL,
            DomainType nvarchar(32) NOT NULL,
            VerificationState nvarchar(32) NOT NULL,
            VerificationToken nvarchar(80) NULL,
            CONSTRAINT PK_control_InstanceDomain PRIMARY KEY (StoreId, Hostname),
            CONSTRAINT FK_control_InstanceDomain_Instance FOREIGN KEY (StoreId, InstanceId) REFERENCES [control].[Instance] (StoreId, Id)
        );
        IF OBJECT_ID(N'[control].[PaymentMethod]', N'U') IS NULL
        CREATE TABLE [control].[PaymentMethod] (
            StoreId nvarchar(40) NOT NULL,
            Id nvarchar(64) NOT NULL,
            Name nvarchar(200) NOT NULL,
            Instructions nvarchar(2000) NOT NULL,
            RequiresReference bit NOT NULL,
            Enabled bit NOT NULL,
            CONSTRAINT PK_control_PaymentMethod PRIMARY KEY (StoreId, Id)
        );
        IF OBJECT_ID(N'[control].[Invoice]', N'U') IS NULL
        CREATE TABLE [control].[Invoice] (
            StoreId nvarchar(40) NOT NULL,
            Number nvarchar(64) NOT NULL,
            CheckoutId nvarchar(64) NOT NULL,
            TenantId nvarchar(64) NOT NULL,
            AmountDue decimal(18, 2) NOT NULL,
            CurrencyCode nvarchar(8) NOT NULL,
            Status nvarchar(32) NOT NULL,
            SettledPaymentId nvarchar(64) NULL,
            SettledAmount decimal(18, 2) NULL,
            CONSTRAINT PK_control_Invoice PRIMARY KEY (StoreId, Number),
            CONSTRAINT FK_control_Invoice_Tenant FOREIGN KEY (StoreId, TenantId) REFERENCES [control].[Tenant] (StoreId, Id)
        );
        IF OBJECT_ID(N'[control].[InvoiceLine]', N'U') IS NULL
        CREATE TABLE [control].[InvoiceLine] (
            StoreId nvarchar(40) NOT NULL,
            InvoiceNumber nvarchar(64) NOT NULL,
            [LineNo] int NOT NULL,
            Kind nvarchar(32) NOT NULL,
            PluginId nvarchar(64) NULL,
            Description nvarchar(400) NOT NULL,
            Amount decimal(18, 2) NOT NULL,
            CONSTRAINT PK_control_InvoiceLine PRIMARY KEY (StoreId, InvoiceNumber, [LineNo]),
            CONSTRAINT FK_control_InvoiceLine_Invoice FOREIGN KEY (StoreId, InvoiceNumber) REFERENCES [control].[Invoice] (StoreId, Number)
        );
        IF OBJECT_ID(N'[control].[Payment]', N'U') IS NULL
        CREATE TABLE [control].[Payment] (
            StoreId nvarchar(40) NOT NULL,
            Id nvarchar(64) NOT NULL,
            CheckoutId nvarchar(64) NOT NULL,
            TenantId nvarchar(64) NOT NULL,
            InvoiceNumber nvarchar(64) NOT NULL,
            MethodId nvarchar(64) NOT NULL,
            Reference nvarchar(200) NULL,
            PaymentDate nvarchar(32) NOT NULL,
            SubmittedAmount decimal(18, 2) NOT NULL,
            ExpectedAmount decimal(18, 2) NOT NULL,
            Notes nvarchar(2000) NULL,
            ProofId nvarchar(64) NULL,
            ProofExtension nvarchar(8) NULL,
            ProofContentType nvarchar(80) NULL,
            State nvarchar(32) NOT NULL,
            CustomerMessage nvarchar(500) NULL,
            ProvisioningError nvarchar(500) NULL,
            SubmittedAtUtc datetimeoffset NOT NULL,
            CONSTRAINT PK_control_Payment PRIMARY KEY (StoreId, Id),
            CONSTRAINT FK_control_Payment_Tenant FOREIGN KEY (StoreId, TenantId) REFERENCES [control].[Tenant] (StoreId, Id)
        );
        IF OBJECT_ID(N'[control].[PaymentSubmission]', N'U') IS NULL
        CREATE TABLE [control].[PaymentSubmission] (
            StoreId nvarchar(40) NOT NULL,
            PaymentId nvarchar(64) NOT NULL,
            Sequence int NOT NULL,
            MethodId nvarchar(64) NOT NULL,
            Reference nvarchar(200) NULL,
            PaymentDate nvarchar(32) NOT NULL,
            Amount decimal(18, 2) NOT NULL,
            Notes nvarchar(2000) NULL,
            ProofId nvarchar(64) NULL,
            ProofExtension nvarchar(8) NULL,
            SubmittedAtUtc datetimeoffset NOT NULL,
            CONSTRAINT PK_control_PaymentSubmission PRIMARY KEY (StoreId, PaymentId, Sequence),
            CONSTRAINT FK_control_PaymentSubmission_Payment FOREIGN KEY (StoreId, PaymentId) REFERENCES [control].[Payment] (StoreId, Id)
        );
        IF OBJECT_ID(N'[control].[PaymentAudit]', N'U') IS NULL
        CREATE TABLE [control].[PaymentAudit] (
            StoreId nvarchar(40) NOT NULL,
            Id nvarchar(64) NOT NULL,
            PaymentId nvarchar(64) NOT NULL,
            ActorId nvarchar(200) NOT NULL,
            ActorRole nvarchar(64) NOT NULL,
            PreviousState nvarchar(32) NOT NULL,
            NewState nvarchar(32) NOT NULL,
            Action nvarchar(64) NOT NULL,
            Reason nvarchar(2000) NOT NULL,
            AtUtc datetimeoffset NOT NULL,
            CONSTRAINT PK_control_PaymentAudit PRIMARY KEY (StoreId, Id)
        );
        IF OBJECT_ID(N'[control].[PlanRevision]', N'U') IS NULL
        CREATE TABLE [control].[PlanRevision] (
            StoreId nvarchar(40) NOT NULL,
            PlanId nvarchar(64) NOT NULL,
            Revision int NOT NULL,
            DisplayName nvarchar(200) NOT NULL,
            Description nvarchar(2000) NOT NULL,
            Price decimal(18, 2) NOT NULL,
            BillingPeriod nvarchar(32) NOT NULL,
            Status nvarchar(32) NOT NULL,
            ActorId nvarchar(64) NOT NULL,
            AtUtc datetimeoffset NOT NULL,
            CONSTRAINT PK_control_PlanRevision PRIMARY KEY (StoreId, PlanId, Revision)
        );
        IF OBJECT_ID(N'[control].[PlanBenefit]', N'U') IS NULL
        CREATE TABLE [control].[PlanBenefit] (
            StoreId nvarchar(40) NOT NULL,
            PlanId nvarchar(64) NOT NULL,
            Revision int NOT NULL,
            Position int NOT NULL,
            Benefit nvarchar(400) NOT NULL,
            CONSTRAINT PK_control_PlanBenefit PRIMARY KEY (StoreId, PlanId, Revision, Position),
            CONSTRAINT FK_control_PlanBenefit_Revision FOREIGN KEY (StoreId, PlanId, Revision) REFERENCES [control].[PlanRevision] (StoreId, PlanId, Revision)
        );
        IF OBJECT_ID(N'[control].[PlanFeature]', N'U') IS NULL
        CREATE TABLE [control].[PlanFeature] (
            StoreId nvarchar(40) NOT NULL,
            PlanId nvarchar(64) NOT NULL,
            Revision int NOT NULL,
            FeatureId nvarchar(80) NOT NULL,
            MinimumLevel int NULL,
            Enabled bit NOT NULL,
            CONSTRAINT PK_control_PlanFeature PRIMARY KEY (StoreId, PlanId, Revision, FeatureId),
            CONSTRAINT FK_control_PlanFeature_Revision FOREIGN KEY (StoreId, PlanId, Revision) REFERENCES [control].[PlanRevision] (StoreId, PlanId, Revision)
        );
        IF OBJECT_ID(N'[control].[CustomPlan]', N'U') IS NULL
        CREATE TABLE [control].[CustomPlan] (
            StoreId nvarchar(40) NOT NULL,
            Id nvarchar(64) NOT NULL,
            ApplicationCode nvarchar(32) NOT NULL,
            DisplayName nvarchar(200) NOT NULL,
            Description nvarchar(2000) NOT NULL,
            NumericLevel int NOT NULL,
            Price decimal(18, 2) NOT NULL,
            ActorId nvarchar(64) NOT NULL,
            AtUtc datetimeoffset NOT NULL,
            CONSTRAINT PK_control_CustomPlan PRIMARY KEY (StoreId, Id)
        );
        IF OBJECT_ID(N'[control].[CustomPlanBenefit]', N'U') IS NULL
        CREATE TABLE [control].[CustomPlanBenefit] (
            StoreId nvarchar(40) NOT NULL,
            PlanId nvarchar(64) NOT NULL,
            Position int NOT NULL,
            Benefit nvarchar(400) NOT NULL,
            CONSTRAINT PK_control_CustomPlanBenefit PRIMARY KEY (StoreId, PlanId, Position),
            CONSTRAINT FK_control_CustomPlanBenefit_Plan FOREIGN KEY (StoreId, PlanId) REFERENCES [control].[CustomPlan] (StoreId, Id)
        );
        IF OBJECT_ID(N'[control].[ManagementAudit]', N'U') IS NULL
        CREATE TABLE [control].[ManagementAudit] (
            Id bigint IDENTITY(1, 1) NOT NULL CONSTRAINT PK_control_ManagementAudit PRIMARY KEY,
            StoreId nvarchar(40) NOT NULL,
            ActorId nvarchar(64) NOT NULL,
            Action nvarchar(64) NOT NULL,
            Resource nvarchar(200) NOT NULL,
            Detail nvarchar(2000) NOT NULL,
            AtUtc datetimeoffset NOT NULL
        );
        IF OBJECT_ID(N'[control].[ConnectionProfile]', N'U') IS NULL
        CREATE TABLE [control].[ConnectionProfile] (
            StoreId nvarchar(40) NOT NULL,
            Id nvarchar(64) NOT NULL,
            Name nvarchar(200) NOT NULL,
            SecretReference nvarchar(200) NOT NULL,
            Purpose nvarchar(64) NOT NULL,
            CONSTRAINT PK_control_ConnectionProfile PRIMARY KEY (StoreId, Id)
        );
        """;
}
