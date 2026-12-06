# EAOS-PRODUCT-001B-04 — Metadata Definition and Schema-Validation Contracts

**Parent specification:** EAOS-PRODUCT-001B v1.0, sections 7.1–7.6, 7.8–7.9, 13–14, 17–22  
**Decisions used:** B-DEC-06, B-DEC-07, B-DEC-08, B-DEC-14, B-DEC-15, B-DEC-16, B-DEC-21  
**Status:** P001-B-04 — Owner Decisions D1–D5, D7, D9–D21 Incorporated; Final Specification Review Pending  
**Implementation:** Not authorized. Specification acceptance and implementation-plan approval remain separate gates. No implementation, tests, or runtime verification are claimed.  
**Repository inspected:** `D:\GitHub\EAOS\DruChi-EAOS`  
**Branch inspected:** `feature/EAOS-PRODUCT-001`  
**HEAD inspected:** `608cd1d` (`608cd1d21f935731c1464775a8e578d8105db046`)  
**Predecessors:** P001-B-01 Owner Accepted 2 December 2026; P001-B-02 Owner Accepted 3 December 2026; P001-B-03 Owner Accepted 3 December 2026  
**Revision:** 3 December 2026 corrections C1–C11 plus owner-approved decisions D1–D5, D7, D9–D21. Revised for final owner review; no implementation or verification performed.

C10–C11 preserve the distinction between customization-owned versions, instance-context version, target-version claims, and composite target identity. Owner-approved decisions D1–D5, D7, D9, and D10–D21 are incorporated. D6 (definition-version compatibility policy) and D8 (same-layer conflict resolution) remain deferred. Two implementation-level clarifications remain explicitly open for final owner review: numeric representation capable of honoring precision 38 without contradicting .NET `decimal` limits, and the initial supported Spatial CRS/validation-engine profile. P001-B remains implementing and incomplete. EAOS-DEV-003 remains open and in progress.

This document prepares the next increment. It does not authorize implementation. The approved parent specification was not changed. Accepted B-01, B-02, and B-03 contracts were not changed.

Words in this document:

- MUST and MUST NOT are approved constraints or constraints required by this correction.
- SHOULD is a recommendation.
- OWNER DECISION REQUIRED is not approved.
- DEFERRED is outside B-04 and is not a rule invented here.

## 1. Task identity and status

| Item | Value |
|---|---|
| Task | P001-B-04 |
| Title | Metadata definition and schema-validation contracts |
| Status | Revised with Owner Decisions D1–D5, D7, D9–D21; Submitted for Final Owner Review |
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

An entity payload MUST identify all of the following members:

- Stable `EntityId`.
- Owning `PluginId`.
- `MetadataSchemaVersion` and `MetadataDefinitionVersion`.
- Field membership: the complete set of field declarations owned by this entity.
- Relationship membership: the complete set of relationship declarations owned by this entity.
- Lookup declaration references.
- Validation declaration references.
- Calculation declaration references.
- Permission declaration references.
- Supported UI presentation declarations, which are presentation facts and not a second entity identity.
- Optional Workflow declaration reference. Absence of a workflow is valid.

The entity identifier is stable across `MetadataDefinitionVersion` values of that same entity. B-04 does not define rename, deletion, conversion, or data migration when a version changes. That behavior is DEFERRED.

The same local entity identifier under two definition owners, or under two definition namespaces, is two definitions. It is not one entity and it is not a duplicate. A plugin MUST NOT publish a second definition for an entity identity it does not own. That private-entity redefinition MUST be rejected.

B-04 MUST NOT define Product, Inventory, Sales, or any other Commerce business entity.

## 8. Field metadata contract

A field payload MUST identify:

| Member | Contract |
|---|---|
| Stable field identifier | `FieldId`, unique within the owning entity; not the display label or presentation order. |
| Display label | Presentation text. |
| Data type | One of the closed D3 type catalog: Text, Integer, Decimal, Float, Double, Boolean, Date, Time, DateTime, Identifier, Longitude, Latitude, Spatial. Unknown/plugin-defined type strings are rejected. |
| Required | Independent business-requirement declaration. |
| Nullable | Independent nullability declaration. Required and nullable are not aliases; each combination is structurally evaluated under D17. |
| Default value declaration | Declaration only. B-04 does not apply the default or infer required/nullability from it. |
| Length / precision / scale | Explicit type-specific structural constraints. Decimal precision, scale and rounding policy are mandatory. Spatial geometry type, SRID, dimensionality, axis order and validity policy are mandatory. |
| Format and display hints | Presentation only. |
| Lookup association | Reference to a Lookup declaration identity. Lookup behavior is deferred. |
| Relationship association | Reference to a Relationship payload in the same definition set. A deferred declaration does not satisfy it. |
| Validation references | References to Validation declaration identities. Shared validation execution is B-05. |
| Calculation references | References to Calculation declaration identities. Formula execution and dependency tracking are B-05. |
| Permission references | References to Permission declaration identities. Authorization evaluation is B-07. |
| Read-only / calculated | Declaration only; a calculated field marked read-only is structurally invalid under D17. |
| Visibility / presentation hints | Presentation only. |

### 8.1 Required, nullable, default and calculated-field rules

`Required` and `Nullable` MUST be represented independently and validated independently. B-04 MUST NOT collapse them into one Boolean or infer one from the other. Defaults are metadata declarations only; B-04 MUST NOT apply a default, synthesize a value, or infer required/nullability from a default declaration.

A calculated field MUST remain editable. A calculated field declared read-only is structurally invalid and MUST be rejected. B-04 declares the field/reference contract only; it does not execute formulas, track dependencies, recalculate, manage manual overrides, or persist a final value. The later calculation runtime (B-05) MUST implement this cycle: dependency changes invalidate the previous manual override; the runtime calculates a new value; the user may edit that value; the manual edit is final for the current cycle, otherwise the calculated result is final; the final value is persisted. These are handoff requirements, not B-04 runtime behavior.

### 8.2 Closed data-type rules

- `Integer` is signed 64-bit. Values outside `[-9223372036854775808, 9223372036854775807]` are invalid.
- `Decimal` is mandatory for currency and financial amounts. `Float` and `Double` MUST NOT be used for financial values.
- `Float` is IEEE 754 single precision. `Double` is IEEE 754 double precision.
- `Date` has no time or timezone. `Time` is time-of-day with no date or timezone. `DateTime` represents a UTC instant; local display conversion is separate.
- `Longitude` and `Latitude` are distinct scalar decimal-degree types, not Spatial geometry. Longitude range is -180 through +180; latitude range is -90 through +90.
- Currency scale is explicitly declared and MUST NOT be assumed to be 2.
- Missing required type-specific constraints MUST be rejected.

### 8.3 Decimal declaration

Every Decimal field MUST declare precision, scale and one closed rounding policy. Precision MUST be between 1 and 38 inclusive. Scale MUST be between 0 and precision inclusive. The approved rounding policies are `ToEven`, `AwayFromZero`, `TowardZero`, `TowardPositiveInfinity`, and `TowardNegativeInfinity`. Missing or out-of-range precision, scale, or rounding policy is invalid. Overflow MUST be rejected; silent truncation, wraparound, or implicit precision reduction is prohibited.

The approved D11 decision names .NET `decimal` while also setting maximum precision to 38. Those requirements are technically inconsistent: .NET `decimal` cannot represent the full SQL Server `decimal(38,s)` domain. This specification therefore records the conflict as D22 and does not silently narrow the approved precision or substitute a different representation. D22 must be resolved before final specification acceptance and implementation.

### 8.4 Spatial declaration

Every Spatial field MUST declare geometry type, SRID, dimensionality (2D or 3D), axis order, and validity policy. The closed geometry catalog is `Point`, `LineString`, `Polygon`, `MultiPoint`, `MultiLineString`, `MultiPolygon`, and `GeometryCollection`. Untyped Spatial is invalid. Empty geometry and invalid geometry are rejected. Every member of a `GeometryCollection` MUST be validated against the supported geometry catalog and CRS profile.

The default SRID is EPSG:4326. SRID is mandatory and MUST NOT be inferred. For EPSG:4326, the contract's canonical coordinate order is X=longitude, Y=latitude; geographic coordinate ranges are longitude -180 through +180 and latitude -90 through +90. 2D is the default dimensionality, but dimensionality MUST still be explicit in each declaration. Other SRIDs are allowed only when explicitly supported by the platform's trusted CRS profile. An unsupported SRID is rejected. No implicit coordinate transformation is performed by B-04.

