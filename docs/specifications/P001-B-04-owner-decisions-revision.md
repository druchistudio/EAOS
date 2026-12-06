# EAOS-PRODUCT-001B-04 — Metadata Definition and Schema-Validation Contracts

**Parent specification:** EAOS-PRODUCT-001B v1.0, sections 7.1–7.6, 7.8–7.9, 13–14, 17–22  
**Decisions used:** B-DEC-06, B-DEC-07, B-DEC-08, B-DEC-14, B-DEC-15, B-DEC-16, B-DEC-21  
**Status:** Owner decisions recorded; specification revision required; final specification approval pending  
**Implementation:** Not authorized. Owner approval is pending. Not verified and not accepted.  
**Repository inspected:** `D:\GitHub\EAOS\DruChi-EAOS`  
**Branch inspected:** `feature/EAOS-PRODUCT-001`  
**HEAD inspected:** `608cd1d` (`608cd1d21f935731c1464775a8e578d8105db046`)  
**Predecessors:** P001-B-01 Owner Accepted 2 December 2026; P001-B-02 Owner Accepted 3 December 2026; P001-B-03 Owner Accepted 3 December 2026  
**Revision:** 3 December 2026 corrections C1–C11 plus owner decisions D1–D10 and amended D3/D4 requirements. This revision records decisions and requirements; implementation is not authorized and no implementation verification is claimed.

C1–C11 specification corrections are retained. The owner has approved D1, D2-A, D2-B's namespace-separation principle, D3 with amended numeric/time/spatial types, D4 with editable calculated fields, D5, D7, D9, D6 Deferred, D8 Deferred, and D10 Approved. D2-B's exact plugin namespace source remains to be finalized before implementation. Additional D3 details for spatial representation and coordinate precision, and the calculated-field recalculation/override invalidation rule, require explicit confirmation as identified in the owner-decision register. P001-B remains implementing and incomplete. EAOS-DEV-003 remains open and in progress.

This document prepares the next increment. It does not authorize implementation. The approved parent specification was not changed. Accepted B-01, B-02, and B-03 contracts were not changed.

Words in this document:

- MUST and MUST NOT are approved constraints or constraints required by this correction.
- SHOULD is a recommendation.
- OWNER DECISION REQUIRED is not approved.
- DEFERRED is outside B-04 and is not a rule invented here.

## Owner decision record — 3 December 2026

The owner approved the following recommendations, subject to the explicit amendments and unresolved implementation details below:

| Decision | Owner decision | Status |
|---|---|---|
| D1 | CLR contracts and ordinary C# validation | Approved |
| D2-A | New stable metadata identifier types | Approved |
| D2-B | Stable plugin-owned metadata namespace, distinct from application namespace | Separation principle approved; exact namespace source must be finalized before implementation |
| D3 | Expanded closed type catalog, including Decimal, Float, Double, Time, Spatial, Longitude, and Latitude | Approved with implementation details listed under D3 |
| D4 | Calculated fields are editable; user-edited final values are persisted | Approved; recalculation-after-override rule requires confirmation |
| D5 | Closed relationship cardinality and ownership sets | Approved |
| D6 | Definition-version compatibility | Deferred |
| D7 | Proposed closed diagnostic vocabulary | Approved |
| D8 | Same-layer conflict resolution | Deferred |
| D9 | Five-property presentation allow-list | Approved |
| D10 | Unknown metadata categories fail closed | Approved |

**No implementation authorization is granted by these decisions.** P001-B-04 must be revised, reviewed, and explicitly accepted before implementation authorization.

### Owner-approved financial calculated-field examples

The calculated-editable contract applies at minimum to GST amount, discount amount, taxable value, and invoice value. The system calculates these values from related inputs; the user may correct the result to match a vendor/supplier invoice; and the corrected value is the final value to persist for that calculation cycle. This is a field-value behavior, not permission to alter protected metadata or bypass accounting validation.

### Unresolved items before implementation

1. D2-B: exact source and representation of the plugin-owned metadata namespace.
2. D3: Integer range; Decimal precision/scale and rounding; Float/Double precision contract; DateTime time-zone semantics; Longitude/Latitude numeric precision; Spatial geometry forms, CRS/SRID, serialization, and validation.
3. D4: whether a dependency change clears a prior manual override or preserves it until an explicit reset. Recommended: clear on dependency change, recalculate, then permit a new edit.
4. Calculation ownership: §10.4 assigns Calculation declarations to B-05; the B-05 specification must explicitly confirm calculation dependency execution, recalculation, override handling, and final-value persistence responsibilities. B-04 only specifies the metadata contract and behavior requirement.

## 1. Task identity and status

| Item | Value |
|---|---|
| Task | P001-B-04 |
| Title | Metadata definition and schema-validation contracts |
| Status | Owner decisions recorded; specification revision and final owner acceptance pending |
| Implementation | Not authorized |
| Parent | P001-B remains Implementing and is not complete |

## 2. Parent specification references

| Parent section | Use in this task |
|---|---|
| §7.1 | One reusable Metadata Engine. Plugins declare metadata. Plugins MUST NOT host a second engine. |
| §7.2 | Independent versions. A plugin upgrade MUST NOT automatically invalidate instance UI customizations. |
| §7.3 | The sixteen approved metadata categories. Invalid metadata is rejected as a complete definition. |
| §7.4 | Entity metadata members and private-entity ownership. |
| §7.5 | Field metadata members. Presentation stays distinct from business semantics. |
| §7.6 | Relationship metadata members. Child selection requires an eligible declared relationship. |
| §7.8 | Approved precedence. B-04 preserves it as a constraint. It does not execute a resolver. |
| §7.9 | Administrator ownership of instance customization. User preferences are separate. |
| §13 | Metadata Definition and Metadata Validation are the B-04 boundaries. |
| §14 | Proposed project locations are not verified file targets until inspection. |
| §17 | B-DEC-06, B-DEC-07, B-DEC-08, B-DEC-14, B-DEC-15, B-DEC-16, B-DEC-21. |
| §18.4 | Structural metadata tests. Resolver execution tests are not B-04 tests. |
| §19 | Parent acceptance still requires later increments. B-04 does not complete P001-B. |
| §20 | B-04 is metadata definition and schema-validation contracts. |
| §21–22 | Specification review is separate from implementation authorization. |

## 3. Objective and scope

B-04 defines independently testable contracts for metadata definitions and structural schema validation.

In scope:

- Metadata definition contracts.
- Structural schema-validation contracts.
- Definition identity and ownership.
- Metadata category contracts and the meaning of a reference.
- Structural validation diagnostics and outcomes.
- Compatibility facts needed to validate a definition, limited to rules already approved.
- Metadata layer and customization contracts that preserve the approved precedence model.
- Explicit constraints on which layers may override or extend other layers.

Out of scope for this task:

- A general-purpose metadata resolution engine.
- Conflict-resolution algorithms.
- Resolver execution tests.
- Definition-version upgrade or migration.
- Runtime validation, rendering, authorization, and persistence.

A plugin MUST declare metadata through these contracts. A plugin MUST NOT implement a competing metadata engine for the same declarations.

Creating or validating a definition MUST NOT mutate a plugin manifest, an application definition, an application instance, or a composition.

## 4. Approved architectural constraints

The following are approved and are not open decisions.

- Metadata is reusable EAOS infrastructure. It is not reimplemented inside each plugin. (§7.1, B-DEC-06)
- The version types in section 12 are independent. None is a substitute for another. (§7.2, B-DEC-07)
- A change to plugin version MUST NOT, by itself, invalidate an application-instance customization. Compatibility MUST be validated explicitly. No such definition-version policy is approved yet; see D6.
- A calculated field is not inherently read-only. Calculated fields MUST be editable under the approved calculated-value/override behavior in section 8.1. A calculated amount MUST be capable of retaining a user-entered final value for persistence.
- `InstanceMetadataVersion` on `ApplicationInstanceIdentity` is the version of the validated instance metadata context. It is not the customization definition's own `MetadataDefinitionVersion`. B-04 MUST NOT introduce a second instance-metadata version.
- The approved precedence is plugin base, then application defaults, then application-instance customization, then permitted user presentation preferences. (§7.8, B-DEC-08)
- That precedence is a constraint on any future resolver. B-04 does not execute it.
- A higher layer MUST NOT change business semantics, field data type, mandatory business validation, authorization, persistence behavior, or plugin ownership.
- A future resolver MUST be deterministic. It MUST NOT choose between same-layer conflicts by registration order or by any other unstated selection. The algorithm is DEFERRED.
- Plugin base metadata MUST remain a separate record from application-instance customization. (B-DEC-21)
- A plugin MUST NOT redefine another plugin's private entity. Cross-plugin use MUST go through a declared public contract. That public-contract type is not established for B-04, so B-04 fails closed; see section 15.
- Each application instance's customization is independent. One instance MUST NOT read or write another instance's customization. (§3.4, §7.9)
- One application instance has one database. Plugin-owned data stays owned by that plugin. B-04 does not share metadata across instances.
- Metadata operations MUST use a validated application-instance context when the record is instance-scoped. Browser-supplied tenant, instance, or database identifiers are not authoritative.
- Application administrators own instance metadata customization through UIC and the applicable constraints. Ordinary business-data access does not grant that authority. (B-DEC-14, §7.9) Evaluating that authority is B-07.
- Workflow definitions are optional. The Metadata Engine MUST NOT require every entity to declare a workflow. (B-DEC-15)
- An invalid metadata definition MUST be rejected as a whole. Partial activation is prohibited. (B-DEC-16, §7.3)
- Unknown categories fail closed. No approved extension mechanism exists.
- B-04 MUST NOT execute shared validation, enforce Projection invariants, evaluate authorization, render DruChi Elements, or resolve dependency graphs.

