# EAOS GST Plugin Architecture

## Governance & Technical Specification

**Document ID:** EAOS-GST-ARCH-001  
**File:** `EAOS-GST-plugin-architecture.md`  
**Version:** 1.1  
**Status:** Proposed governance baseline — pending owner approval  
**Date:** 14 December 2026  
**Owner:** EAOS Architecture Governance  
**Scope:** Universal Indian GST capability for all EAOS applications

------------------------------------------------------------------------

## Document control

| Attribute                     | Value                                                                                                                            |
|:------------------------------|:---------------------------------------------------------------------------------------------------------------------------------|
| Document type                 | Architecture and governance specification                                                                                        |
| Governing platform            | Enterprise Application Operating System (EAOS)                                                                                   |
| Capability                    | Universal GST                                                                                                                    |
| Primary implementation        | Independent EAOS GST Plugin and registration-level compliance services                                                           |
| Consumers                     | DruChi Commerce, DruChi Academy, DruChi Hospital, DruChi Resort, DruChi Trading and future applications                          |
| Related platform capabilities | EAOS Core, Accounts Plugin, application transaction plugins, DruChi Studio, SaaS Management Platform                             |
| Database strategy             | SQL Server; isolated tenant/application-instance databases, with separately owned compliance coordination storage where required |
| UI strategy                   | Existing EAOS Admin Shell, shared DruChi Elements, ListViewEngine, FormViewEngine and metadata-driven forms                      |
| Approval                      | Owner approval required before implementation baseline is locked                                                                 |

### Version history

| Version | Date        | Description                                                    |
|:--------|:------------|:---------------------------------------------------------------|
| 1.0     | 14-Dec-2026 | Initial complete GST architecture and governance specification |

### Approval record

This document is a proposed architecture baseline. It becomes a locked
EAOS governance specification only after owner approval. Implementation
must not silently reinterpret or weaken its mandatory requirements.

------------------------------------------------------------------------

# 1. Executive summary

EAOS shall provide one independent, reusable, multi-application GST
capability. GST shall not be implemented separately inside DruChi
Commerce, Academy, Hospital, Resort or Trading.

The GST capability shall provide the tax determination, calculation,
statutory document, e-invoice, e-way bill, return preparation, ITC,
reverse charge, reconciliation, reporting and compliance services
required by EAOS applications.

The architecture separates three business responsibilities:

1.  **Application transaction ownership:** Applications own operational
    documents and workflows, such as sales invoices, purchase invoices,
    fee invoices, patient bills, room invoices, dispatches and goods
    receipts.
2.  **GST ownership:** The GST Plugin owns tax rules, tax determination,
    GST calculations, statutory tax treatment, compliance records and
    GST workflows.
3.  **Accounting ownership:** The independent Accounts Plugin owns the
    chart of accounts, financial ledgers, journals, receivables,
    payables, trial balance and financial statements.

A registration-level GST Compliance Coordinator shall consolidate
eligible records from multiple application instances using authenticated
APIs and events. It shall not access application databases directly.

### 1.1 Architecture principles

- One universal GST engine for all EAOS applications.
- GST and Accounts remain independent plugins.
- GST registration belongs to a legal entity and state, not to an
  application.
- One GST registration may serve multiple applications and application
  instances.
- Application invoices remain editable after save until statutory
  documents have been generated, subject to applicable legal issuance
  and reporting deadlines.
- Saving an invoice makes it eligible for GST processing; it does not
  itself mean that an IRN or e-way bill has been generated.
- E-invoice and e-way bill generation support manual bulk processing by
  default.
- Automatic e-invoice and e-way bill generation are separate
  tenant-level options, both defaulting to `false`.
- Tax rates are effective-dated and historical calculations are
  reproducible.
- HSN/SAC is a classification input, not the sole determinant of the tax
  result.
- EAOS manages its GSP/ASP subscriptions and provider integrations;
  tenants do not configure provider accounts.
- Tenant UI must use the minimum required inputs and reuse data already
  available in the application.
- No direct cross-plugin private-table access.
- All compliance operations are auditable, tenant-isolated and
  idempotent.

------------------------------------------------------------------------

# 2. Goals and non-goals

## 2.1 Goals

EAOS GST shall:

1.  Provide common GST setup for all EAOS applications.
2.  Maintain legal entities, GST registrations and registration-specific
    settings.
3.  Maintain or consume statutory HSN/SAC classifications, rates,
    notifications and rules.
4.  Determine tax treatment using classification, supply context,
    statutory dates and applicable rules.
5.  Calculate CGST, SGST, IGST, cess and other legally applicable
    components.
6.  Support tax-inclusive and tax-exclusive pricing, discounts,
    advances, credit notes and debit notes.
7.  Integrate with application sales, purchases, billing and
    goods-movement workflows.
8.  Integrate tax postings and reconciliation with Accounts.
9.  Generate and manage e-invoices and e-way bills through EAOS-managed
    providers.
10. Prepare, validate, reconcile and track applicable GST returns.
11. Manage ITC, RCM, exemptions and other applicable GST treatments.
12. Consolidate records for a GST registration used by multiple
    applications.
13. Provide tenant-facing GST dashboards, reports, exceptions and audit
    history.
14. Support offline-first application operations where statutory online
    actions are unavailable.
15. Support subscription entitlements and role-based access control.

## 2.2 Non-goals

The GST Plugin shall not:

- Own the general ledger or chart of accounts.
- Replace application sales, purchase, inventory, fee, patient-billing
  or hospitality workflows.
- Directly read or write another plugin’s private database tables.
- Assume that every invoice requires an e-invoice or e-way bill.
- Treat every HSN/SAC code as having one unconditional, permanent tax
  rate.
- Treat GRN date, dispatch date, invoice entry date or payment date as a
  universal substitute for statutory time-of-supply analysis.
- Allow a user to modify an IRN-registered document as if it were an
  ordinary unregistered invoice.
- Require tenants to subscribe to or configure their own GSP/ASP
  accounts.
- Guarantee government portal availability or successful statutory
  submission while offline.

------------------------------------------------------------------------

# 3. EAOS platform context and plugin boundaries

## 3.1 Logical architecture

``` mermaid
flowchart TB
    subgraph Apps["EAOS Applications"]
      COM["DruChi Commerce"]
      ACA["DruChi Academy"]
      HOS["DruChi Hospital"]
      RES["DruChi Resort"]
      TRA["DruChi Trading"]
      FUT["Future Applications"]
    end

    subgraph Domains["Application-owned transaction domains"]
      SALES["Sales / Billing"]
      PUR["Purchase"]
      INV["Inventory / Dispatch / GRN"]
      FEES["Fees / Admissions"]
      PAT["Patient Billing"]
      HOSP["Rooms / Restaurant / Events"]
    end

    subgraph Platform["Shared EAOS capabilities"]
      CORE["EAOS Core: tenancy, plugin runtime, identity, events"]
      GST["EAOS GST Plugin: tax and compliance"]
      ACC["EAOS Accounts Plugin: GL and accounting"]
      UI["Shared Admin Shell and DruChi Elements"]
      STUDIO["DruChi Studio: metadata and visual authoring"]
    end

    subgraph Compliance["Registration-level compliance"]
      COORD["GST Compliance Coordinator"]
      PROVIDER["EAOS-managed GSP / ASP provider adapters"]
      GOV["GSTN / IRP / E-Way Bill / authorised channels"]
    end

    COM --> SALES
    COM --> PUR
    COM --> INV
    ACA --> FEES
    HOS --> PAT
    RES --> HOSP
    TRA --> SALES
    TRA --> PUR

    SALES --> GST
    PUR --> GST
    INV --> GST
    FEES --> GST
    PAT --> GST
    HOSP --> GST
    FUT --> GST

    SALES --> ACC
    PUR --> ACC
    FEES --> ACC
    PAT --> ACC
    HOSP --> ACC

    GST --> CORE
    ACC --> CORE
    UI --> CORE
    STUDIO --> UI
    GST <--> COORD
    COORD --> PROVIDER
    PROVIDER --> GOV
```

The diagram represents logical contracts and consumption. It does not
authorize direct project references to private implementation details or
cross-plugin database access.

## 3.2 Ownership matrix

| Capability / data                                   | Owner                                   |
|:----------------------------------------------------|:----------------------------------------|
| Sales invoice and invoice lines                     | Application Sales/Billing plugin        |
| Purchase invoice and purchase lines                 | Application Purchase plugin             |
| GRN, dispatch and inventory movement                | Application Inventory/Operations plugin |
| Product and service master                          | Relevant application domain             |
| HSN/SAC statutory classification reference          | GST domain (applications reference it)  |
| GST registration, including e-invoice and e-way bill capability flags | GST domain                              |
| Tax rates, conditions and statutory rule versions   | GST domain                              |
| Tax determination and calculation snapshot          | GST domain                              |
| IRN, signed QR data and e-invoice lifecycle         | GST domain                              |
| E-way bill lifecycle                                | GST domain                              |
| ITC and RCM compliance registers                    | GST domain                              |
| GST returns and GST reconciliations                 | GST domain                              |
| Chart of accounts and ledger masters                | Accounts Plugin                         |
| General ledger and journal entries                  | Accounts Plugin                         |
| Trial balance and financial statements              | Accounts Plugin                         |
| Tenant identity, authorization and plugin lifecycle | EAOS Core                               |
| Shared forms, tables, shell and navigation          | EAOS shared UI                          |
| Theme and visual template authoring                 | DruChi Studio                           |
| Provider subscriptions and provider credentials     | EAOS platform operations                |

## 3.3 Dependency rules

- GST depends on EAOS Core contracts and platform services.
- Accounts depends on EAOS Core contracts.
- Business applications compose GST and Accounts as required.
- GST must not depend on Commerce, Academy, Hospital, Resort or Trading.
- Accounts must not implement its own competing GST tax calculation
  engine.
- GST and Accounts communicate through versioned contracts, commands,
  events and reconciliation references.
- Application plugins must not query GST private tables directly.
- GST must not query application private tables directly.

------------------------------------------------------------------------

# 4. Tenant, legal entity, GST registration and application model

## 4.1 Required hierarchy

``` mermaid
flowchart TD
    T["EAOS Tenant"]
    T --> LE1["Legal Entity A"]
    T --> LE2["Legal Entity B"]
    LE1 --> R1["GST Registration: Karnataka"]
    LE1 --> R2["GST Registration: Maharashtra"]
    LE2 --> R3["GST Registration: Other State"]
    R1 --> A1["Commerce Instance"]
    R1 --> A2["Hospital Instance"]
    R1 --> A3["Resort Instance"]
    R2 --> A4["Commerce Instance"]
    R2 --> A5["Trading Instance"]
    R3 --> A6["Academy Instance"]
    R1 --> C["Registration-level Compliance Coordinator"]
    R2 --> C
    R3 --> C
```

A tenant may own multiple legal entities. A legal entity may hold
multiple GST registrations. A GST registration may be consumed by
multiple application instances. The registration-to-application
relationship must be explicit and effective-dated.

## 4.2 Registration configuration

Maintain, as applicable:

- Legal entity reference.
- GSTIN and registration state.
- Registration type and status.
- Effective-from and effective-to dates.
- Principal place of business.
- Additional places of business.
- Return frequency and applicable scheme.
- E-invoice applicability configuration.
- E-way bill applicability configuration.
- Authorized signatory/contact references.
- Application-instance mappings.
- Invoice-series mappings where relevant.
- Provider routing and registration credentials held securely by EAOS.

Do not ask the tenant to re-enter registration information in every
application. The GST registration is configured once and selected or
resolved automatically from the application context.

## 4.3 Multiple application use

The same registration can serve Commerce, Hospital and Resort. Each
application publishes its own finalized source documents with unique
source references. The compliance coordinator aggregates those records
for the registration and filing period.

The coordinator must prevent duplicate ingestion using stable source
identity, document version and idempotency key.

------------------------------------------------------------------------

# 5. GST functional capability catalogue

The GST Plugin shall provide the following functional modules. The
precise statutory applicability of each feature depends on the taxpayer,
supply, registration, current law and notifications.

## 5.1 GST registration and legal entity management

Functions:

- Create and maintain legal-entity GST registrations.
- Validate GSTIN structure and state-code consistency.
- Maintain registration status and effective dates.
- Maintain principal and additional business places.
- Map application instances to registrations.
- Configure document series and applicable registration-level policies.
- Maintain registration change history.
- Record registration suspension, cancellation and restoration events
  where relevant.
- Support multiple GSTINs under one tenant/legal entity.

## 5.2 GST configuration

Configuration areas:

- Registration settings.
- Tax determination policy.
- Tax components and rate configuration.
- HSN/SAC reference data.
- Exemption and nil-rated treatment.
- Reverse charge rules.
- ITC policy and classifications.
- E-invoice automation.
- E-way bill automation.
- Provider routing (EAOS-managed, not tenant GSP setup).
- Return periods and filing controls.
- Rounding policy.
- Document series and statutory document settings.
- Application-to-registration mappings.

### Tenant automation defaults

| Setting                    | Default | Behavior when enabled                                                                                        |
|:---------------------------|--------:|--------------------------------------------------------------------------------------------------------------|
| Auto E-Invoice Generation  | `false` | A saved, eligible invoice enters the automatic IRN queue after required validations                          |
| Auto E-Way Bill Generation | `false` | An eligible goods movement enters the automatic EWB queue when required movement/transport data is available |

The two settings are independent. Enabling one must not enable the
other.

Public runtime metadata exposes the capability choices as independent
`EnableEinvoice` and `EnableEwayBill` fields on `gst.registration`.
There is no separate public `gst.configuration` entity. An enabled
capability flag does not start IRN or e-way bill generation and does
not replace the internal automation settings.

Automatic generation must use the same validation, idempotency, retry,
audit and provider handling as manual generation.

## 5.3 HSN/SAC classification

Support:

- Goods HSN and services SAC classification.
- Code, description and classification type.
- Effective dates and source notification/reference.
- Applicable rate-condition references.
- Unit of quantity where required.
- Search and validation.
- Classification version history.
- Application-specific product/service mapping.
- Controlled invoice-line override with permission and reason.

HSN/SAC is a principal classification input, not a complete tax
decision. Conditional rates, exemptions and special treatments must be
represented in rules.

## 5.4 Tax rate and notification management

Every tax rule/rate record should support:

- Classification reference.
- Supply category and conditions.
- Rate components.
- Effective-from and effective-to dates.
- Notification / circular / statutory source reference.
- Geographic or registration context, if applicable.
- Taxpayer or recipient conditions, if applicable.
- Exemption, nil-rate or non-taxable treatment.
- Reverse-charge treatment.
- ITC consequence reference.
- Rule version and approval state.
- Created/approved by and timestamps.

Rate updates must be versioned. They must never silently rewrite
historical posted invoice calculations.

## 5.5 Tax determination engine

The tax determination engine evaluates, as applicable:

1.  Goods or services and HSN/SAC.
2.  Product/service description and classification.
3.  Nature of supply.
4.  Supplier GST registration and location.
5.  Recipient and recipient GST status.
6.  Place of supply.
7.  Supply category (domestic, export, SEZ or other statutory category).
8.  Applicable notification and effective date.
9.  Conditional rate and exemption requirements.
10. Forward charge or reverse charge.
11. Composite/mixed supply treatment.
12. Relevant statutory time-of-supply rules.
13. Rate-change provisions, including Section 14 where applicable.
14. ITC classification and restrictions.

The engine returns a structured determination containing the applicable
tax treatment, components, reasons, rule version and evidence
references.

It must not determine tax solely by comparing supplier and recipient
state codes. Place-of-supply rules must be evaluated for the relevant
transaction type.

## 5.6 Tax calculation engine

Support:

- CGST, SGST, IGST and applicable cess.
- Tax-inclusive and tax-exclusive prices.
- Multiple tax rates on one invoice.
- Line-level and document-level discounts.
- Taxable and non-taxable lines.
- Exempt, nil-rated and zero-rated treatment.
- Composite and mixed supplies where applicable.
- Advances and adjustments.
- Credit notes and debit notes.
- Rounding at configured statutory/financial precision.
- Quantity and unit-of-measure effects.
- RCM calculations.
- Historical rule reproduction.
- Calculation explanation and audit trace.

Each posted invoice line must retain its tax determination snapshot.
Recalculation using a newer rate must not alter a historical posted
document.

### Illustrative calculation

For a taxable intra-state supply with taxable value ₹10,000 and an
illustrative total GST rate of 18%:

| Component     |  Amount |
|:--------------|--------:|
| Taxable value | ₹10,000 |
| CGST 9%       |    ₹900 |
| SGST 9%       |    ₹900 |
| Total tax     |  ₹1,800 |
| Invoice total | ₹11,800 |

For an inter-state supply under the corresponding illustrative
treatment, IGST would be ₹1,800. Actual rate and treatment must be
determined from the applicable law and transaction facts.

## 5.7 Time of supply and rate-change engine

The GST engine must distinguish:

- Document invoice date.
- Application entry/save timestamp.
- Actual supply date or relevant statutory event date.
- Dispatch date.
- Delivery date.
- GRN date.
- Payment receipt/payment date and amount.
- Contractual delivery terms and relevant evidence.
- Statutory time-of-supply result.

For goods, services, reverse charge, vouchers, advances and rate
changes, apply the relevant statutory provision. Rate-change cases must
evaluate Section 14 where applicable, alongside the normal
time-of-supply rules.

Delivery terms such as Ex-Works, customer pickup, FOR destination or
supplier-arranged transport may provide evidence of the transaction
facts. They are not automatic tax-rate selectors.

**Governance prohibition:** Never hardcode `GRN date = tax date`,
`dispatch date = tax date`, `invoice entry date = tax date` or
`payment date = tax date` as a universal rule.

If the available facts are insufficient to determine the legally
relevant date, the engine must return a clear exception asking only for
the missing mandatory information. It must not guess.

### Rate-change example (illustrative)

Assume an applicable notification changes a classification’s rate from
5% to 12% effective 1 October 2026. The engine must:

- Retrieve the rule version applicable to the statutory determination.
- Evaluate the relevant supply, invoice and payment dates under the
  applicable legal provision.
- Apply Section 14 where its conditions are met.
- Store the dates, evidence, selected rule and reasoning.
- Preserve the original determination after later rule updates.

The examples used in design discussions are not a substitute for a
complete statutory decision table validated against current law.
Production rules must be reviewed by a qualified GST practitioner and
tied to exact notifications and effective dates.

## 5.8 GST document compliance

Support applicable document types, including:

- Tax invoice.
- Bill of supply.
- Receipt voucher.
- Refund voucher.
- Payment voucher, where applicable.
- Delivery challan.
- Credit note.
- Debit note.
- Export invoice.
- Self-invoice where legally required.
- Other prescribed documents as rules evolve.

Validate mandatory particulars, document numbering, supplier/recipient
details, HSN/SAC, taxable value, tax components and other applicable
fields.

## 5.9 Input Tax Credit (ITC)

Functions:

- Input CGST, SGST, IGST and cess registers.
- Eligible, ineligible and blocked credit classification.
- Supplier invoice capture.
- GSTR-2A/2B data ingestion and reconciliation.
- ITC eligibility checks.
- ITC reversal and re-availment tracking.
- RCM tax payment and credit tracking.
- Supplier-wise ITC analysis.
- Period-wise ITC summary.
- ITC claimed versus available reconciliation.
- Evidence and reason codes for manual adjustments.

Keep these states distinct:

1.  Supplier invoice captured.
2.  Portal statement record received.
3.  Internal match status.
4.  Legal eligibility assessment.
5.  Credit claimed in a return.
6.  Credit reversed or re-availed.

A supplier invoice must not automatically be treated as eligible ITC.

## 5.10 Reverse Charge Mechanism (RCM)

Functions:

- Identify applicable notified RCM supplies.
- Determine recipient-side liability.
- Calculate applicable tax components.
- Capture required supporting details.
- Generate/track applicable self-invoice or payment voucher
  requirements.
- Post liability through Accounts integration.
- Track payment and eligible ITC separately.
- Include eligible records in return preparation and reconciliation.

RCM must be a statutory rules workflow, not a checkbox that merely
changes tax components.

## 5.11 E-invoice / IRN

Functions:

- Determine e-invoice applicability.
- Validate invoice data against applicable schema/rules.
- Generate provider request.
- Submit to authorized IRP channel through EAOS-managed provider.
- Store IRN, acknowledgement number/date and signed data.
- Store signed QR code data/reference.
- Track cancellation and error outcomes.
- Reconcile uncertain provider responses.
- Print/display required e-invoice details.
- Enforce applicable reporting time limits.
- Maintain immutable submitted document snapshot and version.

## 5.12 E-way bill

Functions:

- Determine e-way bill applicability.
- Validate consignment and movement details.
- Capture transporter, vehicle and transport-document details where
  required.
- Generate and track Part A/Part B as applicable.
- Track EWB number, date and validity.
- Update vehicle/transporter information where permitted.
- Support cancellation, extension and other permitted operations.
- Reconcile provider response and uncertain outcomes.
- Maintain statutory history and movement references.

An invoice does not automatically require an EWB. Applicability must be
determined from current rules, thresholds, exceptions, movement facts
and notifications.

## 5.13 GST returns and filing

Support applicable return/statement workflows, including as relevant:

- GSTR-1.
- GSTR-3B.
- GSTR-2A data.
- GSTR-2B data.
- GSTR-9.
- GSTR-9C.
- GSTR-4.
- CMP-08.
- Other applicable statements, forms and future statutory formats.
- Invoice Management System (IMS) data/workflows where applicable.

Return workflow states must distinguish:

- Data collected.
- Draft prepared.
- Validated.
- Ready for review.
- Submitted/uploaded.
- Filing action completed.
- Filing acknowledgement received.
- Rejected or failed.
- Amended or subsequent-period adjustment.

Preparing or uploading a return must not be represented as filing unless
the statutory system confirms filing.

## 5.14 GST reconciliation

Provide:

- Sales invoices versus GSTR-1.
- Purchase records versus GSTR-2A/2B.
- ITC available versus eligible versus claimed.
- GST tax determination versus Accounts tax ledgers.
- GST liability versus Accounts balances.
- E-invoice records versus application invoices.
- E-way bill records versus dispatch/movement documents.
- Return data versus source transaction records.
- Filed return values versus prepared return snapshots.
- Cross-application registration-level duplicate and omission checks.

