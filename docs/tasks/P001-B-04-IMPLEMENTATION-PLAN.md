# P001-B-04 Implementation Plan

**Document:** P001-B-04-IMPLEMENTATION-PLAN  
**Version:** 1.0  
**Date:** 3 December 2026  
**Specification:** `docs/tasks/P001-B-04.md`  
**Specification status:** Owner Accepted — 3 December 2026  
**Plan status:** Authorized with the 3 December 2026 owner instruction  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD:** `608cd1d21f935731c1464775a8e578d8105db046`

Specification acceptance does not accept the implementation. D6 and D8 remain Deferred. B-05, B-06, B-07, and B-08 are outside this plan.

## 1. Reused contracts

| Existing type | Use |
|---|---|
| `PlatformIdentifier` | Stable-identifier rule for the four new metadata identities. Internal to `EAOS.Contracts`. |
| `PluginId` | Trusted source for plugin namespace derivation. Not a metadata definition, entity, field, or relationship identity. |
| `MetadataNamespace` | The only namespace type. Plugin namespaces are parsed from the trusted `PluginId`. |
| `MetadataSchemaVersion`, `MetadataDefinitionVersion`, `MetadataSchemaCompatibility` | Reused by later increments. `IsSatisfiedBy` is the only schema-compatibility check. |
| `ApplicationId`, `ApplicationDefinitionVersion`, `ApplicationInstanceId`, `InstanceMetadataVersion` | Definition-set and customization context in IMP-02. |
| `DependencyDiagnosticCode` | Not reused. Metadata diagnostics use the D7 list. |

`EAOS.Metadata` and `EAOS.Core` stay out of the solution.

## 2. Increments

### IMP-01 — Identifiers, decimal representation, and spatial profile

**Status:** Implemented in this execution. Not implementation acceptance.

**Specification:** D2-A, D2-B, D3, D11, D12, D13, D14, D15, D22, D23; §§5, 6.1, 8.2–8.4.

**Files:**

- `src/server/EAOS.Contracts/Metadata/MetadataIdentifiers.cs`
- `src/server/EAOS.Contracts/Metadata/MetadataDecimal.cs`
- `src/server/EAOS.Contracts/Metadata/MetadataSpatial.cs`
- `tests/contracts/EAOS.Contracts.Tests/MetadataIdentifierTests.cs`
- `tests/contracts/EAOS.Contracts.Tests/MetadataDecimalTests.cs`
- `tests/contracts/EAOS.Contracts.Tests/MetadataSpatialTests.cs`
- `tests/contracts/EAOS.Contracts.Tests/SpatialEngineVerificationTests.cs`

**Public behavior:** stable identifiers follow the existing 3–64 character rule. `MetadataDecimal` stores a signed `BigInteger` coefficient and an explicit scale, rejects precision above 38, and converts to SQL `decimal(p,s)` only when the conversion is exact. `DecimalFieldDeclaration` requires precision, scale, and one of the five rounding policies. Scale has no default. `FinancialValueRules.RequireDecimal` rejects Float, Double, and every non-Decimal financial type. `InitialSpatialCrsProfile` accepts SRID 4326 and rejects 3857 and every other SRID. Geometry type, dimensionality, axis order, and validity policy are required constructor arguments.

**Gap coverage:** gap 8 derivation helper; gap 10 integer, longitude, latitude, and currency-scale boundaries.

**Excluded here:** geometry topology execution inside `EAOS.Contracts`, and every later payload. Explicit numeric rounding is IMP-01A.

### IMP-01A — Numeric precision, scale, and rounding policy

**Status:** Corrected, reviewed in the consolidated pass, and pending owner review. The review found no numeric-policy defect. Not implementation acceptance of P001-B-04.

The initial IMP-01A verification remains historical evidence: focused numeric tests 25 passed, full Contracts tests 200 passed, and `dotnet build EAOS.sln --nologo` with 0 warnings and 0 errors. The corrective run is recorded separately in the implementation report.

**Specification:** §§8.2–8.3, D11, D12, D22, and the numeric policy approved 3 December 2026.

**Files:**

