# EAOS GST Plugin — Implementation-Ready Engineering Specification

**Document ID:** EAOS-GST-ENG-001  
**Version:** 1.0  
**Date:** 14 December 2026  
**Status:** Engineering baseline for implementation; final plugin approval is reserved until live application verification  
**Governing architecture:** `EAOS-GST-plugin-architecture-v1.1.md`  
**Target repository:** `DruChi-EAOS`  
**Implementation handoff:** One Cursor execution prompt is included in Section 18.

---

## 1. Purpose and implementation mandate

This specification converts the EAOS GST architecture into an implementation plan that can be executed in the existing repository without another documentation approval cycle.

The implementation must add the GST capability as an independent EAOS Plugin and make its models and metadata consumable by existing EAOS Core engines.

### 1.1 Strict scope boundary

**Allowed implementation scope**

1. GST Plugin source code and plugin manifest/registration metadata.
2. GST domain models, value objects, enums, validation rules and domain services.
3. GST-owned persistence models, entity mappings, plugin-owned schema/migrations and configuration metadata, but only where the repository's existing plugin persistence conventions permit them.
4. GST metadata definitions required by existing EAOS Core engines to discover and consume GST entities, fields, relationships, forms, lists and actions.
5. GST plugin tests, fixtures and developer documentation needed to verify the plugin in isolation.

**Not allowed without explicit owner permission**

- Add, edit, remove, rename or refactor any API, endpoint, controller, route, API DTO exposed outside the GST Plugin's existing plugin contract, API gateway or API host.
- Add or edit frontend UI, pages, components, navigation, menus, forms, list views, dialogs, CSS, design tokens or application screens.
- Add, edit or replace query, report, dashboard, analytics, export or visualization implementations.
- Modify EAOS Core engines, shared UI components, ListViewEngine, FormViewEngine, metadata runtime, shell, plugin runtime, identity, tenancy, provisioning, Accounts Plugin, or any application plugin.
- Add duplicate UI/API/query/report/dashboard engines inside GST.
- Modify existing application invoice, purchase, dispatch, customer, supplier, inventory or accounting workflows.
- Change existing database schemas outside the GST plugin-owned schema.
- Change shared build configuration, package versions, workspace structure or global tooling unless explicitly authorized.

If a GST capability appears to require any prohibited change, Cursor must **stop before changing files** and report:
1. exact file(s) and symbols proposed for change;
2. add/edit/remove operation;
3. why the change is necessary;
4. impact and compatibility risk;
5. smallest alternative that stays inside the GST Plugin;
6. recommended option.

Wait for explicit owner permission before proceeding with that change. Continue unrelated in-scope plugin work if it can be completed safely without the prohibited change.

### 1.2 Important interpretation: plugin APIs versus platform API changes

This first implementation is a **Plugin + Model + Metadata** delivery. Do not create new HTTP endpoints, controllers, public REST APIs, GraphQL APIs, frontend API clients or API-host registrations.

Use only extension points already present in EAOS for plugin discovery, model registration, metadata registration, persistence and Core Engine consumption. If the repository's current plugin contract requires a plugin-owned service registration or internal interface, implement it inside the GST Plugin and follow the existing convention. Do not expand a public or host API surface.

If Core Engine consumption cannot work without modifying Core, API or UI code, do not work around the boundary by copying or forking the engine. Raise a permission request with the exact proposed change.

### 1.3 Approval policy

No pre-implementation approval round is required for this engineering specification. Implement within the strict scope above, run automated tests, launch the existing application, and verify actual GST metadata/model consumption through the live EAOS application.

The owner will decide whether to approve the GST Plugin only after reviewing the live working application and evidence. A successful build or isolated unit test is not equivalent to plugin approval.

---

## 2. Governing architecture and non-negotiable decisions

The following decisions are binding for this implementation:

| Area | Required decision |
|---|---|
| Runtime | Existing EAOS modular monolith and plugin runtime |
| Backend | Existing ASP.NET Core / .NET 10 conventions |
| Frontend | Existing React + TypeScript platform; no frontend work in this task |
| Database | SQL Server; GST-owned objects only in the applicable tenant/application-instance database |
| Multi-tenancy | Preserve existing string tenant identifiers; never convert them to GUIDs |
| Plugin boundary | GST is independent of Commerce, Academy, Hospital, Resort, Trading and Accounts |
| Data ownership | GST owns GST rules/configuration/compliance models; source applications own operational documents; Accounts owns accounting records |
| Core consumption | Existing EAOS Core engines consume plugin models and metadata |
| UI | Existing Core metadata-driven FormViewEngine/ListViewEngine and shared UI remain the only UI implementation |
| API | No API surface changes in this task |
| Query/report/dashboard | No query, report, dashboard or analytics implementation changes in this task |
| Provider execution | All GSP/ASP and statutory network calls execute on EAOS servers, never directly from browser, desktop or mobile |
| Provider credentials | EAOS-managed server-side secret storage; never tenant-facing provider credential forms |
| Offline | Offline clients may save locally and queue work; statutory success is never shown until server/provider response is persisted |
| Tax rules | Effective-dated, versioned and evidence-backed; no invented rates or thresholds |
| Invoice lifecycle | Saving an application invoice makes it eligible for GST processing; it does not imply IRN/EWB generation |
| Automation | Auto e-invoice and auto e-way bill defaults are false |
| Idempotency | Durable jobs, idempotency keys, safe retries and uncertain-outcome reconciliation |
| Historical accuracy | Persist tax calculation snapshots and rule versions; never silently recalculate posted historical documents |

### 2.1 Responsibility boundaries