## 5. Reused B-01, B-02, and B-03 contracts

Inspection confirmed these accepted types. B-04 MUST reuse them and MUST NOT change their behavior.

| Existing contract | Reuse |
|---|---|
| `PluginId`, `PluginVersion`, `PublisherId` | Owning plugin. Plugin version is not a metadata version. |
| `ApplicationId`, `ApplicationDefinitionVersion` | Application identity and application definition version. This specification uses `ApplicationDefinitionVersion` for the correction's "ApplicationVersion". No second application version type is added. |
| `ApplicationInstanceId`, `TenantId`, `FirmId` | Validated instance context. Not caller-supplied database identity. |
| `MetadataNamespace` | Existing stable namespace type. Where it binds is section 14 and D2. |
| `MetadataSchemaVersion`, `MetadataDefinitionVersion` | Schema shape and one definition's identity version. The definition version is not a range. |
| `MetadataSchemaCompatibility` | The only approved metadata compatibility range. B-04 MUST call `IsSatisfiedBy` for schema compatibility. |
| `CompositionVersion` | Instance plugin-composition version. Not metadata compatibility. |
| `DatabaseMigrationVersion` | Migration identity. It is a timestamp-and-name token, not a semantic version. |
| `InstanceMetadataVersion` | Version of the validated instance metadata context. Not the customization definition's own `MetadataSchemaVersion` or `MetadataDefinitionVersion`. |
| `CapabilityId` | Capability references stay capability ids. B-04 does not resolve them. |
| `PluginManifest`, `PluginIdentity` | Ownership is checked against a supplied manifest or identity. B-04 does not register plugins. |
| `ApplicationDefinition` | Supplies `MetadataNamespace` and `ApplicationDefinitionVersion` for application context. |
| `ApplicationInstanceIdentity` | The validated instance, including `InstanceMetadataVersion`. B-04 does not create or mutate one. |
| B-03 dependency and composition contracts | Unchanged. Metadata validation MUST NOT walk edges or discover cycles. |

`PlatformIdentifier` requires a stable identifier of 3–64 lowercase letters, digits, or hyphens, with no leading hyphen. New metadata identifiers SHOULD use that rule. The type names and their assembly location are D2.

`DependencyDiagnosticCode` is the accepted dependency diagnostic vocabulary: Missing, Incompatible, Conflict, Cycle, AmbiguousCapabilityProvider, AmbiguousPluginVersion, InvalidProviderSelection, InvalidReplacement, MissingReplacement, UnsatisfiedConstraints. Metadata diagnostics MUST NOT reuse that enum or those names.

## 6. Metadata definition model

A metadata definition is one complete declaration. It is not a database row, not an active runtime document, and not a global registry entry.

The envelope MUST be able to carry:

| Member | Rule |
|---|---|
| Metadata definition identity | Stable identity of this definition. Not `PluginId` and not an entity or field identity. |
| Definition owner | The authority for this definition. Section 6.2. Not the definition-set owner. |
| Scope | One of plugin base, application context, or instance customization. Section 14. |
| Definition namespace | The namespace of this definition. Section 6.1. Not the definition-set namespace list. |
| Owning plugin | `PluginId` when the definition owner is a plugin. Application or instance context does not replace it. |
| Application context | `ApplicationId` and `ApplicationDefinitionVersion` only when the record is application-scoped or is bound for consumption. Binding MUST NOT transfer ownership. |
| Instance context | `ApplicationInstanceId` only when the record is an instance customization. This is the set context, not a target-descriptor field. |
| Own metadata schema version | `MetadataSchemaVersion` of this declaration. On a customization, this is the customization's own schema version, not the target's. |
| Own metadata definition version | `MetadataDefinitionVersion` of this declaration. On a customization, this is the customization's own exact version, not the target's. |
| Target-version claims | Only on an instance customization. Recorded alongside the target reference in section 6.4. Not part of the composite target identity, and not inferred from the customization's own versions or from `InstanceMetadataVersion`. |
| Category | One approved category from §7.3. |
| Payload or reference kind | Section 10. Entity, field, and relationship have payloads. Other categories use an explicit reference kind. |
| Declared references | Only the reference kinds defined in section 10. |
| Schema compatibility | Checked with the owning plugin's `MetadataSchemaCompatibility` when a plugin owner exists. |
| Validation outcome | Produced by validation. An author-supplied status MUST NOT mark an invalid definition valid. |

The envelope MUST NOT contain a connection string, a tenant database name, or a browser-supplied tenant, instance, or database identifier.

### 6.1 Namespaces

Definition namespace and definition-set namespace are different facts.

A definition namespace belongs to one metadata definition:

- A plugin-owned base definition keeps its plugin namespace. Consuming it MUST NOT rewrite that namespace to an application's `MetadataNamespace`. The concrete plugin-namespace value remains D2.
- An application-owned definition uses that application's `MetadataNamespace`.

A definition set does not have one namespace that every member must share. It has a declared namespace list: the definition namespaces admitted to that validation. The list MAY contain more than one namespace. An application instance MAY consume plugin definitions from more than one plugin namespace. Those namespaces are not a conflict and are not a duplicate.

Each member is checked against its own definition namespace:

- That namespace MUST be one of the set's declared namespaces.
- It MUST be the namespace of that definition, or of the customization's target definition.
- A namespace that is absent from the declared list, or that is not the target definition's namespace, MUST be rejected.
- A matching namespace is not proof of ownership and is not proof of compatibility.

There is no global namespace registry. Namespace membership is only the list supplied with that validation call.

### 6.2 Owners

Definition owner and definition-set owner are different facts. They MAY differ. The definition-set owner does not become the definition owner of the members.

| Fact | Meaning |
|---|---|
| Definition owner | The owner of the target definition. Plugin-owned target: `PluginId`. Application-owned target: `ApplicationId`. |
| Definition-set owner | The context of the set that contains the record. Plugin base set: `PluginId`. Application defaults set: `ApplicationId`. Instance customization set: the validated `ApplicationInstanceId`. |
| Customization target identity | The composite target. It is only the stable definition identity, the definition owner, and the definition namespace. Target category and target-version claims are not part of it. A local entity identifier alone is not sufficient. |
| Customization record ownership reference | The target definition owner retained on the customization record. It is `PluginId` or `ApplicationId`. It MUST NOT be replaced by `ApplicationInstanceId`. |
| Application and instance context | Isolation and binding facts. They MUST NOT replace the target definition owner. |

An instance customization is authored inside an instance-owned customization set. `ApplicationInstanceId` is only that set's definition-set owner. It does not transfer ownership of a plugin-owned or application-owned target to the instance.

The customization record MUST retain the customization record ownership reference and the customization target identity. A customization of a plugin-owned definition continues to name that `PluginId`. A customization of an application-owned definition continues to name that `ApplicationId`. Authority to author or apply a customization is not ownership of the target. Evaluating that authority remains B-07. B-04 adds no persistence entity, table, or ownership-transfer mechanism.

A value on the customization record is a claim. It is not proof of authority. Validation MUST compare the one composite target identity, the target category, and the target-version claims associated with that reference, with the trusted target-definition descriptor in section 11.7. The composite identity is only the stable definition identity, the definition owner, and the definition namespace. Category and target-version claims are attributes of the target reference. They are not additional identity dimensions and they are not a second identity. The customization's own schema version, own definition version, and `InstanceMetadataVersion` are not those claims. Deciding who may customize remains B-07.

### 6.4 Version facts and target-version claims

These version facts are distinct. None is inferred from another.

| Group | Facts | Source |
|---|---|---|
| Customization definition's own versions | Its own `MetadataSchemaVersion` and its own `MetadataDefinitionVersion` | The customization declaration |
| Instance-context version | `InstanceMetadataVersion` | The validated instance context. This is the instance metadata context version. It is not the customization definition's own version |
| Target-version claims | The expected target `MetadataSchemaVersion` and the expected target `MetadataDefinitionVersion` | Recorded alongside the customization target reference. Not members of the composite target identity. Not the customization's own version fields and not `InstanceMetadataVersion` |
| Trusted descriptor facts | The actual target `MetadataSchemaVersion` and the actual target `MetadataDefinitionVersion`, plus the composite target identity and the target category | The trusted-input parameter in section 11.7. Category and actual versions are attributes, not uniqueness-key dimensions |

