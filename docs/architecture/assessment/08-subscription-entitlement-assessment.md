# 08 — Subscription and Entitlement Assessment

Source inspection only. No checkout was executed. Confidence: **MEDIUM**.

## Plans in the seed

`CatalogueSeed.cs` plan rows:

| Application | Name | Numeric level | Price in seed |
|---|---|---|---|
| Commerce | Silver | 1 | 49 |
| Commerce | Gold | 2 | 99 |
| Commerce | Diamond | 3 | 149 |
| Commerce | Platinum | 4 | null |
| Academy | Basic | 1 | 39 |
| Academy | Intermediate | 2 | 89 |
| Academy | Advanced | 3 | 129 |
| Academy | Premium | 4 | null |

Level 4 text in the seed says no additional plugins are approved for that tier. `BuildQuote` throws `plan-unpriced` when both the quoted price and the plan price are null (`OnboardingService`). Platinum and Premium cannot be invoiced until a price exists.

Management allows custom plans with an internal level from 1 to 9 (`OnboardingService.Management`). Customer-facing messages use the plan display name, not the numeric level (`AuthorizationModel`).

Currency and tax: quote tax is a zero line (`OnboardingService` quote construction). There is no tax engine.

## Included, mandatory, and ala-carte

A plugin is included when the plan-plugin table says so, or it is mandatory for that application, or `IncludedFromLevel` is set and the plan level is at least that value (`PlatformCatalogue`).

Quote line kinds (`OnboardingService` quote builder):

| Kind | Meaning |
|---|---|
| `plan` | Plan price |
| `included` | Amount 0 |
| `ala-carte` | Selected and not included |
| `dependency` | Required by a selected plugin and not already included |

Amount due sums plan, ala-carte, and dependency. `accounts` and `online-ordering` have prices and `IncludedFromLevel = null`, so they are ala-carte. `fees` depends on `accounts`. An Intermediate academy quote that selects fees stays not payable until that dependency is approved (`ModuleDependencyResolver`, quote payable check).

Commerce mandatory plugins (product catalogue, inventory, purchase, sales) are included for Commerce and cannot be deactivated (`baseline-protected`).

## Entitlement calculation

Feature ids and minimum levels are seed data (`CatalogueSeed`). Examples traced in source: bulk discount at level 2; advanced discount, profit analysis, and advanced valuation at level 3; academy features at the matching levels.

Online runtime composition adds a feature id only when the plugin is active, the toggle is on, and the plan level is at least `MinimumLevel` (`OnboardingService.Runtime`).

`DemandInstance` sets `PlanLevel` from `instance.NumericLevel` and `MinimumLevel` from the feature. `AuthorizationEvaluator` denies `UpgradeRequired` when the plan level is lower.

Menus and entities are hidden when the permission or entitlement check fails (`RuntimeMetadataResolver`).

## Payment approval

| Step | Enforcement |
|---|---|
| Client `PaymentSucceeded` flag | Ignored (`OnboardingService.Payments`). |
| Amount | Must match the recomputed invoice. |
| Submit | Payment moves to `UnderVerification`. Proof stored as a file. |
| Verify | `VerifyPayment` requires an administrator actor and sets `checkout.Paid = true`. The actor check is the header gate in `PaymentEndpoints`, not SMP bearer. See identity report. |
| Activate priced plugin | Throws `payment-required` when the plugin is not included. Throws `approval-required` when resolution does not authorize it. |
| Open workspace | Requires `checkout.Paid == true`. Otherwise `subscription-restricted`. |

## Expiration and suspension

| Mechanism | Status | Evidence |
|---|---|---|
| Billing period | Stored, default `Monthly` | Not compared to a clock in `WorkspaceAvailability` or `DemandInstance`. |
| Plan end date | NOT_IMPLEMENTED | No subscription end column check was found on those paths. |
| Tenant or instance `suspended` | COMPLETED in source | Host resolution and workspace availability reject it. |
| Membership `Suspended` | COMPLETED in source | `AuthorizationEvaluator` denies. |
| Membership `ExpiresAt` | COMPLETED in source | Status becomes `Expired`. This is membership expiry, not plan expiry. |
| Offline snapshot expiry | COMPLETED in source | Separate from plan expiry. |

## Offline entitlement

`BuildSnapshot` (`OnboardingService.Authorization`) issues plugins, features, numeric level, and `ExpiresAt = now + WindowHours`.

Defaults in that method:

| Application | Window | Grace | After expiry |
|---|---|---|---|
| Commerce | 72 hours | 24 hours | `read-only` |
| Academy | 48 hours | 12 hours | `deny` |

`AuthorizationEvaluator` denies `EntitlementExpired` unless the operation is read, the clock is inside grace, and after-expiry is `read-only`.

The client verifies the signature, stores the snapshot (`RuntimeScreen`), and calls `guardStoredEntitlement` before writes. The same screen states that online calls still use the server.

`DemandInstance` does not set `Expired`, `SignatureValid`, or `WithinGrace` on the online decision. Online authorization uses live membership, permissions, plugin ids, and plan level.

Module manifests declare `operatesOffline: false`. There is no offline catalogue or stock engine. The browser database is an in-memory map. Offline entitlement is a signed snapshot and a client guard, not offline commerce.

Status: **PARTIALLY_IMPLEMENTED**.

## Frontend enforcement

Client `authorization.ts` mirrors the evaluator for offline decisions and hides actions. Server `DemandInstance` is the online authority for runtime and commerce. Payment and onboarding do not use it. A hidden button is not the control.

## Caching

The snapshot is the cache. There is no separate entitlement cache layer with invalidation on plan change. A plan change takes effect online on the next `DemandInstance` because that path reads `instance.NumericLevel`. An already issued offline snapshot remains valid until its `ExpiresAt`. That split is visible in source and was not timed in a running system.

## Reference scenarios

### Commerce

Mandatory plugins are included at every level. Optional plugins follow `IncludedFromLevel` or ala-carte price. Feature gates at levels 2 and 3 exist as permission checks. The commands behind bulk discount and advanced discount throw that the sales workflow is not complete. Entitlement can show or hide a feature whose command still fails. Status of the business feature: **PLACEHOLDER** behind a real gate.

### Academy

Basic includes academic structure, admission, and attendance as catalogue plugins. Intermediate adds examination and fees at level 2, and fees pull in accounts as a dependency that must be approved. Premium is unpriced. Runtime menus exist for the class entity and for accounts, not for admission, attendance, examination, fees, or timetable. A cross-application check that assumes those screens render will fail. The shell states that academy business functionality is not implemented beyond the shared engines (`Shell.tsx`).

## Tests present, not executed

`PaymentVerificationTests.cs` (2 facts), `CommerceRuntimeTests.cs` (2), `CommerceCatalogueInventoryTests.cs` (7), `CommerceCapabilityValidationTests.cs` (1 fact in the module test project). No project is named subscription. These tests can open SQL when run. They were not run.
