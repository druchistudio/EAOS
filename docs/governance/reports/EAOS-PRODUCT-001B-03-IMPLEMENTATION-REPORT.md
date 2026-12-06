# EAOS-PRODUCT-001B-03 Implementation Report

**Task:** P001-B-03 — Dependency and Instance-Composition Contracts  
**Specification:** `docs/tasks/P001-B-03.md`, approved 3 December 2026  
**Parent specification:** EAOS-PRODUCT-001B Specification v1.0  
**Date:** 3 December 2026  
**Authorization:** Owner approved D1–D7 and authorized implementation on 3 December 2026.  
**Status:** P001-B-03 — Implemented; final C3 correction submitted for owner verification — not owner accepted. C1–C5 remain in place.  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD:** `608cd1d` (`608cd1d21f935731c1464775a8e578d8105db046`)

No commit and no push were made. P001-B-04 was not started. P001-B is not complete.

## 1. Preflight

Repository root: `D:\GitHub\EAOS\DruChi-EAOS`.

| Check | Result |
|---|---|
| Branch | `feature/EAOS-PRODUCT-001`. It was not switched. |
| HEAD | `608cd1d21f935731c1464775a8e578d8105db046`. It matched the expected value. |
| Working tree | Uncommitted P001-A, DEV-003, P001-B-01, P001-B-02, and the B-03 specification were already present. They were preserved. |

`EAOS.Contracts` is in the solution and has no project references. `EAOS.PluginPlatform` references only `EAOS.Contracts` and contains `FirstPartyPluginRegistry`. The accepted names `PluginDependencyDeclaration`, `CapabilityId`, `PluginManifest`, `PluginIdentity`, `ApplicationDefinition`, `ApplicationInstanceIdentity`, `SemanticVersion`, `SemanticVersionRange`, `CompositionVersion`, and `FirstPartyPluginRegistry` are present. No competing type was added.

The B-01 and B-02 implementation reports were not rewritten.

## 2. Approved decisions

D1–D7 are implemented as approved.

D3 uses the owner's clarification:

- `Incompatible`: one range has no registered version of a plugin that is registered.
- `Conflict`: two or more ranges for the same plugin id have an empty intersection, even when each range matches some registered version.
- `Missing`: no registered manifest has the plugin id, or no registered plugin declares the capability.
- `AmbiguousPluginVersion`: registered versions tie under semantic precedence. Build metadata does not break the tie.

D4 selects the greatest semantic precedence that satisfies every applicable range. Node order is plugin id, ordinal. Plugin edges are ordered by consumer id, then target id. Capability edges use the same shape and follow plugin edges. Diagnostics are ordered by code, then plugin id, then capability id. Input order is not kept.

## 3. Contracts

Namespace: `EAOS.Contracts.Plugins`.

| Contract | Behavior |
|---|---|
| `DependencyResolutionRequest` | Holds the instance, matching application definition, optional selections, explicit version constraints, capability-provider selections, alternatives, and a copied manifest list. It does not select a plugin or change the instance. |
| `PluginVersionSelection` | Selects one plugin id from supplied ranges and manifests. It does not walk other dependencies. |
| `CapabilityProviderRules` | Selects the only declaring plugin, or the explicit provider. Several providers without a selection are ambiguous. An explicit provider that does not declare the capability is invalid. |
| `DependencyGraph` | One node per plugin id. Caller-supplied edges. Ordered independently of registration order. |
| `DependencyResolutionResult` | `IsValid` and `CanProceedToConfirmation` are true only when there are no diagnostics. A diagnostic result cannot carry a proposal. |
| `InstancePluginComposition` | One `ApplicationInstanceId`. Reuses `CompositionVersion`. Membership origin is mandatory, optional, or transitive. |
| `CompositionProposal` | Requires a different semantic precedence. Does not change the current composition object. |
| `DependencyAlternativeRules` | Checks direct manifest dependencies only. A missing or invalid explicit replacement is reported. No replacement is searched for. |
| `PluginLifecycleFact` | Six vocabulary values. Membership stores only `PluginOperationalState?`. |