An instance customization MUST record both expected target-version claims alongside its customization target reference. They name the exact target schema version and the exact target definition version the customization expects. Section 11.7 compares each expected value with the descriptor's actual value by exact equality. That comparison is an identity and consistency check. It is not a compatibility range, not an accepted compatibility pair, not `MetadataSchemaCompatibility`, and not `InstanceMetadataVersion`.

These claims are conceptual members of the customization record, associated with the target reference. They are not a persistence schema and not a stored compatibility policy. Definition-version compatibility remains D6 and stays deferred.

### 6.3 Definition set

A definition set is the collection supplied to one validation call. It is not a global mutable registry.

| Fact | Rule |
|---|---|
| Identity | The set has no separate registry id. It is identified by its scope, definition-set owner, declared namespace list, and the version facts supplied with the call. |
| Definition-set owner | Section 6.2. It does not acquire the members' definition owners. |
| Declared namespaces | The namespace list in section 6.1. Not one uniform namespace. |
| Context | Application and instance facts only when the scope uses them. A plugin base set does not require an instance. |
| Membership | The entity, field, relationship, and category declarations included in the call. Each keeps its own definition owner and definition namespace. |
| Internal references | Section 10. A missing declaration identity is an unresolved reference. A missing payload is a different error. |
| External references | A reference to another plugin is not resolved by searching outside the set. Section 15. |

An instance customization set is grouped by the validated `ApplicationInstanceId`. Customizations whose targets use different plugin namespaces are members of that one set when each target namespace is declared for the call. They are validated per target. They are not rewritten into one namespace.

Two definition sets supplied for two instances are two validations. Identical plugin base content in those sets is not a duplicate and is not one shared mutable record.

## 7. Entity metadata contract

An entity payload MUST identify:

- A stable entity identifier. Display text is not that identifier.
- The owning `PluginId`.
- `MetadataSchemaVersion` and `MetadataDefinitionVersion`.
- Field definitions owned by that entity.
- Relationship definitions owned by that entity.
- Lookup references, using the reference kind in section 10.
- Validation declaration references, using that reference kind.
- Calculation declaration references, using that reference kind.
- Permission references, using that reference kind.
- Supported UI presentation declarations. These are presentation facts, not a second entity identity.
- An optional workflow reference. Absence of a workflow is valid.

The entity identifier is stable across `MetadataDefinitionVersion` values of that same entity. B-04 does not define rename, deletion, conversion, or data migration when a version changes. That behavior is DEFERRED.

The same local entity identifier under two definition owners, or under two definition namespaces, is two definitions. It is not one entity and it is not a duplicate.

A plugin MUST NOT publish a second definition for an entity identity it does not own. That is a private-entity redefinition and MUST be rejected.

B-04 MUST NOT define Product, Inventory, Sales, or any other Commerce business entity.

## 8. Field metadata contract

A field payload MUST identify:

| Member | Boundary |
|---|---|
| Stable field identifier | Identity within the owning entity. Not the display label and not presentation order. |
| Display label | Presentation text. |
| Data type | A declared type. The allowed set is D3. |
| Required or optional | A business-requirement declaration. Execution is B-05. |
| Nullability | Whether a value may be absent. Combinations are D4. |
| Default value declaration | Declared only. B-04 does not apply it. |
| Length and precision | Structural constraints for types that use them. |
| Format and display hints | Presentation. |
| Lookup association | A reference to a lookup declaration identity. Section 10. Lookup behavior is deferred. |
| Relationship association | A reference to a relationship payload in the same definition set. A deferred declaration does not satisfy it. |
| Validation references | References to validation declaration identities. The shared validation engine is B-05. |
| Calculated behavior and editability | A calculated field is editable. The calculation declaration identifies the calculation; execution is outside B-04. See §8.1. |
| Visibility and presentation hints | Presentation. |

The field identifier is stable across definition versions of the same entity. A later definition version that presents a different label has not created a new field. Rename, deletion, type conversion, and stored-data migration are DEFERRED.

### 8.1 Calculated fields: editable result and user override

A calculated field declares a calculation reference and remains editable. `Calculated` describes how an initial or refreshed value is produced; it MUST NOT imply `ReadOnly`. B-04 defines this metadata contract and its structural constraints. It does not execute formulas, recalculate values, persist values, or implement the calculation engine.

The required logical behavior for a calculated field is:

1. When a related input/dependency changes, the later calculation runtime computes a new calculated result.
2. That result becomes the current calculated value presented to the user.
3. After that calculation, the user MAY edit the calculated field when permitted by the field and application rules.
4. If the user edits it, the user-entered value becomes the final value to persist; it takes precedence over the calculated result for that calculation cycle.
5. If the user does not edit it, the calculated result is the final value to persist.
6. The persisted value MUST be the final value (user override when present, otherwise calculated result), not an earlier intermediate value.

The runtime SHOULD retain enough state to distinguish the calculated result from a user override, so it can determine which value is final. B-04 does not prescribe database columns, audit tables, or a persistence schema.

**Recalculation after a user override:** the owner has not yet specified whether a subsequent dependency change automatically clears the previous override and replaces it with a fresh calculated result, or preserves the override until explicitly reset. The recommended default is: a dependency change starts a new calculation cycle, refreshes the calculated result, and clears the previous override; the user may then edit the refreshed result again. This recommendation requires explicit owner confirmation before implementation.

Calculated fields MUST NOT be structurally rejected merely because they are editable. A calculated field marked read-only MUST be rejected under this approved contract. Non-calculated fields MAY be read-only where their business and application rules require it.

Financial calculated fields such as GST amount, discount amount, taxable value, and invoice value MUST support this editable-result behavior. This permits the user to reconcile system-calculated amounts with a supplier/vendor invoice while preserving the final entered amount for persistence. The calculation formula, tax/rounding policy, accounting treatment, and runtime execution remain outside B-04 and require their respective approved contracts.

B-04 MUST NOT interpret an editable calculated amount as permission to alter protected field type, entity ownership, authorization, or other protected metadata.

Business semantics and visual presentation MUST remain distinct. A customization record MUST NOT change a field's data type, required flag, nullability, validation references, permission references, identity, or owning plugin. Those are protected. Checking that a customization record does not carry a protected change is structural validation of that record. It is not resolver execution.

B-04 MUST NOT execute field validation, calculate a value, or render a control.

## 9. Relationship metadata contract

A relationship payload MUST identify:

- A stable relationship identifier. Not a display label.
- Source entity and source field.
- Target entity and target field.
- Cardinality.
- Ownership direction.
- Parent/child behavior.
- Delete and update constraint declarations where the relationship uses them.
- Lookup eligibility.
- Projection eligibility.

The relationship identifier is stable across definition versions of the owning entity. Rename and migration behavior are DEFERRED.

Cardinality and ownership representation are D5. A relationship source or target requires a payload identity. A missing entity or field payload is a missing payload target. A deferred category declaration MUST NOT satisfy that requirement. A cardinality or ownership value outside the approved set MUST be rejected. A parent/child flag that contradicts the approved ownership rule MUST be rejected.

Lookup eligibility and Projection eligibility are declarations only. Selecting child fields, enforcing Projection invariants, and authorizing that selection are B-06 and B-07. B-04 MUST NOT accept a Projection payload.

A relationship target owned by another plugin is a cross-plugin reference. Section 15. B-04 does not treat that target as present merely because the other plugin is installed.

## 10. Metadata category and reference semantics

The category set is the sixteen names in §7.3:

Entity, Field, Relationship, Lookup, Form, List/Table, Detail, Validation, Calculation, Action, Permission, Entitlement, Report, Custom Function, Workflow, Projection.

Three reference meanings are distinct and MUST NOT be stored as the same unmarked value.

Three identities are distinct:

| Identity | Meaning |
|---|---|
| Declaration identity | The stable identity of a metadata declaration. It identifies that declaration whether its payload is defined in B-04 or deferred. |
| Reference identity | The identity carried by a field, entity, or relationship that points at a declaration. It MUST name the declaration identity, the expected category, the definition owner, and the definition namespace. |
| Payload target identity | The entity, field, or relationship payload a reference requires when that reference kind needs a payload. A deferred declaration does not have one. |

| Kind | Meaning |
|---|---|
| Internal definition reference | Points at a declaration identity in the current definition set. Section 10.1 states when that declaration must also have a payload. |
| Deferred category declaration | States that an approved category is recognized and that its payload contract is not part of B-04. The declaration itself has no payload target. |
| Cross-plugin public reference | Would point at another plugin's explicitly public definition. That contract is DEFERRED. B-04 does not accept this kind. |

### 10.1 Payloads and permitted deferred references

Entity, Field, and Relationship use payloads, not deferred declarations.