Every mismatch must have a reason/status, source reference, owner,
resolution note and audit trail.

## 5.15 GST reports and dashboards

### Dashboard

- Registration-wise GST summary.
- Taxable, exempt, nil-rated and zero-rated outward supplies.
- Output CGST, SGST, IGST and cess.
- Input tax and ITC summary.
- Net estimated liability.
- RCM liability.
- Pending e-invoices.
- E-invoice success/failure.
- Pending e-way bills.
- E-way bill success/failure.
- Return preparation/filing status.
- Reconciliation exceptions.
- Upcoming statutory deadlines.
- Provider integration health.

### Operational reports

- GST sales register.
- GST purchase register.
- HSN/SAC summary.
- Tax-rate-wise sales and purchase.
- GST invoice register.
- Bill of supply register.
- Credit/debit note register.
- Exempt/nil-rated/zero-rated supply report.
- Export/SEZ supply report where applicable.
- RCM register.
- ITC register.
- ITC eligibility and reversal report.
- E-invoice register.
- E-way bill register.
- GST return summary.
- GST liability report.
- Tax ledger reconciliation.
- GSTR-1 versus sales reconciliation.
- GSTR-2B versus purchase reconciliation.
- GST audit trail.
- Batch generation success/failure report.
- Provider error and pending transaction report.
- Registration-wise and application-wise consolidated reports.

Reports must support registration, legal entity, application,
application instance, period, document type and other relevant filters,
subject to permissions.

------------------------------------------------------------------------

# 6. Simplified tenant user experience governance

## 6.1 UX principle

The tenant should not need to understand GST architecture or statutory
provider mechanics to create a normal invoice.

**Capture information once, reuse existing data, calculate automatically
and request additional input only when legally or operationally
necessary.**

Do not expose internal provider interfaces, provider credentials, API
payloads, technical retry IDs or five separate provider configuration
screens to tenants.

## 6.2 Product/service creation

Minimum practical fields:

| Field                | Requirement                                  |
|:---------------------|:---------------------------------------------|
| Product/service type | Goods or Service                             |
| Name                 | Required                                     |
| HSN/SAC              | Required where applicable                    |
| Unit of measurement  | Where applicable                             |
| GST rate/treatment   | Auto-populated from GST rules                |
| ITC classification   | Where relevant to purchase/accounting policy |

The UI should show the derived rate/treatment and allow a controlled
exception only where authorized. Do not ask users to manually calculate
CGST/SGST/IGST.

## 6.3 Purchase invoice

Reuse existing purchase workflow fields:

- Supplier.
- Supplier invoice number.
- Supplier invoice date.
- Items, quantities and prices.
- Existing GRN/receipt information.
- Payment allocation and date from payment workflow.

Do not add a second set of duplicate dates or GST fields if the
application already captures them. Request dispatch, delivery or other
evidence only when needed for statutory determination.

## 6.4 Sales invoice

Reuse existing sales workflow fields:

- Customer.
- Invoice number and invoice date.
- Items, quantities and prices.
- Existing dispatch/delivery information.
- Existing transporter/vehicle data where applicable.

GST calculates automatically from product/service classification,
registration, recipient, place of supply and applicable rules.

## 6.5 Invoice edit policy

There shall be no mandatory tenant-facing statuses named Draft, Saved,
Confirmed or Ready for GST merely to support statutory generation.

Normal behavior:

1.  Tenant creates an invoice.
2.  Tenant saves it using the normal application workflow.
3.  The saved invoice is eligible for applicable GST processing.
4.  Tenant may edit it while no statutory IRN/EWB has been generated,
    subject to normal application controls and statutory deadlines.
5.  When a statutory document has been generated, the application warns
    before edit and enforces the applicable statutory correction path.

The invoice’s ordinary save state must not be confused with statutory
registration state.

The application must maintain internal processing state, document
version and compliance status without burdening the tenant with
unnecessary lifecycle statuses.

## 6.6 E-invoice and E-way bill configuration

Tenant-facing GST configuration exposes two independent options:

- Auto E-Invoice Generation — default OFF.
- Auto E-Way Bill Generation — default OFF.

No tenant GSP/ASP account configuration is required. EAOS manages
provider subscriptions, routing, credentials and platform operations.

## 6.7 Bulk generation entry point

In the Sales List View, provide an action icon with exact tooltip:

- `Generate Bulk e-invoice`

Provide the corresponding e-way bill action in the relevant
Sales/Dispatch List View.

The list action should launch a concise selection workflow:

1.  Select date range.
2.  Optionally select invoice series.
3.  Optionally enter starting and ending invoice numbers.
4.  Optionally enter comma-separated invoice numbers.
5.  Preview eligible invoices.
6.  Confirm.
7.  Show progress and final report.

The date range should default to invoice date unless the tenant
explicitly chooses another supported date basis. Invoice number filters
must be interpreted within the selected series where series is enabled.
When filters are combined, their AND/OR behavior must be explicit and
predictable; date range applies to the selected number set.

Do not force tenants to fill every filter. Partial filter input is
allowed; at least one safe selection criterion and a valid registration
context are required.

## 6.8 Bulk preview

Show:

- Invoice number and date.
- Customer and GSTIN.
- Registration.
- Taxable value and tax summary.
- Total.
- Current IRN/EWB status.
- Eligibility/validation result.

Show excluded documents with concise reasons, such as already generated,
cancelled, not applicable, missing registration or not eligible.

## 6.9 Bulk result

Show totals for:

- Selected.
- Eligible.
- Successful.
- Validation failures.
- Provider failures.
- Outcome unknown / awaiting reconciliation.
- Skipped/excluded.

Provide invoice-wise errors and a retry-failed action. Retry must not
resubmit successful or uncertain records without reconciliation.

------------------------------------------------------------------------

# 7. Manual and automatic e-invoice / e-way bill architecture

## 7.1 Invoice lifecycle

``` mermaid
flowchart TD
    A["Tenant creates invoice"] --> B["Save invoice"]
    B --> C["Invoice remains editable"]
    C --> D{"Applicable statutory processing?"}
    D -->|No| E["No IRN/EWB action"]
    D -->|Yes| F{"Automation enabled?"}
    F -->|Auto OFF| G["Available for manual bulk action"]
    F -->|Auto ON| H["Enter automatic processing queue"]
    G --> I["Preview and tenant confirmation"]
    I --> J["Validate and submit"]
    H --> J
    J --> K{"Provider outcome"}
    K -->|Success| L["Persist IRN/EWB and snapshot"]
    K -->|Validation error| M["Show errors; tenant corrects invoice"]
    K -->|Transport uncertain| N["Reconcile provider outcome"]
    M --> O["Retry corrected document"]
    N --> P{"Existing statutory document found?"}
    P -->|Yes| L
    P -->|No| O
```

The system may use internal processing statuses, but must not add
unnecessary invoice statuses to the normal tenant workflow.

## 7.2 Manual bulk e-invoice workflow

1.  Tenant selects `Generate Bulk e-invoice` from Sales List View.
2.  Tenant enters a date range and optional series/number filters.
3.  Commerce selects saved, non-cancelled, eligible invoices for the
    applicable registration.
4.  Exclude invoices with an existing successful IRN.
5.  Show preview and excluded-document reasons.
6.  Tenant confirms the batch.
7.  Persist the batch and immutable selection/version snapshot.
8.  Revalidate each invoice immediately before submission.
9.  Submit each eligible invoice using the configured EAOS provider
    route.
10. On success, save IRN, acknowledgement data, signed QR data and
    statutory snapshot.
11. On validation/provider failure, save every error and continue to the
    next invoice.
12. Reconcile uncertain outcomes before retry.
13. Display final success/failure/pending summary.
14. Allow retry of corrected eligible failures.

## 7.3 Manual bulk e-way bill workflow

Use the same batch architecture and selection approach, with
movement-specific eligibility and required transport details.

The system must not invent dispatch, transporter, vehicle, distance or
transport-document data. If required information is absent, show a
specific actionable error.

Support permitted Part A/Part B, vehicle update, cancellation, extension
and other provider-supported statutory operations.

## 7.4 Bulk filters

Batch filter model:

- GST registration.
- Invoice date from/to.
- Invoice series (optional).
- Starting invoice number (optional).
- Ending invoice number (optional).
- Explicit comma-separated invoice numbers (optional).
- Additional application context where required.

Date ranges of 15 or 20 days must be supported. EAOS must not impose an
arbitrary 7-day or 15-day selection limit.

The system must separately validate statutory reporting time limits and
highlight records approaching or exceeding them. Selection capability
does not extend a statutory deadline.

## 7.5 Batch persistence and statuses

Batch statuses:

- Created.
- Previewed.
- Awaiting Confirmation.
- Queued.
- Processing.
- Completed.
- Completed With Errors.
- Awaiting Reconciliation.
- Failed.
- Cancelled.

Item statuses:

- Pending.
- Validating.
- Validation Failed.
- Submitted.
- Successfully Generated.
- Provider Error.
- Outcome Unknown.
- Retry Pending.
- Already Generated.
- Skipped.

Suggested entities:

| Entity                        | Responsibility                                  |
|:------------------------------|:------------------------------------------------|
| `GstGenerationBatch`          | Batch header, type, filter and aggregate status |
| `GstGenerationBatchItem`      | One selected source document                    |
| `GstGenerationAttempt`        | Every processing attempt                        |
| `GstGenerationError`          | Validation and provider error details           |
| `GstStatutoryDocument`        | IRN/EWB statutory document record               |
| `GstStatutoryDocumentVersion` | Immutable submitted document snapshot           |
| `GstGenerationAudit`          | User, confirmation and processing history       |
| `GstAutomationConfiguration`  | Independent automation options                  |

## 7.6 Invoice synchronization

On successful statutory generation, update the application invoice’s GST
compliance read model with the relevant references and status:

- IRN.
- IRN generation timestamp.
- Acknowledgement number/date.
- Signed QR data or secure reference.
- E-way bill number/date/validity.
- IRN/EWB status.
- GST statutory document reference.
- Submitted invoice version.
- Originating batch reference.

The GST Plugin remains the authoritative owner of the full statutory
response and document snapshot. The application invoice stores
synchronized fields/references for display, printing and operational
use.

Use an outbox/event or authenticated callback to update the invoice read
model. Do not make the GST Plugin write directly into the Sales Plugin’s
table.

## 7.7 Edit warning and statutory correction

Before editing an invoice with an IRN or EWB, show a clear warning.

The system must:

- Identify which statutory document exists.
- Explain that ordinary editing cannot silently change the registered
  document.
- Apply current statutory cancellation/amendment/credit-note/debit-note
  procedures as appropriate.
- Retain the original submitted version.
- Record the user, reason, operation, provider response and timestamp.
- Prevent unauthorized alteration of statutory fields.

An EWB may have its own amendment, cancellation and validity rules. Do
not assume that editing the invoice automatically cancels or replaces an
EWB.

## 7.8 Retry and uncertain outcomes

A provider timeout does not prove that the provider rejected the
request. The provider may have generated the statutory document and the
response may have been lost.

Therefore:

- Assign a stable idempotency key to each source document/version and
  operation.