`UnsatisfiedConstraints` is the result when ranges still intersect, each range matches some registered version, and no registered version satisfies all of them. That case is not `Missing`, `Incompatible`, or `Conflict` under the approved D3 clarification.

`MissingReplacement` is distinct from `InvalidReplacement`.

A valid graph rejects a selected edge version that misses its range, and it rejects a node version that disagrees with that edge. A cycle is an invalid result when a `Cycle` diagnostic is supplied. The contract does not walk edges to discover a cycle.

## 4. Files

Created:

- `src/server/EAOS.Contracts/Plugins/DependencyGraphContract.cs`
- `src/server/EAOS.Contracts/Plugins/DependencyResolutionContract.cs`
- `src/server/EAOS.Contracts/Plugins/InstanceCompositionContract.cs`
- `tests/contracts/EAOS.Contracts.Tests/PluginContractSamples.cs`
- `tests/contracts/EAOS.Contracts.Tests/DependencyGraphTests.cs`
- `tests/contracts/EAOS.Contracts.Tests/DependencyResolutionTests.cs`
- `tests/contracts/EAOS.Contracts.Tests/InstanceCompositionTests.cs`
- `docs/governance/reports/EAOS-PRODUCT-001B-03-IMPLEMENTATION-REPORT.md`

Modified:

- `docs/tasks/P001-B-03.md`
- `src/server/EAOS.Contracts/README.md`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/EAOS-CHANGELOG.md`

Deleted: none.

`EAOS.PluginPlatform`, `EAOS.Host`, the B-01 identity sources, and the B-02 manifest and registry sources were not edited. No project reference or solution entry was added.

## 5. Tests

```text
dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --filter "FullyQualifiedName~DependencyResolutionTests|FullyQualifiedName~DependencyGraphTests|FullyQualifiedName~InstanceCompositionTests" --nologo
Passed!  - Failed: 0, Passed: 23, Skipped: 0, Total: 23
Exit code: 0
```

The 23 tests cover one matching range, missing identity, individual incompatibility, a non-empty intersection, an empty intersection, the greatest satisfying version, build-metadata ties, an unchanged existing composition, one capability provider, several providers, a valid explicit provider, an invalid provider, a shared node, origin precedence, edge kinds, cycle diagnostics, diagnostic order, one instance, composition version, enabled or disabled only when supplied, explicit replacement, a missing replacement, and an invalid replacement.

```text
dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --nologo
Passed!  - Failed: 0, Passed: 108, Skipped: 0, Total: 108
Exit code: 0
```

The full contract run includes the accepted B-01 tests, the accepted B-02 manifest tests, and these 23 tests.

```text
dotnet test tests/server/EAOS.PluginPlatform.Tests/EAOS.PluginPlatform.Tests.csproj --nologo
Passed!  - Failed: 0, Passed: 9, Skipped: 0, Total: 9
Exit code: 0
```

```text
dotnet test tests/server/EAOS.AppConfiguration.UnitTests/EAOS.AppConfiguration.UnitTests.csproj --nologo
Passed!  - Failed: 0, Passed: 35, Skipped: 0, Total: 35
Exit code: 0
```

## 6. Build

```text
dotnet build EAOS.sln --nologo
Build succeeded. 0 Warning(s). 0 Error(s). Time Elapsed 00:00:19.23
Exit code: 0
```

The solution build compiled the persistence and API test projects. Those tests were not executed. No database, host, or runtime verification was performed.

## 7. Limitations

- There is no recursive resolver and no graph walk. Callers supply edges. `PluginVersionSelection` evaluates one plugin id.
- A cycle is a failed result only when a `Cycle` diagnostic is supplied. Discovering a cycle from edges is deferred.
- Entitlement, installation, and function availability are not stored on membership.
- The contracts do not persist, install, enable, or call `EAOS.Host`.
- `FirstPartyPluginRegistry` was not changed. Selection does not read it, so its registration order cannot affect a result.

## 8. Deviations

No approved decision was replaced. Two diagnostic codes record cases the approved categories keep separate: `UnsatisfiedConstraints` and `MissingReplacement`. The composition uses `InstanceId` and does not add a second `Id`, as the approved task specification requires.

## 9. Handoff

P001-A remains Owner Accepted — 2 December 2026.  
P001-B-01 remains Owner Accepted — 2 December 2026.  
P001-B-02 remains Owner Accepted — 3 December 2026.  
P001-B-03 is implemented and submitted for owner verification. It is not owner accepted.  
P001-B remains Implementing.  
P001-B-04 remains Not Started.  
DEV-003 parent remains open / in progress.

No commit and no push were made.

## 10. Correction round 1

The owner returned P001-B-03 for corrections on 3 December 2026. Scope is C1–C5. Approved D1–D7 and the P001-B specification were not changed. The branch remained `feature/EAOS-PRODUCT-001` at `608cd1d21f935731c1464775a8e578d8105db046`. The existing uncommitted tree was preserved. No commit and no push were made.

| Item | Correction |
|---|---|
| C1 | `PluginVersionSelection.Select` now reports `Incompatible` when any individual range has no registered version. `Conflict` is used only after every individual range is satisfiable and the intersection is empty. |
| C2 | `DependencyAlternativeRules.Evaluate` resolves the existing membership and its exact manifest, then applies the declared range. A matching plugin id with a version outside the range is `Incompatible` unless an explicit valid replacement is supplied. |
| C3 | `DependencyResolutionResult` checks the provider node's exact version against `RegisteredManifests`. That manifest must declare the capability. A declaration on another version of the same plugin id does not satisfy the edge. |
| C4 | Graph node/edge identity and manifest lookup use `SemanticVersion.Equals`, which includes build metadata. `CompositionVersion` change detection still uses `SemanticVersion.Compare`. |
| C5 | Diagnostic order continues through related plugin ids and range text. Explanation order continues through provider selection and range text. Node order remains ordinal plugin id. |

Source files changed in this round:

- `src/server/EAOS.Contracts/Plugins/DependencyResolutionContract.cs`
- `src/server/EAOS.Contracts/Plugins/InstanceCompositionContract.cs`
- `src/server/EAOS.Contracts/Plugins/DependencyGraphContract.cs`
- `tests/contracts/EAOS.Contracts.Tests/P001B03CorrectionTests.cs` (created)
- `docs/tasks/P001-B-03.md`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/EAOS-CHANGELOG.md`
- `docs/governance/reports/EAOS-PRODUCT-001B-03-IMPLEMENTATION-REPORT.md`

