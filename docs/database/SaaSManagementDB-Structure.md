# SaaSManagementDB physical structure

Read-only inventory of the development database. No schema or data was changed. Credentials are not recorded.

## 1. Database overview

`SaaSManagementDB` is the development control-plane and platform-catalogue database. It holds two user schemas:

- `control` is created and rewritten by `ControlPlaneDatabase` in `EAOS.Host`. It stores tenants, checkouts, instances, domains, invoices, payments, plan revisions, connection-profile references, and management audit. A full store save deletes that store and inserts it again in one transaction.
- `saas` is created by EF Core migrations on `SaaSManagementDbContext`. It stores app configuration and the admin theme catalogue.

There is no `dbo` user table. There is no `Plugins` table. There is no `identity` schema and no `smp_identity` schema in this database. Tenant business tables and tenant identity tables, when they exist, are in other databases.

The configured development foundation directory `src/server/EAOS.Host/data/platform-foundation` maps to store `cp3cc21848e0873ec9c979`. That store is one of 176 stores in this database. The other stores are other foundation directories, including test runs, that persisted into the same catalog.

## 2. Inspected environment

| Item | Value |
|---|---|
| Catalog read | 2026-12-10T00:43:01Z |
| Follow-up reads | Same read-only session on 2026-12-10. No writes. |
| Server name | SUJAN\SQLEXPRESS2019 |
| Instance | SQLEXPRESS2019 |
| Product | SQL Server 15.0.2000.5 RTM, Express Edition (64-bit) |
| Database | SaaSManagementDB, database_id 35 |
| Collation | SQL_Latin1_General_CP1_CI_AS |
| Recovery | SIMPLE |
| Status | ONLINE, MULTI_USER |
| Auto close | ON for this database and for every other user database on the instance |
| Auto shrink | OFF |
| Size | 80.0 MB |
| Connection source | `EAOS.SaaSManagement.Host/appsettings.Development.json`, because `ConnectionStrings__SaaSManagementDB` was unset for process, user, and machine |
| Authentication | Integrated security. No SQL password is configured in that file. |
| Encryption | Encrypt true, TrustServerCertificate true |
| Connect timeout in the string | Omitted. The driver default applied by `SqlConnectionStringBuilder` is 15 seconds. |
| Pooling in the string | Omitted. The driver default is pooling on, max pool size 100, min pool size 0. |
| Server triggers | None |
| Extended properties | None |

`nvarchar` lengths below are character lengths. `sys.columns.max_length` stores bytes, so an `nvarchar(32)` column is reported by the catalog as 64 and is written here as `nvarchar(32)`.

## 3. Migration history and schema ownership

| MigrationId | ProductVersion | Owner |
|---|---|---|
| 20261122054806_InitialAppConfiguration | 10.0.15 | EF Core migration. Creates `saas.AppConfiguration`, `saas.AppConfigurationHistory`, and `TR_AppConfigurationHistory_AppendOnly`. |
| 20261205031520_AdminThemeCatalogue | 10.0.15 | EF Core migration. Creates the four theme tables and the two theme triggers. |
| 20261208193000_ControlPlane | 10.0.15 | Marker inserted by `ControlPlaneDatabase.EnsureSchema` when the history table exists and the id is absent. There is no EF migration class with this id. The `control` tables are created by the embedded `SchemaSql` script with `IF OBJECT_ID ... IS NULL`, so a later change to that script does not alter a column that already exists. |

`EAOS.SaaSManagement.Host` opens this database through `SaaSManagementDbContext` when its connection string is non-empty. `EAOS.Host` opens the same database through `SaaSManagementConnection.Resolve()` for the control plane, and opens other databases for tenant applications. Neither host was migrated by this audit.

## 4. Table of contents