- Store provider request identifiers and correlation IDs.
- Query/reconcile provider status after uncertain outcomes where
  supported.
- Do not blindly resubmit uncertain requests.
- Retry only after confirming no statutory document already exists.
- Keep each attempt immutable and auditable.

Process batches with bounded concurrency, provider rate limits and
durable background jobs. A failure on one invoice must not stop
processing the remaining independent invoices.

------------------------------------------------------------------------

# 8. Provider architecture: EAOS-managed GSP/ASP services

## 8.1 Commercial and operational ownership

Tenants are not expected to own GSP/ASP accounts.

EAOS shall:

- Subscribe to and manage approved GSP/ASP/provider services.
- Maintain provider contracts and commercial arrangements.
- Secure provider credentials and certificates.
- Manage provider onboarding and production access.
- Route eligible tenant registrations through EAOS-managed integrations.
- Monitor quotas, provider availability, rate limits and costs.
- Manage provider failover where contractually and technically
  permitted.
- Expose provider-neutral tenant workflows.

Provider subscription cost allocation or packaging is an EAOS commercial
decision. It must not leak provider-specific complexity into normal
tenant GST screens.

## 8.2 Avoid five mandatory tenant/provider configurations

The earlier list of five interfaces represented possible capability
boundaries, not five tenant configuration screens or five provider
subscriptions.

Recommended public-facing internal abstraction:

- `IGstServiceProvider`

The adapter may implement several capabilities. Internally, EAOS may use
smaller capability contracts when useful, for example e-invoice, e-way
bill, returns or data exchange. These are optional implementation
boundaries, not mandatory separate provider accounts.

A single approved provider may support several capabilities. Conversely,
EAOS may route different capabilities to different providers if
contracts, availability and regulatory authorization permit.

## 8.3 Provider architecture

``` mermaid
flowchart TD
    GST["EAOS GST Domain Services"]
    ROUTER["Provider Router / Capability Resolver"]
    CONTRACT["IGstServiceProvider"]
    P1["Approved Provider Adapter A"]
    P2["Approved Provider Adapter B"]
    MOCK["Sandbox / Test Provider"]
    SEC["EAOS Credential Vault"]
    MON["Provider Health, Quota and Cost Monitoring"]
    GOV["IRP / E-Way Bill / GST Portal Channels"]

    GST --> ROUTER
    ROUTER --> CONTRACT
    CONTRACT --> P1
    CONTRACT --> P2
    CONTRACT --> MOCK
    P1 --> GOV
    P2 --> GOV
    SEC --> P1
    SEC --> P2
    MON --> ROUTER
```

Provider adapters must normalize provider-specific requests, responses,
errors, status queries and cancellation/update operations into EAOS
contracts.

## 8.4 Suggested provider contract capabilities

The exact contract should be finalized during implementation, but it
should cover capability discovery and operations such as:

- Validate e-invoice request.
- Generate e-invoice.
- Get e-invoice status.
- Cancel e-invoice where permitted.
- Generate e-way bill.
- Get e-way bill status.
- Update vehicle/transport details where permitted.
- Cancel/extend e-way bill where permitted.
- Submit or exchange return data where authorized.
- Retrieve supported GST data where authorized.
- Normalize provider errors.
- Report provider health and capability availability.

Do not assume every provider supports every operation or that a provider
API is equivalent to direct government portal access. Validate provider
authorization, API coverage, version, contractual terms and statutory
channel for every capability.

## 8.5 Provider security

- Store credentials in an encrypted EAOS-managed secret store.
- Scope credentials to the relevant provider, environment and
  registration where required.
- Never expose secrets to application frontends.
- Rotate credentials and record rotation events.
- Audit provider access and operations.
- Separate sandbox and production credentials.
- Apply least-privilege access.
- Protect taxpayer and invoice data in transit and at rest.

------------------------------------------------------------------------

# 9. GST–Accounts integration

## 9.1 Responsibility boundary

GST determines tax. Accounts records the financial impact.

| Responsibility               | GST                                    | Accounts                          |
|:-----------------------------|:---------------------------------------|:----------------------------------|
| GST rate and treatment       | Owner                                  | Consumer                          |
| Tax calculation              | Owner                                  | Consumer                          |
| Statutory invoice validation | Owner                                  | —                                 |
| GST liability determination  | Owner                                  | Ledger posting                    |
| Tax ledger master            | Reference/mapping                      | Owner                             |
| Journal creation             | Supplies posting instruction/reference | Owner                             |
| Receivables/payables         | —                                      | Owner                             |
| Trial balance                | Reconciliation consumer                | Owner                             |
| Financial statements         | —                                      | Owner                             |
| GST returns                  | Owner                                  | Supplies accounting balances/data |
| GST tax reconciliation       | Owner                                  | Supplies ledger balances          |

## 9.2 Example sales posting

Illustrative intra-state invoice:

| Account             |   Debit |  Credit |
|:--------------------|--------:|--------:|
| Customer receivable | ₹11,800 |       — |
| Sales revenue       |       — | ₹10,000 |
| Output CGST         |       — |    ₹900 |
| Output SGST         |       — |    ₹900 |

GST provides tax component and accounting classification references.
Accounts owns journal creation and ledger balances.

## 9.3 Integration rules

- Use versioned commands/events.
- Include tenant, legal entity, registration, application, instance,
  source document and document-version references.
- Use idempotency keys.
- Use transactional outbox/inbox.
- Preserve source-to-journal correlation.
- Handle posting rejection and replay.
- Reconcile GST tax subledger with Accounts ledger.
- Never let GST directly insert journal rows into Accounts tables.
- Never let Accounts independently recalculate GST.

## 9.4 Suggested integration events

| Event                                 | Publisher                               |
|:--------------------------------------|:----------------------------------------|
| `GstDeterminationRequested`           | Application                             |
| `GstDeterminationCompleted`           | GST                                     |
| `SalesInvoiceSaved`                   | Sales                                   |
| `PurchaseInvoiceSaved`                | Purchase                                |
| `InvoiceStatutoryProcessingRequested` | Application / GST workflow              |
| `GstIrnGenerated`                     | GST                                     |
| `GstIrnGenerationFailed`              | GST                                     |
| `GstEWayBillGenerated`                | GST                                     |
| `GstEWayBillGenerationFailed`         | GST                                     |
| `GstStatutoryDocumentCancelled`       | GST                                     |
| `AccountingPostingRequested`          | Application / integration orchestration |
| `AccountingPostingCompleted`          | Accounts                                |
| `AccountingPostingFailed`             | Accounts                                |
| `GstReturnPrepared`                   | GST                                     |
| `GstReturnFiled`                      | GST                                     |
| `GstReconciliationCompleted`          | GST                                     |

Event names and payload schemas must be versioned and registered in the
EAOS event catalogue.

------------------------------------------------------------------------

# 10. Application integration contracts

## 10.1 Common application inputs

Applications should provide the data they already own:

- Tenant and application-instance identifiers.
- Legal entity and GST registration reference.
- Source document type, ID and version.
- Invoice/document number and date.
- Supplier and recipient details.
- Supplier and recipient locations/GSTINs where applicable.
- Line descriptions, quantities, values and HSN/SAC references.
- Discounts and charges.
- Supply and movement information already captured.
- Payment references/dates where relevant and available.
- Transaction type and business context.

GST should resolve or reuse registration and master data where possible.
It must not require applications to duplicate GST configuration.

## 10.2 Common GST services

Proposed service/API capability groups:

| Service group            | Example operations                                         |
|:-------------------------|:-----------------------------------------------------------|
| Registration             | Resolve registration, list registrations, validate mapping |
| Classification           | Search HSN/SAC, validate classification                    |
| Tax determination        | Determine tax for document/line                            |
| Tax calculation          | Calculate invoice/line tax                                 |
| Tax snapshot             | Persist/retrieve determination snapshot                    |
| Compliance applicability | Check e-invoice/EWB applicability                          |
| E-invoice                | Generate, status, cancel where permitted                   |
| E-way bill               | Generate, status, update/cancel/extend where permitted     |
| Batch                    | Preview, create, confirm, status, retry eligible failures  |
| ITC                      | Import, match, classify, reconcile                         |
| RCM                      | Determine, calculate, track liability                      |
| Returns                  | Prepare, validate, submit/track where authorized           |
| Reconciliation           | Start, retrieve, resolve mismatch                          |
| Reports                  | Registration/application/period report queries             |
| Audit                    | Retrieve authorized operation history                      |

Exact REST route names, DTOs, API versioning and command schemas are
implementation deliverables, not assumed existing APIs.

## 10.3 Illustrative tax determination request

``` json
{
  "tenantId": "tenant-001",
  "applicationCode": "DRUCHI_COMMERCE",
  "applicationInstanceId": "commerce-001",
  "legalEntityId": "legal-entity-001",
  "gstRegistrationId": "gst-registration-001",
  "sourceDocument": {
    "type": "SalesInvoice",
    "id": "invoice-001",
    "version": 3,
    "number": "INV-1001",
    "date": "2026-12-14"
  },
  "supplier": {
    "gstin": "supplier-gstin",
    "locationRef": "supplier-location"
  },
  "recipient": {
    "gstin": "recipient-gstin",
    "locationRef": "recipient-location"
  },
  "lines": [
    {
      "lineId": "1",
      "description": "Example product",
      "classificationCode": "HSN-REFERENCE",
      "quantity": 1,
      "taxableValue": 10000
    }
  ]
}
```

This is an illustrative contract, not an existing EAOS API or valid GST
filing payload.

## 10.4 Illustrative determination response

``` json
{
  "determinationId": "determination-001",
  "sourceDocumentVersion": 3,
  "status": "Determined",
  "supplyCategory": "Domestic",
  "taxTreatment": "Taxable",
  "taxableValue": 10000,
  "components": [
    {
      "type": "CGST",
      "rate": 9,
      "amount": 900
    },
    {
      "type": "SGST",
      "rate": 9,
      "amount": 900
    }
  ],
  "totalTax": 1800,
  "grandTotal": 11800,
  "ruleSetVersion": "GST-RULESET-VERSION",
  "effectiveRuleReference": "NOTIFICATION-REFERENCE",
  "explanationCode": "INTRA_STATE_TAXABLE_SUPPLY"
}
```

Production responses must include validation messages, rounding policy,
currency, relevant statutory dates, evidence references, rule IDs and a
reproducible calculation trace.

------------------------------------------------------------------------

# 11. Database architecture and ownership

## 11.1 Database strategy

EAOS uses separate SQL Server databases per tenant/application instance.
The GST Plugin must respect that isolation model.

Recommended approach:

1.  Each application instance installing GST receives its own `gst`
    schema for local tax configuration references, determination
    snapshots, document references and local processing records as
    required.
2.  The registration-level Compliance Coordinator uses a separately
    owned, isolated data store for cross-application aggregation, filing
    coordination and registration-level jobs.
3.  Application source documents remain in their owning application
    databases.
4.  Accounts data remains in the Accounts database/schema.
5.  Cross-instance synchronization uses authenticated APIs and durable
    events.
6.  No shared database table is directly writable by multiple plugin
    owners.

The exact placement of tenant-wide legal entity and registration master
data must be resolved with EAOS provisioning and ownership. A single
authoritative owner is required; local application copies, if needed,
are read models/cache only.