Deleted: none.

Regression tests are in `P001B03CorrectionTests` (22 tests). They cover the five C1 classifications, compatible and incompatible existing memberships, a valid replacement, an invalid replacement, plugin-id presence that does not bypass the range, selected-version capability acceptance and rejection, a missing provider node, ambiguous providers, explicit valid and invalid selected versions, exact version equality, equal precedence for build-only differences, an unchanged composition version, a build-metadata graph mismatch, and reversed diagnostic and explanation input.

```text
dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --filter "FullyQualifiedName~P001B03CorrectionTests" --nologo
Passed!  - Failed: 0, Passed: 22, Skipped: 0, Total: 22
Exit code: 0
```

```text
dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --filter "FullyQualifiedName~DependencyResolutionTests|FullyQualifiedName~DependencyGraphTests|FullyQualifiedName~InstanceCompositionTests|FullyQualifiedName~P001B03CorrectionTests" --nologo
Passed!  - Failed: 0, Passed: 45, Skipped: 0, Total: 45
Exit code: 0
```

```text
dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --nologo
Passed!  - Failed: 0, Passed: 130, Skipped: 0, Total: 130
Exit code: 0
```

```text
dotnet test tests/server/EAOS.PluginPlatform.Tests/EAOS.PluginPlatform.Tests.csproj --nologo
Passed!  - Failed: 0, Passed: 9, Skipped: 0, Total: 9
Exit code: 0
```