- [control.Application](#control-application) (5 rows)
- [control.ApplicationDomain](#control-applicationdomain) (5 rows)
- [control.Checkout](#control-checkout) (252 rows)
- [control.CheckoutPlugin](#control-checkoutplugin) (158 rows)
- [control.ConnectionProfile](#control-connectionprofile) (0 rows)
- [control.CustomPlan](#control-customplan) (7 rows)
- [control.CustomPlanBenefit](#control-customplanbenefit) (7 rows)
- [control.Instance](#control-instance) (232 rows)
- [control.InstanceDomain](#control-instancedomain) (227 rows)
- [control.InstancePlugin](#control-instanceplugin) (1072 rows)
- [control.Invoice](#control-invoice) (249 rows)
- [control.InvoiceLine](#control-invoiceline) (1906 rows)
- [control.ManagementAudit](#control-managementaudit) (25 rows)
- [control.Payment](#control-payment) (229 rows)
- [control.PaymentAudit](#control-paymentaudit) (743 rows)
- [control.PaymentMethod](#control-paymentmethod) (628 rows)
- [control.PaymentSubmission](#control-paymentsubmission) (243 rows)
- [control.PlanBenefit](#control-planbenefit) (14 rows)
- [control.PlanFeature](#control-planfeature) (0 rows)
- [control.PlanRevision](#control-planrevision) (14 rows)
- [control.Setting](#control-setting) (176 rows)
- [control.Tenant](#control-tenant) (226 rows)
- [control.TenantApplication](#control-tenantapplication) (230 rows)
- [saas.__SaaSManagementMigrations](#saas-saasmanagementmigrations) (3 rows)
- [saas.AppConfiguration](#saas-appconfiguration) (5 rows)
- [saas.AppConfigurationHistory](#saas-appconfigurationhistory) (15 rows)
- [saas.ThemeAssignment](#saas-themeassignment) (1 row)
- [saas.ThemeAudit](#saas-themeaudit) (20 rows)
- [saas.ThemeDefinition](#saas-themedefinition) (4 rows)
- [saas.ThemeVersion](#saas-themeversion) (5 rows)

## 5. Tables

### control.Application

Product catalogue of application codes and root hostnames. EnsureSchema inserts from ProductDomains and does not update an existing row. ResolveHost does not read this table. Row count at inspection: 5.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| Code | nvarchar(32) | NO | (none) | PK (Code) | Stable application code and primary key. EnsureSchema inserts a row from ProductDomains when the code is absent. Host resolution does not read this table. |
| Name | nvarchar(200) | NO | (none) |  | Display name copied from ProductDomains when the row is first inserted. |
| Summary | nvarchar(400) | NO | (none) |  | Short application summary copied from ProductDomains when the row is first inserted. |
| Status | nvarchar(32) | NO | (none) |  | Seeded status. The insert uses active for commerce, academy, and studio, and registered for resort and crm. Existing rows are not updated. |
| RootDomain | nvarchar(253) | NO | (none) | UNIQUE UQ_control_Application_Root | Product root hostname copied from ProductDomains. The live values are *.localhost. The column is not read by ResolveHost. |

### control.ApplicationDomain

One root hostname per product. Insert-only from ProductDomains. No instance id, no token, no timestamps, and no custom-domain flag. ResolveHost does not read this table. Row count at inspection: 5.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| Hostname | nvarchar(253) | NO | (none) | PK (Hostname) | Product root hostname and primary key. There is no separate normalized-hostname column. The value is the ProductDomains root, already lower-case. |
| ApplicationCode | nvarchar(32) | NO | (none) | FK FK_control_ApplicationDomain_Application (ApplicationCode) -> control.Application (Code) | Application that owns this root hostname. Foreign key to control.Application.Code. |
| DomainType | nvarchar(32) | NO | (none) |  | Seeded as root. The table has no custom-domain or activation column. |
| VerificationState | nvarchar(32) | NO | (none) |  | Seeded as verified. The table has no verification token and no timestamp columns. |

### control.Checkout

One onboarding quote per store. Plugin selections are child rows in control.CheckoutPlugin. The save path deletes and reinserts the store. Row count at inspection: 252.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,Id); FK FK_control_Checkout_Tenant (StoreId, TenantId) -> control.Tenant (StoreId, Id) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| Id | nvarchar(64) | NO | (none) | PK (StoreId,Id) | Checkout id. Onboarding quotes and payments are stored against this id. |
| TenantId | nvarchar(64) | NO | (none) | FK FK_control_Checkout_Tenant (StoreId, TenantId) -> control.Tenant (StoreId, Id) | Tenant id inside the store. It matches control.Tenant.Id for the same StoreId. |
| ApplicationCode | nvarchar(32) | NO | (none) |  | Application code. Seeded product codes include commerce, academy, studio, resort, and crm. |
| PlanId | nvarchar(64) | NO | (none) |  | Plan selected for the quote. The plan catalogue itself is PlatformCatalogue, not this table. |
| Paid | bit | NO | (none) |  | True after the checkout is marked paid. Payment verification sets this with the rest of the checkout row on the next full store save. |
| PaymentId | nvarchar(64) | YES | (none) |  | Payment id linked when a payment is recorded. Nullable until then. |
| PaidAmount | decimal(18,2) | YES | (none) |  | Amount recorded as paid. Nullable. decimal(18,2). Not encrypted. |
| InstanceId | nvarchar(64) | YES | (none) |  | Instance created from this checkout, when provisioning has assigned one. No foreign key to control.Instance. |
| FirmId | nvarchar(64) | YES | (none) |  | Firm id copied onto the checkout and later onto the instance. No Firm table exists in this database. |
| PaymentState | nvarchar(32) | NO | (none) |  | Payment workflow state stored as text, for example PendingPayment. The allowed set is not enforced by a check constraint. |
| InvoiceNumber | nvarchar(64) | YES | (none) |  | Invoice number for the quote. Nullable. No foreign key to control.Invoice. |
| QuotedPrice | decimal(18,2) | YES | (none) |  | Quoted total stored on the checkout. Nullable. decimal(18,2). |
| PriceRevision | int | NO | (none) |  | Plan price revision number captured when the quote was built. |

### control.CheckoutPlugin

Ordered plugin ids for a checkout. Kind is selected or approved. This is not a plugin catalogue. Row count at inspection: 158.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,CheckoutId,Kind,PluginId); FK FK_control_CheckoutPlugin_Checkout (StoreId, CheckoutId) -> control.Checkout (StoreId, Id) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| CheckoutId | nvarchar(64) | NO | (none) | PK (StoreId,CheckoutId,Kind,PluginId); FK FK_control_CheckoutPlugin_Checkout (StoreId, CheckoutId) -> control.Checkout (StoreId, Id) | Checkout these plugin ids belong to. |
| Kind | nvarchar(32) | NO | (none) | PK (StoreId,CheckoutId,Kind,PluginId) | Either selected or approved. approved is the dependency id list the checkout accepted. It does not store an approver, time, version, or price. |
| Position | int | NO | (none) |  | Zero-based order of this child row inside its parent. |
| PluginId | nvarchar(64) | NO | (none) | PK (StoreId,CheckoutId,Kind,PluginId) | Plugin id. The id is stored here; the plugin catalogue row is not in this database. |

### control.ConnectionProfile

Named reference to an external secret for tenant runtime. The insert refuses a connection string. Instance.ConnectionProfileId does not have a foreign key, and provisioning does not open SQL Server through this row. Row count at inspection: 0.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,Id) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| Id | nvarchar(64) | NO | (none) | PK (StoreId,Id) | Profile id. RegisterConnectionProfile generates profile- plus eight hex characters. |
| Name | nvarchar(200) | NO | (none) |  | Display name of the profile. |
| SecretReference | nvarchar(200) | NO | (none) |  | Reference to a secret kept outside the row. The insert rejects values that contain =, ;, or Password, so a connection string cannot be stored here. The table had no rows at inspection, so no reference value was read. |
| Purpose | nvarchar(64) | NO | (none) |  | Insert writes the literal tenant-runtime. The column is not a check-constrained enum. |

### control.CustomPlan

Store-specific plan written by management. Benefits are child rows. Row count at inspection: 7.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,Id) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| Id | nvarchar(64) | NO | (none) | PK (StoreId,Id) | Custom plan id for this store. |
| ApplicationCode | nvarchar(32) | NO | (none) |  | Application code. Seeded product codes include commerce, academy, studio, resort, and crm. |
| DisplayName | nvarchar(200) | NO | (none) |  | Custom plan name shown in management. |
| Description | nvarchar(2000) | NO | (none) |  | Custom plan description stored with the revision. |
| NumericLevel | int | NO | (none) |  | Numeric plan level. Customer-facing views are not given this number by the catalogue API. |
| Price | decimal(18,2) | NO | (none) |  | Custom plan price. decimal(18,2). Currency is not a column on this table. |
| ActorId | nvarchar(64) | NO | (none) |  | Actor id supplied by the writer. This column has no foreign key to a user table in this database. |
| AtUtc | datetimeoffset(7) | NO | (none) |  | UTC time the custom plan row was written. |

### control.CustomPlanBenefit

Benefit lines of a custom plan. Row count at inspection: 7.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,PlanId,Position); FK FK_control_CustomPlanBenefit_Plan (StoreId, PlanId) -> control.CustomPlan (StoreId, Id) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| PlanId | nvarchar(64) | NO | (none) | PK (StoreId,PlanId,Position); FK FK_control_CustomPlanBenefit_Plan (StoreId, PlanId) -> control.CustomPlan (StoreId, Id) | Custom plan this benefit line belongs to. |
| Position | int | NO | (none) | PK (StoreId,PlanId,Position) | Zero-based order of this child row inside its parent. |
| Benefit | nvarchar(400) | NO | (none) |  | One benefit line of a custom plan. |

### control.Instance

One application instance and its database assignment. ProvisioningState is a stored flag. It is not evidence that the database exists. Row count at inspection: 232.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,Id); UNIQUE UQ_control_Instance_Database filtered; UNIQUE UQ_control_Instance_Code filtered; FK FK_control_Instance_TenantApplication (StoreId, TenantId, ApplicationCode) -> control.TenantApplication (StoreId, TenantId, ApplicationCode) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| Id | nvarchar(64) | NO | (none) | PK (StoreId,Id) | Application instance id. Provisioning also uses this value as InstanceCode and as the first label of the subdomain. |
| TenantId | nvarchar(64) | NO | (none) | FK FK_control_Instance_TenantApplication (StoreId, TenantId, ApplicationCode) -> control.TenantApplication (StoreId, TenantId, ApplicationCode) | Tenant id inside the store. It matches control.Tenant.Id for the same StoreId. |
| FirmId | nvarchar(64) | NO | (none) |  | Firm id copied from the checkout. No Firm table exists in this database. |
| ApplicationCode | nvarchar(32) | NO | (none) | UNIQUE UQ_control_Instance_Code filtered; FK FK_control_Instance_TenantApplication (StoreId, TenantId, ApplicationCode) -> control.TenantApplication (StoreId, TenantId, ApplicationCode) | Application code. Seeded product codes include commerce, academy, studio, resort, and crm. |
| PlanId | nvarchar(64) | NO | (none) |  | Plan id captured on the instance at provisioning. |
| NumericLevel | int | NO | (none) |  | Numeric plan level copied onto the instance. It is not exposed on the customer launch view. |
| CheckoutId | nvarchar(64) | NO | (none) |  | Checkout that created the instance. No foreign key to control.Checkout. |
| Status | nvarchar(32) | NO | (none) |  | Instance lifecycle text. The provisioning success path sets ready. The failure path sets provisioning. There is no check constraint. |
| DatabaseName | nvarchar(128) | YES | (none) | UNIQUE UQ_control_Instance_Database filtered | Assigned SQL Server database name. Nullable until a name is generated. Existence of this string does not mean the database exists. |
| ProvisioningState | nvarchar(32) | NO | (none) |  | Provisioning state text: Pending, DatabaseCreating, Migrating, Initializing, Completed, Failed, or RecoveryRequired. It is not a live check of sys.databases. |
| ProvisioningError | nvarchar(500) | YES | (none) |  | Last provisioning error, truncated to 500 characters by Sanitize. Cleared when provisioning completes. Nullable. |
| ProvisioningOwner | nvarchar(64) | YES | (none) |  | Lease token while provisioning is in progress. Cleared on completion, failure, and recovery. Nullable. |
| ProvisioningStartedAtUtc | datetimeoffset(7) | YES | (none) |  | UTC time last written by the in-progress path. The final Completed save does not update this column, so it is not a completion timestamp. There is no separate updated-at column. |
| PlanRevision | int | NO | (none) |  | Plan revision number stored on the instance. |
| ProvisioningMode | nvarchar(40) | NO | (none) |  | AutomaticDatabase or PreCreatedDatabase. AutomaticDatabase may create a missing database only before the instance is Completed. PreCreatedDatabase never creates one. |
| DatabaseAvailability | nvarchar(32) | NO | (none) |  | Text availability flag such as NameAssigned, AwaitingCreation, Verifying, Verified, or Unavailable. It is written by provisioning code, not by SQL Server. |
| InstanceCode | nvarchar(64) | NO | (none) | UNIQUE UQ_control_Instance_Code filtered | Instance code used in the hostname. The current provisioner sets it to the instance id. |
| ConnectionProfileId | nvarchar(64) | YES | (none) |  | Optional connection-profile id. TenantSqlDatabase does not read it when opening SQL Server; provisioning uses the configured management connection with the catalog replaced. No foreign key. The profile table was empty at inspection. |

### control.InstanceDomain

Hostname to instance mapping for one store. Subdomains are written at provision time. Custom domains are written by BeginCustomDomain. Row count at inspection: 227.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,Hostname); FK FK_control_InstanceDomain_Instance (StoreId, InstanceId) -> control.Instance (StoreId, Id) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| Hostname | nvarchar(253) | NO | (none) | PK (StoreId,Hostname) | Hostname key for this store. ProductDomains.Normalize is applied before insert. There is no second normalized column, no created-at column, and no activation column. |
| InstanceId | nvarchar(64) | NO | (none) | FK FK_control_InstanceDomain_Instance (StoreId, InstanceId) -> control.Instance (StoreId, Id) | Instance this hostname selects. |
| ApplicationCode | nvarchar(32) | NO | (none) |  | Application code. Seeded product codes include commerce, academy, studio, resort, and crm. |
| DomainType | nvarchar(32) | NO | (none) |  | subdomain for the provisioned host, or custom for a customer domain started by BeginCustomDomain. |
| VerificationState | nvarchar(32) | NO | (none) |  | verified or unverified. ResolveHost requires verified. There is no inactive value in the writer. |
| VerificationToken | nvarchar(80) | YES | (none) |  | Token for a custom domain, shaped eaos-verify- plus a guid. Subdomain rows leave it null. The server compares a caller-supplied string; it does not query DNS. |

### control.InstancePlugin

Ordered plugin ids installed for an instance. Version, mandatory, activation, and price are not stored. Row count at inspection: 1072.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,InstanceId,PluginId); FK FK_control_InstancePlugin_Instance (StoreId, InstanceId) -> control.Instance (StoreId, Id) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| InstanceId | nvarchar(64) | NO | (none) | PK (StoreId,InstanceId,PluginId); FK FK_control_InstancePlugin_Instance (StoreId, InstanceId) -> control.Instance (StoreId, Id) | Instance whose selected plugin ids these rows record. |
| Position | int | NO | (none) |  | Zero-based order of this child row inside its parent. |
| PluginId | nvarchar(64) | NO | (none) | PK (StoreId,InstanceId,PluginId) | Selected plugin id only. Version, mandatory, installation, activation, and price are not columns. Those values are filled at read time from PlatformCatalogue and the in-memory ModuleLifecycle. |

### control.Invoice

Invoice header for a checkout. Lines are child rows. Row count at inspection: 249.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,Number); FK FK_control_Invoice_Tenant (StoreId, TenantId) -> control.Tenant (StoreId, Id) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| Number | nvarchar(64) | NO | (none) | PK (StoreId,Number) | Invoice number, unique inside the store. |
| CheckoutId | nvarchar(64) | NO | (none) |  | Checkout the invoice was quoted for. No foreign key to control.Checkout. |
| TenantId | nvarchar(64) | NO | (none) | FK FK_control_Invoice_Tenant (StoreId, TenantId) -> control.Tenant (StoreId, Id) | Tenant id inside the store. It matches control.Tenant.Id for the same StoreId. |
| AmountDue | decimal(18,2) | NO | (none) |  | Amount due. decimal(18,2). |
| CurrencyCode | nvarchar(8) | NO | (none) |  | Currency code stored with the invoice. Catalogue prices in PlatformCatalogue use USD. |
| Status | nvarchar(32) | NO | (none) |  | Invoice status text, for example open. No check constraint. |
| SettledPaymentId | nvarchar(64) | YES | (none) |  | Payment that settled the invoice, when one has. Nullable. No foreign key to control.Payment. |
| SettledAmount | decimal(18,2) | YES | (none) |  | Settled amount. Nullable. decimal(18,2). |

### control.InvoiceLine

Invoice line snapshot, including plugin charges taken at quote time. Row count at inspection: 1906.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,InvoiceNumber,LineNo); FK FK_control_InvoiceLine_Invoice (StoreId, InvoiceNumber) -> control.Invoice (StoreId, Number) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| InvoiceNumber | nvarchar(64) | NO | (none) | PK (StoreId,InvoiceNumber,LineNo); FK FK_control_InvoiceLine_Invoice (StoreId, InvoiceNumber) -> control.Invoice (StoreId, Number) | Invoice this line belongs to. |
| LineNo | int | NO | (none) | PK (StoreId,InvoiceNumber,LineNo) | Line number within the invoice. |
| Kind | nvarchar(32) | NO | (none) |  | Line kind written by the quote builder, such as a plan line or a plugin line. |
| PluginId | nvarchar(64) | YES | (none) |  | Plugin id for a plugin charge. Nullable for lines that are not a plugin. |
| Description | nvarchar(400) | NO | (none) |  | Line description copied onto the invoice at quote time. |
| Amount | decimal(18,2) | NO | (none) |  | Line amount. decimal(18,2). This is a snapshot, not a live catalogue price. |

### control.ManagementAudit

Append-style management audit. The id is an identity. The store save deletes rows for a store when that store is rewritten, so it is not an immutable ledger across Save. Row count at inspection: 25.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| Id | bigint | NO | (none) | IDENTITY(1,1); PK (Id) | Identity audit id. Seed 1, increment 1. The column is bigint. |
| StoreId | nvarchar(40) | NO | (none) |  | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| ActorId | nvarchar(64) | NO | (none) |  | Actor id supplied by the writer. This column has no foreign key to a user table in this database. |
| Action | nvarchar(64) | NO | (none) |  | Management action name, for example database-recovery-required. |
| Resource | nvarchar(200) | NO | (none) |  | Resource the action names, often an instance id. |
| Detail | nvarchar(2000) | NO | (none) |  | Action detail text written with the audit row. |
| AtUtc | datetimeoffset(7) | NO | (none) |  | UTC time of the management audit row. |

### control.Payment

Payment submitted against an invoice. Proof bytes are files on disk, named by ProofId. Row count at inspection: 229.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,Id); FK FK_control_Payment_Tenant (StoreId, TenantId) -> control.Tenant (StoreId, Id) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| Id | nvarchar(64) | NO | (none) | PK (StoreId,Id) | Payment id. |
| CheckoutId | nvarchar(64) | NO | (none) |  | Checkout being paid. No foreign key to control.Checkout. |
| TenantId | nvarchar(64) | NO | (none) | FK FK_control_Payment_Tenant (StoreId, TenantId) -> control.Tenant (StoreId, Id) | Tenant id inside the store. It matches control.Tenant.Id for the same StoreId. |
| InvoiceNumber | nvarchar(64) | NO | (none) |  | Invoice the payment claims to settle. No foreign key to control.Invoice. |
| MethodId | nvarchar(64) | NO | (none) |  | Payment method id. No foreign key to control.PaymentMethod. |
| Reference | nvarchar(200) | YES | (none) |  | Payer reference. Nullable. Not encrypted. |
| PaymentDate | nvarchar(32) | NO | (none) |  | Payment date as submitted text. The column is nvarchar, not date or datetimeoffset. |
| SubmittedAmount | decimal(18,2) | NO | (none) |  | Amount the payer submitted. decimal(18,2). |
| ExpectedAmount | decimal(18,2) | NO | (none) |  | Amount the invoice expected. decimal(18,2). |
| Notes | nvarchar(2000) | YES | (none) |  | Payer notes. Nullable. Not encrypted. |
| ProofId | nvarchar(64) | YES | (none) |  | Id of a proof file stored on disk under the foundation payment-proofs directory. The file bytes are not in this table. Nullable. |
| ProofExtension | nvarchar(8) | YES | (none) |  | File extension of the proof. Nullable. |
| ProofContentType | nvarchar(80) | YES | (none) |  | Content type of the proof. Nullable. |
| State | nvarchar(32) | NO | (none) |  | Payment review state text. No check constraint. |
| CustomerMessage | nvarchar(500) | YES | (none) |  | Message returned to the customer. Nullable. |
| ProvisioningError | nvarchar(500) | YES | (none) |  | Provisioning error copied onto the payment when provisioning fails after payment. Nullable. Truncated by the same 500-character sanitize path when written from that error. |
| SubmittedAtUtc | datetimeoffset(7) | NO | (none) |  | UTC time the payment was submitted. |

### control.PaymentAudit

Payment state transitions. There is no foreign key to control.Payment. Row count at inspection: 743.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,Id) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| Id | nvarchar(64) | NO | (none) | PK (StoreId,Id) | Audit row id. Not an identity column. |
| PaymentId | nvarchar(64) | NO | (none) |  | Payment this audit entry describes. No foreign key to control.Payment. |
| ActorId | nvarchar(200) | NO | (none) |  | Actor id supplied by the writer. This column has no foreign key to a user table in this database. |
| ActorRole | nvarchar(64) | NO | (none) |  | Role label stored with the audit entry. |
| PreviousState | nvarchar(32) | NO | (none) |  | Payment state before the action. |
| NewState | nvarchar(32) | NO | (none) |  | Payment state after the action. |
| Action | nvarchar(64) | NO | (none) |  | Audit action name. |
| Reason | nvarchar(2000) | NO | (none) |  | Reason text stored with the transition. |
| AtUtc | datetimeoffset(7) | NO | (none) |  | UTC time of the payment audit entry. |

### control.PaymentMethod

Payment methods for one store. Each store receives its own rows, which is why the row count is larger than the number of method kinds. Row count at inspection: 628.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,Id) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| Id | nvarchar(64) | NO | (none) | PK (StoreId,Id) | Payment method id inside the store. Seeded methods are copied per store. |
| Name | nvarchar(200) | NO | (none) |  | Method name shown to the payer. |
| Instructions | nvarchar(2000) | NO | (none) |  | Instructions shown to the payer. |
| RequiresReference | bit | NO | (none) |  | True when the method requires a payer reference. |
| Enabled | bit | NO | (none) |  | True when the method can be selected. |

### control.PaymentSubmission

Each submission attempt for a payment. Row count at inspection: 243.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,PaymentId,Sequence); FK FK_control_PaymentSubmission_Payment (StoreId, PaymentId) -> control.Payment (StoreId, Id) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| PaymentId | nvarchar(64) | NO | (none) | PK (StoreId,PaymentId,Sequence); FK FK_control_PaymentSubmission_Payment (StoreId, PaymentId) -> control.Payment (StoreId, Id) | Payment this submission attempt belongs to. |
| Sequence | int | NO | (none) | PK (StoreId,PaymentId,Sequence) | Sequence of the submission attempt for that payment. |
| MethodId | nvarchar(64) | NO | (none) |  | Method used on this attempt. No foreign key to control.PaymentMethod. |
| Reference | nvarchar(200) | YES | (none) |  | Reference submitted on this attempt. Nullable. Not encrypted. |
| PaymentDate | nvarchar(32) | NO | (none) |  | Payment date text for this attempt. nvarchar, not a date type. |
| Amount | decimal(18,2) | NO | (none) |  | Amount submitted on this attempt. decimal(18,2). |
| Notes | nvarchar(2000) | YES | (none) |  | Notes on this attempt. Nullable. |
| ProofId | nvarchar(64) | YES | (none) |  | Proof file id for this attempt. Bytes are on disk, not in the column. Nullable. |
| ProofExtension | nvarchar(8) | YES | (none) |  | Proof file extension. Nullable. |
| SubmittedAtUtc | datetimeoffset(7) | NO | (none) |  | UTC time of this submission attempt. |

### control.PlanBenefit

Benefit lines of a stored plan revision. The table had rows. Row count at inspection: 14.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,PlanId,Revision,Position); FK FK_control_PlanBenefit_Revision (StoreId, PlanId, Revision) -> control.PlanRevision (StoreId, PlanId, Revision) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| PlanId | nvarchar(64) | NO | (none) | PK (StoreId,PlanId,Revision,Position); FK FK_control_PlanBenefit_Revision (StoreId, PlanId, Revision) -> control.PlanRevision (StoreId, PlanId, Revision) | Plan revision this benefit belongs to. |
| Revision | int | NO | (none) | PK (StoreId,PlanId,Revision,Position); FK FK_control_PlanBenefit_Revision (StoreId, PlanId, Revision) -> control.PlanRevision (StoreId, PlanId, Revision) | Revision number of the plan. |
| Position | int | NO | (none) | PK (StoreId,PlanId,Revision,Position) | Zero-based order of this child row inside its parent. |
| Benefit | nvarchar(400) | NO | (none) |  | One benefit line of a stored plan revision. |

### control.PlanFeature

Feature flags of a stored plan revision. The table existed and had no rows. Row count at inspection: 0.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,PlanId,Revision,FeatureId); FK FK_control_PlanFeature_Revision (StoreId, PlanId, Revision) -> control.PlanRevision (StoreId, PlanId, Revision) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| PlanId | nvarchar(64) | NO | (none) | PK (StoreId,PlanId,Revision,FeatureId); FK FK_control_PlanFeature_Revision (StoreId, PlanId, Revision) -> control.PlanRevision (StoreId, PlanId, Revision) | Plan revision this feature row belongs to. |
| Revision | int | NO | (none) | PK (StoreId,PlanId,Revision,FeatureId); FK FK_control_PlanFeature_Revision (StoreId, PlanId, Revision) -> control.PlanRevision (StoreId, PlanId, Revision) | Revision number of the plan. |
| FeatureId | nvarchar(80) | NO | (none) | PK (StoreId,PlanId,Revision,FeatureId) | Feature id from the plan feature list. The feature catalogue is PlatformCatalogue.Features, not this table. |
| MinimumLevel | int | YES | (none) |  | Optional numeric level at which the feature applies. Nullable. |
| Enabled | bit | NO | (none) |  | True when the stored revision enables the feature. |

### control.PlanRevision

Stored plan price and text revisions. The compiled catalogue in PlatformCatalogue is separate. Row count at inspection: 14.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,PlanId,Revision) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| PlanId | nvarchar(64) | NO | (none) | PK (StoreId,PlanId,Revision) | Plan id this revision records. Combined with Revision it is the primary key. |
| Revision | int | NO | (none) | PK (StoreId,PlanId,Revision) | Revision number. Combined with PlanId it is the primary key. |
| DisplayName | nvarchar(200) | NO | (none) |  | Plan name stored on this revision. |
| Description | nvarchar(2000) | NO | (none) |  | Plan description stored on this revision. |
| Price | decimal(18,2) | NO | (none) |  | Plan price stored on this revision. decimal(18,2). |
| BillingPeriod | nvarchar(32) | NO | (none) |  | Billing period text stored on this revision. |
| Status | nvarchar(32) | NO | (none) |  | Revision status text. No check constraint. |
| ActorId | nvarchar(64) | NO | (none) |  | Actor id supplied by the writer. This column has no foreign key to a user table in this database. |
| AtUtc | datetimeoffset(7) | NO | (none) |  | UTC time the revision row was written. |

### control.Setting

One default provisioning mode per store. The row count equals the number of control-plane stores. Row count at inspection: 176.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| DefaultMode | nvarchar(40) | NO | (none) |  | Default provisioning mode for the store. FoundationState uses AutomaticDatabase when no other mode is stored. One row per store. |

### control.Tenant

Registered organization. The only contact column is AdminEmail. There is no mobile column. Row count at inspection: 226.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,Id); UNIQUE UQ_control_Tenant_Email | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| Id | nvarchar(64) | NO | (none) | PK (StoreId,Id) | Tenant id. RegisterTenant generates it. There is no mobile, phone, or contact column on this table. |
| OrganizationName | nvarchar(200) | NO | (none) |  | Organization name from registration. Trimmed, length 2 to 200 in RegisterTenant. Not encrypted. |
| AdminEmail | nvarchar(200) | NO | (none) | UNIQUE UQ_control_Tenant_Email | Admin email from registration. It is the only contact column. Unique per store. Compared case-insensitively in RegisterTenant and stored as trimmed text. Not encrypted and not a separate normalized column. |
| Status | nvarchar(32) | NO | (none) |  | Tenant status text. New rows are registered. The provisioning success path sets the tenant active. Management can change status. No check constraint. |
| RegisteredAtUtc | datetimeoffset(7) | YES | (none) |  | UTC registration time. Nullable. Five host-store rows had no value at inspection. RegisterTenant sets it for a new tenant. |

### control.TenantApplication

Application membership of a tenant. An instance foreign key points here, so a tenant must have this row before an instance. Row count at inspection: 230.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| StoreId | nvarchar(40) | NO | (none) | PK (StoreId,TenantId,ApplicationCode); FK FK_control_TenantApplication_Tenant (StoreId, TenantId) -> control.Tenant (StoreId, Id) | Control-plane partition. ControlPlaneDatabase.StoreIdFor hashes the foundation directory to cp plus 20 hex characters. It is not a tenant id. |
| TenantId | nvarchar(64) | NO | (none) | PK (StoreId,TenantId,ApplicationCode); FK FK_control_TenantApplication_Tenant (StoreId, TenantId) -> control.Tenant (StoreId, Id) | Tenant id inside the store. It matches control.Tenant.Id for the same StoreId. |
| ApplicationCode | nvarchar(32) | NO | (none) | PK (StoreId,TenantId,ApplicationCode) | Application the tenant has joined. One row per store, tenant, and application. |
| Status | nvarchar(32) | NO | (none) |  | Tenant-application status text. No check constraint. |

### saas.__SaaSManagementMigrations

EF Core history for the saas schema, plus one control-plane marker inserted by EnsureSchema. Row count at inspection: 3.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| MigrationId | nvarchar(150) | NO | (none) | PK (MigrationId) | EF Core migrations-history id for the saas schema. Control-plane history id 20261208193000_ControlPlane is inserted by EnsureSchema; it is not an EF migration class. |
| ProductVersion | nvarchar(32) | NO | (none) |  | EF Core product version recorded by the migration, 10.0.15 for every current row. It is not the SQL Server version. |

### saas.AppConfiguration

Platform app-configuration catalogue in schema saas. Owned by SaaSManagementDbContext. Values and secret references were not printed. Row count at inspection: 5.

Check constraints:

- `CK_AppConfiguration_PlatformOwner`: `([OwnerType]=N'Platform')`
- `CK_AppConfiguration_Scope`: `([ScopeType]=N'Application' AND [ScopeIdKey]=N'' AND [ScopeId] IS NULL OR ([ScopeType]=N'Plugin' OR [ScopeType]=N'Feature' OR [ScopeType]=N'Module') AND [ScopeIdKey]<>N'' AND [ScopeId]=[ScopeIdKey])`
- `CK_AppConfiguration_SecretShape`: `([ValueType]=N'SecretReference' AND [ConfigurationValue] IS NULL AND [SecretReference] IS NOT NULL OR [ValueType]<>N'SecretReference' AND [SecretReference] IS NULL AND [ConfigurationValue] IS NOT NULL)`
- `CK_AppConfiguration_Taxonomy`: `(([ScopeType]=N'Plugin' OR [ScopeType]=N'Feature' OR [ScopeType]=N'Module' OR [ScopeType]=N'Application') AND ([ValueType]=N'SecretReference' OR [ValueType]=N'Json' OR [ValueType]=N'DateTime' OR [ValueType]=N'Decimal' OR [ValueType]=N'Integer' OR [ValueType]=N'Boolean' OR [ValueType]=N'String') AND ([Status]=N'Deprecated' OR [Status]=N'Active') AND [SchemaVersion]>=(1))`

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| Id | uniqueidentifier | NO | (none) | PK (Id) | Configuration row id. uniqueidentifier, generated by the application, not an identity column. |
| OwnerType | nvarchar(16) | NO | (none) | UNIQUE UX_AppConfiguration_Identity; CHECK CK_AppConfiguration_PlatformOwner | Owner kind. The check constraint allows only Platform. |
| OwnerId | nvarchar(64) COLLATE Latin1_General_100_BIN2 | NO | (none) | UNIQUE UX_AppConfiguration_Identity | Owner id. Binary collation Latin1_General_100_BIN2, so comparison is case-sensitive. |
| ScopeType | nvarchar(16) | NO | (none) | UNIQUE UX_AppConfiguration_Identity; CHECK CK_AppConfiguration_Scope; CHECK CK_AppConfiguration_Taxonomy | Scope kind. The check constraint allows Application, Plugin, Feature, and Module. |
| ScopeId | nvarchar(64) COLLATE Latin1_General_100_BIN2 | YES | (none) | CHECK CK_AppConfiguration_Scope | Scope id for plugin, feature, or module scope. Null for application scope. Binary collation. |
| ScopeIdKey | nvarchar(64) COLLATE Latin1_General_100_BIN2 | NO | (none) | UNIQUE UX_AppConfiguration_Identity; CHECK CK_AppConfiguration_Scope | Scope key used in the unique index. Empty when scope is Application; otherwise equal to ScopeId. Binary collation. |
| EnvironmentKey | nvarchar(64) COLLATE Latin1_General_100_BIN2 | NO | (none) | UNIQUE UX_AppConfiguration_Identity | Environment dimension of the configuration identity. Empty means not environment-specific. Binary collation. |
| ConfigurationKey | nvarchar(200) COLLATE Latin1_General_100_BIN2 | NO | (none) | UNIQUE UX_AppConfiguration_Identity | Configuration key. Binary collation. Together with owner, scope, and environment it is unique. |
| ValueType | nvarchar(32) | NO | (none) | CHECK CK_AppConfiguration_SecretShape; CHECK CK_AppConfiguration_Taxonomy | Value kind. The check constraint allows String, Boolean, Integer, Decimal, DateTime, Json, and SecretReference. |
| ConfigurationValue | nvarchar(max) | YES | (none) | CHECK CK_AppConfiguration_SecretShape | Configuration value for a non-secret. Must be null when ValueType is SecretReference. nvarchar(max). This audit did not print stored values. |
| SecretReference | nvarchar(128) COLLATE Latin1_General_100_BIN2 | YES | (none) | CHECK CK_AppConfiguration_SecretShape | Reference to a secret held outside the row. Required when ValueType is SecretReference and otherwise null. Binary collation. This audit did not print stored references. No inspected row had one. |
| SchemaVersion | int | NO | (none) | CHECK CK_AppConfiguration_Taxonomy | Schema version of the value. The check constraint requires 1 or greater. |
| Status | nvarchar(16) | NO | (none) | CHECK CK_AppConfiguration_Taxonomy | Active or Deprecated, enforced by the taxonomy check. |
| RowVersion | timestamp | NO | (none) |  | SQL Server rowversion token. The type name in the catalog is timestamp. EF maps it as a concurrency token. It is not a clock time. |
| CreatedAtUtc | datetimeoffset(7) | NO | (none) |  | UTC time the configuration row was created. |
| CreatedBy | nvarchar(64) | NO | (none) |  | Actor id that created the row. No user-table foreign key. |
| UpdatedAtUtc | datetimeoffset(7) | NO | (none) |  | UTC time the configuration row was last updated. |
| UpdatedBy | nvarchar(64) | NO | (none) |  | Actor id that last updated the row. No user-table foreign key. |
| Label | nvarchar(200) | NO | (none) |  | Display label for the configuration entry. |
| Description | nvarchar(1000) | YES | (none) |  | Optional description. Nullable. |
| Category | nvarchar(100) | YES | (none) |  | Optional category. Nullable. |

### saas.AppConfigurationHistory

Append-only history of app-configuration changes. Trigger TR_AppConfigurationHistory_AppendOnly rejects UPDATE and DELETE. Row count at inspection: 15.

TR_AppConfigurationHistory_AppendOnly is enabled. It is an AFTER UPDATE, DELETE trigger and throws 50001, AppConfiguration history is append-only.

Check constraints:

- `CK_AppConfigurationHistory_Operation`: `([Operation]=N'Deprecated' OR [Operation]=N'Updated' OR [Operation]=N'Created')`

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| Id | uniqueidentifier | NO | (none) | PK (Id) | History row id. uniqueidentifier, not an identity column. |
| ConfigurationId | uniqueidentifier | NO | (none) | FK FK_AppConfigurationHistory_AppConfiguration (ConfigurationId) -> saas.AppConfiguration (Id) | Configuration row this history entry refers to. |
| Operation | nvarchar(16) | NO | (none) | CHECK CK_AppConfigurationHistory_Operation | Created, Updated, or Deprecated. Enforced by CK_AppConfigurationHistory_Operation. |
| PreviousValue | nvarchar(max) | YES | (none) |  | Previous non-secret value. Nullable. nvarchar(max). Not printed by this audit. |
| NewValue | nvarchar(max) | YES | (none) |  | New non-secret value. Nullable. nvarchar(max). Not printed by this audit. |
| PreviousSecretReferenceConfigured | bit | NO | (none) |  | True when the previous row had a secret reference. The reference text itself is not copied here. |
| NewSecretReferenceConfigured | bit | NO | (none) |  | True when the new row has a secret reference. The reference text itself is not copied here. |
| PreviousSchemaVersion | int | YES | (none) |  | Previous schema version. Nullable on create. |
| NewSchemaVersion | int | NO | (none) |  | Schema version after the operation. |
| PreviousValueType | nvarchar(32) | YES | (none) |  | Previous value type. Nullable on create. |
| NewValueType | nvarchar(32) | NO | (none) |  | Value type after the operation. |
| PreviousStatus | nvarchar(16) | YES | (none) |  | Previous status. Nullable on create. |
| NewStatus | nvarchar(16) | NO | (none) |  | Status after the operation. |
| PreviousRowVersion | varbinary(8) | YES | (none) |  | Previous rowversion token. Nullable. varbinary(8). |
| NewRowVersion | varbinary(8) | NO | (none) |  | Rowversion token after the operation. varbinary(8). |
| ActorId | nvarchar(64) | NO | (none) |  | Actor id supplied by the writer. This column has no foreign key to a user table in this database. |
| OccurredAtUtc | datetimeoffset(7) | NO | (none) |  | UTC time of the history entry. |
| CorrelationId | nvarchar(64) | NO | (none) |  | Correlation id supplied with the change. |
| TraceId | nvarchar(64) | NO | (none) |  | Trace id supplied with the change. |

### saas.ThemeAssignment

The one active theme selection per owner. Row count at inspection: 1.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| OwnerId | nvarchar(64) COLLATE Latin1_General_100_BIN2 | NO | (none) | PK (OwnerId) | Owner whose active admin theme this row selects. Primary key. Binary collation. |
| ThemeDefinitionId | uniqueidentifier | NO | (none) | FK FK_ThemeAssignment_ThemeDefinition_ThemeDefinitionId (ThemeDefinitionId) -> saas.ThemeDefinition (Id) | Selected theme definition. |
| ThemeVersionId | uniqueidentifier | NO | (none) | FK FK_ThemeAssignment_ThemeVersion_ThemeVersionId (ThemeVersionId) -> saas.ThemeVersion (Id) | Selected theme version. |
| RowVersion | timestamp | NO | (none) |  | SQL Server rowversion concurrency token. Catalog type name timestamp. |
| UpdatedAtUtc | datetimeoffset(7) | NO | (none) |  | UTC time the assignment was last written. |
| UpdatedBy | nvarchar(64) | NO | (none) |  | Actor id that last wrote the assignment. |

### saas.ThemeAudit

Append-only theme audit. Trigger TR_ThemeAudit_AppendOnly rejects UPDATE and DELETE. Row count at inspection: 20.

TR_ThemeAudit_AppendOnly is enabled. It is an AFTER UPDATE, DELETE trigger and throws 50002, Theme audit is append-only.

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| Id | bigint | NO | (none) | IDENTITY(1,1); PK (Id) | Identity audit id. Seed 1, increment 1. |
| OccurredAtUtc | datetimeoffset(7) | NO | (none) |  | UTC time of the theme audit entry. |
| ActorId | nvarchar(64) | NO | (none) |  | Actor id supplied by the writer. This column has no foreign key to a user table in this database. |
| OwnerId | nvarchar(64) COLLATE Latin1_General_100_BIN2 | NO | (none) |  | Theme owner id. Binary collation. The check on the definition table requires owner type EAOS. |
| Action | nvarchar(64) | NO | (none) |  | Theme action name. |
| ThemeKey | nvarchar(80) | NO | (none) |  | Theme key the action names. |
| VersionNumber | int | YES | (none) |  | Theme version number when the action has one. Nullable. |
| Detail | nvarchar(280) | NO | (none) |  | Audit detail text. The trigger TR_ThemeAudit_AppendOnly rejects update and delete. |

### saas.ThemeDefinition

Admin and CMS theme definitions. Check constraints restrict owner, lifecycle, and applicability. Row count at inspection: 4.

Check constraints:

- `CK_ThemeDefinition_Applicability`: `([Applicability]=N'cms' OR [Applicability]=N'admin')`
- `CK_ThemeDefinition_Lifecycle`: `([Lifecycle]=N'Archived' OR [Lifecycle]=N'Published' OR [Lifecycle]=N'Draft')`
- `CK_ThemeDefinition_Owner`: `([OwnerType]=N'EAOS' AND [PublishingScope]=N'Global')`

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| Id | uniqueidentifier | NO | (none) | PK (Id) | Theme definition id. uniqueidentifier, not an identity column. |
| ThemeKey | nvarchar(80) COLLATE Latin1_General_100_BIN2 | NO | (none) | UNIQUE IX_ThemeDefinition_OwnerId_ThemeKey | Stable theme key. Unique with OwnerId. Binary collation. |
| Name | nvarchar(80) | NO | (none) |  | Theme display name. |
| Description | nvarchar(280) | NO | (none) |  | Theme description. |
| OwnerType | nvarchar(16) | NO | (none) | CHECK CK_ThemeDefinition_Owner | Owner type. CK_ThemeDefinition_Owner allows only EAOS, and only together with PublishingScope Global. |
| OwnerId | nvarchar(64) COLLATE Latin1_General_100_BIN2 | NO | (none) | UNIQUE IX_ThemeDefinition_OwnerId_ThemeKey | Owner id. Binary collation. |
| PublishingScope | nvarchar(16) | NO | (none) | CHECK CK_ThemeDefinition_Owner | Publishing scope. The owner check allows only Global. |
| Applicability | nvarchar(16) | NO | (none) | CHECK CK_ThemeDefinition_Applicability | admin or cms, enforced by CK_ThemeDefinition_Applicability. Inspected rows are admin. |
| Lifecycle | nvarchar(16) | NO | (none) | CHECK CK_ThemeDefinition_Lifecycle | Draft, Published, or Archived, enforced by CK_ThemeDefinition_Lifecycle. |
| CurrentDraftVersionId | uniqueidentifier | YES | (none) |  | Current draft version id. Nullable. No foreign key in the catalog. |
| PublishedVersionId | uniqueidentifier | YES | (none) |  | Published version id. Nullable. No foreign key in the catalog. |
| RowVersion | timestamp | NO | (none) |  | SQL Server rowversion concurrency token. Catalog type name timestamp. |
| CreatedAtUtc | datetimeoffset(7) | NO | (none) |  | UTC time the theme definition was created. |
| CreatedBy | nvarchar(64) | NO | (none) |  | Actor id that created the definition. |
| UpdatedAtUtc | datetimeoffset(7) | NO | (none) |  | UTC time the theme definition was last updated. |
| UpdatedBy | nvarchar(64) | NO | (none) |  | Actor id that last updated the definition. |

### saas.ThemeVersion

Immutable published theme payloads. Trigger TR_ThemeVersion_ImmutablePublished blocks edits and deletes of published or archived versions. Row count at inspection: 5.

TR_ThemeVersion_ImmutablePublished is enabled. It is an AFTER UPDATE, DELETE trigger and throws 50003 when a published or archived payload, version number, theme, or status is changed, or when such a row is deleted.

Check constraints:

- `CK_ThemeVersion_Schema`: `([SchemaVersion]=(1) AND [ProfileVersion]=(1) AND [VersionNumber]>=(1))`
- `CK_ThemeVersion_Status`: `([Status]=N'Archived' OR [Status]=N'Published' OR [Status]=N'Validated' OR [Status]=N'Draft')`

| Field Name | SQL Server Field Type | Nullable | Default | Key / Constraint | Field Description |
|---|---|---|---|---|---|
| Id | uniqueidentifier | NO | (none) | PK (Id) | Theme version id. uniqueidentifier, not an identity column. |
| ThemeDefinitionId | uniqueidentifier | NO | (none) | UNIQUE IX_ThemeVersion_ThemeDefinitionId_VersionNumber; FK FK_ThemeVersion_ThemeDefinition_ThemeDefinitionId (ThemeDefinitionId) -> saas.ThemeDefinition (Id) | Theme definition this version belongs to. |
| VersionNumber | int | NO | (none) | UNIQUE IX_ThemeVersion_ThemeDefinitionId_VersionNumber; CHECK CK_ThemeVersion_Schema | Version number within the theme. Unique with the definition id. The schema check requires 1 or greater. |
| SchemaVersion | int | NO | (none) | CHECK CK_ThemeVersion_Schema | Payload schema version. The check constraint requires 1. |
| ProfileVersion | int | NO | (none) | CHECK CK_ThemeVersion_Schema | Profile version. The check constraint requires 1. |
| Payload | nvarchar(max) | NO | (none) |  | Theme document. nvarchar(max). TR_ThemeVersion_ImmutablePublished blocks changes to a published or archived payload. This audit did not print payloads. |
| Status | nvarchar(16) | NO | (none) | CHECK CK_ThemeVersion_Status | Draft, Validated, Published, or Archived, enforced by CK_ThemeVersion_Status. |
| ValidationSummary | nvarchar(max) | YES | (none) |  | Validation summary text. Nullable. nvarchar(max). |
| ValidationPayloadHash | nvarchar(64) | YES | (none) |  | Hash stored with the validation result. Nullable. The hash input was not recomputed by this audit. |
| RowVersion | timestamp | NO | (none) |  | SQL Server rowversion concurrency token. Catalog type name timestamp. |
| CreatedAtUtc | datetimeoffset(7) | NO | (none) |  | UTC time the version row was created. |
| CreatedBy | nvarchar(64) | NO | (none) |  | Actor id that created the version. |
| PublishedAtUtc | datetimeoffset(7) | YES | (none) |  | UTC publish time. Nullable until published. |
| PublishedBy | nvarchar(64) | YES | (none) |  | Actor id that published the version. Nullable. |

## 7. Relationships

Every foreign key uses `NO ACTION` on delete and update. Columns that look like references but have no foreign key are listed after the diagram.

```mermaid
erDiagram
  Application ||--o{ ApplicationDomain : ApplicationCode
  Tenant ||--o{ TenantApplication : Tenant
  Tenant ||--o{ Checkout : Tenant
  Tenant ||--o{ Invoice : Tenant
  Tenant ||--o{ Payment : Tenant
  TenantApplication ||--o{ Instance : TenantApplication
  Checkout ||--o{ CheckoutPlugin : Checkout
  Instance ||--o{ InstancePlugin : Instance
  Instance ||--o{ InstanceDomain : Instance
  Invoice ||--o{ InvoiceLine : Invoice
  Payment ||--o{ PaymentSubmission : Payment
  PlanRevision ||--o{ PlanBenefit : Revision
  PlanRevision ||--o{ PlanFeature : Revision
  CustomPlan ||--o{ CustomPlanBenefit : Plan
  AppConfiguration ||--o{ AppConfigurationHistory : ConfigurationId
  ThemeDefinition ||--o{ ThemeVersion : ThemeDefinitionId
  ThemeDefinition ||--o{ ThemeAssignment : ThemeDefinitionId
  ThemeVersion ||--o{ ThemeAssignment : ThemeVersionId
```

| From | To | Constraint | On delete |
|---|---|---|---|
| control.ApplicationDomain (ApplicationCode) | control.Application (Code) | FK_control_ApplicationDomain_Application | NO_ACTION |
| control.Checkout (StoreId, TenantId) | control.Tenant (StoreId, Id) | FK_control_Checkout_Tenant | NO_ACTION |
| control.CheckoutPlugin (StoreId, CheckoutId) | control.Checkout (StoreId, Id) | FK_control_CheckoutPlugin_Checkout | NO_ACTION |
| control.CustomPlanBenefit (StoreId, PlanId) | control.CustomPlan (StoreId, Id) | FK_control_CustomPlanBenefit_Plan | NO_ACTION |
| control.Instance (StoreId, TenantId, ApplicationCode) | control.TenantApplication (StoreId, TenantId, ApplicationCode) | FK_control_Instance_TenantApplication | NO_ACTION |
| control.InstanceDomain (StoreId, InstanceId) | control.Instance (StoreId, Id) | FK_control_InstanceDomain_Instance | NO_ACTION |
| control.InstancePlugin (StoreId, InstanceId) | control.Instance (StoreId, Id) | FK_control_InstancePlugin_Instance | NO_ACTION |
| control.Invoice (StoreId, TenantId) | control.Tenant (StoreId, Id) | FK_control_Invoice_Tenant | NO_ACTION |
| control.InvoiceLine (StoreId, InvoiceNumber) | control.Invoice (StoreId, Number) | FK_control_InvoiceLine_Invoice | NO_ACTION |
| control.Payment (StoreId, TenantId) | control.Tenant (StoreId, Id) | FK_control_Payment_Tenant | NO_ACTION |
| control.PaymentSubmission (StoreId, PaymentId) | control.Payment (StoreId, Id) | FK_control_PaymentSubmission_Payment | NO_ACTION |
| control.PlanBenefit (StoreId, PlanId, Revision) | control.PlanRevision (StoreId, PlanId, Revision) | FK_control_PlanBenefit_Revision | NO_ACTION |
| control.PlanFeature (StoreId, PlanId, Revision) | control.PlanRevision (StoreId, PlanId, Revision) | FK_control_PlanFeature_Revision | NO_ACTION |
| control.TenantApplication (StoreId, TenantId) | control.Tenant (StoreId, Id) | FK_control_TenantApplication_Tenant | NO_ACTION |
| saas.AppConfigurationHistory (ConfigurationId) | saas.AppConfiguration (Id) | FK_AppConfigurationHistory_AppConfiguration | NO_ACTION |
| saas.ThemeAssignment (ThemeDefinitionId) | saas.ThemeDefinition (Id) | FK_ThemeAssignment_ThemeDefinition_ThemeDefinitionId | NO_ACTION |
| saas.ThemeAssignment (ThemeVersionId) | saas.ThemeVersion (Id) | FK_ThemeAssignment_ThemeVersion_ThemeVersionId | NO_ACTION |
| saas.ThemeVersion (ThemeDefinitionId) | saas.ThemeDefinition (Id) | FK_ThemeVersion_ThemeDefinition_ThemeDefinitionId | NO_ACTION |

Referenced in code and not enforced by a foreign key:

- `control.Checkout.InstanceId`, `InvoiceNumber`, and `PaymentId`.
- `control.Instance.CheckoutId` and `ConnectionProfileId`.
- `control.Invoice.CheckoutId` and `SettledPaymentId`.
- `control.Payment.CheckoutId`, `InvoiceNumber`, and `MethodId`.
- `control.PaymentAudit.PaymentId`.
- `control.PaymentSubmission.MethodId`.
- `control.InstancePlugin.PluginId` and `control.CheckoutPlugin.PluginId`. There is no plugin table to reference.
- `saas.ThemeDefinition.CurrentDraftVersionId` and `PublishedVersionId`.

## 8. Indexes and unique constraints

Fill factor is 0 on every index, which means the server default. No included columns were present.

| Schema | Table | Index | Type | Unique | Primary key | Filter | Keys |
|---|---|---|---|---|---|---|---|
| control | Application | PK_control_Application | CLUSTERED | True | True |  | Code |
| control | Application | UQ_control_Application_Root | NONCLUSTERED | True | False |  | RootDomain |
| control | ApplicationDomain | PK_control_ApplicationDomain | CLUSTERED | True | True |  | Hostname |
| control | Checkout | PK_control_Checkout | CLUSTERED | True | True |  | StoreId,Id |
| control | CheckoutPlugin | PK_control_CheckoutPlugin | CLUSTERED | True | True |  | StoreId,CheckoutId,Kind,PluginId |
| control | ConnectionProfile | PK_control_ConnectionProfile | CLUSTERED | True | True |  | StoreId,Id |
| control | CustomPlan | PK_control_CustomPlan | CLUSTERED | True | True |  | StoreId,Id |
| control | CustomPlanBenefit | PK_control_CustomPlanBenefit | CLUSTERED | True | True |  | StoreId,PlanId,Position |
| control | Instance | PK_control_Instance | CLUSTERED | True | True |  | StoreId,Id |
| control | Instance | UQ_control_Instance_Database | NONCLUSTERED | True | False | ([DatabaseName] IS NOT NULL) | StoreId,DatabaseName |
| control | Instance | UQ_control_Instance_Code | NONCLUSTERED | True | False | ([InstanceCode]<>N'') | StoreId,ApplicationCode,InstanceCode |
| control | InstanceDomain | PK_control_InstanceDomain | CLUSTERED | True | True |  | StoreId,Hostname |
| control | InstancePlugin | PK_control_InstancePlugin | CLUSTERED | True | True |  | StoreId,InstanceId,PluginId |
| control | Invoice | PK_control_Invoice | CLUSTERED | True | True |  | StoreId,Number |
| control | InvoiceLine | PK_control_InvoiceLine | CLUSTERED | True | True |  | StoreId,InvoiceNumber,LineNo |
| control | ManagementAudit | PK_control_ManagementAudit | CLUSTERED | True | True |  | Id |
| control | Payment | PK_control_Payment | CLUSTERED | True | True |  | StoreId,Id |
| control | PaymentAudit | PK_control_PaymentAudit | CLUSTERED | True | True |  | StoreId,Id |
| control | PaymentMethod | PK_control_PaymentMethod | CLUSTERED | True | True |  | StoreId,Id |
| control | PaymentSubmission | PK_control_PaymentSubmission | CLUSTERED | True | True |  | StoreId,PaymentId,Sequence |
| control | PlanBenefit | PK_control_PlanBenefit | CLUSTERED | True | True |  | StoreId,PlanId,Revision,Position |
| control | PlanFeature | PK_control_PlanFeature | CLUSTERED | True | True |  | StoreId,PlanId,Revision,FeatureId |
| control | PlanRevision | PK_control_PlanRevision | CLUSTERED | True | True |  | StoreId,PlanId,Revision |
| control | Setting | PK_control_Setting | CLUSTERED | True | True |  | StoreId |
| control | Tenant | PK_control_Tenant | CLUSTERED | True | True |  | StoreId,Id |
| control | Tenant | UQ_control_Tenant_Email | NONCLUSTERED | True | False |  | StoreId,AdminEmail |
| control | TenantApplication | PK_control_TenantApplication | CLUSTERED | True | True |  | StoreId,TenantId,ApplicationCode |
| saas | __SaaSManagementMigrations | PK___SaaSManagementMigrations | CLUSTERED | True | True |  | MigrationId |
| saas | AppConfiguration | PK_AppConfiguration | CLUSTERED | True | True |  | Id |
| saas | AppConfiguration | IX_AppConfiguration_OwnerLookup | NONCLUSTERED | False | False |  | OwnerId,Status,ScopeType |
| saas | AppConfiguration | UX_AppConfiguration_Identity | NONCLUSTERED | True | False |  | OwnerType,OwnerId,ScopeType,ScopeIdKey,EnvironmentKey,ConfigurationKey |
| saas | AppConfigurationHistory | PK_AppConfigurationHistory | CLUSTERED | True | True |  | Id |
| saas | AppConfigurationHistory | IX_AppConfigurationHistory_Configuration | NONCLUSTERED | False | False |  | ConfigurationId,OccurredAtUtc |
| saas | ThemeAssignment | PK_ThemeAssignment | CLUSTERED | True | True |  | OwnerId |
| saas | ThemeAssignment | IX_ThemeAssignment_ThemeDefinitionId | NONCLUSTERED | False | False |  | ThemeDefinitionId |
| saas | ThemeAssignment | IX_ThemeAssignment_ThemeVersionId | NONCLUSTERED | False | False |  | ThemeVersionId |
| saas | ThemeAudit | PK_ThemeAudit | CLUSTERED | True | True |  | Id |
| saas | ThemeAudit | IX_ThemeAudit_OwnerId_ThemeKey_OccurredAtUtc | NONCLUSTERED | False | False |  | OwnerId,ThemeKey,OccurredAtUtc |
| saas | ThemeDefinition | PK_ThemeDefinition | CLUSTERED | True | True |  | Id |
| saas | ThemeDefinition | IX_ThemeDefinition_OwnerId_ThemeKey | NONCLUSTERED | True | False |  | OwnerId,ThemeKey |
| saas | ThemeVersion | PK_ThemeVersion | CLUSTERED | True | True |  | Id |
| saas | ThemeVersion | IX_ThemeVersion_ThemeDefinitionId_VersionNumber | NONCLUSTERED | True | False |  | ThemeDefinitionId,VersionNumber |

`UQ_control_Application_Root` is a unique constraint. `UQ_control_Tenant_Email` and the two filtered instance indexes are unique indexes, not constraint objects. The filtered database index allows many null `DatabaseName` values and forbids two rows in the same store from sharing a non-null database name. It does not look at `sys.databases`. The filtered code index ignores an empty `InstanceCode`.

## 9. Migration ownership

Schema `saas` is owned by EF Core migrations `20261122054806_InitialAppConfiguration` and `20261205031520_AdminThemeCatalogue`, applied through `SaaSManagementDbContext`. The history table is `saas.__SaaSManagementMigrations`.

Schema `control` is owned by `ControlPlaneDatabase.EnsureSchema`. It creates missing tables and indexes and does not alter columns that already exist. The history row `20261208193000_ControlPlane` is a marker written by that method. It is not an EF migration class. Details and the three history rows are in section 3.

## 10. Persistence mapping

| Table | Model | Store | Service | API / UI |
|---|---|---|---|---|
| control.Tenant | `StoredTenant` | `OnboardingStore` to `ControlPlaneDatabase` | `OnboardingService.RegisterTenant` | `POST /api/v1/platform/onboarding/tenants`. SMP tenant list reads `ManagementTenantSummary`, which exposes id, name, email, and status. |
| control.TenantApplication | Tenant application list inside `FoundationState` | same store | onboarding application selection | Not a separate public DTO. Required before an instance row. |
| control.Checkout and CheckoutPlugin | `StoredCheckout` | same store | quote and payment | Onboarding quote and pay endpoints. |
| control.Instance | `StoredInstance` | same store | `Provision`, `Launch`, `PrepareDatabase` | Management instance list. Customer launch hides the database name. |
| control.InstancePlugin | `StoredInstance.PluginIds` | same store | provision and plugin activation | Management instance plugin view computes state from the static catalogue plus in-memory lifecycle. |
| control.InstanceDomain | `StoredInstanceDomain` | same store | provision, `BeginCustomDomain`, `ConfirmCustomDomain` | `GET /api/v1/platform/onboarding/host` through `ResolveHost`. |
| control.Application and ApplicationDomain | Not loaded into `FoundationState` | `EnsureSchema` only | product seed | Not used by host resolution. |
| control.Invoice, InvoiceLine, Payment, PaymentSubmission, PaymentAudit, PaymentMethod | matching `Stored*` types | same store | payment verification | Onboarding pay and management payment review. |
| control.PlanRevision, PlanBenefit, PlanFeature, CustomPlan, CustomPlanBenefit | matching `Stored*` types | same store | plan management | SMP plan lists. `PlanFeature` had no rows. |
| control.Setting | `FoundationState.DefaultProvisioningMode` | same store | store load and save | Not a separate screen. |
| control.ConnectionProfile | not part of `FoundationState` | `RegisterConnectionProfile` direct insert | management profile registration | The table was empty. One instance still stores a profile id. |
| control.ManagementAudit | `StoredManagementAudit` | same store, deleted and reinserted with the store | management actions | Management audit is not a separate immutable log across save. |
| saas.AppConfiguration and history | `AppConfigurationEntry`, `AppConfigurationHistoryEntry` | `SaaSManagementDbContext` | SaaS Management app-configuration API | Not the control plane. |
| saas.ThemeDefinition, ThemeVersion, ThemeAssignment, ThemeAudit | theme row types in `EAOS.SaaSManagement.Themes` | `EfThemeCatalogueStore` | theme catalogue API | Admin theme selection. |

## 11. JSON and file-backed data

| Data | Where it actually is |
|---|---|
| Global plugin catalogue | Static `PlatformCatalogue` in source. `ModuleRegistry` and `ModuleLifecycle` are process memory built from that class. |
| Authoring plugin catalogue | JSON files `{PlatformAuthoring directory}/plugins/{pluginId}.json`, created at runtime. None are committed. Onboarding does not read them. |
| Authoring drafts | `{content root}/data/platform-authoring/{applicationId}.json`. |
| Plugin entities | `{authoring directory}/plugin-entities/{pluginId}.json`. |
| Users, roles, memberships, and `mobileNormalized` | `{foundation directory}/access-control.json`. The host file has one user and the mobile property is empty. |
| Control plane when SQL resolution throws before open | `{foundation directory}/control-plane.json`. The host SQL path is in use, so that file is not the authority. |
| Payment proof bytes | `{foundation directory}/payment-proofs/{proofId}.{extension}`. |
| Tenant business tables and `platform.MigrationHistory` | The instance database named by `control.Instance.DatabaseName`, when that database exists. |
| Tenant identity `identity.AspNetUsers` | Intended in the instance database by `EnsureTenantIdentity`. Absent from the nine EAOS databases that could be opened, and absent from `SaaSManagementDB`. |
| SMP identity `smp_identity` | Intended in `SaaSManagementDB` only when `EnsureSmpIdentity` is called. That schema is not in the database. |

## 12. Missing expected tables

| Expected by an operator or a later design | What exists instead |
|---|---|
| `Plugins` catalogue table | Does not exist. Catalogue data is `PlatformCatalogue`. Selection data is `control.InstancePlugin` and `control.CheckoutPlugin`. |
| Tenant mobile column | Does not exist. Registration does not collect a mobile number. A user mobile, when granted, is `mobileNormalized` in `access-control.json`. Identity phone is `identity.AspNetUsers.PhoneNumber` in an instance database, and that table is not present in the databases opened for this audit. |
| `smp_identity` | Schema absent. SMP passwords are not in this database. |
| Production roots `druchi-commerce.com` and `druchi-academic.com` | Not in `control.Application.RootDomain` or `control.ApplicationDomain`. Those rows are `commerce.localhost` and `academy.localhost`. The names occur in governance documents only. |
| Normalized hostname, domain activation time, certificate, DNS target | No such columns. |
| Instance completion timestamp | No such column. `ProvisioningStartedAtUtc` is the last in-progress stamp. |

## 13. Known inconsistencies

- 211 instances are `Completed` and `DatabaseAvailability` is `Verified`. 208 of those database names are not in `sys.databases`. The flag and the server catalog disagree. See the audit report for the row list.
- 16 instances are already `RecoveryRequired`, and all 16 assigned databases are also missing. Reconciliation has run for some rows and not for the 208.
- The development store `cp3cc21848e0873ec9c979` contains Live North academy as `Completed` with database `EAOS_academy_tenant11306bd2_academy313d334c` missing, while Live North commerce is `Completed` and its database is online.
- DruChi Demo in that same store is instance status `ready`, provisioning `Pending`, and has no database name. The only writer of status `ready` found in source also sets `Completed`. How this row reached `ready` with `Pending` was not established from the current source path.
- Instance `commerce-5a0b84a1` stores `ConnectionProfileId` `profile-f425f3c2`, and `control.ConnectionProfile` has no rows.
- Six `EAOSLN...` databases exist, are online, and have platform schema. No `control.Instance` row names them. The prefix `EAOSLN` does not appear in the source tree.
- `EnsureSchema` does not alter existing columns. The live types match the current script, but a future script edit would not change this database.
- Store save rewrites a store by delete and insert. A control-plane row is durable only until the next save of that store. It is not a row-level update log.

Counts and the timeout analysis are in `docs/governance/reports/EAOS-DB-AUDIT-001-REPORT.md`.