A relationship source or target, and a field's relationship association, require a payload target identity in the same definition set. A deferred declaration MUST NOT satisfy that requirement. If the named declaration is absent, the error is an unresolved reference. If the named declaration exists but has no payload, the error is a missing payload target.

An entity or field MAY reference a deferred declaration's declaration identity for Lookup, Validation, Calculation, Permission, and an optional Workflow. That reference is permitted only as a structural reference:

- The declaration MUST exist in the supplied definition set.
- Its category MUST be the category the reference expects.
- Its definition owner and definition namespace MUST match the reference identity.
- The reference is structurally resolved. It MUST NOT be reported as unresolved.
- No lookup, validation, calculation, permission, or workflow behavior is executed.
- The declaration identity MUST NOT be treated as a payload target identity.

Form, List/Table, Detail, Action, Entitlement, Report, Custom Function, and Projection declarations are not targets of those entity or field references in B-04. A reference that expects one of those categories is a missing payload target until the later increment defines the payload. This does not reject the declaration itself when nothing references it.

### 10.2 Deferred category declarations

Lookup, Form, List/Table, Detail, Validation, Calculation, Action, Permission, Entitlement, Report, Custom Function, Workflow, and Projection are deferred category declarations in B-04.

A deferred category declaration MUST carry:

- The approved category.
- Its own declaration identity.
- Its own definition owner. That owner is not replaced by the definition-set owner.
- Its own definition namespace. That namespace is not replaced by another namespace in the set.
- Schema version and definition version of the declaration itself.

It MUST NOT carry a payload target identity. A declaration that nothing references is valid. Validation MUST NOT require a payload for it.

Workflow remains optional. An entity without a workflow reference is valid.

### 10.3 Outcomes

| Situation | Outcome |
|---|---|
| Internal reference to an entity, field, or relationship payload in the set, with matching category, definition owner, and definition namespace | Valid payload reference |
| Internal reference to a permitted deferred declaration in the set, with matching category, definition owner, and definition namespace | Valid deferred-declaration reference. Not unresolved. |
| Deferred category declaration with an approved category and no reference to it | Valid deferred declaration |
| Reference whose declaration identity is absent from the set | Unresolved reference, error |
| Declaration exists but its category is not the expected category | Wrong category, error |
| Declaration exists but its definition owner is not the referenced owner | Wrong owner, error |
| Declaration exists but its definition namespace is not the referenced namespace | Wrong namespace, error |
| Reference kind requires a payload, and the declaration has none | Missing payload target, error |
| Category outside the sixteen names | Unsupported category, error |
| Cross-plugin public reference | Not accepted in B-04, error. Section 15. |

A permitted reference to a deferred declaration MUST NOT be reported as an unresolved reference. A deferred declaration MUST NOT be accepted where a payload target is required.

### 10.4 Later owners

| Category | B-04 form | Later owner of the payload |
|---|---|---|
| Entity, Field, Relationship | Payload | B-04 |
| Lookup, Form, List/Table, Detail, Action, Report, Custom Function | Deferred declaration | Later UI or domain increments |
| Validation, Calculation | Deferred declaration | B-05 |
| Projection | Deferred declaration | B-06 |
| Permission, Entitlement | Deferred declaration | B-07 |
| Workflow | Optional deferred declaration. No states or transitions | Outside P001-B unless separately authorized |

## 11. Metadata schema-validation contract

Validation is a pure function over the supplied definition set, the supplied application, plugin, and instance facts, and, for an instance customization, the trusted-input parameter in section 11.7. It MUST be deterministic, side-effect free, and independent of database access and plugin loading. Input order MUST NOT change the diagnostic set or the diagnostic order.

It does not persist, activate, repair, merge layers, resolve dependencies, authenticate callers, or decide whether an arbitrary object came from trusted infrastructure.

### 11.1 Identity and structural validity

Validation MUST check that:

- Identifiers and version values are well-formed.
- Required envelope and payload members are present.
- Referenced owners and in-set targets are identifiable.
- Required context for the record's scope is present.
- A version of one type is not supplied where another version type is required.
- Duplicate identities match section 16.
- Field and relationship identities are not display labels.
- A permitted reference to an existing deferred declaration is not an unresolved reference, and that declaration is not a payload target.
- A customization record does not include a protected semantic change.
- An instance customization records expected target-version claims alongside its target reference. Those claims are not part of the composite target identity, and they are not its own schema version, its own definition version, or `InstanceMetadataVersion`.

### 11.2 Explicit compatibility

The only approved compatibility algorithm in B-04 is `MetadataSchemaCompatibility.IsSatisfiedBy` for a plugin-owned definition's `MetadataSchemaVersion`.

B-04 MUST NOT:

- Treat `MetadataDefinitionVersion` as a range.
- Treat a newer definition version as automatically compatible.
- Treat a plugin upgrade as compatibility of existing customizations.
- Invent application-version, composition-version, or migration-version compatibility rules.
- Interpret a matching `ApplicationId` or `ApplicationInstanceId` as proof of version compatibility.

Definition-version compatibility policy is DEFERRED. See D6.

### 11.3 Context and ownership

Validation MUST check that:

- A plugin base definition's definition owner is the trusted `PluginId` for that definition.
- An application-owned definition's definition owner is the trusted `ApplicationId`.
- The definition-set owner is recorded separately and does not replace either definition owner.
- An instance customization names the validated `ApplicationInstanceId` of its set and no other instance. That id is the definition-set owner only.
- The customization record ownership reference matches the descriptor's target definition owner and is not the `ApplicationInstanceId`.
- The customization target identity matches the descriptor in section 11.7. A claim that disagrees is rejected.
- The customization record's `ApplicationInstanceId` matches the definition-set `ApplicationInstanceId`. That comparison does not read an instance id from the descriptor.
- The expected target schema version and expected target definition version in section 6.4 match the descriptor's actual versions. The customization's own versions are not used for that comparison.
- Each definition namespace is in the set's declared namespace list and matches that definition or customization target. Section 6.1.

Matching context proves scope. It does not prove version compatibility, ownership, or namespace agreement.

### 11.4 Non-substitution

These invariants are approved:

- A compatible metadata schema does not make every metadata definition compatible.
- A plugin upgrade does not make existing customizations compatible.
- An application definition version does not replace a plugin version.
- A composition version does not replace an instance metadata version.
- A database migration version does not establish metadata-definition compatibility.
- Exact equality of the expected target `MetadataDefinitionVersion` and the descriptor's actual `MetadataDefinitionVersion` verifies that the descriptor names that version. It does not store a compatibility pair and it does not make two different definition versions compatible. D6 stays deferred.

### 11.5 Outcomes

| Outcome | Meaning |
|---|---|
| Schema validity | The payload matches the named schema version, and that version satisfies `MetadataSchemaCompatibility` when a plugin owner applies. |
| Definition structural validity | Required members, identifiers, duplicates, reference kinds, and illegal combinations. |
| Explicit compatibility | Schema compatibility only, until a definition-version policy is approved. |
| Ownership and context | Owner, namespace, and instance or application scope. |

Any error-level diagnostic makes the whole definition set invalid. The result MUST NOT expose an accepted subset. B-04 validators emit errors only. Other severities are not approved for this task.

### 11.6 Diagnostics

A structural diagnostic MUST carry:

| Member | Rule |
|---|---|
| Code | A stable metadata diagnostic code. Not `DependencyDiagnosticCode`. |
| Severity | Error for every diagnostic B-04 emits. |
| Definition identity or scope | The definition, entity, field, relationship, or set the finding concerns. |
| Path | The member path when the finding concerns one member. Empty only when the finding concerns the whole set. |
| Message | A concise stable message. It is not the identity of the diagnostic. The code is. |

Order MUST be independent of input enumeration. Compare by code, then definition or scope identity, then path, then message, using ordinal comparison. Do not use registration order, hash codes, culture, or timestamps.

The closed code list is D7. Recommended names, chosen so they do not reuse `DependencyDiagnosticCode`, are: MissingMember, DuplicateEntity, DuplicateField, DuplicateRelationship, InvalidIdentifier, InvalidCategory, InvalidSchemaVersion, UnsupportedSchema, InvalidOwnership, InvalidReference, UnresolvedReference, InvalidRelationship, InvalidCombination, ProhibitedOverride.

No schema technology, serializer, schema registry, or third-party validation library was found in the inspected contracts. B-04 MUST NOT add one unless D1 selects it.

### 11.7 Trusted target-definition descriptor

Structural validation of an instance customization receives trusted target-definition descriptors on a designated trusted-input parameter. A descriptor is not a member of the customization set, not a database row, and not a second definition owner.

Three responsibilities stay separate:

| Responsibility | Who |
|---|---|
| Trust establishment | Trusted EAOS infrastructure, before validation. It alone may place a descriptor on the trusted-input parameter. How that infrastructure proves provenance is DEFERRED. B-04 does not invent a signature, token, marker, or registration scheme. |
| Structural verification | The pure B-04 validator. It compares claims with the parameter it was given. It does not decide whether an arbitrary object came from trusted infrastructure. |
| Authorization | B-07. The validator does not authenticate callers or authorize access. |

