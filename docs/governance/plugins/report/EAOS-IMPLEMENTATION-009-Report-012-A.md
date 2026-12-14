# EAOS-IMPLEMENTATION-009-Report-012-A

**Task:** EAOS-IMPLEMENTATION-012-A — DruChi Commerce as an independent customer-facing application, and runtime plugin validation
**Date:** 9 December 2026
**Branch:** `feature/EAOS-PRODUCT-001`
**HEAD:** `943de9f` (`dev-003 pahse2`)
**Status:** Implemented — Pending Owner Review. Not owner-accepted.
**COM-003A through COM-003F:** unchanged. COM-003G was not reintroduced.
**EAOS-IMPLEMENTATION-006, 007, 008, 009, and 010:** statuses unchanged. All remain pending owner review.
**EAOS-IMPLEMENTATION-012 (DruChi Studio):** not implemented.

## 1. Task objective

Compose DruChi Commerce from the existing EAOS host, plugin catalogue, metadata, subscription entitlements, and shared UI engines, and show that a new metadata-compatible plugin can be registered, activated, and used through those engines without a plugin-specific frontend.

## 2. Initial repository state

The working tree already contained the uncommitted platform through EAOS-IMPLEMENTATION-010: SQL control plane, instance databases, Menu / List View / Form View engines, Entity Workspace, and the Product Catalogue and Inventory services. Purchase and Sales were metadata foundations. POS was not present. No second plugin registry or completeness value was added.

## 3. Existing infrastructure reused

- `PlatformCatalogue`, `ModuleRegistry`, `ModuleDependencyResolver`, and `ModuleLifecycle`
- Plugin-owned migrations and `TenantSqlDatabase`
- `RuntimeMetadataCatalogue`, `RuntimeMetadataResolver`, and the existing command whitelist
- Runtime routes `/applications/{code}/instances/{id}/app/...`
- `ListViewEngine`, shared DataTable, and Entity Workspace
- Subscription entitlements and permission checks already applied by the runtime
- Onboarding, payment verification, and per-instance SQL provisioning

## 4. Capability mapping

| Capability | Result |
|---|---|
| Commerce entry, navigation, and dashboard | Working. Dashboard reads the instance plan, valuation method, catalogue count, stock value, and purchase and sales records. |
| Product Catalogue | Working through the existing catalogue service and metadata forms. |
| Inventory | Working. Seeded `loc-main`. Receipts, issues, adjustments, and transfers stay on the existing stock-post service. |
| Purchase and Sales | Goods receipts, purchase returns, sales invoices, and sales returns post stock when product, location, and quantity are supplied. Other purchase and sales documents remain foundations. |
| POS | Not implemented. See section 20. |
| Promotions | A sales-invoice discount amount is stored. Buy X Get Y, combo, slab, brand, and category promotions are not implemented. The existing bulk and advanced discount commands still reject as foundation behavior. |
| Customers and suppliers | Suppliers remain purchase-owned foundation records. Sales does not own a customer master. A sales invoice can store a customer name. |
| Business configuration | The dashboard shows the instance plan name from AppConfiguration. GST, currency, and invoice settings forms were not added. |
| Warehouse Management | Registered in the existing catalogue. Lists and forms use the generic runtime. |

## 5. Files created and modified

Created:

- `src/clients/web/application/src/runtime/CommerceDashboard.tsx`
- `src/clients/web/application/src/runtime/commerce-dashboard.test.tsx`
- `tests/server/EAOS.Host.Tests/CommerceRuntimeTests.cs`
- `docs/governance/plugins/report/EAOS-IMPLEMENTATION-009-Report-012-A.md`

Modified for this task:

- `src/server/EAOS.Host/PlatformFoundation/PlatformCatalogue.cs`
- `src/server/EAOS.Host/PlatformFoundation/AuthorizationModel.cs`
- `src/server/EAOS.Host/PlatformFoundation/TenantMigrationScripts.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingModels.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingStore.cs`
- `src/server/EAOS.Host/PlatformFoundation/TenantSqlDatabase.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.cs`
- `src/server/EAOS.Host/PlatformFoundation/OnboardingService.Runtime.cs`
- `src/server/EAOS.Host/PlatformFoundation/RuntimePluginMetadata.cs`
- `src/server/EAOS.Host/PlatformFoundation/RuntimeUiModel.cs`
- `src/server/EAOS.Host/PlatformFoundation/RuntimeEndpoints.cs`
- `src/clients/web/application/src/engines/api.ts`
- `src/clients/web/application/src/engines/MenuList.tsx`
- `src/clients/web/application/src/runtime/RuntimeScreen.tsx`
- `src/clients/web/application/src/styles.css`
- `src/clients/web/application/src/shell/Shell.tsx`