```text
dotnet test tests/server/EAOS.AppConfiguration.UnitTests/EAOS.AppConfiguration.UnitTests.csproj --nologo
Passed!  - Failed: 0, Passed: 35, Skipped: 0, Total: 35
Exit code: 0
```

```text
dotnet build EAOS.sln --nologo
Build succeeded. 0 Warning(s). 0 Error(s). Time Elapsed 00:00:22.80
Exit code: 0
```

The solution build compiled the persistence and API test projects. Those tests were not executed. No database, host, or runtime verification was performed.

Limitations from section 7 remain. This round did not add a resolver, a graph walk, persistence, or host integration. P001-B-04 was not started.

P001-B-03 remains pending owner verification. It is not owner accepted. P001-B remains Implementing. DEV-003 parent remains open / in progress.

## 11. Final C3 correction

Owner verification found that exact selected-version checking did not enforce `DependencyResolutionRequest.CapabilityProviders`. A manually constructed graph could name one of several providers when the request had no selection, or a provider other than the one explicitly selected. C1, C2, C4 and C5 were not changed.

`DependencyResolutionResult.Create` now checks every capability edge against the request:

- Distinct providers are plugin ids. Several versions of one plugin id count as one provider. Registration order does not choose a provider.
- No declaring plugin produces the existing `Missing` diagnostic.
- One declaring plugin may be used automatically. An explicit selection, and the graph edge, must name that plugin.
- Several declaring plugins require an explicit selection. The graph edge must name that selected plugin. A different declaring plugin is `InvalidProviderSelection`. Absence of a selection is `AmbiguousCapabilityProvider`.
- After that identity check, the provider node's exact manifest must declare the capability. Build metadata remains part of that identity.

No new diagnostic code was added. The branch remained `feature/EAOS-PRODUCT-001` at `608cd1d21f935731c1464775a8e578d8105db046`. No commit and no push were made.

Production file changed: `src/server/EAOS.Contracts/Plugins/DependencyResolutionContract.cs`.

Test files changed:

- `tests/contracts/EAOS.Contracts.Tests/P001B03CorrectionTests.cs`
- `tests/contracts/EAOS.Contracts.Tests/PluginContractSamples.cs`

The request helper now keeps `capabilityProviders`. The new result-boundary tests are: the only provider without a selection; several providers without a selection; the explicitly selected provider; a different graph provider; a selected version that does not declare the capability; no declaring manifest; several versions of one plugin id; an explicit selection that contradicts the only provider; registration order; and helper retention of the selection.

```text
dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --filter "FullyQualifiedName~P001B03CorrectionTests" --nologo
Passed!  - Failed: 0, Passed: 32, Skipped: 0, Total: 32
Exit code: 0
```

```text
dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --filter "FullyQualifiedName~DependencyResolutionTests|FullyQualifiedName~DependencyGraphTests|FullyQualifiedName~InstanceCompositionTests|FullyQualifiedName~P001B03CorrectionTests" --nologo
Passed!  - Failed: 0, Passed: 55, Skipped: 0, Total: 55
Exit code: 0
```

```text
dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --nologo
Passed!  - Failed: 0, Passed: 140, Skipped: 0, Total: 140
Exit code: 0
```

```text
dotnet test tests/server/EAOS.PluginPlatform.Tests/EAOS.PluginPlatform.Tests.csproj --nologo
Passed!  - Failed: 0, Passed: 9, Skipped: 0, Total: 9
Exit code: 0
```

```text
dotnet test tests/server/EAOS.AppConfiguration.UnitTests/EAOS.AppConfiguration.UnitTests.csproj --nologo
Passed!  - Failed: 0, Passed: 35, Skipped: 0, Total: 35
Exit code: 0
```

```text
dotnet build EAOS.sln --nologo
Build succeeded. 0 Warning(s). 0 Error(s). Time Elapsed 00:00:16.30
Exit code: 0
```

The solution build compiled the persistence and API test projects. Those tests were not executed. No database, host, or runtime verification was performed.

The graph still does not walk edges or discover cycles. P001-B-04 was not started. P001-B-03 is not owner accepted.

## 12. Missing-capability precedence