## 11.2 Suggested GST schema catalogue

| Table/entity                  | Purpose                                                           |
|:------------------------------|:------------------------------------------------------------------|
| `GstLegalEntityRef`           | Legal entity reference owned by authoritative platform/GST domain |
| `GstRegistration`             | GST registration                                                  |
| `GstRegistrationAddress`      | Registration places                                               |
| `GstRegistrationApplication`  | Registration-to-application mapping                               |
| `GstRegistrationSeries`       | Registration/document-series mapping                              |
| `GstConfiguration`            | Internal registration currency and rounding; not a public runtime entity |
| `GstAutomationConfiguration`  | Auto-generation settings                                          |
| `GstClassification`           | HSN/SAC classification                                            |
| `GstClassificationVersion`    | Classification history                                            |
| `GstTaxCode`                  | Tax treatment code                                                |
| `GstTaxComponent`             | CGST/SGST/IGST/cess etc.                                          |
| `GstRate`                     | Effective-dated rate                                              |
| `GstNotificationReference`    | Statutory source reference                                        |
| `GstRule`                     | Tax rule                                                          |
| `GstRuleCondition`            | Conditional rule criteria                                         |
| `GstRuleVersion`              | Version history                                                   |
| `GstDetermination`            | Document-level determination                                      |
| `GstDeterminationLine`        | Line-level determination                                          |
| `GstDeterminationEvidence`    | Date/context/evidence used                                        |
| `GstTaxSnapshot`              | Immutable calculation snapshot                                    |
| `GstDocumentReference`        | Application source document reference                             |
| `GstStatutoryDocument`        | IRN/EWB statutory record                                          |
| `GstStatutoryDocumentVersion` | Submitted immutable snapshot                                      |
| `GstGenerationBatch`          | Batch header                                                      |
| `GstGenerationBatchItem`      | Batch invoice item                                                |
| `GstGenerationAttempt`        | Attempt history                                                   |
| `GstGenerationError`          | Error detail                                                      |
| `GstItcRegister`              | ITC records                                                       |
| `GstItcMatch`                 | Portal/source match                                               |
| `GstRcmRegister`              | Reverse charge records                                            |
| `GstReturn`                   | Return period and status                                          |
| `GstReturnSnapshot`           | Prepared return snapshot                                          |
| `GstReturnLine`               | Return data                                                       |
| `GstReconciliation`           | Reconciliation job/result                                         |
| `GstReconciliationItem`       | Mismatch record                                                   |
| `GstIntegrationLog`           | Provider interaction metadata                                     |
| `GstAuditLog`                 | Audit history                                                     |

This is a logical catalogue. Physical tables may be split or combined
after detailed schema design, provided ownership, auditability,
versioning and isolation are preserved.

## 11.3 Registration-level coordinator data

The coordinator may own:

- Registration-to-source mappings.
- Cross-application ingestion checkpoints.
- Source document identity/version references.
- Registration-period aggregation snapshots.
- Return preparation and filing state.
- Batch orchestration across source instances.
- Provider operation references and status.
- Registration-level reconciliation results.
- Filing locks and approval history.

It must not own duplicate operational invoices or become a second
general ledger.

## 11.4 Required common columns

Where applicable, records should include:

- Tenant ID (preserve EAOS string tenant identifiers).
- Legal entity ID.
- GST registration ID.
- Application code.
- Application instance ID.
- Source plugin/document ID.
- Source document version.
- Created/updated timestamps.
- Created/updated by.
- Correlation ID.
- Idempotency key.
- Record status.
- Concurrency token.

Do not convert existing string tenant identifiers to GUIDs as part of
GST implementation.

------------------------------------------------------------------------

# 12. Security, authorization and audit

## 12.1 Authorization

Use EAOS role-based authorization and existing identity isolation.

Suggested permissions:

- `GST.Registration.View`
- `GST.Registration.Manage`
- `GST.Configuration.View`
- `GST.Configuration.Manage`
- `GST.TaxRules.View`
- `GST.TaxRules.Manage`
- `GST.InvoiceCompliance.View`
- `GST.EInvoice.Generate`
- `GST.EInvoice.Cancel`
- `GST.EWayBill.Generate`
- `GST.EWayBill.Update`
- `GST.EWayBill.Cancel`
- `GST.Return.Prepare`
- `GST.Return.Approve`
- `GST.Return.File`
- `GST.ITC.View`
- `GST.ITC.Manage`
- `GST.Reconciliation.View`
- `GST.Reconciliation.Resolve`
- `GST.Reports.View`
- `GST.Audit.View`
- `GST.ProviderOperations.Manage` (EAOS platform operations only)

Use separation of duties for sensitive actions such as tax-rule
approval, filing, cancellation and credential administration.

## 12.2 Audit requirements

Audit:

- GST registration changes.
- Tax rule/rate changes and approvals.
- Classification overrides.
- Tax determination overrides.
- Invoice statutory submission.
- IRN/EWB generation and cancellation.
- Batch selection and confirmation.
- Retry and reconciliation.
- Return preparation, approval and filing.
- ITC classification and adjustments.
- Provider credential/configuration changes.
- Access to sensitive provider and taxpayer information.

Audit records must be append-only or tamper-evident under the EAOS audit
architecture.

## 12.3 Data protection

- Encrypt data in transit and at rest.
- Store provider credentials in a secret store.
- Do not log credentials, authentication tokens or unnecessary personal
  data.
- Restrict access by tenant, legal entity, registration and role.
- Apply retention and deletion policies consistent with statutory
  obligations.
- Protect exports and downloaded statutory reports.
- Record administrative access to production provider operations.

------------------------------------------------------------------------

# 13. Offline-first and resilience

EAOS applications may operate offline. GST must distinguish local
business operations from online statutory actions.

## 13.1 Offline capabilities

Where synchronized rule data is available, applications may:

- Resolve known classifications.
- Calculate using cached, versioned tax rules.
- Save invoice tax snapshots.
- Queue eligible statutory operations.
- Display pending synchronization status.
- Retry after connectivity returns.

## 13.2 Online-only or provider-dependent capabilities

**All GSP/ASP calls must execute on EAOS-controlled server
infrastructure.** A tenant browser, Tauri desktop client or mobile
client must never call a GSP/ASP API directly and must never contain
provider credentials, certificates or secrets.

The tenant client calls an authenticated EAOS API. EAOS authorizes the
tenant and GST registration, persists a durable job, and invokes the
EAOS-managed provider adapter from a server-side worker. The provider
call is server-to-server.

``` mermaid
sequenceDiagram
    participant UI as Tenant Client
    participant API as EAOS GST API
    participant Worker as EAOS Server Worker
    participant GSP as EAOS-managed GSP/ASP
    participant Portal as IRP / EWB / GST Portal
    UI->>API: Request statutory operation
    API->>API: Authorize and persist job
    API-->>UI: Queued / accepted
    Worker->>API: Load job and server-side credentials
    Worker->>GSP: Server-to-server request
    GSP->>Portal: Authorized statutory request
    Portal-->>GSP: Statutory response
    GSP-->>Worker: Provider response
    Worker->>API: Persist result and audit
    UI->>API: Retrieve status
    API-->>UI: Result / actionable error
```

The following require tenant connectivity to EAOS and server
connectivity from EAOS to the provider/statutory channel: IRN
generation, EWB generation and updates, return submission/filing, live
portal status verification, and live portal data retrieval.

Offline clients may save invoices and calculate using synchronized,
versioned tax rules where supported. They may queue statutory work, but
must show it as pending. EAOS must never show IRN/EWB generated, return
filed or portal-verified until an authoritative provider/statutory
response has been received and persisted. Provider calls must not be
made from the tenant client.

## 13.3 Resilience controls

- Durable background jobs.
- Transactional outbox/inbox.
- Idempotency.
- Bounded retries with backoff.
- Dead-letter queues.
- Provider circuit breaker and rate limiting.
- Uncertain-outcome reconciliation.
- Batch resume after restart.
- No duplicate statutory submissions.
- Monitoring and alerting.

------------------------------------------------------------------------

# 14. Application-specific integration

## 14.1 DruChi Commerce

- Product HSN classification.
- Sales and purchase tax.
- GST invoices and bill of supply.
- Credit/debit notes.
- Discounts and promotions.
- ITC and RCM.
- E-invoice and EWB.
- GST returns and reconciliation.
- Dispatch and stock-movement linkage.

## 14.2 DruChi Academy

- Admission and fee invoices.
- Tuition and other education-related services.
- Hostel, transport and other services.
- Advance fees and refunds.
- Exempt and taxable treatment.
- Credit/debit notes and accounting integration.

Exemption must be based on the actual supply and applicable statutory
conditions. Do not assume all education-related revenue is exempt.

## 14.3 DruChi Hospital

- Patient billing.
- Consultation and treatment services.
- Room/bed charges.
- Pharmacy goods.
- Diagnostics and other services.
- Insurance/TPA billing context.
- Exempt and taxable supply separation.

Healthcare exemptions must be evaluated against applicable definitions
and conditions. Pharmacy and other independent supplies may require
different treatment.

## 14.4 DruChi Resort

- Room accommodation.
- Restaurant and food services.
- Banquet and event services.
- Spa and other facilities.
- Packages and composite/mixed supplies.
- Advances and refunds.
- Different service classifications and applicable rate conditions.

## 14.5 DruChi Trading

- B2B/B2C trading.
- Interstate and intrastate supplies.
- Purchase and sales returns.
- Stock transfers where relevant.
- E-invoice and EWB.
- ITC and supplier reconciliation.

Applications provide their operational context. The universal GST engine
determines the statutory treatment.

------------------------------------------------------------------------

# 15. Subscription and entitlement governance

GST capabilities must integrate with EAOS feature-level subscription
entitlements.

Illustrative packaging (commercial policy subject to owner approval):

| Capability                                   | Possible entitlement |
|:---------------------------------------------|:---------------------|
| Basic tax determination/calculation          | Core                 |
| GST invoice compliance                       | Core                 |
| Standard GST reports                         | Core                 |
| ITC and RCM management                       | Advanced             |
| E-invoice integration                        | Advanced             |
| E-way bill integration                       | Advanced             |
| Return preparation/automation                | Premium              |
| Multi-application registration consolidation | Enterprise           |

Entitlements must be enforced in backend APIs and frontend UI, including
offline-aware entitlement snapshots. A hidden button is not sufficient
authorization.

Statutory obligations are not changed by subscription level. EAOS
packaging must not imply that a tenant is legally exempt from a
compliance obligation because a feature is not subscribed. Provide a
clear capability/upgrade/alternative process consistent with product
policy.

Provider usage costs and EAOS subscription billing must be handled
separately from tax calculations.

------------------------------------------------------------------------

# 16. Monitoring and operational administration

EAOS platform operations should monitor:

- Provider availability and latency.
- API success/failure rates.
- Provider quotas and rate limits.
- Provider subscription/credential expiry.
- Pending and uncertain statutory operations.
- Batch duration and backlog.
- E-invoice/EWB failures.
- Return submission failures.
- Registration synchronization failures.
- Reconciliation exceptions.
- Rule update publication and approval.
- Background worker health.
- Cross-application ingestion lag.

Provide operational dashboards for EAOS support staff, with tenant
isolation and controlled support access.