The parameter MUST carry only these facts for each descriptor:

| Fact | Role |
|---|---|
| Stable target definition identity | Part of the composite target identity. |
| Target definition owner | `PluginId` or `ApplicationId`. Part of the composite target identity. Never `ApplicationInstanceId`. |
| Target definition namespace | Part of the composite target identity. |
| Target definition category | An attribute of that target. Not an extra identity dimension. |
| Actual target `MetadataSchemaVersion` | An attribute. Not `MetadataSchemaCompatibility`. |
| Actual target `MetadataDefinitionVersion` | An exact attribute. Not a range and not an extra identity dimension. |

The descriptor MUST NOT carry `ApplicationInstanceId`, `PluginVersion`, `CompositionVersion`, `DatabaseMigrationVersion`, `InstanceMetadataVersion`, or `MetadataSchemaCompatibility`. Instance context stays on the customization record and the definition set.

Composite target identity, for uniqueness, is only the stable definition identity, the target definition owner, and the target definition namespace. Two descriptors with that same composite identity are duplicates even when their category or version attributes differ. The same local identifier with a different owner is a different identity. The same local identifier and owner with a different namespace is a different identity. A category or version mismatch does not create a second identity. This uniqueness rule applies only to the descriptors supplied in that call. It is not a global registry.

The validator compares the one composite target identity by its three constituents, then compares attributes. It does not apply a second identity or a different uniqueness key:

1. Stable target definition identity, as one constituent of the composite target identity.
2. Target definition owner, as one constituent of that same composite identity.
3. Target definition namespace, as one constituent of that same composite identity.
4. Target category, an attribute of the target reference, not an identity dimension.
5. Expected target schema version recorded alongside the target reference, against the descriptor's actual schema version.
6. Expected target definition version recorded alongside the target reference, against the descriptor's actual definition version.

Steps 1–3 are one identity comparison. The uniqueness key remains stable definition identity, owner, and namespace.

It also compares the customization record's `ApplicationInstanceId` with the definition-set `ApplicationInstanceId`. That comparison does not use the descriptor.

Browser or client target facts are not authoritative. Copying them into a descriptor-shaped object does not establish trust and MUST NOT be how a value reaches the trusted-input parameter. The pure validator does not detect that copy. The infrastructure boundary MUST refuse it before validation. B-04 MUST NOT load facts from a database, a global registry, plugin loading, or runtime resolution.

Every failure below is an error, uses the diagnostic shape in section 11.6, and rejects the whole set. The code is the approved D7 name. No new diagnostic code is added. Input order MUST NOT change duplicate detection or diagnostic order.

| Failure | Recommended code |
|---|---|
| The trusted-input parameter has no descriptor for the customization target | UnresolvedReference |
| Two descriptors share one composite target identity | InvalidCombination |
| The stable definition identity constituent differs | UnresolvedReference |
| Target owner differs | InvalidOwnership |
| Target namespace differs | InvalidReference |
| Target category differs | InvalidCategory |
| Expected target schema version differs from the actual schema version | InvalidSchemaVersion |
| Expected target definition version differs from the actual definition version | InvalidReference |
| The customization record's `ApplicationInstanceId` differs from the set's `ApplicationInstanceId` | InvalidOwnership |

A definition-version mismatch means the expected exact version is not the descriptor's actual exact version. It MUST NOT be read as compatibility, an upgrade, or a migration. If the facts do not support a compatibility conclusion, validation MUST NOT infer one.

The descriptor confirms identity and the structural facts above. It MUST NOT import another plugin's private declarations, satisfy a cross-plugin reference, or widen section 10 or section 15. A descriptor that names a target outside the current set does not make that target an internal reference.

## 12. Metadata versioning and compatibility

These types MUST remain distinct. A value of one MUST NOT satisfy a parameter of another.

| Name in this correction | Existing type | Purpose |
|---|---|---|
| Plugin version | `PluginVersion` | The plugin package. A change does not by itself invalidate a customization. |
| Metadata schema compatibility | `MetadataSchemaCompatibility` | The only approved schema range. Checked with `IsSatisfiedBy`. |
| Metadata schema version | `MetadataSchemaVersion` | The schema shape a definition uses. |
| Metadata definition version | `MetadataDefinitionVersion` | The exact version of one definition. Not a range and not a compatibility policy. |
| Instance metadata version | `InstanceMetadataVersion` | The version of the validated instance metadata context. Not the customization definition's own `MetadataDefinitionVersion`. No second instance-metadata version is added. |
| Application version | `ApplicationDefinitionVersion` | The application definition. Not a plugin version and not a metadata schema version. |
| Composition version | `CompositionVersion` | The instance's selected plugins. Not an instance metadata version. |
| Database migration version | `DatabaseMigrationVersion` | A migration token. Not semantic and not definition compatibility. |

`MetadataSchemaCompatibility` is the only approved compatibility algorithm. Exact equality of an expected target `MetadataDefinitionVersion` and a descriptor's actual `MetadataDefinitionVersion` is an identity and consistency check from section 11.7. It does not approve or store a compatibility pair, and it is not a second compatibility mechanism. B-04 does not upgrade definitions, migrate customizations, or apply migrations.

## 13. Precedence constraints without resolver execution

The approved order remains:

1. Plugin base metadata.
2. Application-level metadata defaults.
3. Application-instance customizations.
4. Permitted user presentation preferences.

B-04 defines the records for those layers and the override constraints. It does not merge them into an effective metadata document. Merge, same-layer conflict selection, and resolver tests are DEFERRED to a separately authorized resolver task.

A layer record MUST classify each carried property as presentation or protected.

Protected properties MUST NOT appear as overrides on application defaults, instance customizations, or user presentation preferences. Protected properties are business semantics, field data type, required and mandatory validation declarations, authorization and permission references, persistence behavior, plugin ownership, entity identity, field identity, and relationship structure. The editable value of a calculated field is business data, not a metadata-layer override; the calculated-field behavior in §8.1 does not permit a higher metadata layer to change protected metadata.

Presentation properties are the only properties a higher layer may carry as overrides. The exact allow-list is D9. Until D9 is approved, B-04 MUST reject every higher-layer record that changes a protected property, and MUST NOT invent additional presentation properties.

Plugin base and instance customization MUST be separate values. Validation MUST NOT write one into the other.

Same-layer conflicts MUST NOT be resolved by registration order. B-04 does not choose a winner. D8 is DEFERRED.

## 14. Plugin ownership, application context, and instance isolation

Three scopes are separate.

### 14.1 Plugin-owned base metadata

- The plugin remains the definition owner.
- Consuming an application does not give that application permission to mutate the plugin's protected base definitions.
- Reusable plugin metadata MUST remain usable by a compatible application without transferring ownership.
- The namespace MUST identify that plugin-owned scope. It MUST NOT be rewritten to the consuming application's `MetadataNamespace`.
- Whether that namespace is a new plugin metadata namespace or another existing value is D2. It is not approved.

### 14.2 Application-level metadata context

- An application declares the plugins it supports through the accepted `ApplicationDefinition` plugin lists.
- `ApplicationDefinition.MetadataNamespace` is the application's own namespace.
- Application context is a compatibility and binding context. It is an ownership boundary only for metadata the application itself defines.
- Binding a plugin definition into an application MUST NOT convert that definition into an application-owned definition.
- An application default layer may carry presentation overrides only, under section 13. It is not a copy of the plugin base that the application then owns.

How an application names the plugin namespaces it consumes, beyond the plugin ids it already lists, is D2.

### 14.3 Instance-level customization

- A customization record carries the set's validated `ApplicationInstanceId`, its own `MetadataSchemaVersion` and `MetadataDefinitionVersion`, the instance-context `InstanceMetadataVersion`, the composite customization target identity, the customization record ownership reference from section 6.2, and the expected target-version claims recorded alongside that reference. Those claims are not part of the composite identity.
- The instance is the definition-set owner of the customization set. The ownership reference remains the target's `PluginId` or `ApplicationId`.
- Customizations for targets in different plugin namespaces stay in that instance set when those namespaces are declared. Each customization keeps its target namespace and target owner.
- It is isolated to that instance. Another instance that uses the same plugin MUST NOT see or mutate it.
- The one-instance-per-database boundary and plugin-owned private data remain in force.
- B-04 does not introduce cross-instance metadata sharing.
- A customization MUST NOT be stored as a change to the plugin base definition.

### 14.4 Namespace matching

The earlier draft required every definition namespace to equal the application's `MetadataNamespace` whenever the definition was bound to that application. That rule is withdrawn for plugin-owned base definitions because it would collapse plugin ownership into the application.

Replacement, pending D2:

- An application-owned definition MUST use that application's `MetadataNamespace`.
- A plugin-owned base definition MUST keep its plugin namespace and MUST NOT be required to equal the application's `MetadataNamespace`.
- An instance customization MUST keep the target definition's namespace and definition owner, and MUST carry its own validated `ApplicationInstanceId`.
- A set MAY declare more than one namespace. A member whose namespace is not declared, or does not match its target definition, MUST be rejected.
- Two plugin namespaces consumed by one instance are not a namespace conflict and are not a duplicate.

No approved decision currently defines the plugin scope namespace value. D2 remains OWNER DECISION REQUIRED.

## 15. Cross-plugin public references

Three boundaries:

| Boundary | B-04 rule |
|---|---|
| Private metadata | Another plugin MUST NOT reference it. |
| Explicit public metadata contract | Not specified by an accepted contract. DEFERRED. |
| Permitted use of that public contract | DEFERRED with the contract. A public reference would not grant table access, mutation, or ownership. |

Until that contract exists, a reference from one plugin's definition set to another plugin's entity, field, or relationship MUST be rejected. B-04 MUST NOT infer a public contract from installation, a shared capability id, a matching name, or a trusted target-definition descriptor. The descriptor MUST NOT enable a cross-plugin reference.

This does not weaken B-DEC-06. It refuses implicit private access.

## 16. Duplicate identity

| Identity | Duplicate when | Not a duplicate |
|---|---|---|
| Entity | The same target identity appears twice in one definition set. | The same local entity identifier under a different definition owner or definition namespace. The same plugin base content supplied separately for two instances. |
| Field | The same field identifier appears twice on one entity. | The same field identifier on two different entities. |
| Relationship | The same relationship identifier appears twice in one owning entity's set. | A relationship in a different entity or a different instance's set. |
| Set membership | The same definition identity appears twice in one set. | Two sets validated in two calls. |
| Trusted descriptor | Two descriptors in one call share one composite target identity: definition identity, definition owner, and definition namespace. Version or category differences do not make them distinct. | The same local identifier with a different owner, or the same owner with a different namespace. A separate validation call. |

Duplicate detection applies only inside one validation call. It MUST NOT treat separate application instances as one registry.

## 17. Structural validation and later runtime work

| Concern | Where it belongs |
|---|---|
| Shape, identity, ownership, reference kind, schema compatibility, protected-override rejection | B-04 structural validation |
| Field, conditional, cross-field, and entity validation execution | B-05 |
| Projection composition and invariants | B-06 |
| Authorization evaluation | B-07 |
| Rendering | B-08 |
| Persistence, activation, migrations, dependency walking | Not B-04 |

A structural check MUST NOT evaluate a business rule against business data, render a form, or read a database.

## 18. Customization ownership

Approved and unchanged:

- Application administrators own instance customization through UIC, parent-entity permissions, entitlements, and the tenant and instance boundary. (§7.9, B-DEC-14)
- Ordinary users do not gain that authority from business-data access.
- User presentation preferences are not instance customizations. They may carry only presentation overrides and MUST NOT carry security or business metadata.

B-04 defines those records. It does not implement UIC, the permission evaluator, or preference storage. It does not resolve the effective screen.

## 19. Logical contract and project boundaries

| Boundary | B-04 | Not in B-04 |
|---|---|---|
| Metadata Definition | Envelope, payloads, deferred declarations, definition sets | Persistence, activation |
| Metadata Validation | Structural, schema, ownership, and reference-kind checks | Repair, partial acceptance, resolver merge |
| Metadata layers | Separate layer records and protected-property constraints | Effective-document resolution |
| Validation Definition / Result | Deferred declaration only | B-05 |
| Projection Definition | Deferred declaration and eligibility flags only | B-06 |
| Permission Reference | Deferred declaration only | B-07 |

`EAOS.Contracts` has no project references. Metadata contracts SHOULD stay there so they remain independently testable.

`EAOS.PluginPlatform` MUST NOT gain a metadata engine. `EAOS.Host` MUST NOT gain a metadata endpoint in this increment.

## 20. Proposed exact file targets

Inspection on 3 December 2026. This correction created or modified no source, test, project, or solution file.

### Verified existing locations

| Path | Verified state |
|---|---|
| `src/server/EAOS.Contracts/EAOS.Contracts.csproj` | In `EAOS.sln`. No project references. `net10.0`. |
| `src/server/EAOS.Contracts/Identity/` | Accepted identity and version types, including `InstanceMetadataVersion`. |
| `src/server/EAOS.Contracts/Plugins/` | Accepted manifest, dependency, and composition contracts, including `DependencyDiagnosticCode`. |
| `src/server/EAOS.PluginPlatform/EAOS.PluginPlatform.csproj` | In the solution. References only `EAOS.Contracts`. |
| `src/server/EAOS.Metadata/` | Reserved. Project file and README only. Not in `EAOS.sln`. No source files. |
| `src/server/EAOS.Core/` | Reserved. Project file and README only. Not in `EAOS.sln`. No source files. |
| `tests/contracts/EAOS.Contracts.Tests/` | Existing B-01 through B-03 tests. |
| `src/clients/web/application/` and `src/clients/web/druchi-studio/` | No metadata package. |

### Proposed new files

Proposals only. They do not exist. Do not create them under this revision.

| Proposed file | Role |
|---|---|
| `src/server/EAOS.Contracts/Metadata/MetadataDefinitionContract.cs` | Envelope, definition set, category, and reference kinds. |
| `src/server/EAOS.Contracts/Metadata/EntityMetadataContract.cs` | Entity payload. |
| `src/server/EAOS.Contracts/Metadata/FieldMetadataContract.cs` | Field payload. |
| `src/server/EAOS.Contracts/Metadata/RelationshipMetadataContract.cs` | Relationship payload. |
| `src/server/EAOS.Contracts/Metadata/MetadataLayerContract.cs` | Layer records and protected-versus-presentation constraints. Not a resolver. |
| `src/server/EAOS.Contracts/Metadata/MetadataSchemaValidationContract.cs` | Pure structural validation and diagnostics. |
| `tests/contracts/EAOS.Contracts.Tests/MetadataDefinitionTests.cs` | Future tests. Not created now. |

### Left reserved

`EAOS.Metadata` and `EAOS.Core` stay empty and outside the solution. Adding either to the solution requires owner approval. No frontend metadata package is created.

### Not modified

Identity sources, plugin sources, B-01 through B-03 reports, P001-A, and DEV-003.

## 21. Owner decision register

Status values are Approved, Deferred, or Owner Decision Required. A recommendation is not an approval.

### D1 — Serialization and schema representation

**Status:** Owner Approved — 3 December 2026.

**Owner decision:** In-memory CLR contracts and ordinary C# validation. No document-format definition model and no third-party schema-validation library.

**Consequence:** Later persistence must not become a second definition model.

### D2 — Identifier and namespace conventions

**Status:** Partially Approved — 3 December 2026. D2-A and the D2-B separation principle are approved; the exact plugin namespace source remains unresolved.

**Decision:** The type names and location of metadata definition, entity, field, and relationship identifiers, and the namespace value used by plugin-owned base metadata.

**D2-A — Approved:** New `MetadataDefinitionId`, `EntityId`, `FieldId`, and `RelationshipId` values in `EAOS.Contracts.Metadata`, using the existing stable-identifier rule. Do not reuse `PluginId` as those identities and do not add them to Identity sources.

**D2-B — Approved principle:** Plugin base namespace MUST be stable and distinct from `ApplicationDefinition.MetadataNamespace`; consuming an application MUST NOT rewrite it. The exact source and representation of the plugin-owned namespace remain unresolved and MUST be decided before implementation.

**Consequence:** Section 14 cannot be implemented until the plugin namespace source is chosen. Application-owned records can still use the existing application namespace.

### D3 — Data types

**Status:** Owner Approved — 3 December 2026, with spatial representation details requiring confirmation before implementation.

**Owner decision:** Use `Decimal` for currency and financial amounts. Use `Float` and `Double` for approximate fractional numeric values. Add time-only, spatial, longitude, and latitude data types. The approved catalog is closed; arbitrary plugin-defined type strings are not permitted.

**Approved field type catalog:**

| Type | Meaning and structural contract |
|---|---|
| `Text` | Text/string data. Length constraints apply where declared. |
| `Integer` | Whole-number numeric data. Exact storage width and signed range must be fixed by the contract implementation specification. |
| `Decimal` | Exact base-10 decimal representation. Mandatory for currency and financial amounts, including price, GST/tax amount, discount amount, taxable value, invoice value, and other accounting amounts. Precision and scale are explicit structural metadata or centrally defined constraints; binary floating-point types MUST NOT be used for currency. |
| `Float` | Approximate binary floating-point value using single precision. For non-financial fractional measurements where its precision is sufficient. MUST NOT be used for currency or accounting amounts. |
| `Double` | Approximate binary floating-point value using double precision. For non-financial fractional measurements requiring greater range/precision than `Float`. MUST NOT be used for currency or accounting amounts. |
| `Boolean` | True/false data. |
| `Date` | Calendar date without a time-of-day component. |
| `Time` | Time-of-day only, without a calendar date. It MUST NOT be silently converted to `DateTime`. Time-zone semantics are not implied by this type. |
| `DateTime` | Combined date and time. Time-zone/offset normalization policy must be specified by the owning contract before implementation; B-04 does not silently infer it. |
| `Identifier` | Stable identifier data, not a display label. |
| `Longitude` | Geographic longitude, constrained to the inclusive range -180 through +180 degrees. |
| `Latitude` | Geographic latitude, constrained to the inclusive range -90 through +90 degrees. |
| `Spatial` | Spatial/geographic value represented by a typed spatial payload. Geometry family, coordinate reference system/SRID, serialization, and supported geometry forms remain to be confirmed before implementation. |