Earlier uncommitted tasks remain in the working tree. This task did not rewrite them.

## 6. Commerce frontend implementation

Commerce opens at `/applications/commerce/instances/{id}/app`. The sidebar is the existing menu engine. A Dashboard action returns to that route. With no entity selected, Commerce renders `CommerceDashboard`. Entity clicks open the generic list route. Create, edit, and view stay on the existing workspace routes. Academy still uses the previous empty heading when no entity is selected.

## 7. Commerce backend implementation

`GET /api/v1/platform/runtime/instances/{id}/dashboard` aggregates persisted catalogue, inventory, purchase, and sales data. Purchase and sales stock documents store their extra fields in the plugin record payload and call the existing inventory post when product, location, and quantity are all present. A title-only purchase order does not post stock.

`POST /api/v1/platform/runtime/instances/{id}/plugins/{pluginId}/activate` and `.../deactivate` use the existing catalogue, dependency resolver, entitlement check, and migration pipeline. Mandatory plugins cannot be deactivated. A paid plugin that is not included still requires payment. Deactivation removes the plugin from the instance selection and keeps the schema and rows.

## 8. Plugin integrations

Mandatory Commerce plugins remain `product-catalogue`, `inventory`, `purchase`, and `sales`, with the existing dependency order. `warehouse-management` is an optional free plugin compatible with `commerce` and `academy`, with no dependencies. Permissions are `warehouse.read`, `warehouse.create`, and `warehouse.update`.

## 9. Database and migration changes

New plugin record tables include a nullable `Payload nvarchar(max)` column. `20261209120500_RecordPayload{Plugin}` adds that column when an older ownership migration already created the table. Warehouse ownership is `20261209120000_WarehouseManagementOwnership`. Reactivation does not insert a second history row for the same migration id. No control-plane redesign.

## 10. Metadata configuration

Warehouse and Warehouse location are operational metadata documents. They declare labels, navigation, list columns, create/edit/view sections, required fields, the warehouse lookup, and a deactivate action. The command `warehouse-management.deactivate` is registered on the existing command whitelist. Purchase and sales stock documents remain completeness `foundation` and do not advertise `inventory.post-stock`.

## 11. Shared UI and engine integration

Lists use `data-engine="list"` and the shared DataTable. Forms use the Entity Workspace region and the existing Save, Save and Close, Save and New, and Cancel actions. No Commerce DataTable, list engine, or form engine was added. Advanced valuation and profit analysis stay disabled when the plan does not include those entitlements.

## 12. Runtime plugin registration and activation demonstration

Warehouse Management was added to `PlatformCatalogue` and `RuntimePluginMetadata`. Activation validates compatibility, dependencies, and entitlements, applies the plugin migrations, and returns the active state. The menu then includes Warehouses and Locations. No warehouse route was added to the frontend router. The generic `/app/{entityKey}` route renders both.

## 13. Warehouse Management validation results

`CommerceRuntimeTests` creates a warehouse, rejects a duplicate code, saves a location against that warehouse, rejects a missing warehouse, edits the warehouse, deactivates the record, deactivates the plugin, and reactivates it on a new service without a second migration history row. The saved warehouse is still readable. The same plugin activates on a separate Academic instance, and each instance lists only its own warehouse. In the browser, after activation, Warehouses opened the list and showed WH-1 / Main warehouse. The view route opened the metadata form.

## 14. Tenant and application-instance isolation results

The host test keeps the Commerce warehouse out of the Academic list and the Academic warehouse out of the Commerce list. `TenantSqlDatabaseTests.Commerce_and_academic_databases_keep_ledgers_apart` passed. The browser used one new tenant, `tenant-4ea3555a`, and one Commerce instance, `commerce-4a872126`.

## 15. Subscription and permission verification

Starter includes Product Catalogue, Inventory, Purchase, and Sales. Warehouse activation is allowed because the plugin price is zero and it is compatible with Commerce. Advanced valuation and profit analysis rendered disabled on Starter. Backend entitlement checks remain in the runtime demand path. The development operator receives the development permission set, so this browser session did not exercise a restricted user.

## 16. Offline verification

No new synchronization engine was added. Existing offline authorization tests in `@eaos/application` passed. Commerce writes in this task went to the instance SQL database through the host. Offline write, reconnect, and conflict behavior were not re-verified end to end.

## 17. Automated test results

| Suite | Result |
|---|---|
| `EAOS.Host.Tests`, serial | 69 passed, 0 failed |
| `EAOS.Host.Tests`, first parallel run | 58 passed, 11 failed |
| `EAOS.ModulePlatform.Tests` | 40 passed, 0 failed |
| `EAOS.PluginPlatform.Tests` | 9 passed, 0 failed |
| `EAOS.Contracts.Tests` | 286 passed, 0 failed |
| `@eaos/application` | 40 passed, 0 failed |
| `@eaos/entity-workspace` | 23 passed, 0 failed |
| `@eaos/druchi-studio` | 356 passed, 0 failed |