| Data/capability | Authoritative owner | GST Plugin behavior |
|---|---|---|
| Sales invoice and lines | Application Sales/Billing plugin | Consume a versioned snapshot/contract; do not own or mutate source invoice |
| Purchase invoice and lines | Application Purchase plugin | Consume a versioned snapshot/contract |
| Customer/supplier master and addresses | Application party domain | Consume selected address snapshots and stable references |
| Product/service master and stock | Application domain | Consume classification references and transaction facts |
| Dispatch, GRN and movement facts | Application operations/inventory domain | Consume facts needed for tax/time-of-supply/EWB evaluation |
| GSTIN registrations and GST setup | GST Plugin | Own |
| HSN/SAC reference and tax rules | GST Plugin | Own or import verified statutory reference data |
| Tax determination/calculation result | GST Plugin | Own |
| IRN, signed invoice, EWB and statutory status | GST Plugin | Own compliance record and provider interaction history |
| ITC/RCM and GST registers | GST Plugin | Own tax subledger/register records |
| Chart of accounts, journals and GL | Accounts Plugin | Send/consume integration contracts only; no direct table access |
| Provider subscriptions, credentials and routing | EAOS platform operations | GST consumes server-side provider abstraction; never expose secrets |

### 2.2 Dependency direction

Permitted logical dependency direction:

```mermaid
flowchart LR
  CORE["EAOS Core extension points"] --> GST["GST Plugin"]
  APP["Application-owned source models/contracts"] --> GST
  GST --> ACC["Accounts integration contract"]
  GST --> PROV["EAOS server provider abstraction"]
  CORE --> META["Core metadata engines"]
  GST --> META
```

The diagram describes runtime composition, not permission to create reverse references or private-table access. GST must not reference Commerce/Academy/Hospital/Resort/Trading implementation projects. GST must not reference Accounts persistence internals.

---

## 3. Repository reconnaissance and implementation safety

Cursor must begin by inspecting the repository before creating files.

### 3.1 Inspect and record

- Solution and project structure.
- Existing plugin interface/base class, manifest format, discovery and lifecycle.
- Existing plugin model/entity conventions.
- Existing plugin schema and migration conventions.
- Existing metadata schema, metadata registration and validation conventions.
- Existing Core engine metadata contract and plugin consumption mechanism.
- Existing tenant/application-instance context and string ID types.
- Existing audit, authorization and current-user abstractions.
- Existing event/outbox/inbox and background job patterns, if any.
- Existing Accounts integration contracts, without editing Accounts.
- Existing test framework, naming, fixtures and test commands.
- Existing local development startup command and live application URL/ports.
- Existing plugin examples that are closest to the required pattern.

Do not assume names or paths in this document are exact repository paths. Map the logical layout in Section 4 to the actual repository conventions. Do not create a second plugin framework or a parallel metadata system.

### 3.2 Baseline protection

Before edits:
1. Record current branch, HEAD commit and working-tree status.
2. Record all pre-existing modified/untracked files.
3. Do not revert, overwrite, stage, commit or format unrelated changes.
4. Keep the diff restricted to new GST Plugin files and approved GST-owned model/metadata files.
5. If an in-scope task requires touching a prohibited shared file, stop and request permission.
6. At completion, provide a changed-file inventory and prove that prohibited areas were not modified.

### 3.3 Existing engine compatibility is mandatory

The plugin must conform to the current metadata contract exactly. Do not invent metadata properties, engine hooks or registration APIs. If required metadata capability does not exist, report the gap and request permission rather than modifying Core.

---

## 4. Target plugin structure

Use the repository's established naming and project conventions. The following is the logical target structure, not an instruction to force these exact paths if the monorepo has a different plugin layout.

```text
plugins/
  gst/
    backend/
      EAOS.Plugins.GST/
        Plugin/
          GstPlugin.cs
          GstPluginManifest.cs              # only if this matches existing convention
          GstPluginRegistration.cs           # only if existing convention requires it
        Domain/
          Registrations/
          Classification/
          TaxRules/
          TaxDetermination/
          TaxCalculation/
          Compliance/
          EInvoice/
          EWayBill/
          InputTaxCredit/
          ReverseCharge/
          Reconciliation/
          Provider/
          Shared/
        Models/
          Entities/
          ValueObjects/
          Enums/
          Snapshots/
        Metadata/
          plugin manifest metadata
          entity definitions
          field definitions
          relationship definitions
          validation metadata
          form/list/action metadata supported by existing Core engines
        Persistence/
          Configurations/
          Migrations/
          Seed/
        Contracts/
          Internal/
          Integration/
        Services/
        Validation/
        Tests/
```

### 4.1 Structure rules

- Keep business rules in domain services/value objects, not in metadata files.
- Keep persistence mappings in GST-owned persistence code.
- Keep metadata declarative and aligned to Core's existing schema.
- Avoid a generic repository abstraction if the repository already has an established persistence pattern.
- Do not introduce MediatR, event sourcing, CQRS, workflow engines, mapping libraries or validation packages unless already adopted by the repository or explicitly approved.
- Do not create a new API project or frontend package.
- No GST-specific UI component package.
- No query/report/dashboard folder or implementation in this delivery.
- A plugin-owned background processor may be added only if the current EAOS plugin runtime has an approved existing worker extension point. Otherwise define the domain/job model and document the host extension gap; do not alter the host.

---

## 5. Domain model specification

### 5.1 Common model conventions

Every GST-owned persisted entity must follow existing EAOS conventions and include, where applicable:

- `Id`: existing platform key convention; do not introduce GUIDs if the platform uses another key type.
- `TenantId`: existing string tenant ID.
- `ApplicationInstanceId`: existing string application-instance ID when the data is instance-scoped.
- `LegalEntityId`: stable GST-owned/legal-entity reference according to current platform ownership.
- `GstRegistrationId`: GST registration scope where relevant.
- `CreatedAtUtc`, `CreatedBy`, `UpdatedAtUtc`, `UpdatedBy`.
- `IsActive` only for reference/configuration records where soft deactivation is appropriate.
- `RowVersion`/concurrency token where supported by existing persistence conventions.
- `SourceSystem`, `SourceApplication`, `SourceDocumentType`, `SourceDocumentId`, `SourceDocumentVersion` for source-linked compliance records.
- `CorrelationId` and `IdempotencyKey` for asynchronous/provider operations where applicable.

Do not add redundant status flags if a state can be derived safely. Do not duplicate tenant or registration values inconsistently across aggregates.

### 5.2 Aggregate roots and entities

#### A. Registration and configuration