The validator MUST enforce structural CRS/type/dimensionality/range declarations. Full topology and geometry validity MUST use a standards-based geometry validation implementation; B-04 MUST NOT invent geometry algorithms. The concrete initial supported-SRID profile and validation-engine dependency are D23 and must be resolved before final specification acceptance and implementation.

The field identifier is stable across definition versions of the same entity. Rename, deletion, type conversion, and stored-data migration are DEFERRED. Business semantics and visual presentation MUST remain distinct. A customization MUST NOT change data type, required, nullability, validation references, permission references, identity, or owning plugin. It also MUST NOT alter Decimal or Spatial semantic constraints. B-04 MUST NOT execute field validation, calculate a value, transform coordinates, or render a control.

## 9. Relationship metadata contract

A relationship payload MUST identify:

- Stable `RelationshipId`.
- Source entity and source field.
- Target entity and target field.
- Cardinality: `OneToOne`, `OneToMany`, `ManyToOne`, or `ManyToMany`.
- Ownership: `SourceOwnsTarget`, `TargetOwnsSource`, or `None`.
- Parent/child behavior.
- Delete and update declarations, each from `Restrict`, `Cascade`, `SetNull`, or `NoAction`, where applicable.
- Lookup-eligibility declaration.
- Projection-eligibility declaration.

Parent/child behavior is valid only when ownership is not `None` and cardinality is `OneToMany` or `ManyToOne`. A contradictory parent/child declaration is invalid. `SetNull` is invalid when the affected relationship/field cannot be nullable. These are declarations only; B-04 does not execute delete/update behavior.

Source and target entity/field references MUST resolve to payload identities in the same definition set. A deferred category declaration cannot satisfy a relationship source or target. Lookup and Projection eligibility do not create a Lookup or Projection payload. Projection payloads and invariant enforcement remain B-06; authorization remains B-07.

A relationship target owned by another plugin is a cross-plugin reference and MUST be rejected under section 15, even if that plugin is installed.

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

D19 approves this exact closed code list. No additional diagnostic codes may be introduced by B-04. Failure mapping is mandatory:

| Failure | Code |
|---|---|
| Missing required envelope or payload member | `MissingMember` |
| Duplicate entity / field / relationship identity | `DuplicateEntity` / `DuplicateField` / `DuplicateRelationship` |
| Invalid stable identifier or identifier format | `InvalidIdentifier` |
| Unknown category or unsupported data type / geometry type | `InvalidCategory` |
| Invalid schema version or schema compatibility mismatch | `InvalidSchemaVersion` |
| Unsupported schema shape/version | `UnsupportedSchema` |
| Owner mismatch, invalid owner, or invalid instance/set ownership | `InvalidOwnership` |
| Namespace, category-reference, or other reference identity mismatch | `InvalidReference` |
| Missing trusted target descriptor or missing declaration | `UnresolvedReference` |
| Invalid cardinality, ownership combination, source/target shape, or relationship declaration | `InvalidRelationship` |
| Invalid Decimal/Spatial declaration member, precision/scale/rounding combination, geometry/CRS/dimensionality combination, or invalid required/nullability/default/calculated combination | `InvalidCombination` |
| Attempt to change a protected property, including type, required, nullability, ownership, identity, Decimal semantics, or Spatial semantics | `ProhibitedOverride` |

Section 11.7's trusted-descriptor failure mapping MUST use these same approved codes. D19 also approves the §11.7 failure-to-code table as binding; the table may be refined for clarity but MUST NOT add codes or contradict the mapping above.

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

Every failure below is an error, uses the diagnostic shape in section 11.6, and rejects the whole set. The code is the approved D7 name. D19 confirms that no new diagnostic code is added. Input order MUST NOT change duplicate detection or diagnostic order.

| Failure | Code |
|---|---|
| The trusted-input parameter has no descriptor for the customization target | `UnresolvedReference` |
| Two descriptors share one composite target identity | `InvalidCombination` |
| The stable definition identity constituent differs | `UnresolvedReference` |
| Target owner differs | `InvalidOwnership` |
| Target namespace differs | `InvalidReference` |
| Target category differs | `InvalidCategory` |
| Expected target schema version differs from the actual schema version | `InvalidSchemaVersion` |
| Expected target definition version differs from the actual definition version | `InvalidReference` |
| The customization record's `ApplicationInstanceId` differs from the set's `ApplicationInstanceId` | `InvalidOwnership` |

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