`Decimal` is the authoritative type for financial arithmetic and persisted monetary values. `Float` and `Double` are approximate numeric types and MUST NOT be substituted for `Decimal` in currency, tax, discount, taxable-value, invoice-value, ledger, or accounting fields. Longitude and latitude are distinct semantic field types and MUST enforce their respective ranges. A spatial field is not interchangeable with a longitude or latitude scalar.

The catalog is closed. A plugin cannot introduce an arbitrary type name. A future domain-specific type requires an explicit owner-approved extension to this catalog.

**Unresolved implementation-level decisions:** exact `Integer` width/range; `Decimal` precision/scale policy and rounding mode; `Float`/`Double` precision contract; `DateTime` time-zone/offset policy; `Longitude`/`Latitude` underlying numeric representation and precision; and `Spatial` geometry family, SRID/CRS, serialization, and validation rules. These must be resolved in the implementation specification before coding. They do not reopen the owner's approval of the semantic type catalog.

### D4 — Nullability, default, and calculated fields

**Status:** Owner Approved — 3 December 2026, amended from the original recommendation.

**Owner decisions:**

- Required and nullability are independent declarations.
- A calculated field MUST be editable; `Computed` MUST NOT imply `ReadOnly`.
- A calculated field marked read-only is structurally invalid under this contract.
- A calculated value is computed when related inputs change. The user may then edit the result.
- If the user edits the result, that edited value is the final value to persist for that calculation cycle. If the user does not edit it, persist the calculated result.
- Financial calculated values, including GST amount, discount amount, taxable value, and invoice value, MUST support user correction and persistence to reconcile with vendor/supplier invoices.
- Non-calculated fields MAY be read-only where required.
- B-04 does not execute calculations or persist values. The calculation runtime and persistence owner must implement the behavior in the appropriate later increment.

**Recalculation after a user override — owner confirmation required:** The recommended behavior is that a change to any calculation dependency starts a new calculation cycle, refreshes the calculated result, and clears the previous manual override; the user may then edit the refreshed result. Confirm whether this is the intended behavior or whether a manual override must survive dependency changes.

**Defaults:** B-04 records default declarations only. It does not apply defaults or introduce a default-value policy.

**Consequence:** B-04 structurally validates calculated-field editability and metadata references. The calculation runtime must preserve the distinction between calculated result, optional user override, and final persisted value. Formula execution, dependency tracking, rounding, audit, and persistence implementation remain outside B-04.

### D5 — Cardinality and ownership

**Status:** Owner Approved — 3 December 2026.

**Decision:** The representation of cardinality, ownership, and parent/child.

**Owner decision:** Cardinality is `OneToOne`, `OneToMany`, `ManyToOne`, or `ManyToMany`. Ownership is `SourceOwnsTarget`, `TargetOwnsSource`, or `None`. Parent/child is valid only when ownership is set and cardinality is `OneToMany` or `ManyToOne`. Delete and update declarations are `Restrict`, `Cascade`, `SetNull`, or `NoAction`. They are declarations only and are not executed by B-04.

**Consequence:** Relationship structural tests depend on this set. B-06 reads the declarations and does not get an implied model.

### D6 — Definition-version compatibility

**Status:** Deferred.

**Decision deferred:** Whether a customization remains compatible when `MetadataDefinitionVersion` changes, who declares that compatibility, where it is stored, whether it is an exact version or a range, and what an upgrade does.

**Why deferred:** No approved EAOS decision defines a definition-version compatibility policy. Option B is selected. B-04 does not approve or store a compatibility pair, a compatibility range, or upgrade behavior.

**What B-04 still permits:** An instance customization records an exact expected target `MetadataDefinitionVersion`, and an exact expected target `MetadataSchemaVersion`, alongside the target reference. Validation compares each expected value with the actual value on the trusted descriptor and rejects a mismatch by exact equality. That claim is an identity and consistency check. It is not a compatibility declaration and it is not an accepted definition-version pair.

**What remains deferred:** A definition-version compatibility policy, compatibility ranges, accepted version-pair rules, automatic compatibility across different definition versions, version upgrade or migration, and any new compatibility mechanism.

**What B-04 still requires:** The version types stay distinct. `MetadataDefinitionVersion` is an exact version. `InstanceMetadataVersion` is the instance-context version and is not a second definition version. Schema compatibility uses `MetadataSchemaCompatibility` only. A plugin upgrade is not definition compatibility.

**Consequence:** A future task must approve the policy before customizations can be accepted or rejected across different definition versions. Exact mismatch rejection does not approve that policy.

### D7 — Diagnostic vocabulary

**Status:** Owner Approved — 3 December 2026.

**Decision:** The closed set of metadata diagnostic codes.

**Owner decision:** Approve the closed diagnostic vocabulary listed in section 11.6, with code, severity, scope, path, and message; deterministic ordering; Error severity for all B-04 diagnostics; no reuse of `DependencyDiagnosticCode`; and rejection of the whole set on any error.

### D8 — Same-layer conflicts

**Status:** Deferred.

**Decision deferred:** How a future resolver behaves when two records in the same precedence layer disagree.

**Constraint that remains:** The future resolver MUST NOT select a winner by registration order or by any other unstated rule. B-04 does not implement that selection.

**Consequence:** B-04 tests do not include resolver conflict cases.

### D9 — Presentation-only properties

**Status:** Owner Approved — 3 December 2026. The protected boundary and five-property allow-list are approved.

**Approved boundary:** Higher layers MUST NOT override business semantics, data type, mandatory validation, authorization, persistence, ownership, or identity. (B-DEC-08, §7.8)

**Owner decision:** Higher layers may override only Display label, Format hint, Display hint, Visibility, and Presentation hint. Default value, required, nullability, validation, permissions, business semantics, data type, ownership, identity, and persistence behavior remain protected.

### D10 — Unknown categories

**Status:** Approved.

**Basis:** B-DEC-16 requires complete rejection of invalid metadata, and no approved category-extension mechanism exists. This correction requires unknown categories to fail closed.

**Rule:** A category outside the sixteen approved names is an error and rejects the whole set. A recognized deferred category is not unknown and is not an unresolved reference.

## 22. Explicit exclusions

B-04 MUST NOT implement:

- A metadata resolver, merge algorithm, or same-layer conflict selector.
- Definition-version upgrade or customization migration.
- Shared validation execution or validation result contracts (B-05).
- Projection payloads or Projection invariant enforcement (B-06).
- Permission catalogue implementation or authorization evaluation (B-07).
- DruChi Elements mapping or rendering (B-08).
- Metadata-driven React forms or lists, or a metadata administration UI.
- Theme Designer changes.
- Database persistence, provisioning, or migrations.
- Runtime activation or plugin loading.
- Plugin installation or lifecycle transitions.
- Production tenant resolution.
- Subscription or entitlement enforcement.
- Commerce business entities.
- A workflow runtime.
- Cross-plugin public metadata contracts beyond the fail-closed boundary.
- Changes to accepted B-01, B-02, or B-03 contracts.
- Closure of EAOS-DEV-003.
- A second metadata engine inside a plugin.

B-04 MUST NOT be combined with B-05 or B-06.

## 23. Test requirements for a future implementation

No tests are created or executed by this revision. After implementation is separately authorized, tests MUST cover the following. They MUST NOT require a resolver.

### Definitions