| Entity | Purpose | Key fields |
|---|---|---|
| `GstLegalEntity` | GST legal/taxable person boundary, if not already authoritatively owned by EAOS | `LegalEntityId`, `TenantId`, legal name, PAN reference/token, entity status |
| `GstRegistration` | GSTIN registration | legal entity ref, GSTIN, state code, registration type, effective from/to, status, principal place reference |
| `GstApplicationRegistration` | Map application instances to GST registration | registration ID, application ID, instance ID, effective dates, enabled |
| `GstConfiguration` | Registration-scoped behavior | registration ID, currency/rounding settings, default place-of-supply policy where legally valid |
| `GstAutomationSettings` | Auto processing toggles | registration ID, `AutoGenerateEinvoice=false`, `AutoGenerateEWayBill=false` |
| `GstBusinessAddressSnapshot` | Immutable GST-relevant address facts when required by compliance | source address ref, address fields, GSTIN, state code, PIN, captured timestamp |

If EAOS already owns legal entities, do not create a competing legal entity master. Store the existing stable reference and only GST-specific attributes.

#### B. Classification and statutory reference

| Entity | Purpose | Key fields |
|---|---|---|
| `GstHsnSacCode` | HSN/SAC classification | code, type (HSN/SAC), description, parent, validity dates |
| `GstClassificationAttribute` | Additional statutory classification facts | code ref, attribute key/value, effective dates |
| `GstNotification` | Source notification/order/circular reference | authority, reference number, published/effective dates, source URL/document reference, verification state |
| `GstTaxRuleSet` | Versioned rule collection | rule-set version, jurisdiction, effective range, source notification ref, publication/approval state |
| `GstTaxRule` | Deterministic tax decision rule | priority, conditions, tax treatment, effective range, source refs |
| `GstTaxRateComponent` | CGST/SGST/IGST/cess components | component type, rate, calculation basis, effective range |
| `GstTaxCondition` | Conditional applicability | attribute/operator/value, basis, evaluation order |
| `GstTaxBoundary` | Explicit threshold semantics | amount, currency, inclusive/exclusive comparator, basis and rounding policy |

Rates and thresholds must be sourced from verified statutory material. Do not seed illustrative examples as production rules.

#### C. Tax determination and calculation

| Entity/value object | Purpose |
|---|---|
| `GstSupplyContext` | Supply category, supplier/recipient registration context, recipient type, place of supply, transaction date, supply/movement facts |
| `GstTaxDeterminationRequest` | Normalized application transaction input |
| `GstTaxDeterminationResult` | Selected rule, tax treatment, rate components, explanation and evidence |
| `GstTaxCalculationRequest` | Lines, quantities, prices, discounts, charges, inclusive/exclusive mode, rounding scope |
| `GstTaxCalculationResult` | Per-line and document-level tax breakdown |
| `GstTaxLineSnapshot` | Immutable result per source line |
| `GstTaxDocumentSnapshot` | Immutable document-level calculation and rule-version evidence |
| `GstChargeAllocation` | Allocation of freight/packing/etc. where required |
| `GstTimeOfSupplyEvidence` | Relevant invoice, payment, dispatch, delivery, completion and other legally relevant event facts |
| `GstTaxOverride` | Authorized, reasoned override with evidence and audit; never a silent rate input |

#### D. Compliance and provider processing

| Entity | Purpose |
|---|---|
| `GstComplianceDocument` | Link source document to GST processing state |
| `GstEInvoiceRecord` | IRN, acknowledgement, signed invoice/QR references and provider response |
| `GstEWayBillRecord` | EWB number, validity, vehicle/transporter and provider response |
| `GstComplianceBatch` | Durable manual/automatic batch |
| `GstComplianceBatchItem` | One invoice/transport document work item |
| `GstProviderJob` | Durable server-side provider operation |
| `GstProviderAttempt` | Attempt history and normalized result |
| `GstProviderCallback` | Verified provider callback/inbound status where supported |
| `GstStatutoryCancellation` | Cancellation/correction request and result |
| `GstComplianceAudit` | Append-only compliance lifecycle audit |

#### E. ITC, RCM, return preparation and reconciliation

| Entity | Purpose |
|---|---|
| `GstInputTaxCreditEntry` | ITC candidate/claim/reversal record |
| `GstItcEligibilityAssessment` | Eligibility rule and evidence snapshot |
| `GstReverseChargeEntry` | RCM liability and related ITC state |
| `GstTaxPeriod` | Return period definition |
| `GstReturnWorkpaper` | Registration/period return preparation snapshot |
| `GstReturnLine` | Return section/line aggregation |
| `GstReturnSubmission` | Provider filing submission and acknowledgement |
| `GstExternalStatementImport` | Imported portal/provider data metadata and hash |
| `GstReconciliationRun` | Reconciliation run parameters and result |
| `GstReconciliationItem` | Matched/unmatched/mismatch record with source references |
| `GstReconciliationAdjustment` | Reviewed adjustment proposal; must not silently alter source or GL |

These models are part of the domain foundation. They do not authorize implementation of tenant-facing reports, dashboards, query builders or new UI/API surfaces in this task.

### 5.3 Model relationship overview

```mermaid
erDiagram
  GST_LEGAL_ENTITY ||--o{ GST_REGISTRATION : has
  GST_REGISTRATION ||--o{ GST_APP_REGISTRATION : serves
  GST_REGISTRATION ||--o{ GST_CONFIGURATION : configures
  GST_REGISTRATION ||--o{ GST_TAX_RULE_SET : uses
  GST_TAX_RULE_SET ||--o{ GST_TAX_RULE : contains
  GST_TAX_RULE ||--o{ GST_TAX_RATE_COMPONENT : yields
  GST_TAX_RULE ||--o{ GST_TAX_CONDITION : evaluates
  GST_HSN_SAC_CODE ||--o{ GST_TAX_RULE : classifies
  GST_COMPLIANCE_DOCUMENT ||--o{ GST_TAX_DOCUMENT_SNAPSHOT : snapshots
  GST_COMPLIANCE_DOCUMENT ||--o{ GST_EINVOICE_RECORD : generates
  GST_COMPLIANCE_DOCUMENT ||--o{ GST_EWAY_BILL_RECORD : generates
  GST_COMPLIANCE_BATCH ||--o{ GST_COMPLIANCE_BATCH_ITEM : contains
  GST_COMPLIANCE_BATCH_ITEM ||--o{ GST_PROVIDER_JOB : schedules
  GST_PROVIDER_JOB ||--o{ GST_PROVIDER_ATTEMPT : attempts
  GST_REGISTRATION ||--o{ GST_ITC_ENTRY : records
  GST_REGISTRATION ||--o{ GST_RCM_ENTRY : records
  GST_REGISTRATION ||--o{ GST_TAX_PERIOD : closes
  GST_TAX_PERIOD ||--o{ GST_RETURN_WORKPAPER : prepares
  GST_RETURN_WORKPAPER ||--o{ GST_RETURN_SUBMISSION : submits
  GST_REGISTRATION ||--o{ GST_RECONCILIATION_RUN : reconciles
  GST_RECONCILIATION_RUN ||--o{ GST_RECONCILIATION_ITEM : contains
```

