# Document control

| Field | Value |
|---|---|
| Document ID | DTS-120 |
| Title | Global Access and Menu Visibility |
| Version | 0.1 |
| Status | Draft — owner review required |
| Architecture baseline | EAOS v1.2 (v1.2 addendum to v1.1) |
| Batch | B — Identity, authentication and authorization |
| Implementation authorization | Not granted |
| Prepared | 22 November 2026 |

> **Authority and constraints:** These specifications elaborate the approved EAOS architecture and Master Plan. They preserve the strict separation between SMP employee identity and tenant identity, the approved product/tenant database boundaries, and server-side authorization. Proposed mechanisms and open decisions are not approved implementation choices. These documents do not authorize code, database, repository or infrastructure changes.

## 1. Purpose
Define Global Access as the platform capability for controlling discoverability and visibility of application navigation and menu entries based on product composition and authorization.

## 2. Scope
Navigation/menu visibility, capability discovery, role-aware menu composition, route/deep-link handling and separation of presentation visibility from actual authorization.

## 3. Baseline constraints
The platform supports product/plugin/page/entity/field/record/action permission levels. Global Access and menu visibility is an explicit Batch B specification. Hiding a menu item does not grant or deny server access by itself.

## 4. Requirements

| ID | Requirement | Priority |
|---|---|---|
| DTS120-FR-001 | Menu entries shall be derived from active product/module composition and authorized capability metadata. | Must |
| DTS120-FR-002 | Menu visibility shall be evaluated for the active security domain, tenant/product and user context. | Must |
| DTS120-FR-003 | Hidden menu entries shall not be treated as the authorization control for the underlying route or API. | Must |
| DTS120-FR-004 | Direct URL, deep link, bookmark and SDI window launch shall independently enforce authorization. | Must |
| DTS120-FR-005 | Menu visibility shall respect page/feature access and required parent navigation visibility rules. | Must |
| DTS120-FR-006 | Inactive, unavailable or incompatible plugins shall not expose launchable menu entries. | Must |
| DTS120-FR-007 | Navigation metadata shall have stable identifiers independent of localized labels. | Must |
| DTS120-FR-008 | Cached navigation shall be invalidated when role, permission, tenant, product or plugin composition changes. | Must |
| DTS120-FR-009 | SMP navigation shall use SMP employee permissions and must not consume tenant menu grants. | Must |
| DTS120-FR-010 | Accessibility semantics and keyboard navigation shall remain valid when entries are hidden or disabled. | Should |

## 5. Menu metadata contract
A menu item may define stable item ID, label key, icon reference, route/command, parent item, ordering, required capability, product/plugin owner, visibility condition and feature availability. This is a logical contract; exact schema belongs with product metadata specifications.

Visibility conditions must be declarative and bounded. Arbitrary executable expressions in menu metadata are not permitted by this specification.

## 6. Visibility behavior
- If the user lacks the required page/feature permission, the menu entry is omitted or disabled according to an approved UX policy.
- A parent menu with no visible authorized descendants should normally be omitted.
- A disabled entry must not imply that the server will permit the action.
- The route/API must re-evaluate authorization at execution time.
- Menu composition must not reveal restricted plugin or product information to users who cannot discover it.
- Permission failure after a menu was rendered must be handled safely; stale UI cannot retain access.

## 7. Global Access distinction
Global Access is the navigation/capability visibility experience, not a global bypass permission. It must not become a wildcard permission or a mechanism that elevates privileges. The exact user-facing meaning and scope of the “Global Access” label must be confirmed if it refers to a broader product feature than menu composition.

## 8. Testing
Test menu composition by role/context, plugin activation/deactivation, stale cache, direct route/API access, deep links, parent/child menu pruning, SMP/tenant isolation, localization and accessibility.

## 9. Dependencies
- Upstream: DTS-116–119.
- Coordination: DTS-170–176 product composition, DTS-187–195 Studio/CMS, DTS-196–202 SDI/native clients.
- Downstream: web, desktop and mobile navigation experiences.

## 10. Open decisions
- **OD-120-01:** Confirm precise product meaning and scope of “Global Access”.
- **OD-120-02:** Decide hide versus disabled behavior for inaccessible menu entries.
- **OD-120-03:** Define menu metadata ownership and extension rules for plugins.
- **OD-120-04:** Define navigation cache invalidation/freshness contract.
- **OD-120-05:** Define whether capability discovery exposes inaccessible features to administrators only.

## 11. Acceptance criteria
Navigation reflects active composition and authorized visibility; route/API authorization remains independent; caches invalidate correctly; no cross-domain visibility leakage.

## 12. Implementation boundary and approval
No menu registry, route guard or UI implementation is authorized. Technical/UX/security/owner review pending.