------------------------------------------------------------------------

# 17. Statutory source and rule governance

GST law and portal specifications change. The architecture must not
treat a static document or manually entered rate as permanently
authoritative.

## 17.1 Rule source hierarchy

Use, as applicable:

1.  Acts and rules as officially published and amended.
2.  Official Gazette notifications.
3.  CBIC circulars and official clarifications.
4.  GSTN/IRP/E-way bill system advisories and schema specifications.
5.  Authorized provider technical documentation for integration
    behavior.
6.  Qualified GST practitioner/legal review for interpretation and
    operational policy.

## 17.2 Rule change lifecycle

``` mermaid
flowchart TD
    A["Statutory source / notification identified"] --> B["Rule impact analysis"]
    B --> C["Draft rule and effective dates"]
    C --> D["GST practitioner / authorized review"]
    D --> E{"Approved?"}
    E -->|No| F["Revise or reject"]
    F --> C
    E -->|Yes| G["Automated regression tests"]
    G --> H{"Tests pass?"}
    H -->|No| F
    H -->|Yes| I["Publish versioned rule set"]
    I --> J["Synchronize to tenant instances"]
    J --> K["Audit and monitor"]
```

Every published rule must retain source reference, effective dates,
author, approver, test evidence and version.

## 17.3 Legal validation disclaimer

This architecture defines software behavior and governance. It does not
replace professional tax advice. Production tax rules, rate tables,
exemptions, time-of-supply decision tables, e-invoice applicability and
return formats must be validated against current official sources and
reviewed by a qualified GST practitioner before release.

------------------------------------------------------------------------

# 18. Testing and acceptance criteria

## 18.1 Tax engine tests

- HSN/SAC classification and invalid classification.
- Effective-dated rates before, on and after effective date.
- Conditional rates and exemptions.
- Intra-state and inter-state place-of-supply cases.
- Goods and services time-of-supply cases.
- Section 14 rate-change cases.
- Reverse charge.
- Inclusive/exclusive pricing.
- Discounts and multiple tax rates.
- Rounding.
- Credit/debit notes and advances.
- Historical determination reproducibility.
- Missing/contradictory evidence must return an actionable exception,
  not a guessed rate.

All statutory decision tables must have practitioner-reviewed expected
results and references to the exact rule/notification.

## 18.2 Bulk e-invoice tests

- Date range of 15 and 20 days.
- Invoice number range.
- Comma-separated invoice numbers.
- Combined filters and series handling.
- Exclusion of already generated IRNs.
- Exclusion of cancelled/ineligible invoices.
- Preview and confirmation.
- Invoice changed after preview.
- Validation failure continues to next invoice.
- Provider error continues to next invoice.
- Provider timeout and uncertain outcome.
- No duplicate IRN submission.
- Success/failure report.
- Corrected failed invoice retry.
- Successful invoices never reprocessed.
- Restart/resume of batch.
- Reporting deadline warning.

## 18.3 Bulk e-way bill tests

- Eligibility and exemption conditions.
- Missing transport details.
- Part A/Part B workflow.
- Transporter/vehicle updates.
- Cancellation and validity.
- Provider failure and uncertain outcome.
- Retry without duplicate statutory document.
- Batch reporting and audit.

## 18.4 Accounts tests

- Sales journal mapping.
- Purchase journal mapping.
- Input/output tax ledger mapping.
- RCM liability and credit handling.
- Duplicate event delivery.
- Accounts posting rejection and replay.
- GST-to-GL reconciliation.
- No direct table access.

## 18.5 Multi-application tests

- One registration used by multiple application instances.
- Multiple GST registrations under one legal entity.
- Multiple legal entities under one tenant.
- Registration-level aggregation.
- Duplicate source event prevention.
- Missing event recovery.
- Cross-application period reconciliation.
- Tenant isolation.
- Application-instance isolation.

## 18.6 UX tests

- Normal invoice creation requires no duplicate GST inputs.
- HSN/SAC selection automatically resolves available treatment.
- Only genuinely mandatory missing facts are requested.
- Bulk action is discoverable from Sales List View.
- Preview is understandable to a non-technical tenant.
- Failure messages explain what to correct.
- Provider credentials and internal provider configuration are not
  exposed.
- IRN/EWB edit warning appears when applicable.

## 18.7 Release acceptance

A GST release is not complete until:

- Architecture and ownership boundaries are verified.
- Database migrations and rollback/recovery are tested.
- Statutory rule test cases are approved.
- Security and tenant isolation tests pass.
- Provider sandbox and production certification/authorization
  requirements are met.
- Failure and uncertain-outcome handling is demonstrated.
- Accounts reconciliation passes.
- Application integration tests pass.
- User acceptance testing is completed.
- Operational monitoring and support procedures exist.

------------------------------------------------------------------------

# 19. Implementation workstream

Recommended workstream: **EAOS-IMPLEMENTATION-023 — Universal GST Plugin
& Multi-Application GST Architecture**.

| Task  | Scope                                                              |
|:------|:-------------------------------------------------------------------|
| 023-A | Architecture and governance specification                          |
| 023-B | GST Plugin foundation, manifest and contracts                      |
| 023-C | GST database schema and migrations                                 |
| 023-D | Legal entity, GST registration and application mapping             |
| 023-E | HSN/SAC and statutory reference master                             |
| 023-F | Effective-dated rules and notification management                  |
| 023-G | Tax determination, time-of-supply and calculation engine           |
| 023-H | GST–Accounts integration                                           |
| 023-I | Commerce sales/purchase GST integration                            |
| 023-J | Registration-level compliance coordinator                          |
| 023-K | E-invoice provider integration and bulk generation                 |
| 023-L | E-way bill provider integration and bulk generation                |
| 023-M | ITC, RCM, returns and reconciliation                               |
| 023-N | GST dashboards, reports and audit                                  |
| 023-O | Academy, Hospital, Resort and Trading integration                  |
| 023-P | Offline processing, security, subscriptions and regression testing |

Tasks must be broken down into implementation tickets with repository
paths, acceptance criteria, dependencies and test evidence before
execution.

------------------------------------------------------------------------

# 20. Mandatory governance requirements

The following requirements are mandatory unless formally amended by the
owner.

| ID          | Requirement                                                                                      |
|:------------|:-------------------------------------------------------------------------------------------------|
| GST-REQ-001 | One independent universal EAOS GST Plugin                                                        |
| GST-REQ-002 | GST and Accounts remain independent                                                              |
| GST-REQ-003 | GST owns tax determination, tax calculation and statutory compliance                             |
| GST-REQ-004 | Accounts owns general ledger and journal entries                                                 |
| GST-REQ-005 | Applications own operational source documents                                                    |
| GST-REQ-006 | One GST registration may serve multiple applications/instances                                   |
| GST-REQ-007 | Registration-level compliance consolidation                                                      |
| GST-REQ-008 | No direct cross-plugin private-table access                                                      |
| GST-REQ-009 | HSN/SAC alone must not determine complete tax treatment                                          |
| GST-REQ-010 | Effective-dated, versioned statutory rules                                                       |
| GST-REQ-011 | Historical tax snapshots must remain reproducible                                                |
| GST-REQ-012 | Apply applicable time-of-supply and rate-change provisions                                       |
| GST-REQ-013 | Preserve invoice, entry, dispatch, delivery, GRN and payment dates independently where available |
| GST-REQ-014 | Do not assume one delivery term or dispatch/GRN date universally determines supply timing        |
| GST-REQ-015 | Normal invoice save makes it eligible for applicable GST processing                              |
| GST-REQ-016 | No unnecessary Draft/Saved/Confirmed/Ready-for-GST tenant status workflow                        |
| GST-REQ-017 | Invoice remains editable before statutory document generation, subject to legal controls         |
| GST-REQ-018 | Warn and enforce statutory correction rules after IRN/EWB generation                             |
| GST-REQ-019 | Manual bulk e-invoice generation                                                                 |
| GST-REQ-020 | Manual bulk e-way bill generation                                                                |
| GST-REQ-021 | Date-range, invoice-series, number-range and comma-separated selection                           |
| GST-REQ-022 | Preview and tenant confirmation before manual batch submission                                   |
| GST-REQ-023 | Continue batch after individual failures                                                         |
| GST-REQ-024 | Save statutory response and synchronize invoice read model                                       |
| GST-REQ-025 | Show batch success, failure, skipped and uncertain outcomes                                      |
| GST-REQ-026 | Retry corrected failures without resubmitting successful records                                 |
| GST-REQ-027 | Idempotency and uncertain-outcome reconciliation                                                 |
| GST-REQ-028 | Auto E-Invoice default `false`                                                                   |
| GST-REQ-029 | Auto E-Way Bill default `false`                                                                  |
| GST-REQ-030 | Automation options are independent                                                               |
| GST-REQ-031 | Automation uses the same validation and processing engine as manual generation                   |
| GST-REQ-032 | EAOS manages GSP/ASP/provider subscriptions and credentials                                      |
| GST-REQ-033 | No tenant requirement to configure five provider accounts/interfaces                             |
| GST-REQ-034 | Provider-neutral contract and adapter architecture                                               |
| GST-REQ-035 | Tenant UI uses minimum mandatory inputs                                                          |
| GST-REQ-036 | Reuse existing application data and shared EAOS UI components                                    |
| GST-REQ-037 | GST returns distinguish preparation, submission and confirmed filing                             |
| GST-REQ-038 | ITC availability, eligibility and claimed credit remain distinct                                 |
| GST-REQ-039 | GST and Accounts tax-ledger reconciliation                                                       |
| GST-REQ-040 | Registration, tenant and application-instance isolation                                          |
| GST-REQ-041 | Durable offline queues and safe online statutory processing                                      |
| GST-REQ-042 | Role-based authorization and immutable/tamper-evident audit                                      |
| GST-REQ-043 | Statutory reporting deadlines are monitored independently of batch date-range selection          |
| GST-REQ-044 | All rule changes have source references, approval and regression evidence                        |
| GST-REQ-045 | Shared EAOS Admin Shell and DruChi Elements are reused; no duplicate form/list/table engines     |

------------------------------------------------------------------------

# 21. Architecture decisions and open decisions

## 21.1 Decisions recommended for approval

1.  Adopt the independent Universal GST Plugin.
2.  Adopt the GST/Accounts/application ownership boundaries.
3.  Adopt the registration-level Compliance Coordinator.
4.  Adopt effective-dated, versioned tax rules.
5.  Adopt minimal-input tenant UX.
6.  Adopt save-and-edit invoice workflow until statutory registration,
    subject to statutory controls.
7.  Adopt manual bulk e-invoice and e-way bill generation as default.
8.  Set both automation options to false by default.
9.  Adopt EAOS-managed provider subscriptions and provider-neutral
    adapters.
10. Adopt durable, idempotent batch processing.
11. Adopt the reporting, ITC, RCM and reconciliation capability
    catalogue.

## 21.2 Decisions to finalize during detailed design

- Authoritative physical ownership/location of legal entity and GST
  registration master data within EAOS.
- Exact division between local GST plugin schemas and coordinator
  storage.
- Exact provider(s), capability coverage, commercial terms and
  production authorization.
