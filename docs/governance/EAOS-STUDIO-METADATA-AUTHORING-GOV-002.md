# EAOS-STUDIO-METADATA-AUTHORING-GOV-002

## Entity-Centric Metadata Authoring Governance

**Document ID:** EAOS-STUDIO-METADATA-AUTHORING-GOV-002\
**Version:** 1.0\
**Status:** Proposed — Owner Review\
**Applies to:** EAOS / DruChi Studio plugin-owned entity and field
authoring\
**Approval:** Pending explicit owner approval

## 1. Purpose

This document establishes the governance model for metadata authoring in
DruChi Studio. Metadata customization belongs primarily within the
Models workspace, alongside the plugin-owned entity and field
definitions it describes.

The separate Metadata page is not the primary metadata authoring
location. A future platform-level Metadata Registry may support
cross-entity inspection and administration, but that capability requires
a separate specification and approval.

## 2. Normative language

**MUST** and **MUST NOT** express mandatory requirements; **SHOULD** and
**SHOULD NOT** express recommendations; **MAY** expresses an optional
capability.

## 3. Ownership model

-   Applications own application definitions and application-specific
    plugin composition.
-   Plugins are independent, reusable definitions.
-   Plugins own entity definitions.
-   Entities own field definitions.
-   Entity-level metadata belongs to the entity definition.
-   Field-level metadata belongs to the field definition.

A plugin may be composed into multiple applications. Its entities,
fields, and metadata MUST NOT be duplicated per application merely
because the plugin is reused.

``` text
Application
  └── composes Plugin
        └── owns Entity
              ├── Entity-level Metadata
              └── Fields
                    └── Field-level Metadata
```

Applications MUST NOT become the owner of plugin entity or field
metadata.

## 4. Models workspace responsibility

Models is the central Entity and Metadata Designer. It MUST allow an
authorized user to select an independent plugin, browse its entities,
create and edit entities, configure entity-level metadata, manage
fields, configure field-level metadata, preview the authored definition,
and save the complete definition.

Models MUST NOT require the selected plugin to be composed into an
application.

## 5. Entity form structure

The entity form SHOULD organize authoring into four distinct sections:

### 5.1 Entity Properties

-   Entity Name --- human-readable name.
-   Entity Code --- technical identifier.
-   Definition ID --- stable definition identity.
-   Description --- optional descriptive text.

These properties MUST remain distinct. Changing Entity Name MUST NOT
silently change Entity Code or Definition ID.

### 5.2 Entity Metadata

Contains metadata applying to the entity as a whole. Categories MAY
include display and presentation, entity behavior, search and listing
behavior, access and visibility, and other supported entity-level
metadata.

These categories are examples, not a declaration that every property is
already implemented. The implementation MUST use supported contracts or
introduce explicitly versioned contracts through normal review. It MUST
NOT invent runtime behavior through UI-only flags.

### 5.3 Entity Fields

The field collection MUST remain a table inside the parent entity form.
It SHOULD show technical field name, display label, data type, required
status, and actions.

Supported operations remain Add, Edit, Clone, and Delete. Field
create/edit uses a reusable popup or dialog. Changes remain pending in
the parent entity form until the entity is saved.

### 5.4 Field Metadata

The field editor SHOULD organize supported configuration into suitable
groups, such as General, Validation, Display, Behavior, and Advanced
Metadata.

Available properties MUST depend on the field data type and supported
field contract. Unsupported options MUST NOT be presented as active
capabilities.

## 6. Persistence and save boundary

Metadata edits are part of the entity or field definition.

-   Entity-level metadata edits update parent entity form state.
-   Field-level metadata edits update the corresponding field in parent
    form state.
-   Add/Edit/Clone/Delete field operations update parent form state.
-   Field and metadata popups MUST NOT independently persist changes.
-   Saving the entity submits the complete entity, field collection, and
    their metadata through the established entity save operation.
-   Canceling the entity form discards all pending entity, field, and
    metadata changes.

Preserve plugin-owned entity storage and Host-side ownership validation.
This governance does not introduce a separate field or metadata
persistence endpoint.

## 7. Separate Metadata page

The separate Metadata page MUST NOT remain the primary location for
entity- or field-level metadata customization.

The implementation SHOULD remove it from primary authoring navigation
after inspecting its current responsibilities, data, API consumers,
links, routes, and deep-link behavior.

Existing metadata data MUST NOT be deleted as part of removing the page
from navigation.

A compatibility route MAY redirect to Models or display a migration
notice, provided existing routing conventions and deep-link behavior are
preserved. The implementation must document the selected approach.

## 8. Future Metadata Registry

A platform-level Metadata Registry is optional future work. A separately
approved specification may define cross-plugin/entity discovery, search,
schema/version inspection, dependency analysis, validation diagnostics,
comparison, and package import/export.

A Registry MUST NOT create a competing ownership model or duplicate
Models' editing responsibility.

## 9. Metadata Engine boundary

Metadata authoring and Metadata Engine execution are separate
capabilities.