Protected properties MUST NOT appear as overrides on application defaults, instance customizations, or user presentation preferences. Protected properties are business semantics, field data type, required and mandatory validation declarations, authorization and permission references, persistence behavior, plugin ownership, entity identity, field identity, and relationship structure.

Presentation properties are the only properties a higher layer may carry as overrides. The exact allow-list is D9. Until D9 is approved, B-04 MUST reject every higher-layer record that changes a protected property, and MUST NOT invent additional presentation properties.

Plugin base and instance customization MUST be separate values. Validation MUST NOT write one into the other.

Same-layer conflicts MUST NOT be resolved by registration order. B-04 does not choose a winner. D8 is DEFERRED.

## 14. Plugin ownership, application context, and instance isolation

Three scopes are separate.

### 14.1 Plugin-owned base metadata

- The plugin remains the definition owner.
- Consuming an application does not give that application permission to mutate the plugin's protected base definitions.
- Reusable plugin metadata MUST remain usable by a compatible application without transferring ownership.
- The namespace MUST be derived from the trusted `PluginId` stable identifier, parsed as the existing `MetadataNamespace`. It MUST remain stable across plugin versions and MUST NOT be rewritten to the consuming application's `MetadataNamespace`. No second namespace type or global namespace registry is introduced. Browser/payload-supplied plugin identity is not a trusted source.

### 14.2 Application-level metadata context

- An application declares the plugins it supports through the accepted `ApplicationDefinition` plugin lists.
- `ApplicationDefinition.MetadataNamespace` is the application's own namespace.
- Application context is a compatibility and binding context. It is an ownership boundary only for metadata the application itself defines.
- Binding a plugin definition into an application MUST NOT convert that definition into an application-owned definition.
- An application default layer may carry presentation overrides only, under section 13. It is not a copy of the plugin base that the application then owns.

The namespace list supplied to validation MUST contain the plugin namespaces derived from trusted plugin identities for the plugin definitions being validated. It is a per-validation declaration, not a global registry.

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

Approved replacement:

- An application-owned definition MUST use that application's `MetadataNamespace`.
- A plugin-owned base definition MUST keep its plugin namespace and MUST NOT be required to equal the application's `MetadataNamespace`.
- An instance customization MUST keep the target definition's namespace and definition owner, and MUST carry its own validated `ApplicationInstanceId`.
- A set MAY declare more than one namespace. A member whose namespace is not declared, or does not match its target definition, MUST be rejected.
- Two plugin namespaces consumed by one instance are not a namespace conflict and are not a duplicate.

The plugin scope namespace is derived from the trusted `PluginId` stable identifier and parsed as the existing `MetadataNamespace`.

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
| `src/server/EAOS.Contracts/Metadata/MetadataDecimalContract.cs` | Decimal precision, scale and rounding declarations, subject to D22. |
| `src/server/EAOS.Contracts/Metadata/MetadataSpatialContract.cs` | Geometry, SRID, dimensionality, axis-order and validity declarations, subject to D23. |
| `src/server/EAOS.Contracts/Metadata/RelationshipMetadataContract.cs` | Relationship payload. |
| `src/server/EAOS.Contracts/Metadata/MetadataLayerContract.cs` | Layer records and protected-versus-presentation constraints. Not a resolver. |
| `src/server/EAOS.Contracts/Metadata/MetadataSchemaValidationContract.cs` | Pure structural validation and diagnostics. |
| `tests/contracts/EAOS.Contracts.Tests/MetadataDefinitionTests.cs` | Future envelope, ownership, namespace, identity and duplicate tests. Not created now. |
| `tests/contracts/EAOS.Contracts.Tests/MetadataFieldTypeTests.cs` | Future Decimal, Spatial, numeric-boundary, required/nullability and calculated-field tests. Not created now. |
| `tests/contracts/EAOS.Contracts.Tests/MetadataRelationshipTests.cs` | Future relationship enumeration, parent/child, SetNull and cross-plugin tests. Not created now. |
| `tests/contracts/EAOS.Contracts.Tests/MetadataDiagnosticTests.cs` | Future closed-code, failure-mapping and deterministic-order tests. Not created now. |