- Provider routing/failover policy.
- Return filing approval and digital-signature/credential workflow.
- Exact API routes, DTOs and event schemas.
- Exact rule authoring and approval UI.
- Retention schedules and data residency requirements.
- GST feature packaging and provider usage billing.
- Exact statutory rule decision tables, after practitioner review.

These open decisions must not be silently guessed during implementation.

------------------------------------------------------------------------

# 22. Official statutory and technical references

The implementation team must use current official sources and retain the
exact version/date used for each rule.

Primary source categories:

- Central Goods and Services Tax Act, 2017, including applicable
  amendments.
- CGST Rules and amendments.
- Integrated Goods and Services Tax Act and rules.
- Official Gazette notifications and corrigenda.
- CBIC circulars and clarifications.
- GST Portal/GSTN advisories and return specifications.
- Invoice Registration Portal (IRP) specifications and advisories.
- E-Way Bill system rules, API specifications and advisories.
- Authorized GSP/ASP technical documentation and contractual capability
  statements.

Useful official entry points:

- CBIC GST: https://www.cbic-gst.gov.in/
- GST Portal: https://www.gst.gov.in/
- E-Way Bill Portal: https://ewaybillgst.gov.in/
- NIC E-Invoice: https://einvoice.gst.gov.in/

Do not rely on an old portal advisory or a third-party product
description as the sole source for a current statutory rule. Verify
effective dates, applicability thresholds, exceptions and amendments.

------------------------------------------------------------------------

# 23. Final architecture statement

EAOS shall provide one universal GST platform capability shared by every
application.

**Applications own business transactions. GST owns tax determination and
statutory compliance. Accounts owns financial accounting. EAOS owns
platform tenancy, identity, plugin governance and provider operations.**

The tenant experience must remain simple:

1.  Create and save the normal business invoice.
2.  Reuse existing product, customer, supplier, delivery and payment
    information.
3.  Let GST determine and calculate tax automatically.
4.  Generate statutory e-invoices and e-way bills manually in bulk by
    default, or automatically when the tenant independently enables each
    option.
5.  Review concise success/failure results and correct only the affected
    records.
6.  Prepare, reconcile and file applicable returns through controlled
    compliance workflows.

This architecture is intended to make GST a reusable EAOS platform
service rather than a Commerce-specific feature, while preserving
statutory accuracy, application boundaries, financial accounting
integrity and a low-friction tenant experience.

------------------------------------------------------------------------

**End of document**

------------------------------------------------------------------------

# 24. Conditional GST rates based on billing value

## 24.1 Requirement

The tax engine must support GST rates that depend on the qualifying
billing/value amount as well as HSN/SAC and other statutory conditions.

Illustrative rule: value below ₹2,500 attracts 5%; value above ₹2,500
attracts 12%. This is a software example only, not a statement that
these rates apply to a particular supply under current law.

**The exact treatment of a value equal to ₹2,500 must be configured from
the relevant notification.** The rule must explicitly define `<`, `<=`,
`>` or `>=`. EAOS must not guess the boundary.

## 24.2 Required rule attributes

| Attribute              | Description                                                                                  |
|------------------------|----------------------------------------------------------------------------------------------|
| HSN/SAC                | Classification                                                                               |
| Supply category        | Goods, services or specified category                                                        |
| Value basis            | Per unit, per item, per room/night, per service, per line, per consignment or document total |
| Value source           | Transaction value, tariff value or other legally prescribed basis                            |
| Discount basis         | Before/after permitted discount as prescribed                                                |
| Lower/upper bounds     | Numeric thresholds                                                                           |
| Boundary operators     | Inclusive/exclusive comparison                                                               |
| Rate/components        | Applicable GST rate and tax components                                                       |
| Conditions             | Supplier, recipient, supply, location or other statutory conditions                          |
| Effective dates        | Effective-from and effective-to                                                              |
| Notification reference | Official source/clause                                                                       |
| Rule version           | Approved immutable version                                                                   |

The engine must support multiple bands, detect overlapping/gapped bands
where prohibited, and retain the selected band in the calculation
snapshot.

## 24.3 Evaluation flow

``` mermaid
flowchart TD
    A["Read product/service and HSN/SAC"] --> B["Load effective statutory rules"]
    B --> C["Evaluate supply conditions"]
    C --> D["Determine prescribed value basis"]
    D --> E["Calculate qualifying value"]
    E --> F["Match exact value band and boundary"]
    F --> G["Calculate GST components"]
    G --> H["Save rule, value and explanation snapshot"]
```

## 24.4 Illustrative band table

| Qualifying value | Configured boundary | Illustrative rate |
|-----------------:|---------------------|------------------:|
|  ₹0 to ₹2,499.99 | Value `< ₹2,500`    |                5% |
| ₹2,500 and above | Value `>= ₹2,500`   |               12% |

This example assumes the statutory notification places exactly ₹2,500 in
the 12% band. If the actual notification says otherwise, configure the
actual legal boundary.

Tenant UX remains simple: product/service classification is already
known; the invoice provides the billing value; GST selects the rate
automatically. Ask for extra information only if the legally prescribed
value basis cannot be derived from existing fields.

Persist qualifying value, unit/basis, discount treatment, selected band,
operator, rate, notification, rule version and explanation code.

------------------------------------------------------------------------

# 25. GST treatment of incidental expenses, consumables and capital goods/services

## 25.1 Incidental expenses and additional charges

The calculation engine must distinguish charges included in the value of
a supply from separate supplies, recipient-side costs and qualifying
pure-agent disbursements.

Potential charges include freight, packing, forwarding,
loading/unloading, handling, insurance, commission and other amounts
charged in relation to a supply. Their treatment depends on who incurs
and charges the expense, its relationship to the supply, timing,
contract and applicable valuation provisions. Do not mark every expense
code taxable automatically.

| Input                       | Purpose                                                                                 |
|-----------------------------|-----------------------------------------------------------------------------------------|
| Charge type                 | Freight, packing, handling, insurance, commission, other                                |
| Amount                      | Charge amount                                                                           |
| Charged by                  | Supplier, recipient or third party                                                      |
| Charged on supplier invoice | Yes/no                                                                                  |
| Related supply/lines        | Lines to which charge relates                                                           |
| Treatment                   | Included in value, separate supply, recipient-side cost, qualifying exclusion or review |
| Allocation                  | Direct line, value, quantity, weight/volume or manual                                   |
| HSN/SAC                     | Required where it is a separately classified supply                                     |
| Evidence                    | Supporting document/reason                                                              |

Calculation sequence:

1.  Determine whether the amount is includible in the supplier’s value
    of supply under the applicable valuation provisions.
2.  If included, allocate it to relevant supply lines or apply the
    legally appropriate document-level treatment.
3.  If it is a distinct supply, determine its own classification and tax
    treatment.
4.  Do not automatically add recipient-side costs to the supplier’s
    invoice taxable value.
5.  Apply a pure-agent exclusion only when the statutory conditions are
    satisfied and evidence is retained.
6.  If the facts are insufficient, return a review exception rather than
    guessing.

Illustrative example, assuming ₹500 supplier-charged packing/freight is
includible in the product supply value:

| Component                    |  Amount |
|------------------------------|--------:|
| Product value                | ₹10,000 |
| Includible incidental charge |    ₹500 |
| Taxable value                | ₹10,500 |
| Illustrative GST at 18%      |  ₹1,890 |
| Total                        | ₹12,390 |

The rate and inclusion are illustrative; actual treatment follows the
relevant law and facts.

## 25.2 Consumables, stationery and machinery spares

Distinguish the nature of the item from its accounting treatment.

Examples include stationery, operating consumables, cleaning materials,
machinery spares, repair materials, production supplies, resale goods
and items consumed while providing a service.

For purchases, GST is determined from the actual goods HSN/SAC,
applicable rate/conditions, supplier/recipient context and statutory
time of supply. Calling an item a consumable, expense or spare does not
itself determine the GST rate.

For outward supplies, separately supplied consumables are classified and
taxed under their applicable rules. Items consumed internally while
providing another supply may form part of that supply’s value or be
relevant to composite/mixed supply analysis. Do not automatically add
internal consumption costs as separate invoice lines.

| Attribute            | Purpose                                                                      |
|----------------------|------------------------------------------------------------------------------|
| Item classification  | Resale, raw material, consumable, spare, stationery, operating supply        |
| HSN/SAC              | Statutory classification                                                     |
| GST treatment        | Derived by GST engine                                                        |
| ITC review category  | Eligible, restricted, blocked, ineligible or review                          |
| Inventory tracking   | Whether quantity is tracked                                                  |
| Accounting nature    | Expense, inventory, WIP or fixed asset; owned by Accounts/application policy |
| Business-use context | Evidence relevant to ITC assessment                                          |

Accounting labels are not substitutes for statutory classification or
ITC rules.

## 25.3 Capital goods and capital services

GST must support capital goods and capitalized services without taking
ownership of fixed-asset accounting.

Purchase-side rules:

- Determine GST from HSN/SAC and applicable conditions.
- The application/Accounts domain owns capitalization and fixed-asset
  classification.
- GST calculates input tax and assesses ITC under applicable provisions,
  restrictions and blocked-credit rules.
- Capitalization does not automatically block ITC.
- Where depreciation is claimed on the GST component of capital goods
  under income-tax law, evaluate the relevant GST restriction.
- Capitalized services are not automatically capital goods; assess them
  under the relevant input-service provisions and restrictions.

Sale/disposal-side rules:

- Determine output GST from the applicable supply classification and
  rate.
- Evaluate special provisions for disposal of capital goods on which ITC
  was taken, including Section 18(6) and Rule 40(2) where applicable.
- Do not derive disposal tax solely from the original ITC amount without
  applying the statutory formula and conditions.

| Concern                                  | Owner                             |
|------------------------------------------|-----------------------------------|
| HSN/SAC and output rate                  | GST                               |
| Input tax calculation                    | GST                               |
| ITC eligibility/restriction              | GST                               |
| Fixed-asset master and capitalization    | Accounts/application asset domain |
| Depreciation                             | Accounts/fixed-asset domain       |
| Purchase invoice tax snapshot            | GST                               |
| Journal and asset capitalization posting | Accounts                          |
| Capital asset disposal tax               | GST                               |
| Disposal gain/loss                       | Accounts                          |

Tenant forms should reuse existing item/category/account fields. GST
should not ask the tenant to calculate ITC manually.

------------------------------------------------------------------------

# 26. Multiple customer/supplier addresses and e-way bill logistics

## 26.1 Address master

Customer and Supplier masters must support multiple addresses:
registered office, billing office, branch, factory, warehouse,
construction site, delivery location and other premises.

| Field            | Description                                                                      |
|------------------|----------------------------------------------------------------------------------|
| Address ID       | Stable identifier                                                                |
| Address name     | Head Office, Factory, Warehouse, Site 1, etc.                                    |
| Address type     | Registered, billing, dispatch, delivery, branch, factory, warehouse, site, other |
| Address lines    | Full postal address                                                              |
| City/town        | City                                                                             |
| District         | District where applicable                                                        |
| State/state code | State and GST state code                                                         |
| PIN code         | Postal PIN                                                                       |
| Country          | Country                                                                          |
| GSTIN            | Location GSTIN where applicable                                                  |
| Contact          | Optional contact person/phone/email                                              |
| Default billing  | Default billing address flag                                                     |
| Default delivery | Default delivery address flag                                                    |
| Active           | Active/inactive                                                                  |