- `src/server/EAOS.Contracts/Metadata/MetadataDecimal.cs` — `RoundToScale`.
- `src/server/EAOS.Contracts/Metadata/NumericFieldPolicy.cs` — declaration defaults and one-time prepare-for-persistence.
- `tests/contracts/EAOS.Contracts.Tests/MetadataNumericPolicyTests.cs`

**Behavior:** omitted precision, scale, and policy become Decimal 38 / Float 7 / Double 15, scale 6, and `AwayFromZero`. Omission is not an error. `NumericFieldDeclaration` is the only numeric rule source. `DecimalFieldDeclaration` delegates to it. All five policies round positive and negative values, including midpoints. Precision is checked after rounding. SQL conversion of a Decimal result is exact and does not round again. Float and Double use significant digits, keep a declared scale through 38 without padding a coefficient past 38 digits, reject NaN and infinity, and do not claim exact decimal storage. Integer and spatial contracts are unchanged.

**Corrective increment:** same IMP-01A, 3 December 2026. It reconciles the specification's required-versus-default wording and D22's one-rounding rule, and it stops Float/Double scale 38 from overflowing the Decimal coefficient by trailing-zero padding. It does not start IMP-02.

**Depends on:** IMP-01.

**Does not include:** IMP-02 through IMP-06.

### IMP-02 — Definition envelope, definition set, and customization facts

**Status:** Implemented in this execution. Pending owner review. Not implementation acceptance.

**Specification:** §§6, 6.1–6.4, 12, 14; D2-B, D20.

**Proposed file:** `src/server/EAOS.Contracts/Metadata/MetadataDefinitionContract.cs`

**Tests:** `tests/contracts/EAOS.Contracts.Tests/MetadataDefinitionTests.cs`

**Behavior:** separate definition owner and definition-set owner; declared namespace list; plugin, application, and instance scopes; own schema and definition versions; `InstanceMetadataVersion` as instance context; composite target identity of definition identity, owner, and namespace; expected target versions beside that reference. A browser-supplied plugin id cannot derive a namespace. No connection string or caller-authoritative tenant or database identifier.

**Depends on:** IMP-01.

**Gap coverage:** gap 8 validation; gap 9.

### IMP-03 — Entity, field, and relationship payloads

**Status:** Implemented in this execution. Pending owner review. Not implementation acceptance.

**Specification:** §§7–10, 15, 16; D3, D4, D5, D16, D17, D18.

**Proposed files:** `EntityMetadataContract.cs`, `FieldMetadataContract.cs`, `RelationshipMetadataContract.cs`

**Tests:** extend `MetadataDefinitionTests.cs` and add `MetadataRelationshipTests.cs`

**Behavior:** complete entity members; independent required and nullable; defaults as declarations only; calculated fields editable and calculated plus read-only rejected; closed cardinality, ownership, and delete/update sets; parent/child only for non-`None` ownership with `OneToMany` or `ManyToOne`; `SetNull` rejected when the affected field is non-nullable; reference identity carries declaration identity, category, owner, and namespace; source and target entity and field; lookup and projection eligibility without payloads; all cross-plugin entity, field, and relationship references rejected; a plugin cannot publish another owner's entity definition.

**Depends on:** IMP-01 and IMP-02.

**Gap coverage:** gaps 1, 2, 4, 5, 6, and 7.

### IMP-04 — Structural validation, diagnostics, and trusted descriptors

**Status:** Implemented in this execution. Pending owner review. Not implementation acceptance.

**Specification:** §§11–12, 16; D7, D10, D19, D21.

**Proposed file:** `MetadataSchemaValidationContract.cs`

**Tests:** `MetadataDiagnosticTests.cs` plus the version non-substitution cases in §23.

**Behavior:** pure validation; error diagnostics only; D7 codes and the §11.6 and §11.7 mappings with no new code; ordinal ordering by code, identity, path, and message; one error rejects the whole set; no accepted subset; trusted descriptor contents checked without inventing provenance; exact target-version comparison is not D6 compatibility.

**Depends on:** IMP-02 and IMP-03.

**Gap coverage:** gaps 3 and 11.

### IMP-05 — Layer records and protected properties