### Left reserved

`EAOS.Metadata` and `EAOS.Core` stay empty and outside the solution. Adding either to the solution requires owner approval. No frontend metadata package is created.

### Not modified

Identity sources, plugin sources, B-01 through B-03 reports, P001-A, and DEV-003.

## 21. Owner decision register

Status values are Approved, Deferred, or Owner Decision Required. Owner approval is recorded separately from specification acceptance and implementation authorization.

| Decision | Status | Approved rule |
|---|---|---|
| D1 — Serialization and schema representation | Approved | In-memory CLR contracts and ordinary C# validation; no schema library. |
| D2-A — Stable identifiers | Approved | `MetadataDefinitionId`, `EntityId`, `FieldId`, and `RelationshipId` in `EAOS.Contracts.Metadata`. |
| D2-B — Plugin namespace | Approved | Derive from trusted `PluginId` stable identifier and parse as existing `MetadataNamespace`; stable across plugin versions; no second namespace type or global registry; never trust browser/payload-supplied plugin identity. |
| D3 — Data types | Approved | Closed catalog: Text, Integer, Decimal, Float, Double, Boolean, Date, Time, DateTime, Identifier, Longitude, Latitude, Spatial. Type-specific rules in §8. |
| D4 — Required/nullability/default/calculated | Approved | Required and nullable independent; defaults declarations only; calculated fields editable; calculated + read-only invalid. Runtime cycle handed to B-05. |
| D5 — Relationships | Approved | Exact cardinality, ownership, parent/child and delete/update enumerations and constraints in §9. Declarations are not executed. |
| D6 — Definition-version compatibility | Deferred | No compatibility policy, range, accepted version pair, migration or upgrade behavior. Exact target-version comparison remains a consistency check only. |
| D7 — Diagnostic vocabulary | Approved | Exact closed code list in §11.6 and binding failure mapping, including §11.7. |
| D8 — Same-layer conflicts | Deferred | No same-layer winner or conflict-resolution algorithm in B-04. |
| D9 — Presentation-only properties | Approved | Display label, format hint, display hint, visibility, presentation hint. Protected semantic/identity/authorization/persistence properties cannot be overridden. |
| D10 — Unknown categories | Approved | Unknown categories fail closed; recognized deferred categories remain distinct from unknown categories. |
| D11 — Decimal precision, scale and representation | Approved, with technical consistency issue D22 | Explicit precision and scale; maximum precision 38; Decimal mandatory for financial values; no implicit two-place currency scale; Float/Double prohibited for financial values. The representation must honor the full approved range; see D22. |
| D12 — Decimal rounding policy | Approved | Closed policies: `ToEven`, `AwayFromZero`, `TowardZero`, `TowardPositiveInfinity`, `TowardNegativeInfinity`. |
| D13 — Spatial geometry catalog | Approved | `Point`, `LineString`, `Polygon`, `MultiPoint`, `MultiLineString`, `MultiPolygon`, `GeometryCollection`. |
| D14 — Spatial reference system | Approved, initial profile detail D23 | Mandatory SRID; default EPSG:4326; other SRIDs only when explicitly supported; no silent inference. |
| D15 — Spatial dimensions and validity | Approved, engine/profile detail D23 | Explicit 2D/3D, axis order and validity policy; reject empty/invalid geometry and out-of-range geographic coordinates; standards-based validation. |
| D16 — Relationship enumerations | Approved | Cardinality, ownership, parent/child, delete/update values exactly as §9. |
| D17 — Calculated / required / nullable / defaults | Approved | Calculated fields editable; calculated + read-only invalid; required and nullability independent; defaults declarations only. |
| D18 — References and plugin ownership | Approved | Full reference identity; reject all cross-plugin entity, field and relationship references; plugin cannot publish another owner's entity definition. |
| D19 — Diagnostics | Approved | Existing D7 code list and §11.7 mapping are binding; deterministic ordering; no new codes. |
| D20 — Customization and version facts | Approved | Own schema/definition versions, instance-context `InstanceMetadataVersion`, composite target identity, target owner reference, expected target versions alongside target reference; exact comparison is not D6 compatibility. |
| D21 — Duplicate and regression rules | Approved | All §16 duplicate rules and §23 version non-substitution/regression tests are mandatory. |
| D22 — Decimal runtime representation consistency | Owner Decision Required | D11's precision-38 requirement conflicts with .NET `decimal` capacity (approximately 28–29 significant decimal digits). Recommendation: use an immutable decimal value represented as signed `BigInteger` coefficient + explicit scale, with precision validation capped at 38; provide explicit conversion to/from SQL `decimal(38,s)` and reject values that cannot be represented by a requested target. Alternatively, retain `System.Decimal` and reduce maximum precision to 28. Do not silently combine `System.Decimal` with precision 38. |
| D23 — Initial Spatial CRS profile and geometry engine | Owner Decision Required | Recommendation: initial allow-list EPSG:4326 only, with axis order X=longitude/Y=latitude, 2D/3D as declared; use a standards-based .NET geometry engine (evaluate NetTopologySuite) for topology validity. Add further SRIDs only through an explicitly versioned trusted platform CRS profile. Confirm whether EPSG:3857 is required at initial release. |