The ERD is logical. Implement foreign keys and aggregate boundaries according to existing EF Core/SQL conventions. Cross-database/source-plugin references are opaque identifiers, not SQL foreign keys.

---

## 6. Tax determination and calculation engine

### 6.1 Determination input contract

The GST domain must be able to evaluate, at minimum:

- Tenant, application and application-instance identifiers.
- GST registration/supplier context.
- Source document type and source document ID/version.
- Transaction/document date and relevant time-of-supply event facts.
- Goods/service and HSN/SAC classification.
- Supply type and place-of-supply facts.
- Supplier and recipient GST registration status/type.
- Recipient type and relevant exemption/composition/SEZ/export facts.
- Quantity, UOM, unit value, line value, discounts and document value.
- Conditional rate basis and value band context.
- RCM indicator/facts where legally applicable.
- Incidental charges and whether charged by supplier or a third party.
- Relevant movement/dispatch/delivery/payment evidence.

The GST Plugin must not infer a statutory fact from a UI label or accounting category alone. Unknown or contradictory legally material inputs must produce a review/validation result rather than a guessed rate.

### 6.2 Rule evaluation order

Implement a deterministic, explainable evaluation pipeline:

1. Validate tenant, registration and source document context.
2. Normalize dates, currency, quantity/UOM and classification.
3. Resolve applicable rule-set version by jurisdiction and statutory effective period.
4. Evaluate supply category and place-of-supply context.
5. Evaluate exemption, nil/zero-rated, composition, RCM and special treatments.
6. Evaluate HSN/SAC and classification attributes.
7. Evaluate conditional value thresholds using explicitly configured basis and boundary comparator.
8. Evaluate time-of-supply and change-in-rate provisions using supplied event evidence.
9. Resolve tax components and calculation basis.
10. Return result with rule ID/version, notification/source reference, evaluation trace and any missing facts.
11. Calculate amounts only after determination is valid.
12. Persist immutable snapshot with source document version and calculation/rule versions.

Do not use a simple `HSN -> rate` lookup as the whole engine.

### 6.3 Conditional rates and boundary semantics

Every conditional rule must define:

- `ValueBasis`: per unit, per item, per line, per service occurrence, per room/night, per consignment, document total, or another explicitly supported basis.
- `ComparisonOperator`: `LT`, `LTE`, `GT`, `GTE`, `EQ`, `BETWEEN`, as permitted by the rule.
- Lower/upper boundary and whether each boundary is inclusive.
- Value timing: before/after discount, before/after charge allocation, or another legally sourced basis.
- Currency and rounding/precision.
- Effective-from/effective-to.
- Classification and supply constraints.
- Notification/source reference and verified status.

A boundary such as ₹2,500 must never be interpreted by guesswork. If a statutory source does not establish the exact comparator/basis, mark the rule unresolved and prevent production activation.

### 6.4 Time of supply and rate changes

Do not select the rate based only on invoice date or GRN date. The rule engine must accept relevant statutory event evidence, including invoice, supply/completion, payment, dispatch, delivery/receipt and contract/delivery terms when relevant. Apply the statutory rule set for the transaction and effective date.

For Section 14/change-in-rate scenarios, encode the legally validated decision matrix as effective-dated rule data. Do not hardcode an informal rule such as “goods dispatched before the effective date always use the old rate.” Missing evidence must produce a clear exception.

### 6.5 Calculation behavior

Support the architecture's required cases:

- CGST + SGST/UTGST, IGST, cess and applicable components.
- Inclusive and exclusive pricing.
- Multiple rates within one document.
- Discounts and price adjustments.
- Exempt, nil-rated, non-GST, zero-rated and export/SEZ treatments as applicable.
- Composite/mixed supply classification where applicable.
- Advances, credit notes and debit notes.
- RCM and related liability/credit records.
- Taxable incidental charges and separately supplied charges.
- Per-line and document-level rounding according to configured legal/accounting policy.
- Historical recalculation in a non-mutating diagnostic mode only.

The result must include taxable value, each tax component amount, gross amount, rounding delta, determination outcome, rule version and explanation.

### 6.6 Tax snapshot immutability

Persist a full snapshot sufficient to explain and reproduce the tax result:
- source document/line IDs and source version;
- normalized input facts;
- selected GST registration;
- HSN/SAC;
- tax rule/rule-set version;
- statutory source reference;
- tax components/rates;
- taxable bases and calculated amounts;
- discount/charge allocation;
- time-of-supply evidence references;
- calculation engine version;
- created timestamp and actor.

Later rule changes must not rewrite historical snapshots.

---

## 7. Incidental expenses, consumables and capital goods/services

### 7.1 Incidental expenses

Model charges such as freight, packing/forwarding, loading/unloading, handling, insurance and commission with explicit attributes:

- charge type and description;
- amount and currency;
- charged by (supplier, transporter, third party, recipient);
- whether present on supplier's invoice;
- whether linked to the principal supply or a separate supply;
- affected source lines;
- allocation method (direct, proportional taxable value, quantity, weight, volume, manual evidenced allocation);
- HSN/SAC when a separately supplied service requires classification;
- tax treatment and statutory source;
- evidence/reference.

Do not mark every charge taxable automatically. The valuation and composite-supply treatment must be driven by verified rules and transaction facts. Pure-agent treatment must not be assumed without satisfying configured legal conditions.

