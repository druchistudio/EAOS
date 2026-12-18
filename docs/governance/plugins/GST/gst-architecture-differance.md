# EAOS GST Plugin Architecture — Version 1.0 to 1.1 Diff

## Header Metadata Change
* **Version:** `1.0` -> `1.1`

---

## Section 13.2: Online-only or provider-dependent capabilities (Updated)

**All GSP/ASP calls must execute on EAOS-controlled server
infrastructure.** A tenant browser, Tauri desktop client or mobile
client must never call a GSP/ASP API directly and must never contain
provider credentials, certificates or secrets.

The tenant client calls an authenticated EAOS API. EAOS authorizes the
tenant and GST registration, persists a durable job, and invokes the
EAOS-managed provider adapter from a server-side worker. The provider
call is server-to-server.

```mermaid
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

---

## Newly Added Sections (24 through 30)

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

```mermaid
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

| **Attribute** | **Purpose** |
|---|---|
| Item classification | Resale, raw material, consumable, spare, stationery, operating supply |
| HSN/SAC | Statutory classification |
| GST treatment | Derived by GST engine |
| ITC review category | Eligible, restricted, blocked, ineligible or review |
| Inventory tracking | Whether quantity is tracked |
| Accounting nature | Expense, inventory, WIP or fixed asset; owned by Accounts/application policy |
| Business-use context | Evidence relevant to ITC assessment |

Accounting labels are not substitutes for statutory classification or
ITC rules.

## 25.3 Capital goods and capital services
GST must support capital goods and capitalized services without taking
ownership of fixed-asset accounting.

Purchase-side rules:

*   Determine GST from HSN/SAC and applicable conditions.
*   The application/Accounts domain owns capitalization and fixed-asset
classification.
*   GST calculates input tax and assesses ITC under applicable provisions,
restrictions and blocked-credit rules.
*   Capitalization does not automatically block ITC.
*   Where depreciation is claimed on the GST component of capital goods
under income-tax law, evaluate the relevant GST restriction.
*   Capitalized services are not automatically capital goods; assess them
under the relevant input-service provisions and restrictions.

Sale/disposal-side rules:

*   Determine output GST from the applicable supply classification and
rate.
*   Evaluate special provisions for disposal of capital goods on which ITC
was taken, including Section 18(6) and Rule 40(2) where applicable.
*   Do not derive disposal tax solely from the original ITC amount without
applying the statutory formula and conditions.

| **Concern** | **Owner** |
|---|---|
| HSN/SAC and output rate | GST |
| Input tax calculation | GST |
| ITC eligibility/restriction | GST |
| Fixed-asset master and capitalization | Accounts/application asset domain |
| Depreciation | Accounts/fixed-asset domain |
| Purchase invoice tax snapshot | GST |
| Journal and asset capitalization posting | Accounts |
| Capital asset disposal tax | GST |
| Disposal gain/loss | Accounts |

Tenant forms should reuse existing item/category/account fields. GST
should not ask the tenant to calculate ITC manually.

---

# 26. Multiple customer/supplier addresses and e-way bill logistics
## 26.1 Address master
Customer and Supplier masters must support multiple addresses:
registered office, billing office, branch, factory, warehouse,
construction site, delivery location and other premises.

| **Field** | **Description** |
|---|---|
| Address ID | Stable identifier |
| Address name | Head Office, Factory, Warehouse, Site 1, etc. |
| Address type | Registered, billing, dispatch, delivery, branch, factory, warehouse, site, other |
| Address lines | Full postal address |
| City/town | City |
| District | District where applicable |
| State/state code | State and GST state code |
| PIN code | Postal PIN |
| Country | Country |
| GSTIN | Location GSTIN where applicable |
| Contact | Optional contact person/phone/email |
| Default billing | Default billing address flag |
| Default delivery | Default delivery address flag |
| Active | Active/inactive |

A party may have several addresses of the same type.

## 26.2 Distance is route-specific
Distance is fundamentally associated with an origin-destination pair,
not with a destination alone.

To keep the tenant experience simple:

*   Permit a default distance to be stored against an address when it is
explicitly relative to a configured default dispatch origin.
*   Prefer a saved route record keyed by origin address and destination
address.
*   Prefill distance from the saved route when the origin/destination pair
is selected.
*   Permit an authorized movement-specific distance override with an audit
reason.
*   Retain the distance value and source used for EWB generation.
*   Do not reuse a distance when the selected origin changes.

| **Route field** | **Description** |
|---|---|
| Route ID | Unique route |
| From address ID | Dispatch origin |
| To address ID | Delivery destination |
| Default distance KM | Saved route distance |
| Distance source | Manual or approved provider/source |
| Verified on | Verification date |
| Active | Reusable route status |

## 26.3 Billing and delivery selection
Forms must support separate selections for:

*   Billing Address.
*   Delivery/Ship-To Address.
*   Dispatch-From Address where relevant.
*   Bill-From Address where relevant.
*   Return-From and Return-To addresses for return movements.

Default the selectors from the party master. Allow the tenant to select
another saved address for the current transaction without changing the
master.

| **Transaction** | **Party** | **Billing address** | **Physical movement** |
|---|---|---|---|
| Sales invoice | Customer | Customer billing address | Seller dispatch-from → customer ship-to |
| Purchase invoice | Supplier | Supplier billing address | Supplier dispatch-from → buyer receiving location |
| Sales return | Customer | Customer billing/reference address | Customer return-from → seller return-to/warehouse |
| Purchase return | Supplier | Supplier billing/reference address | Buyer dispatch-from → supplier return-to |
| Other movement | Relevant party | Relevant billing address | Explicit from/to locations |

## 26.4 Snapshot addresses on the transaction
When a customer or supplier is selected, copy the selected address into
the invoice/return/document snapshot:

*   Address name and lines.
*   City and district.
*   State and state code.
*   PIN code and country.
*   GSTIN where applicable.
*   Address reference ID and address type.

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

*   Transporter name, ID and GSTIN.
*   Transport mode.
*   Vehicle number.
*   Transport document type and number.
*   LR/GR/RR/AWB reference.
*   Transport document date.
*   Actual distance in kilometres.
*   Dispatch date/time.
*   Dispatch-from and ship-to addresses.
*   Other data required by the current EWB schema/rules.

Prefill from saved master/route data where available. Ask the tenant
only for missing or changed values.