D22 and D23 are narrow technical consistency decisions exposed by translating the approved D11–D15 outcomes into implementable contracts. They do not revoke D11–D15; they prevent an internally contradictory or underspecified implementation. Final specification acceptance should wait until D22 and D23 are decided.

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
- Coordinate transformation, spatial indexing, map rendering, or geospatial business operations. Geometry validity checks are limited to the approved B-04 structural contract and selected validation adapter; runtime transformations remain out of scope.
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
- Duplicate relationship identifiers in one owning entity set are rejected.
- The same relationship identifier in a different owning entity is not a duplicate.
- The same definition identity appearing twice in one set is rejected.
- The same definition identity in two separate validation calls is not a duplicate.
- Trusted descriptors sharing the same composite target identity (definition identity + owner + namespace) are rejected even if category or version attributes differ.
- The same local descriptor identifier with a different owner is not a duplicate.
- The same local descriptor identifier and owner with a different namespace is not a duplicate.
- Duplicate detection is limited to one validation call and never combines separate application instances.
- The same field identifier on another entity is not a duplicate.
- The same plugin base content in two instance-scoped validations is not a duplicate.
- A field label is not field identity.
- An invalid identifier is rejected.
- An unknown category is rejected.
- A deferred category declaration without a target is accepted and is not an unresolved reference.
- An internal reference with a missing target is an unresolved reference.
- A cross-plugin entity reference is rejected.
- A plugin-owned definition keeps its plugin namespace when an application consumes it.
- The plugin namespace is derived from the stable identifier of the trusted PluginId and parsed as the existing MetadataNamespace.
- A browser/payload-supplied PluginId cannot establish a plugin namespace.
- The same plugin namespace remains stable across plugin versions.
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

### Field types and Decimal

- Every type in the closed D3 catalog is accepted when its required declaration members are valid.
- An unknown or plugin-defined type string is rejected.
- Integer minimum and maximum signed 64-bit values are accepted; values below/above those bounds are rejected.
- Longitude and Latitude are distinct scalar types and are not treated as Spatial.
- Longitude values outside -180..+180 and Latitude values outside -90..+90 are rejected.
- Currency scale is not assumed to be 2.
- Float and Double declarations for financial values are rejected.
- Decimal without precision, scale, or rounding policy is rejected.
- Decimal precision outside 1..38, scale outside 0..precision, or unknown rounding policy is rejected.
- Each of the five approved rounding policies is recognized; B-04 validates the declaration and does not execute rounding.
- Decimal overflow or implicit truncation is rejected by the value-validation/runtime boundary; no silent precision reduction is permitted.
- D22 representation tests prove the selected representation can honor every declared precision/scale combination.

### Spatial

- Every Spatial declaration requires geometry type, SRID, dimensionality, axis order and validity policy.
- Each of the seven approved geometry types is recognized.
- Missing/unknown geometry type, missing/unsupported SRID, missing dimensionality, or missing axis order is rejected.
- Empty geometry and invalid geometry are rejected.
- GeometryCollection validates every member.
- EPSG:4326 uses X=longitude/Y=latitude and rejects coordinates outside longitude -180..+180 or latitude -90..+90.
- 2D and 3D declarations are validated; coordinate dimensionality inconsistent with the declaration is rejected.
- No implicit SRID inference or coordinate transformation occurs.
- A CRS not present in the trusted supported-CRS profile is rejected.
- D23 tests run against the selected standards-based geometry engine and exact supported-CRS profile.