### 7.2 Consumables and spares

“Consumable”, “stationery”, “machinery spare”, “cleaning material” or “repair material” is not a GST rate. Tax treatment follows classification and supply context.

- If separately sold, classify and determine tax as a supply.
- If consumed internally, do not automatically create an outward supply line.
- Preserve the application's accounting/inventory nature without using it as a tax-rate shortcut.
- ITC eligibility is assessed separately using recipient, use, restrictions and statutory evidence.

### 7.3 Capital goods and capital services

- GST determines classification, rate, tax amount and potential ITC treatment.
- The application/Accounts asset domain owns fixed asset creation, capitalization, depreciation and disposal workflow.
- Capitalization alone does not decide ITC eligibility.
- Apply blocked-credit and depreciation-related statutory restrictions using explicit eligibility assessment.
- Capitalized services are not automatically capital goods.
- Disposal/sale of capital goods must use the applicable statutory calculation, including relevant Section 18(6)/Rule 40(2) treatment where applicable; do not derive the result from original ITC alone without the validated formula and facts.

---

## 8. Addresses, logistics and e-way bill input model

### 8.1 Address ownership

Customer/supplier address masters remain owned by the application party domain. GST consumes a selected address reference and a transaction-time snapshot; it must not create a competing customer/supplier master.

Support address categories in the source application contract: registered office, billing, branch, factory, warehouse, construction/site, delivery/ship-to and other.

Transaction snapshots must preserve address lines, city, district, state/state code, PIN, country, GSTIN if applicable, contact and selected address reference.

### 8.2 Route-specific distance

Distance belongs to an origin-destination pair. A reusable route record, if supported by existing domain ownership, must be keyed by from-address and to-address references, with distance, source, verification date and active state. A destination-only default is valid only relative to a configured origin.

If origin changes, do not silently reuse the prior distance. Permit a movement-specific distance override with actor, reason/source and timestamp.

### 8.3 Transport facts

The GST determination/EWB request must be able to receive:
- dispatch-from and ship-to address snapshots;
- transporter name, ID and GSTIN where applicable;
- transport mode;
- vehicle number;
- transport document type/number/date (LR/GR/RR/AWB etc.);
- actual distance;
- dispatch date/time;
- movement direction and reason;
- source document references.

For sales return and purchase return, derive movement direction from the actual return flow; do not copy the original invoice direction mechanically.

---

## 9. Provider execution and durable processing

### 9.1 Server-only rule

All provider/statutory network operations execute on EAOS servers. Browser, Tauri desktop and mobile clients must never call GSP/ASP/IRP/GSTN/EWB endpoints directly.

The tenant client submits a request only through existing EAOS mechanisms (if available). The server persists a durable job; a server-side worker invokes the configured EAOS provider adapter; the normalized response is persisted; the application receives status through the existing synchronization mechanism.

If the existing platform has no server-side job/worker extension point, do not add or alter host APIs/workers in this task. Implement the GST-owned job model and report the exact platform extension required for permission.

### 9.2 Provider abstraction

Use one primary internal abstraction such as `IGstServiceProvider`, aligned to existing EAOS provider conventions. A provider adapter may implement multiple capabilities. Do not create five tenant configuration screens or require tenants to own provider subscriptions.

Conceptual internal capability operations:

```csharp
public interface IGstServiceProvider
{
    Task<GstProviderResult<EInvoiceResult>> GenerateEInvoiceAsync(
        EInvoiceProviderRequest request,
        CancellationToken cancellationToken);

    Task<GstProviderResult<EWayBillResult>> GenerateEWayBillAsync(
        EWayBillProviderRequest request,
        CancellationToken cancellationToken);

    Task<GstProviderResult<ReturnSubmissionResult>> SubmitReturnAsync(
        ReturnSubmissionRequest request,
        CancellationToken cancellationToken);

    Task<GstProviderResult<ProviderDocumentStatus>> GetDocumentStatusAsync(
        ProviderStatusRequest request,
        CancellationToken cancellationToken);
}
```

This is a conceptual contract. Use the repository's actual result, async, cancellation and dependency-injection conventions. Do not introduce public HTTP endpoints or change an existing API host.

### 9.3 Job state model

Use explicit, persisted states appropriate to existing conventions:

`Queued -> Validating -> ReadyToSubmit -> Submitting -> Succeeded`

Failure/recovery states:
- `ValidationFailed`
- `ProviderRejected`
- `RetryScheduled`
- `OutcomeUnknown`
- `Cancelled`
- `RequiresManualReview`

A timeout after request transmission is `OutcomeUnknown`, not an automatic failure. Reconcile provider status using the provider's supported reference/idempotency mechanism before resubmitting.

### 9.4 Idempotency and batch behavior

- One batch item represents one source invoice/movement.
- Each item is independently validated and processed.
- One failure must not stop unrelated items.
- Persist batch filters, selected source IDs/versions, user confirmation, item outcomes and error details.
- Use stable idempotency keys scoped to tenant + GST registration + operation + source document/version.
- Prevent duplicate IRN/EWB generation.
- Retry only when safe; query/reconcile uncertain outcomes first.
- Store normalized provider request/response references with secrets and sensitive payloads protected.
- Provider credentials/certificates remain server-side in EAOS secret storage.
- Support manual bulk processing by date range, optional invoice series, start/end invoice number and explicit comma-separated invoice numbers.
- Preview and confirm are UI behavior owned by existing engines; do not implement a new UI in this task.
- Auto e-invoice/EWB default false. If later enabled, use the same durable processing pipeline.

---

## 10. Accounts and application integration contracts

### 10.1 No private-table access

GST must not read/write Accounts tables or application transaction tables. Integrations use existing plugin contracts/events or a versioned internal contract where that is already supported.

Do not add API endpoints or modify Accounts/application plugins in this task. If the current repository lacks an integration extension point, document the missing contract and request permission.

### 10.2 Source document snapshot contract

Conceptual application-to-GST input:

```csharp
public sealed record GstSourceDocumentSnapshot(
    string TenantId,
    string ApplicationId,
    string ApplicationInstanceId,
    string SourceDocumentType,
    string SourceDocumentId,
    long SourceDocumentVersion,
    DateOnly DocumentDate,
    string CurrencyCode,
    string SupplierRegistrationReference,
    string? RecipientRegistrationNumber,
    string? RecipientType,
    string? PlaceOfSupplyStateCode,
    IReadOnlyList<GstSourceLineSnapshot> Lines,
    IReadOnlyList<GstSourceChargeSnapshot> Charges,
    GstMovementSnapshot? Movement,
    IReadOnlyList<GstTimeOfSupplyEvidenceInput> TimeOfSupplyEvidence);
```

The concrete types must match EAOS's existing string IDs, date/time and serialization standards. This record is a domain contract, not an instruction to add an API DTO or edit an application API.

### 10.3 GST-to-Accounts posting contract

GST supplies tax facts; Accounts decides ledger mapping and posts journal entries through its supported integration contract.

Conceptual posting payload:
- tenant and application instance;
- source document reference/version;
- GST registration;
- posting date and currency;
- output/input tax component totals;
- RCM liability/eligible ITC totals where applicable;
- rounding/adjustment;
- tax snapshot reference;
- idempotency key.

GST must not create GL accounts, journal tables or financial statements. No direct Accounts persistence references.

### 10.4 Integration events

Where EAOS already has an event/outbox convention, use it. Candidate semantic events:
- `GstTaxDeterminationCompleted`
- `GstTaxSnapshotCreated`
- `GstComplianceJobQueued`
- `GstEInvoiceGenerated`
- `GstEWayBillGenerated`
- `GstComplianceFailed`
- `GstInputTaxCreditAssessed`
- `GstReturnWorkpaperPrepared`
- `GstReconciliationCompleted`

Events must include tenant/instance scope, source document reference/version, correlation ID and schema version. Do not add a new event bus or modify Core to support these events without permission.

---

## 11. Metadata contract for existing EAOS Core engines

This is the central deliverable for platform consumption.

### 11.1 Metadata-first rule

All GST entities intended for Core Engine consumption must be declared using the exact metadata schema already used by EAOS. Core must discover:
- plugin identity and dependencies;
- GST entity/model identity;
- fields and types;
- required/optional and validation metadata;
- relationships and reference sources;
- tenant/registration scope;
- permissions/claims if supported by current metadata;
- supported engine capabilities;
- display labels and ordering;
- field visibility/editability rules supported by existing engines.

Do not author React components, forms, tables, lists, pages or custom UI. Do not create a GST-specific rendering engine. Metadata describes the model; Core engines render it.

### 11.2 Minimum metadata groups

| Metadata group | GST entities |
|---|---|
| Registration | GST registration, registration-to-application mapping, GST configuration, automation settings |
| Classification | HSN/SAC code and classification attributes |
| Tax rules | Notification, rule set, tax rule, tax condition, tax rate component, tax boundary |
| Tax results | Determination result, calculation snapshot, line snapshot |
| Compliance | Compliance document, IRN record, EWB record, batch, batch item, provider job, provider attempt |
| Tax registers | ITC entry, RCM entry, tax period, return workpaper, return submission |
| Reconciliation | Import metadata, reconciliation run, reconciliation item, adjustment proposal |

Metadata for operational reporting, dashboards, query builders or analytics is out of scope. If Core currently requires list/form metadata for a model to be discoverable, provide only the minimum schema metadata already supported; do not build a new report/list/query implementation.

### 11.3 Metadata design example (illustrative only)

The following is a conceptual example to map to the repository's actual metadata format. Do not copy it verbatim if the real schema differs.

```json
{
  "entity": "GstRegistration",
  "plugin": "EAOS.GST",
  "model": "GstRegistration",
  "scope": {
    "tenant": true,
    "applicationInstance": false
  },
  "fields": [
    {
      "name": "Gstin",
      "type": "String",
      "required": true,
      "maxLength": 15,
      "sensitive": false
    },
    {
      "name": "StateCode",
      "type": "String",
      "required": true,
      "maxLength": 2
    },
    {
      "name": "EffectiveFrom",
      "type": "Date",
      "required": true
    },
    {
      "name": "EffectiveTo",
      "type": "Date",
      "required": false
    }
  ],
  "relationships": [
    {
      "name": "LegalEntity",
      "target": "EAOS.LegalEntity",
      "cardinality": "ManyToOne"
    }
  ]
}
```

### 11.4 Metadata validation

Add automated tests that:
- every declared entity maps to an actual GST model;
- every metadata field maps to a valid model property or supported computed/reference field;
- metadata type matches model type;
- required/length/range constraints are consistent;
- relationships target valid metadata or explicitly declared external references;
- plugin/entity names are unique;
- tenant and application-instance scopes are explicit;
- no metadata exposes provider secrets or sensitive raw payloads;
- no metadata references an unsupported engine capability;
- Core can load the GST metadata through the existing plugin discovery mechanism.

---

## 12. Persistence and migration requirements

### 12.1 Schema ownership