## 26.6 E-way bill distance flow
```mermaid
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

---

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

---

# 28. Additional logical database entities
| **Entity** | **Responsibility** |
|---|---|
| `PartyAddress` (application-owned) | Multiple customer/supplier addresses |
| `PartyAddressSnapshot` | Address copied into a transaction |
| `GstRouteDistance` | Distance keyed by origin/destination |
| `GstTransportDetails` | Per-document transport information |
| `GstChargeLine` | Freight, packing, handling and other charges |
| `GstChargeAllocation` | Allocation of charges to invoice lines |
| `GstConditionalRateBand` | Value-based rate bands |
| `GstRuleValueCondition` | Threshold, operator and value basis |
| `GstCapitalItcAssessment` | Capital goods/services ITC assessment reference |
| `GstValuationEvidence` | Evidence for inclusion/exclusion of charges |
| `GstProviderOperation` | Server-side provider operation/correlation metadata |

Address masters remain owned by Customer/Supplier domains. GST consumes
address snapshots and route references through contracts; it does not
own the party master.

---

# 29. Additional tests and acceptance criteria
## 29.1 Conditional rate tests
*   HSN/SAC plus value-based conditional rate.
*   Multiple value bands.
*   Exact threshold boundary.
*   Per-unit versus per-document basis.
*   Before/after discount basis.
*   Effective-date change inside a value band.
*   Overlapping or missing bands rejected where invalid.
*   Selected band and qualifying value retained in snapshot.

## 29.2 Expense, consumable and capital tests
*   Supplier-charged freight/packing included when legally required.
*   Separate supply charge classified independently where required.
*   Recipient-side expense not automatically added to supplier invoice.
*   Pure-agent exclusion requires evidence and conditions.
*   Charge allocation across multiple invoice lines.
*   Internal consumables versus separately supplied consumables.
*   Machinery spares and stationery use correct HSN/SAC.
*   Capital goods ITC restrictions and depreciation-related checks.
*   Capitalized services assessed under applicable input-service rules.
*   Capital asset disposal assessed under applicable statutory provisions.

## 29.3 Address and EWB tests
*   Multiple customer addresses and multiple supplier addresses.
*   Separate billing and delivery address selection.
*   Dispatch-from and ship-to selection.
*   Purchase return and sales return movement direction.
*   Address snapshot remains stable after master edit.
*   Route distance resolved using origin/destination pair.
*   Default distance prefilled and movement-specific override audited.
*   Dynamic transporter/vehicle/document data per movement.
*   Missing/invalid PIN code and distance validation.
*   Return movement does not blindly reuse original direction.

## 29.4 Server-side provider tests
*   Browser, desktop and mobile clients never call provider APIs directly.
*   No provider credentials in client bundles or local configuration.
*   Provider calls originate only from EAOS server workers/services.
*   Tenant offline state leaves statutory operation pending.
*   EAOS/provider outage does not report false success.
*   Authoritative response persisted before success is displayed.
*   Retry and uncertain outcomes do not create duplicate statutory
documents.

## 29.5 Additional mandatory requirements
| **ID** | **Requirement** |
|---|---|
| GST-REQ-046 | Support conditional GST rates based on statutory billing/value thresholds |
| GST-REQ-047 | Support exact inclusive/exclusive threshold boundaries and configurable value basis |
| GST-REQ-048 | Retain qualifying value, selected band, rule and explanation in tax snapshot |
| GST-REQ-049 | Support incidental expenses/additional charges under applicable valuation rules |
| GST-REQ-050 | Support allocation of includible charges to relevant invoice lines |
| GST-REQ-051 | Distinguish supplier charges, recipient costs, separate supplies and qualifying pure-agent amounts |
| GST-REQ-052 | Support consumables, stationery and machinery spares without using accounting labels as tax rates |
| GST-REQ-053 | Support capital goods/services with separate GST/ITC and Accounts capitalization responsibilities |
| GST-REQ-054 | Support capital asset disposal tax determination where applicable |
| GST-REQ-055 | Customer and Supplier masters support multiple addresses |
| GST-REQ-056 | Address records support city, state, PIN code, GSTIN and address purpose/type |
| GST-REQ-057 | Support billing and delivery address selection on invoices and returns |
| GST-REQ-058 | Snapshot selected address data into each transaction |
| GST-REQ-059 | Support route distance keyed by origin and destination |
| GST-REQ-060 | Allow default distance prefill and audited movement-specific override |
| GST-REQ-061 | Capture dynamic transporter, vehicle, transport-document and movement data on relevant forms |
| GST-REQ-062 | Use correct movement direction for purchase returns and sales returns |
| GST-REQ-063 | All GSP/ASP/provider calls execute server-side on EAOS infrastructure |
| GST-REQ-064 | Tenant clients never store provider credentials or call provider APIs directly |
| GST-REQ-065 | Statutory provider operations require tenant connectivity to EAOS and server connectivity to provider |
| GST-REQ-066 | Offline clients may queue operations but cannot display statutory success without authoritative response |
| GST-REQ-067 | All governance tables use portable Markdown pipe-table formatting |

---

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

---

## Public runtime registration capabilities

The public runtime entity is `gst.registration`. `EnableEinvoice` and `EnableEwayBill` are independent boolean fields on that registration. `gst.configuration` is not a public runtime entity. The internal `GstConfiguration` record remains for registration currency and rounding, and its physical table is retained. A configuration flag value is copied onto a registration only when that configuration identifies exactly one registration. Unmatched configuration records stay stored and are not assigned to an arbitrary registration. Registrations without a matching configuration keep both flags false. An enabled flag does not by itself authorize e-invoice or e-way bill generation.

---

## Formatting Note (Sections 0–23)
In addition to the content additions above, all existing multiline/grid tables across Sections 0–23 were converted into standard Markdown pipe-table syntax in accordance with `GST-REQ-067`.