**Status:** Implemented in this execution. Pending owner review. D8 remains Deferred. Not implementation acceptance.

**Specification:** §§13 and 18; D8, D9.

**Proposed file:** `MetadataLayerContract.cs`

**Behavior:** four layer records stay separate. The D9 allow-list is the only presentation override. Protected changes, including Decimal and Spatial semantics, are rejected. No merged document and no same-layer winner.

**Depends on:** IMP-03. D8 stays Deferred.

### IMP-06 — Geometry validity adapter

**Status:** Implemented in this execution. Pending owner review. The adapter is `EAOS.Geometry`, not `EAOS.Contracts`. Validity remains planar. Not implementation acceptance.

**Specification:** D15, D23; §8.4.

**Behavior:** call the verified engine for empty and invalid geometry. Reject coordinates outside the geographic ranges. Do not transform coordinates. Record that NetTopologySuite 2.6.0 validity is planar and that Z is retained as an ordinate, not validated as a solid.

**Depends on:** IMP-01. It can proceed beside IMP-02, but it must not enter `EAOS.Contracts` until the adapter boundary is explicit.

## 3. Requirement traceability

| Gap | Increment | Test evidence |
|---|---|---|
| 1. Calculated, required, nullable, defaults | IMP-03 | Future payload tests. The B-05 cycle is not executed. |
| 2. Relationship enumerations and constraints | IMP-03 | `MetadataRelationshipTests.cs` |
| 3. D7 diagnostics and §11.7 mapping | IMP-04 | `MetadataDiagnosticTests.cs` |
| 4. Complete reference identity | IMP-03 | Reference-member tests |
| 5. Complete entity payload | IMP-03 | Entity-member tests |
| 6. Relationship source, target, and eligibility | IMP-03 | Relationship tests |
| 7. Cross-plugin reference and ownership | IMP-03 | Rejection tests |
| 8. Trusted PluginId namespace | IMP-01 helper; IMP-02 validation | `MetadataIdentifierTests` now; definition tests later |
| 9. Customization and version facts | IMP-02 | Definition tests |
| 10. Longitude, latitude, currency scale, signed 64-bit integer | IMP-01 | `MetadataDecimalTests` |
| 11. Duplicate rules and version non-substitution | IMP-04 | Diagnostic and definition tests |
| D22 precision-38 decimal | IMP-01 | `MetadataDecimalTests` |
| D23 EPSG:4326 profile | IMP-01 | `MetadataSpatialTests` |
| D23 geometry validity execution | IMP-06 | Adapter tests after the engine boundary is implemented |

## 4. Commands

```text
dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --nologo
dotnet build EAOS.sln --nologo
```

Focused metadata filter used during IMP-01:

```text
dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --nologo --filter FullyQualifiedName~Metadata
```

## 5. Acceptance

An increment is ready for owner review only when its tests were executed, the full `EAOS.Contracts.Tests` suite passes, and the report lists files, results, and limitations. B-04 implementation acceptance requires IMP-01 through IMP-06, or an owner decision that IMP-06's planar-Z limit is the accepted validity behavior, plus regression evidence. This plan does not close P001-B.

## 6. Exclusions

No resolver, same-layer winner, definition-version migration, B-05 execution, B-06 projection payload, B-07 authorization, B-08 rendering, persistence, plugin loading, workflow runtime, Commerce entities, or a second metadata engine. No new diagnostic code. No `System.Decimal` representation for the precision-38 contract.

## 7. Final audit correction

**Status:** F-01 through F-04 corrected in this execution. Pending owner review. Not implementation acceptance.

The correction follows the accepted specification. A plugin-owned namespace is derived from that definition's owner. An instance customization set owner remains the application instance and does not replace the target definition owner. Numeric defaults are copied onto the validated result through `NumericFieldDeclaration`. Descriptor owner and namespace mismatches use `InvalidOwnership` and `InvalidReference`. Customization replacement payloads remain `ProhibitedOverride`. D6 and D8 were not implemented. Evidence is section 13 of `docs/governance/reports/EAOS-PRODUCT-001B-04-IMPLEMENTATION-REPORT.md`.