Use the existing tenant/application-instance database provisioning and plugin migration system. Create only GST-owned tables in the GST schema (or the repository's established plugin schema naming convention).

Do not modify:
- shared Core tables;
- Accounts tables;
- application-owned sales/purchase/party/inventory tables;
- identity schemas;
- SMP schemas;
- unrelated migration history.

### 12.2 Multi-instance registration coordination

The architecture permits a registration-level coordinator for cross-application consolidation. For this implementation phase:
- keep GST-owned operational data in the correct plugin database scope;
- use existing stable registration/legal-entity references;
- do not create a new central database or cross-instance database access mechanism without existing platform support;
- if cross-instance coordinator storage is not already provisioned, define its model/contract and report the required infrastructure decision rather than adding a new database or provisioning workflow.

### 12.3 Migration quality

- Migrations must be deterministic and repeatable under the EAOS plugin migration runner.
- Include plugin identity and migration version in the existing migration history convention.
- Support clean installation and upgrade from the current repository baseline.
- Avoid destructive changes.
- Seed only safe reference metadata that is verified and approved for local development; do not seed guessed statutory rates.
- No production GSTINs, credentials, secrets or customer data in fixtures.

---

## 13. Security, audit and privacy

- Reuse existing EAOS identity, tenant context, authorization and audit facilities.
- Never create a parallel identity or tenant system.
- Enforce tenant and registration scope on every service operation.
- Apply least privilege to registration setup, rule administration, compliance generation, cancellation, ITC review and return submission.
- Do not expose provider credentials, certificates, access tokens or unredacted sensitive payloads in metadata, logs or UI.
- Protect GSTIN/PAN and personal/contact data according to existing platform data-protection conventions.
- Audit rule changes, tax overrides, registration changes, batch confirmation, provider submissions, cancellation, return filing and reconciliation adjustments.
- Audit records must capture actor, timestamp, tenant, registration, source reference, correlation ID, before/after or immutable event details.
- Provider responses must be normalized and safely retained with redaction/encryption where needed.

---

## 14. Testing and acceptance criteria

### 14.1 Automated tests required

**Plugin lifecycle and metadata**
- GST plugin is discovered by the existing plugin runtime.
- Dependency declaration is valid and does not introduce forbidden application/Accounts dependencies.
- GST models and metadata register successfully.
- Existing Core metadata engines can consume GST metadata without Core modifications.
- Metadata/model consistency tests pass.
- Plugin install/migration and uninstall/disable behavior follow current conventions.

**Tenant isolation**
- Tenant A cannot read or mutate Tenant B GST records.
- Application-instance scoping is enforced.
- Registration-to-application mapping cannot cross tenant boundaries.
- Existing string tenant IDs are preserved.

**Tax rules**
- Effective-date boundary before/on/after.
- Overlapping rule detection and deterministic priority.
- Conditional threshold `<`, `<=`, `>`, `>=`, equality and ranges.
- Missing comparator/basis rejected.
- HSN/SAC classification and supply context.
- Intra-state/inter-state component selection.
- Exempt/nil/zero-rated/RCM scenarios.
- Inclusive/exclusive calculations and discounts.
- Incidental expense inclusion/allocation and separate supply handling.
- Consumable/spare classification independent of accounting label.
- Capital ITC assessment and restricted credit.
- Time-of-supply evidence and rate-change decision matrix.
- Historical snapshot remains unchanged after rule updates.
- Rounding behavior and reproducibility.

**Compliance processing**
- Server-only provider execution.
- No provider credential in client-facing metadata or logs.
- Idempotent duplicate submission protection.
- Batch continues after an item fails.
- Safe retry and `OutcomeUnknown` reconciliation.
- Provider timeout does not create false failure/success.
- IRN/EWB state persists only after authoritative provider result.
- Provider failure details are actionable and correlated.

**Integration**
- Source document version is captured.
- GST does not mutate source invoice.
- Accounts integration is contract-only and idempotent.
- No private-table access.
- No direct dependency on a specific application plugin.

### 14.2 Prohibited-change verification

The implementation is rejected if its diff includes unapproved changes to:
- API projects, controllers, routes, endpoints, API contracts/DTOs or API clients;
- frontend projects, UI components/pages/navigation/forms/styles;
- query/report/dashboard/analytics/export implementations;
- EAOS Core engines/runtime/shared components;
- Accounts or application plugin source;
- global build/dependency configuration;
- unrelated schemas or migrations.

If any such change is necessary, Cursor must stop and request explicit permission with the brief impact report defined in Section 1.1.

### 14.3 Live application acceptance

The implementation is ready for owner review only after:
1. repository builds successfully using the existing commands;
2. all relevant tests pass;
3. GST plugin installs/discovers in the actual local EAOS runtime;
4. GST models and metadata are visible to the existing Core engines;
5. a live tenant can create/read/update GST-owned configuration/model records through the existing application experience, without new UI/API code;
6. metadata-driven forms/lists render using existing engines where supported;
7. tenant isolation is demonstrated;
8. no prohibited file was modified;
9. the Cursor completion report includes screenshots or a concise screen recording if available, test logs, migration evidence and exact changed-file list.

If existing Core engines cannot render a required GST model without changes, mark the capability blocked and request permission. Do not silently change Core.

---

## 15. Implementation sequence

Execute in this order, keeping each step small and testable:

| Step | Work | Exit condition |
|---|---|---|
| 0 | Repository reconnaissance and baseline capture | Existing conventions and protected paths documented |
| 1 | GST plugin skeleton and manifest using existing conventions | Plugin is discoverable; no Core/API/UI changes |
| 2 | Domain model foundation and value objects | Models compile; ownership boundaries respected |
| 3 | GST metadata definitions | Metadata validates against actual model and existing schema |
| 4 | GST persistence mappings and plugin-owned migrations | Clean install/upgrade tests pass |
| 5 | Registration/configuration and classification models | Tenant/registration isolation tests pass |
| 6 | Tax rule, conditional threshold and determination domain | Rule engine unit tests pass |
| 7 | Calculation, expense allocation and immutable snapshots | Calculation tests pass |
| 8 | ITC/RCM/return/reconciliation domain models | Model and rule tests pass; no reporting UI/code |
| 9 | Compliance batch/job/provider domain models | Durable state/idempotency tests pass |
| 10 | Existing extension-point integration | Core discovers metadata; no prohibited changes |
| 11 | Full regression and live runtime verification | Evidence package complete |
| 12 | Owner live review | Owner decides plugin approval |

Do not start application-specific UI/API integration or report/dashboard work in this task.

---

## 16. Decisions requiring owner approval

The following are the only decisions that may require owner input. Recommended defaults are provided so the implementation can proceed without blocking on routine design choices.

| # | Decision | Recommended option | When approval is needed |
|---|---|---|---|
| 1 | Legal entity master ownership | Reuse existing EAOS legal-entity/tenant business identity if present; GST stores only a stable reference and GST-specific attributes | Only if no authoritative entity owner exists |
| 2 | Cross-application GST registration coordinator storage | Reuse an existing EAOS registration/coordination store if one exists; otherwise defer central store creation and implement plugin-local models/contracts first | Before creating a new database, schema outside tenant DB, or provisioning workflow |
| 3 | Server-side worker/job execution | Reuse the existing EAOS durable background-job/outbox mechanism | If no extension point exists and host/Core changes are required |
| 4 | Application source document integration | Reuse existing plugin contracts/events; do not add application APIs in this task | Before modifying any application plugin or API |
| 5 | Accounts integration | Reuse existing Accounts integration contract; GST emits tax posting facts only | Before modifying Accounts plugin/API |
| 6 | Statutory rule data | Load only verified effective-dated rules with official source evidence; keep unverified rules inactive | Before enabling production rule sets |
| 7 | GSP/ASP provider selection and commercial routing | EAOS centrally manages provider(s); use an adapter selected by platform operations | Before production provider credentials or live filing |
| 8 | New Core/API/UI extension required | Do not proceed with code change; submit exact permission request and recommended smallest change | Always, before touching protected files |

**Default execution posture:** proceed with recommended options where they fit existing repository capabilities. If an option requires a new database, provisioning behavior, Core/API/UI changes, or changes to another plugin, stop only that dependent work and present the permission request. Do not block independent in-scope plugin/model/metadata implementation.

---

## 17. Completion report required from Cursor

At the end, Cursor must report:

1. Branch, starting HEAD and final working-tree status.
2. GST plugin project/path and plugin identity.
3. Files added and files modified (with reason for every modified file).
4. Confirmation that no prohibited API/UI/query/report/dashboard/Core/Accounts/application files were changed.
5. Domain models implemented and deferred.
6. Metadata entities registered and Core engine consumption evidence.
7. Database schema and migrations added.
8. Build/test commands and pass/fail totals.
9. Live application startup URL and verification steps/results.
10. Known limitations and any required permission requests.
11. Exact approval decision still reserved for owner after live review.

Do not claim the GST Plugin is approved. Report it as **Implemented — Pending Owner Live Review** only when all live acceptance checks pass.

---

## 18. Single Cursor implementation prompt

Copy the complete prompt below into Cursor. Attach/open this engineering specification and the governing `EAOS-GST-plugin-architecture-v1.1.md` in the repository context.

> **CURSOR TASK: Implement the EAOS GST Plugin foundation and domain models/metadata only.**
>
> Read `EAOS-GST-ENG-001` in `EAOS-GST-Engineering-Specification-v1.0.md` and `EAOS-GST-plugin-architecture-v1.1.md` completely before editing.
>
> Treat the GST architecture as the governing baseline. Implement the GST capability as an independent EAOS Plugin, following the repository's existing plugin, model, metadata, persistence and test conventions.
>
> **Strict scope: add only GST Plugin code, GST-owned domain models/value objects, GST-owned persistence mappings/migrations where permitted by existing plugin conventions, and GST metadata for consumption by existing EAOS Core engines.** The goal is for EAOS Core engines to discover and consume GST models and metadata without duplicating engines.
>
> **Do not add, edit, remove or refactor APIs, endpoints, controllers, routes, API DTOs, API clients, UI, frontend pages/components/navigation/forms/styles, queries, reports, dashboards, analytics, exports, EAOS Core engines/runtime, shared components, Accounts Plugin, application plugins, identity, tenancy, provisioning or global build configuration.** Do not create a new API or UI project. Do not create duplicate engines.
>
> Before coding, inspect the repository and identify the actual plugin interface, manifest, discovery, metadata schema, model/persistence conventions, migration runner, tenant context, audit/auth abstractions, event/job extension points and test commands. Record branch, HEAD and dirty working-tree state. Preserve all pre-existing user changes. Map the specification's logical paths to the actual repository; do not force a parallel structure.
>
> Implement in small steps: plugin skeleton; domain models/value objects; metadata; GST-owned mappings/migrations; registration/configuration/classification; tax rule and conditional-rate model; tax determination/calculation and immutable snapshots; expense/consumable/capital ITC domain models; compliance batch/job/provider models; ITC/RCM/return/reconciliation domain models; metadata validation; tests; live runtime verification.
>
> Reuse the existing EAOS Core metadata engine contract exactly. Do not invent metadata fields or modify Core to make GST work. If the existing engines cannot consume a GST model using the current extension points, stop before touching Core and submit a permission request.
>
> Provider calls must be modeled as server-side operations only. Never call GSP/ASP/statutory services from browser, desktop or mobile. Reuse existing server-side worker/job/outbox facilities only. If a worker or API-host change is needed and no existing extension point is available, do not modify the host; report the exact gap and request permission.
>
> Do not seed guessed GST rates, thresholds, notification interpretations or production credentials. Use verified source-backed rules only; keep unverified statutory rules inactive. Implement explicit conditional threshold operators and bases. Persist effective-dated rule versions and immutable tax snapshots.
>
> Preserve existing string tenant IDs. Enforce tenant and registration isolation. GST must not access application or Accounts private tables. Do not create a new central database or provisioning workflow without explicit permission.
>
> **Mandatory permission gate:** If you believe any API or UI code must be added/edited/removed, or any query/report/dashboard/Core/shared component/Accounts/application plugin/provisioning/global configuration must change, stop before making that change. Present a concise request listing exact file paths and symbols, add/edit/remove operation, reason, impact, smallest alternative, and your recommendation. Wait for my explicit permission. Do not interpret this task as permission.
>
> Run existing builds and tests, add GST-focused tests, install/discover the plugin in the live local EAOS application using existing startup procedures, and verify that the existing Core engines consume GST models and metadata. Do not simulate live success with mocked UI. If a live step is blocked by a prohibited change, report it accurately and request permission.
>
> Finish with the completion report in Section 17, a changed-file inventory, test evidence, migration evidence and live application verification evidence. Do not commit or push unless separately instructed. Do not declare the plugin approved. Final status, if all checks pass, is **Implemented — Pending Owner Live Review**.

---

## 19. Final implementation rule

The objective is not to build a second GST application inside EAOS. The objective is to deliver a well-bounded GST Plugin whose models and metadata are consumed by the existing EAOS platform engines.

**Plugin + Model + Metadata are the implementation scope. Existing Core Engines are the consumption layer. API/UI/Query/Report/Dashboard changes are permission-gated and are not part of this task.**

The owner approves the GST Plugin only after reviewing the implemented, tested and live-working application.