A party may have several addresses of the same type.

## 26.2 Distance is route-specific

Distance is fundamentally associated with an origin-destination pair,
not with a destination alone.

To keep the tenant experience simple:

- Permit a default distance to be stored against an address when it is
  explicitly relative to a configured default dispatch origin.
- Prefer a saved route record keyed by origin address and destination
  address.
- Prefill distance from the saved route when the origin/destination pair
  is selected.
- Permit an authorized movement-specific distance override with an audit
  reason.
- Retain the distance value and source used for EWB generation.
- Do not reuse a distance when the selected origin changes.

| Route field         | Description                        |
|---------------------|------------------------------------|
| Route ID            | Unique route                       |
| From address ID     | Dispatch origin                    |
| To address ID       | Delivery destination               |
| Default distance KM | Saved route distance               |
| Distance source     | Manual or approved provider/source |
| Verified on         | Verification date                  |
| Active              | Reusable route status              |

## 26.3 Billing and delivery selection

Forms must support separate selections for:

- Billing Address.
- Delivery/Ship-To Address.
- Dispatch-From Address where relevant.
- Bill-From Address where relevant.
- Return-From and Return-To addresses for return movements.

Default the selectors from the party master. Allow the tenant to select
another saved address for the current transaction without changing the
master.

| Transaction      | Party          | Billing address                    | Physical movement                                 |
|------------------|----------------|------------------------------------|---------------------------------------------------|
| Sales invoice    | Customer       | Customer billing address           | Seller dispatch-from → customer ship-to           |
| Purchase invoice | Supplier       | Supplier billing address           | Supplier dispatch-from → buyer receiving location |
| Sales return     | Customer       | Customer billing/reference address | Customer return-from → seller return-to/warehouse |
| Purchase return  | Supplier       | Supplier billing/reference address | Buyer dispatch-from → supplier return-to          |
| Other movement   | Relevant party | Relevant billing address           | Explicit from/to locations                        |

## 26.4 Snapshot addresses on the transaction

When a customer or supplier is selected, copy the selected address into
the invoice/return/document snapshot:

- Address name and lines.
- City and district.
- State and state code.
- PIN code and country.
- GSTIN where applicable.
- Address reference ID and address type.

Apply this to sales invoices, purchase invoices, purchase returns, sales
returns and other relevant forms.

Later edits to the party master must not silently change an existing
document’s address. If the user changes the selected address on an
editable document, update the snapshot with audit history. A document
with IRN/EWB must follow statutory correction controls.

## 26.5 Dynamic transport inputs

Transport data changes per movement and belongs on the relevant
Purchase/Sales/Return/Dispatch form, not solely in the party master.

Examples:

- Transporter name, ID and GSTIN.
- Transport mode.
- Vehicle number.
- Transport document type and number.
- LR/GR/RR/AWB reference.
- Transport document date.
- Actual distance in kilometres.
- Dispatch date/time.
- Dispatch-from and ship-to addresses.
- Other data required by the current EWB schema/rules.

Prefill from saved master/route data where available. Ask the tenant
only for missing or changed values.

## 26.6 E-way bill distance flow

``` mermaid
flowchart TD
    A["Select customer/supplier"] --> B["Load saved addresses"]
    B --> C["Select billing address"]
    B --> D["Select delivery/ship-to address"]
    E["Select dispatch-from address"] --> F["Resolve origin-destination route"]
    D --> F
    F --> G["Prefill saved distance"]
    G --> H{"Distance correct for this movement?"}
    H -->|Yes| I["Use prefilled distance"]
    H -->|No| J["Enter/verify actual distance"]
    I --> K["Confirm dynamic transport data"]
    J --> K
    K --> L["Validate EWB applicability and required fields"]
    L --> M["Submit through EAOS server-side provider"]
```

Validate distance against current statutory/provider rules, including
tolerance and rounding. Missing or implausible distance must produce an
actionable validation message.

For purchase returns and sales returns, use the actual return movement
direction. Do not blindly copy the original invoice’s
origin/destination. Default original party/address references only where
appropriate and allow the actual return-from/return-to locations to be
selected.

------------------------------------------------------------------------

# 27. Server-side GSP/ASP execution

This requirement is mandatory.

1.  GSP/ASP services are subscribed to and managed by EAOS.
2.  All GSP/ASP provider calls execute on EAOS server infrastructure.
3.  Tenant browser, Tauri desktop and mobile clients call only
    authenticated EAOS APIs.
4.  Provider credentials, certificates and secrets remain in an
    EAOS-managed server-side secret store.
5.  EAOS server workers perform provider requests and persist normalized
    responses.
6.  The client retrieves progress/results from EAOS.
7.  Statutory success is displayed only after an authoritative
    provider/statutory response is received and persisted.

The tenant application must be online to reach EAOS. EAOS servers must
also be online and able to reach the subscribed provider/statutory
channel. Provider/portal availability is a separate dependency.

Offline clients may save invoices and calculate using synchronized rules
where supported. They may queue statutory operations, but must show
pending status. IRN/EWB generation, return submission/filing, live
portal verification and live portal retrieval cannot be represented as
complete while offline.

------------------------------------------------------------------------

# 28. Additional logical database entities

| Entity                             | Responsibility                                      |
|------------------------------------|-----------------------------------------------------|
| `PartyAddress` (application-owned) | Multiple customer/supplier addresses                |
| `PartyAddressSnapshot`             | Address copied into a transaction                   |
| `GstRouteDistance`                 | Distance keyed by origin/destination                |
| `GstTransportDetails`              | Per-document transport information                  |
| `GstChargeLine`                    | Freight, packing, handling and other charges        |
| `GstChargeAllocation`              | Allocation of charges to invoice lines              |
| `GstConditionalRateBand`           | Value-based rate bands                              |
| `GstRuleValueCondition`            | Threshold, operator and value basis                 |
| `GstCapitalItcAssessment`          | Capital goods/services ITC assessment reference     |
| `GstValuationEvidence`             | Evidence for inclusion/exclusion of charges         |
| `GstProviderOperation`             | Server-side provider operation/correlation metadata |

Address masters remain owned by Customer/Supplier domains. GST consumes
address snapshots and route references through contracts; it does not
own the party master.

------------------------------------------------------------------------

# 29. Additional tests and acceptance criteria

## 29.1 Conditional rate tests

- HSN/SAC plus value-based conditional rate.
- Multiple value bands.
- Exact threshold boundary.
- Per-unit versus per-document basis.
- Before/after discount basis.
- Effective-date change inside a value band.
- Overlapping or missing bands rejected where invalid.
- Selected band and qualifying value retained in snapshot.

## 29.2 Expense, consumable and capital tests

- Supplier-charged freight/packing included when legally required.
- Separate supply charge classified independently where required.
- Recipient-side expense not automatically added to supplier invoice.
- Pure-agent exclusion requires evidence and conditions.
- Charge allocation across multiple invoice lines.
- Internal consumables versus separately supplied consumables.
- Machinery spares and stationery use correct HSN/SAC.
- Capital goods ITC restrictions and depreciation-related checks.
- Capitalized services assessed under applicable input-service rules.
- Capital asset disposal assessed under applicable statutory provisions.

## 29.3 Address and EWB tests

- Multiple customer addresses and multiple supplier addresses.
- Separate billing and delivery address selection.
- Dispatch-from and ship-to selection.
- Purchase return and sales return movement direction.
- Address snapshot remains stable after master edit.
- Route distance resolved using origin/destination pair.
- Default distance prefilled and movement-specific override audited.
- Dynamic transporter/vehicle/document data per movement.
- Missing/invalid PIN code and distance validation.
- Return movement does not blindly reuse original direction.

## 29.4 Server-side provider tests

- Browser, desktop and mobile clients never call provider APIs directly.
- No provider credentials in client bundles or local configuration.
- Provider calls originate only from EAOS server workers/services.
- Tenant offline state leaves statutory operation pending.
- EAOS/provider outage does not report false success.
- Authoritative response persisted before success is displayed.
- Retry and uncertain outcomes do not create duplicate statutory
  documents.

## 29.5 Additional mandatory requirements

| ID          | Requirement                                                                                              |
|-------------|----------------------------------------------------------------------------------------------------------|
| GST-REQ-046 | Support conditional GST rates based on statutory billing/value thresholds                                |
| GST-REQ-047 | Support exact inclusive/exclusive threshold boundaries and configurable value basis                      |
| GST-REQ-048 | Retain qualifying value, selected band, rule and explanation in tax snapshot                             |
| GST-REQ-049 | Support incidental expenses/additional charges under applicable valuation rules                          |
| GST-REQ-050 | Support allocation of includible charges to relevant invoice lines                                       |
| GST-REQ-051 | Distinguish supplier charges, recipient costs, separate supplies and qualifying pure-agent amounts       |
| GST-REQ-052 | Support consumables, stationery and machinery spares without using accounting labels as tax rates        |
| GST-REQ-053 | Support capital goods/services with separate GST/ITC and Accounts capitalization responsibilities        |
| GST-REQ-054 | Support capital asset disposal tax determination where applicable                                        |
| GST-REQ-055 | Customer and Supplier masters support multiple addresses                                                 |
| GST-REQ-056 | Address records support city, state, PIN code, GSTIN and address purpose/type                            |
| GST-REQ-057 | Support billing and delivery address selection on invoices and returns                                   |
| GST-REQ-058 | Snapshot selected address data into each transaction                                                     |
| GST-REQ-059 | Support route distance keyed by origin and destination                                                   |
| GST-REQ-060 | Allow default distance prefill and audited movement-specific override                                    |
| GST-REQ-061 | Capture dynamic transporter, vehicle, transport-document and movement data on relevant forms             |
| GST-REQ-062 | Use correct movement direction for purchase returns and sales returns                                    |
| GST-REQ-063 | All GSP/ASP/provider calls execute server-side on EAOS infrastructure                                    |
| GST-REQ-064 | Tenant clients never store provider credentials or call provider APIs directly                           |
| GST-REQ-065 | Statutory provider operations require tenant connectivity to EAOS and server connectivity to provider    |
| GST-REQ-066 | Offline clients may queue operations but cannot display statutory success without authoritative response |
| GST-REQ-067 | All governance tables use portable Markdown pipe-table formatting                                        |

------------------------------------------------------------------------

# 30. Final clarification

The GST engine is not a fixed HSN-to-rate lookup. It evaluates
classification, conditional value bands, supply context, statutory time,
valuation adjustments, place of supply, RCM and ITC treatment.

The invoice form remains simple: product/service classification and
existing invoice data drive the determination. Incidental charges,
consumables and capital items receive the appropriate statutory and
accounting treatment without unnecessary tenant inputs.

Customer and Supplier masters support multiple addresses. The
transaction selects and snapshots billing and delivery locations. Route
distance uses the origin/destination pair. Transporter, vehicle and
transport-document details remain dynamic at the movement/invoice level.

GSP/ASP integrations are exclusively EAOS server-side services. The
tenant client calls EAOS; EAOS securely calls its subscribed provider.
Offline operation can preserve local work and queue requests, but
statutory generation and filing require online server-side processing
and an authoritative response.

**End of Version 1.1 amendments**
