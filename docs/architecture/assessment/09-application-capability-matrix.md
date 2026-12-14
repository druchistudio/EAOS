# 09 — Application Capability Matrix

Statuses describe the working tree. “Workflow” means a user can create a business document and the server persists a consequence. “Foundation” means menus or record kinds exist and the domain rules are incomplete. Tests listed were not executed.

## EAOS Host

| Capability | Expected baseline | Actual | Status | Evidence |
|---|---|---|---|---|
| HTTP host | ASP.NET Core | Minimal APIs in `Program.cs` | COMPLETED | Routes mapped lines 185–213 |
| Tenant application config API | Configuration engine | Returns 501 | NOT_IMPLEMENTED | `TenantConfigurationDisabled` |
| Health | Diagnostics | `GET /health` | COMPLETED | `Program.cs` |
| Logging | Diagnostics | No `ILogger` in the host | NOT_IMPLEMENTED | Search of host |
| Background jobs | Platform services | None | NOT_IMPLEMENTED | No hosted service under `src` |

## SMP (SaaS Management Platform)

There is no project named EAOS.ControlPanel. SMP is split.

| Capability | Actual | Status | Evidence |
|---|---|---|---|
| Control-plane database | Schema `control` created by `ControlPlaneDatabase` | IMPLEMENTED_PENDING_REVIEW | SQL strings. Live catalog not queried. |
| SMP identity | Schema `smp_identity`, separate login | IMPLEMENTED_PENDING_REVIEW | `IdentityEndpoints` `/smp/login` |
| Management API | `MapPlatformManagement` requires SMP admin bearer | IMPLEMENTED_PENDING_REVIEW | `ManagementEndpoints` |
| Payment console | Header actor, not SMP bearer | ARCHITECTURAL_VIOLATION | `PaymentEndpoints.cs` 40–46 |
| App configuration | EF `saas.AppConfiguration` on `EAOS.SaaSManagement.Host` | IMPLEMENTED_PENDING_REVIEW | Migrations and service |
| Theme catalogue | EF theme tables, Studio theme builder | IMPLEMENTED_PENDING_REVIEW | `AdminThemeCatalogue` migration, Studio theme tests in source |
| SMP UI | Studio `SmpSignIn`, `ManagementConsole` | PARTIALLY_IMPLEMENTED | No standalone SMP frontend package |
| Management lists | Hardcoded columns plus shared list engine | PARTIALLY_IMPLEMENTED | `ManagementListCatalogue` |

## DruChi Studio

Studio is an authoring and operations application. Catalogue flag `CustomerOnboarding = false`. It is not a customer product instance.

| Capability | Status | Evidence |
|---|---|---|
| Plugin and entity authoring | PARTIALLY_IMPLEMENTED | `PlatformAuthoringService`, `EntityAuthoring.tsx`. Writes contract JSON. Does not become the runtime catalogue by itself. |
| Catalogue model edit | PARTIALLY_IMPLEMENTED | `CatalogueModelStore`. Can add simple fields. Refuses `select` and `lookup`. |
| Theme builder | IMPLEMENTED_PENDING_REVIEW | `ThemeBuilder.tsx` and many Studio tests in source |
| App configuration screen | IMPLEMENTED_PENDING_REVIEW | Talks to the SaaS host, not to the 501 tenant route |
| Payment verification screen | PARTIALLY_IMPLEMENTED | UI exists. API trusts headers. |
| Management console | PARTIALLY_IMPLEMENTED | `ManagementConsole.tsx` |
| Login | IMPLEMENTED_PENDING_REVIEW | `SmpSignIn.tsx` uses `LoginKit` |
| Admin shell | PARTIALLY_IMPLEMENTED | Custom layout, 900px breakpoint, not the shared application shell |

## DruChi Commerce

Application code `commerce`. Customer onboarding enabled in the seed. Domain `commerce.localhost` and the mapped dev port.

| Capability | Status | What the source does |
|---|---|---|
| Product catalogue | IMPLEMENTED_PENDING_REVIEW | `CatalogueStore` tables and `CommerceEndpoints` for categories, brands, units, attributes, products, barcodes, variants, archive. Runtime load/save calls those services. |
| Inventory | IMPLEMENTED_PENDING_REVIEW | Locations, lots, movements, valuation. Kinds include opening, receipt, issue, adjustment, transfer, return, reconciliation. |
| Purchase | PARTIALLY_IMPLEMENTED | Menus for suppliers, orders, goods receipts, invoices, returns. Storage is generic `Record`. Orders and invoices do not receive stock. Goods receipt and purchase return post stock when stock fields are supplied. |
| Sales | PARTIALLY_IMPLEMENTED | Quotations, orders, and credit notes are foundations. Invoices and returns can post stock. Discount amount can be stored. Bulk and advanced discount commands throw. Profit analysis returns an empty list. No customer master. |
| Accounts | PARTIALLY_IMPLEMENTED | Optional plugin. Foundation ledgers, groups, vouchers, receipts, payments, periods. Balances are not posted. |
| POS | NOT_IMPLEMENTED | Shell text. No route or session type. |
| Business profile | PLACEHOLDER | `application.profile` JSON configuration key. No profile entity or screen in runtime metadata. |
| GST settings | NOT_IMPLEMENTED | Product fields `hsn` and `taxClass` exist. Quote tax is zero. No settings workflow. |
| Promotions | PLACEHOLDER | Discount amount on an invoice. Commands reject as incomplete. |
| Loyalty | NOT_IMPLEMENTED | No type under `src`. |
| Online ordering | PLACEHOLDER | Catalogue plugin and record kind `web-order`. No menu contribution and no ordering service. |
| Route sales | NOT_IMPLEMENTED | No type under `src`. |
| Stock reconciliation | PARTIALLY_IMPLEMENTED | Permission `inventory.reconcile` and stock kind `reconciliation` adjust on-hand to a counted quantity. No cycle-count document. |
| Dashboard | PARTIALLY_IMPLEMENTED | Commerce counters only. |
| Reports | PARTIALLY_IMPLEMENTED | Read-only inventory lists. |