### Required, nullable, defaults and calculated fields

- Required and nullable are independently represented and validated.
- A default declaration is retained as a declaration and is not executed or used to infer required/nullability.
- A calculated editable field is structurally valid.
- A calculated field marked read-only is rejected.
- A change to a calculation dependency invalidating a manual override is a B-05 runtime test, not a B-04 test.

### Relationships and ownership

- All four cardinality values and all three ownership values are accepted.
- Values outside those closed sets are rejected.
- Parent/child is valid only with non-None ownership and OneToMany or ManyToOne cardinality.
- Delete/update declarations accept only Restrict, Cascade, SetNull, NoAction.
- SetNull with a non-nullable affected field is rejected.
- Source entity/source field and target entity/target field are mandatory payload references.
- Lookup and Projection eligibility flags do not create payloads.
- Every cross-plugin entity, field and relationship reference is rejected.
- A plugin cannot publish a second definition for an entity identity it does not own.

### Reference identity and entity members

- Reference identity includes declaration identity, expected category, definition owner and definition namespace.
- Declaration identity, reference identity and payload-target identity are not interchangeable.
- Entity payload includes owning PluginId, both metadata version fields, field/relationship membership, Lookup, Validation, Calculation, Permission references and optional Workflow reference.

### Relationship payload and reference resolution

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
- `MetadataSchemaVersion`, `MetadataDefinitionVersion`, `PluginVersion`, `ApplicationDefinitionVersion`, `CompositionVersion`, `DatabaseMigrationVersion`, and `InstanceMetadataVersion` are never substituted for one another.
- A customization's own schema/definition versions are not substituted for its expected target schema/definition version claims.
- Target category and expected target versions are not added to the composite target identity.
- `MetadataDefinitionVersion` is not treated as a range.
- A plugin version change alone is not reported as definition compatibility. Definition compatibility is not tested as a policy, because that policy is deferred.
- An exact expected-target definition-version mismatch is rejected. That rejection is a consistency check, not a compatibility policy. D6 remains deferred.

### Layers

- A plugin base record and an instance customization are separate values.
- A customization that changes data type, required, nullability, Decimal precision/scale/rounding, Spatial geometry/CRS/dimensionality, ownership, or identity is rejected.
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
9. Diagnostics have a required shape and deterministic order. D7/D19 code vocabulary and failure mapping are closed and tested.
10. B-05, B-06, B-07, and B-08 work is excluded.
11. D1–D5, D7, D9–D21 are owner-approved. D6 and D8 remain deferred. D22 and D23 are the only remaining owner decisions required to resolve technical implementation consistency before final acceptance.
12. Section 20 separates verified paths from proposed files.
13. B-01, B-02, and B-03 stay unchanged.
14. The document does not claim implementation, tests, or runtime verification.

Final owner review of this revision is required. D22 and D23 must be resolved before specification acceptance. Implementation remains unauthorized.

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
| P001-B-04 | Revised with Owner Decisions D1–D5, D7, D9–D21; Submitted for Final Owner Review. Implementation is not authorized. Owner approval is pending. |
| P001-B-05 through P001-B-09 | Not Started |
| P001-B | Implementing. Not complete. |
| EAOS-DEV-003 parent | Open / in progress. Not accepted. |

This document is a proposed revised specification for owner review. The repository decision register, current-state record, implementation register, changelog, and canonical `docs/tasks/P001-B-04.md` have not been changed by this assistant. Cursor must apply the approved decision-register and specification changes after owner direction, preserving repository conventions and uncommitted work. The implementation plan remains submitted for owner review and not approved.

No source file, test, project file, package manifest, or solution entry was created or modified.

No commit and no push were made.


## 27. Owner decision receipt — 3 December 2026

The owner explicitly approved D11, D12, D13, D14, D15, D16, D17, D18, D19, D20, and D21 with no conditions. This receipt records the decision in the working specification draft. It does not constitute specification acceptance, implementation-plan approval, IMP-00 authorization, or implementation authorization.