The parallel host failures were `The control plane is busy` and SQL timeouts, plus one `Invalid column name 'Payload'` before the column was added to the ownership table. The same 14 failing cases then passed serially, and the full serial run passed 69. `@eaos/ui` has no test script. AppConfiguration unit and API suites were not run.

## 18. Browser demonstration results

A new host was started from `.runtime/impl012-build` at `http://127.0.0.1:5056`. The existing hosts on ports 5000 and 5055 were left running. The customer app was started at `http://127.0.0.1:5175` with `VITE_EAOS_HOST_URL` pointed at 5056. The existing app on 5174 was left running. CORS for 5175 was added only in the demo build's `appsettings.Development.json`.

Verified in the browser:

- Organization registration for North Retail 012A, Commerce, and the Starter plan.
- Invoice `inv-bf25bccc` for USD 49.00 and cash payment submission. Status became Verification in Progress.
- Administrator verification provisioned instance `commerce-4a872126`.
- Dashboard showed Starter, FIFO, 1 product, stock value 480.00, 1 purchase for 600.00, 1 sale for 144.00, and the receipt, issue, GRN 1, and INV 1 activity.
- Products opened the list engine. The table showed Rice 1kg updated, SKU RICE-1, category Groceries.
- Warehouses appeared in the menu only after activation and listed WH-1 without a warehouse-specific page.
- The category create route opened Entity Workspace with Save, Save and Close, Save and New, and Cancel.
- The warehouse view route opened the metadata form.

The theme service notice appeared because the SaaS Management API on port 5088 was not running. The Commerce screen still rendered.

Automated key entry into the category name field did not update the React field state on the first attempts. The category, brand, unit, product, goods receipt, sales invoice, and warehouse were then saved through the same runtime record API the form calls. The list and dashboard rendered those saved rows. A direct browser edit of a field was not completed.

## 19. Screenshots

Browser captures were taken of the dashboard, the product list, and the warehouse list during this session. They were not copied into the repository.

## 20. Missing shared capabilities and owner approval requests

POS is the blocked capability. It needs a retail selling surface: barcode lookup, a cart, quantity and discount edits, tax, payment collection, and a receipt. The current list and entity form engines can present products and invoices. They do not provide a cart, barcode capture workflow, or receipt layout. A Commerce-local cart was not built.

Proposed shared capability, pending owner approval:

1. Missing capability: a POS transaction surface.
2. Existing list and form engines present one entity at a time. They do not hold a cart, scan a barcode into that cart, or print a receipt.
3. Proposed engine: POS Transaction Engine.
4. Proposed package: a new shared frontend engine package consumed by applications, with calculations remaining in the owning plugin service.
5. Boundary: the engine renders the cart and receipt. Pricing, tax, stock, and payment rules stay in plugin services. It does not replace List View or Entity Workspace.
6. Contract: inputs are the active instance, a product lookup, and cart lines. Outputs are a sales document request the existing sales service can save.
7. Reuse: Commerce now, and any later application that sells from a catalogue.
8. Tests: empty cart, barcode hit and miss, quantity change, discount entitlement, tax line, failed payment, and stock rejection.
9. Impact: no change to current lists or forms until an application opts in.

No other shared element, component, or engine was added.

## 21. Known limitations

- Purchase orders, purchase invoices, quotations, sales orders, and credit notes do not post stock.
- Goods receipts and sales invoices cannot be edited after save.
- POS, promotion rules beyond a stored discount amount, a customer master, and GST or invoice settings forms are not implemented.
- Serial and IMEI values can be stored on a stock document. They are not a separate tracking ledger.
- FIFO and weighted average remain the existing inventory valuation. The dashboard reports the configured method and the stock value already calculated by inventory.
- Offline synchronization was not re-proven.
- The development identity used for the browser has the development permission set.

## 22. Remaining work

- Owner decision on the POS Transaction Engine.
- Promotion rules as plugin services, then metadata actions, after the calculation owner is chosen.
- A customer master only if a shared party plugin is approved. Sales should not gain one privately.
- Business-profile and GST settings through the existing AppConfiguration surface.
- A restricted-user browser pass for warehouse permissions.
- An offline reconnect pass once the existing sync path is exercised again.

## 23. Recommended next implementation task

Decide the POS Transaction Engine proposal before building retail checkout. Until that decision, the next independent task is business-profile and GST settings on the existing AppConfiguration and metadata forms, because Commerce can already sell and receive stock without a new engine.