Working business workflows, as source paths that persist domain rows:

- Maintain catalogue masters and products.
- Post inventory movements and valuation rows.
- Post stock from a goods receipt, purchase return, sales invoice, or sales return when the stock fields are present.

Scaffolding and demo behavior:

- Academy-style Grade 1 seed does not apply to commerce.
- Purchase and sales documents other than the stock-posting kinds.
- Discount commands and profit analysis.
- Development application-context endpoint, which is a config catalogue and not these tables.

## DruChi Academy

Application code `academy`. Customer onboarding enabled.

| Capability | Status | Evidence |
|---|---|---|
| Application shell and login boundary | PARTIALLY_IMPLEMENTED | Same host and `LoginKit`. Identity open allows `academy`. |
| Academic structure | PARTIALLY_IMPLEMENTED | Runtime entity `academic-structure.class`. Provisioning inserts “Grade 1”. |
| Student admission | PLACEHOLDER | Record kind and reference checks. No runtime menu. |
| Attendance | PLACEHOLDER | Record kind only. |
| Examination | PLACEHOLDER | Catalogue plugin at level 2. Record kind only. |
| Fees | PARTIALLY_IMPLEMENTED | Record kind. A fee demand appends an accounts `ledger-entry`. That entry is not a posted balance. No fee menu in `RuntimePluginMetadata`. |
| Timetable | PLACEHOLDER | Record kind only. |
| Accounts | PARTIALLY_IMPLEMENTED | Shared optional plugin. Same foundation screens as commerce when the plugin is active. |
| Dashboard | NOT_IMPLEMENTED | No academy dashboard method. |
| Business functionality claim | NOT_IMPLEMENTED | `Shell.tsx` states academy business functionality is not implemented beyond the shared engines. |

The Grade 1 row is seed data written at provision time, not a registrar workflow.

## Shared engines as seen by applications

Commerce and Academy both receive menus from `RuntimePluginMetadata` filtered by entitlement. Academy’s contributed menu set is the class entity plus any shared plugin that has a contribution (accounts, warehouse). The application does not implement a second list or form engine.

## Resort and CRM

`ProductDomains` maps `resort.localhost` and `crm.localhost`. They are not catalogue applications and have no plugins in `CatalogueSeed`. Status: **PLACEHOLDER** domain names.

## Desktop and mobile

| Client | Status | Evidence |
|---|---|---|
| Tauri desktop | PLACEHOLDER | README only. `createTauriDesktopPort` is an adapter over an injected API. |
| Capacitor mobile | PLACEHOLDER | README only. Android credential store refuses writes. |

## Capability matrix (summary)

| Capability | Expected | Actual | Status | Gap | Priority |
|---|---|---|---|---|---|
| Commerce catalogue | Owned plugin | Host store and tables | IMPLEMENTED_PENDING_REVIEW | Review schema FKs and scale | P1 |
| Commerce inventory | Owned plugin | Host store and tables | IMPLEMENTED_PENDING_REVIEW | Review cross-store coupling | P1 |
| Purchase documents | Owned plugin | Generic records, partial stock | PARTIALLY_IMPLEMENTED | No purchase tables or full workflow | P3 |
| Sales documents | Owned plugin | Generic records, partial stock | PARTIALLY_IMPLEMENTED | No customer, no completed discount workflow | P3 |
| Academy operations | Application | One class entity and record kinds | PARTIALLY_IMPLEMENTED | Menus and workflows | P3 |
| Studio authoring | Application | JSON authoring plus catalogue edit | PARTIALLY_IMPLEMENTED | Authoring does not drive runtime by itself | P2 |
| SMP control plane | Separate platform | Same host process plus second config host | PARTIALLY_IMPLEMENTED | Payment auth and process boundary | P0 |
| POS | Commerce feature | Absent | NOT_IMPLEMENTED | No engine | P3 |
| GST | Commerce feature | Tax class field, zero quote tax | NOT_IMPLEMENTED | No settings or tax calculation | P3 |