Preflight on 3 December 2026: repository `D:\GitHub\EAOS\DruChi-EAOS`, branch `feature/EAOS-PRODUCT-001`, HEAD `608cd1d21f935731c1464775a8e578d8105db046`. The working tree already contained uncommitted P001-A, DEV-003, P001-B-01, P001-B-02, and P001-B-03 changes. Those changes were preserved. The branch was not switched.

Cause: `CapabilityProviderRules.Resolve` evaluated `explicitSelection` before counting distinct declaring plugin ids. An explicit selection with no declaring manifest therefore returned `InvalidProviderSelection`.

Corrected order: validate the existing inputs, count distinct declaring plugin ids, return `Missing` when that count is zero, and evaluate the explicit selection only when at least one declaring provider exists. Unique-provider and multiple-provider behavior is unchanged. No new diagnostic code was added.

Regression test: `Reports_missing_when_an_explicit_selection_names_a_capability_nobody_declares`. It builds the request and graph through the existing helper, with an explicit selection and with the manifest list reversed. Both results are `Missing` and neither is `InvalidProviderSelection`. The earlier test with no explicit selection remains.

One existing assertion in `Requires_an_explicit_provider_when_several_plugins_declare_a_capability` expected `InvalidProviderSelection` for a manifest list in which nobody declared the capability. That expectation was the defect. It now expects `Missing`. The assertion that a non-declaring selection is `InvalidProviderSelection` when other plugins do declare the capability was kept.

Files modified:

- `src/server/EAOS.Contracts/Plugins/DependencyResolutionContract.cs`
- `tests/contracts/EAOS.Contracts.Tests/P001B03CorrectionTests.cs`
- `tests/contracts/EAOS.Contracts.Tests/DependencyResolutionTests.cs`
- `docs/tasks/P001-B-03.md`
- `docs/governance/reports/EAOS-PRODUCT-001B-03-IMPLEMENTATION-REPORT.md`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/EAOS-CHANGELOG.md`

Created: none. Deleted: none. `DependencyGraphContract.cs`, `InstanceCompositionContract.cs`, and `PluginContractSamples.cs` were not changed. C1, C2, C4, and C5 were not changed. Accepted P001-A, B-01, and B-02 implementation was not rewritten.

```text
dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --filter "FullyQualifiedName~P001B03CorrectionTests" --nologo
Passed!  - Failed: 0, Passed: 33, Skipped: 0, Total: 33
Exit code: 0
```

```text
dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --filter "FullyQualifiedName~DependencyResolutionTests|FullyQualifiedName~DependencyGraphTests|FullyQualifiedName~InstanceCompositionTests|FullyQualifiedName~P001B03CorrectionTests" --nologo
Passed!  - Failed: 0, Passed: 56, Skipped: 0, Total: 56
Exit code: 0
```

```text
dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --nologo
Passed!  - Failed: 0, Passed: 141, Skipped: 0, Total: 141
Exit code: 0
```

```text
dotnet test tests/server/EAOS.PluginPlatform.Tests/EAOS.PluginPlatform.Tests.csproj --nologo
Passed!  - Failed: 0, Passed: 9, Skipped: 0, Total: 9
Exit code: 0
```

```text
dotnet test tests/server/EAOS.AppConfiguration.UnitTests/EAOS.AppConfiguration.UnitTests.csproj --nologo
Passed!  - Failed: 0, Passed: 35, Skipped: 0, Total: 35
Exit code: 0
```

```text
dotnet build EAOS.sln --nologo
Build succeeded. 0 Warning(s). 0 Error(s). Time Elapsed 00:00:21.59
Exit code: 0
```

The first B-03 and full-contract runs, taken before the old zero-provider assertion was aligned, failed that one assertion with actual `Missing`. The counts above are the runs after that alignment. The solution build compiled the persistence and API test projects. Those tests were not executed. No database or host verification was performed.

The graph still does not walk edges or discover cycles. DEV-003 parent remains open / in progress. P001-B-04 was not started. P001-B-03 is not owner accepted. No commit and no push were made.