- A valid entity payload is accepted.
- A missing required member is an error and rejects the set.
- Duplicate entity identifiers in one set are rejected.
- Duplicate field identifiers on one entity are rejected.
- The same field identifier on another entity is not a duplicate.
- The same plugin base content in two instance-scoped validations is not a duplicate.
- A field label is not field identity.
- An invalid identifier is rejected.
- The approved field type catalog includes Text, Integer, Decimal, Float, Double, Boolean, Date, Time, DateTime, Identifier, Longitude, Latitude, and Spatial.
- Currency and financial amounts use Decimal; Float and Double are rejected for currency/accounting fields.
- Time represents time-of-day without a date.
- Longitude values outside -180 through +180 are rejected.
- Latitude values outside -90 through +90 are rejected.
- Spatial values are validated against the owner-approved geometry/CRS/serialization contract once those details are finalized.
- An unknown category is rejected.
- A deferred category declaration without a target is accepted and is not an unresolved reference.
- An internal reference with a missing target is an unresolved reference.
- A cross-plugin entity reference is rejected.
- A plugin-owned definition keeps its plugin namespace when an application consumes it.
- An application-owned definition uses the application namespace.
- An instance customization keeps the target definition namespace and cannot change it.
- Two plugin namespaces in one instance validation are not a duplicate and are not a namespace conflict.
- A namespace that is not declared, or that does not match the target definition, is rejected.
- Two instances using the same plugin metadata stay isolated.
- A plugin-owned definition inside an instance customization keeps its original definition owner.
- The instance set context is not that target's definition owner.
- A customization that names the wrong definition owner or the wrong target identity is rejected.
- The same local entity identifier in two plugins is two definitions.
- A caller-supplied owner cannot override the trusted target owner.
- A plugin-owned target in an instance set keeps that `PluginId` as its ownership reference.
- An application-owned target in an instance set keeps that `ApplicationId` as its ownership reference.
- The instance set owner does not replace the target definition owner.
- A customization whose trusted descriptor matches its target identity and target-version claims passes that structural check.
- The customization's own schema version and own definition version are not used as the target-version claims.
- `InstanceMetadataVersion` is the instance-context version. It is not the customization definition's own version and it is not a target-version claim.
- Expected target versions are attributes recorded alongside the target reference. They are not part of the composite target identity.
- A missing trusted-input descriptor is rejected.
- Two descriptors with the same composite target identity are rejected even when their version facts differ.
- The same local identifier under a different owner is not a duplicate descriptor.
- The same local identifier and owner under a different namespace is not a duplicate descriptor.
- A category or version mismatch is not a second target identity.
- Reversed descriptor input produces the same duplicate diagnostic order.
- An identity, owner, namespace, category, expected schema-version, or expected definition-version mismatch against the descriptor is rejected.
- A customization `ApplicationInstanceId` that differs from the set is rejected.
- That instance comparison does not read an instance id from the descriptor, and the instance id is not part of composite target identity.
- Equal expected and actual `MetadataDefinitionVersion` values do not make a different definition version compatible.
- No migration or upgrade is inferred from a version match or mismatch.
- A trusted descriptor does not make a cross-plugin reference valid.
- A reference to an existing permitted deferred declaration is structurally valid and is not unresolved.
- A reference to a missing declaration is rejected.
- A reference to the wrong category, definition owner, or definition namespace is rejected.
- A deferred declaration is not accepted as a payload target.
- A relationship or other payload-required reference rejects a declaration that has no payload.
- A deferred declaration that nothing references remains valid.
- A cross-plugin reference remains rejected.

Trusted-infrastructure boundary tests are separate from pure structural validator tests:

- Trusted infrastructure can place an established descriptor on the trusted-input parameter.
- A browser or client value cannot enter that parameter.
- Copying a client value into a descriptor-shaped object does not make it trusted input.
- Ordinary untrusted input cannot bypass the trusted-input parameter.

Trusted infrastructure establishes descriptor trust before validation. The pure validator does not authenticate descriptor provenance. It checks the contents and consistency of the descriptor supplied on the trusted-input parameter. Authorization remains B-07.

### Relationships

- A relationship whose in-set source and target exist is accepted.
- A missing in-set target entity or field is rejected.
- A cardinality or ownership outside the approved set is rejected.
- A parent/child flag that contradicts the approved rule is rejected.
- Eligibility flags do not create a Projection payload.

### Versions

- A schema version inside `MetadataSchemaCompatibility` passes.
- A schema version outside it fails.
- A plugin version is not accepted as a schema version.
- An application definition version is not accepted as a plugin version.
- A composition version is not accepted as an instance metadata version.
- A migration token is not accepted as a semantic metadata version.
- `MetadataDefinitionVersion` is not treated as a range.
- A plugin version change alone is not reported as definition compatibility. Definition compatibility is not tested as a policy, because that policy is deferred.
- An exact expected-target definition-version mismatch is rejected. That rejection is a consistency check, not a compatibility policy. D6 remains deferred.

### Calculated fields

- A calculated field remains editable.
- A calculated field marked read-only is rejected.
- A calculated result is the final value when the user does not edit it.
- A user-edited value is the final value to persist for the current calculation cycle.
- Financial calculated amounts can be corrected by the user and the corrected amount is persisted as the final value.
- A dependency change causes recalculation. The override-clearing/preservation behavior is not testable until the owner confirms that rule.

### Layers

- A plugin base record and an instance customization are separate values.
- A customization that changes data type, ownership, or identity is rejected.
- Validation does not produce an effective merged document.
- Diagnostic order is the same for reversed input order.

### Fail-closed behavior

- One error rejects the whole set.
- The result has no accepted subset.
- A customization for a different `ApplicationInstanceId` is rejected.
- No contract property accepts a browser-supplied tenant, instance, or database name as authority.

### Regression

- P001-A behavior is unchanged.
- B-01, B-02, and B-03 contracts are unchanged, including C1–C5.
- DEV-003 sources are unchanged.
- No second metadata engine is introduced.

Future commands, after authorization, SHOULD include the new contract tests, full `EAOS.Contracts.Tests`, `EAOS.PluginPlatform.Tests`, AppConfiguration unit tests, and `dotnet build EAOS.sln --nologo`. Those commands were not run for this revision.

## 24. Acceptance criteria for this specification

This revised specification is ready for final owner review because:

1. Requirements trace to the parent sections in section 2 or to an accepted type.
2. Each version type has one purpose, and no unapproved compatibility algorithm was added.
3. Entity, field, and relationship payloads are defined. Other categories are deferred declarations, not unresolved references.
4. Structural validation is separated from resolver execution and from runtime validation.
5. Precedence remains an approved constraint and is not implemented as a resolver.
6. Plugin ownership, application binding, and instance isolation are separate scopes. Definition owner and definition-set owner are separate, and a set may declare more than one definition namespace.
7. An invalid definition is rejected as a whole.
8. Duplicate scope and field identity are explicit. The composite customization target identity is stable definition identity, owner, and namespace. Target category and expected target versions are attributes recorded alongside that reference, not identity dimensions. `InstanceMetadataVersion` is the instance-context version. The customization record keeps the target owner separately from the instance set context. A trusted descriptor is a separate input and uses the same composite identity as its uniqueness key. The pure validator checks descriptor contents and does not authenticate provenance. A permitted reference to a deferred declaration is not an unresolved reference, and it is not a payload target.
9. Diagnostics have a required shape and a deterministic order. The code list remains D7. The approved field-type catalog and calculated-editable behavior are included; unresolved representation and recalculation details are explicitly identified.
10. B-05, B-06, B-07, and B-08 work is excluded.
11. D1, D2-A, D2-B separation principle, D3, D4, D5, D7, and D9 are approved, subject to the explicitly listed unresolved implementation details. D6 and D8 are deferred. D10 is approved.
12. Section 20 separates verified paths from proposed files.
13. B-01, B-02, and B-03 stay unchanged.
14. The document does not claim implementation, tests, or runtime verification.

Owner review of this revision is still required. Implementation remains unauthorized.

## 25. Handoff to later tasks

| Later task | Receives | Must not assume B-04 did |
|---|---|---|
| Future resolver task | Layer records and protected-property constraints. | A merge algorithm or a same-layer winner. |
| Definition-compatibility task | Distinct version types, schema-only compatibility, and exact target-version equality that is not compatibility. | An approved definition-version policy. |
| Trusted-input infrastructure | The duty to establish descriptors before calling validation. | A signature, token, or other provenance mechanism. B-04 does not define one. |
| B-05 | Deferred validation and calculation declarations. Field declarations. | Execution or a validation result. |
| B-06 | Deferred Projection declarations and eligibility flags. | Projection payloads or invariant enforcement. |
| B-07 | Deferred permission declarations and the customization-authority boundary. | A permission evaluator. |
| B-08 | Presentation facts after D9 is approved. | Component mapping. |
| Public-contract task | The fail-closed cross-plugin boundary. The trusted descriptor does not cross it. | A public metadata reference type. |

## 26. Governance and authorization

| Increment | Status |
|---|---|
| P001-A | Owner Accepted — 2 December 2026 |
| P001-B-01 | Owner Accepted — 2 December 2026 |
| P001-B-02 | Owner Accepted — 3 December 2026 |
| P001-B-03 | Owner Accepted — 3 December 2026 |
| P001-B-04 | Owner decisions D1–D10 recorded, including amended D3/D4. Specification revision and final owner acceptance pending. Implementation is not authorized. |
| P001-B-05 through P001-B-09 | Not Started |
| P001-B | Implementing. Not complete. |
| EAOS-DEV-003 parent | Open / in progress. Not accepted. |

Governance files were not changed by this decision record. The canonical task specification and governance records must be updated by Cursor after owner review. This document does not itself authorize implementation.

No source file, test, project file, package manifest, or solution entry was created or modified.

No commit and no push were made.