This governance authorizes the authoring experience and required
contract integration only. It does NOT authorize Metadata Engine
runtime, client/server execution, offline execution, workflow execution,
projection execution, or new dynamic runtime behavior.

Existing EAOS Metadata Engine architectural requirements remain
applicable to future implementation, including deterministic shared
semantics, client/server consistency, local metadata packages, offline
operation, and server authority. This task MUST NOT claim these runtime
capabilities are implemented.

## 10. Compatibility and versioning

Before changing contracts, inspect entity, field, metadata schema,
serialization, validation, and persistence contracts.

1.  Existing entity and field definitions MUST continue to load.
2.  Existing metadata MUST NOT be silently discarded or rewritten.
3.  New metadata properties MUST have explicit types and validation.
4.  Unknown metadata MUST follow existing compatibility policy and MUST
    NOT be silently interpreted as executable behavior.
5.  Contract changes MUST follow established versioning or
    backward-compatibility conventions.
6.  Stable entity and field identities MUST remain unchanged unless a
    separately approved migration authorizes change.
7.  Application projections MUST continue exposing compatible
    plugin-owned entity definitions.
8.  No automatic migration of Academy or Commerce drafts is authorized.

Any required data migration must be separately described, tested, and
approved before execution.

## 11. Validation and authorization

Metadata authoring MUST respect existing authorization, tenant
isolation, plugin ownership, entity/field identity rules,
data-type-specific validation, and metadata schema validation.

The UI is not the security boundary. Host-side validation remains
authoritative. Metadata configuration MUST NOT grant permissions or
bypass authorization by setting a presentation property.

## 12. UX standards

Models SHOULD provide clear separation between Entity Properties, Entity
Metadata, Entity Fields, and Preview; consistent design tokens and form
controls; reusable tables and dialogs; data-type-aware configuration;
clear validation messages; keyboard-accessible controls; and predictable
save/cancel behavior.

Advanced options SHOULD be progressively disclosed. Unsupported
properties MUST NOT be displayed as functional controls.

## 13. Out of scope

-   Metadata Engine implementation.
-   A new independent metadata ownership layer.
-   Application-owned copies of plugin metadata.
-   Separate field or metadata persistence APIs.
-   Projection or workflow execution.
-   Automatic legacy data migration.
-   Full redesign of unrelated Studio workspaces.
-   Metadata Registry implementation.

## 14. Implementation and change control

Implementation MUST inspect the repository and current contracts;
inventory existing Metadata page capabilities and data dependencies; map
existing metadata capabilities to entity-level or field-level authoring
(or explicitly identify them as unsupported/out of scope); preserve
metadata and API compatibility; implement authoring within entity and
field forms; remove the Metadata page from primary navigation only after
accounting for its responsibilities; preserve route/deep-link
compatibility; test save, edit, cancel, refresh, validation, and
compatibility; preserve unrelated working-tree changes and accepted
evidence; and submit an implementation report.

Any deviation from ownership, persistence, or Metadata Engine boundaries
requires explicit owner approval.

## 15. Governance decisions

  -----------------------------------------------------------------------
  ID                      Decision                Status
  ----------------------- ----------------------- -----------------------
  MAD-001                 Models is the central   Proposed
                          Entity and Metadata     
                          Designer.               

  MAD-002                 Entity-level metadata   Proposed
                          is authored in the      
                          Entity form.            

  MAD-003                 Field-level metadata is Proposed
                          authored in the Field   
                          popup/form.             

  MAD-004                 Metadata edits share    Proposed
                          the parent entity       
                          save/cancel boundary.   

  MAD-005                 The separate Metadata   Proposed
                          page is removed from    
                          primary authoring       
                          navigation.             

  MAD-006                 A future Metadata       Proposed
                          Registry is optional    
                          and requires separate   
                          specification.          

  MAD-007                 Metadata authoring does Proposed
                          not authorize Metadata  
                          Engine execution.       

  MAD-008                 Existing metadata and   Proposed
                          entity data must remain 
                          compatible and must not 
                          be silently migrated or 
                          discarded.              
  -----------------------------------------------------------------------

## 16. Acceptance criteria

-   [ ] Models exposes entity-level metadata authoring.
-   [ ] Field editing exposes field-level metadata authoring.
-   [ ] Existing metadata declarations are mapped and accounted for.
-   [ ] Metadata changes remain within the parent entity save/cancel
    boundary.
-   [ ] Existing metadata data is preserved.
-   [ ] Existing entity and field identity semantics are preserved.
-   [ ] Metadata page is no longer the primary authoring destination.
-   [ ] Route and deep-link compatibility is documented and verified.
-   [ ] Host-side validation and authorization remain authoritative.
-   [ ] No Metadata Engine runtime is introduced.
-   [ ] Automated tests and browser verification pass.
-   [ ] Implementation report is submitted for owner review.

## 17. Approval

**Current status: Proposed — Owner Review.** This document is not
approved or ratified until the owner explicitly accepts it.

  Role          Decision                 Date
  ------------- ------------------------ ---------
  Owner         Pending                  Pending
  Engineering   Implementation pending   Pending
