# EAOS-PRODUCT-001B-01 Implementation Report

**Task:** P001-B-01 — Application, Instance and Plugin Identity Contracts  
**Specification:** EAOS-PRODUCT-001B Specification v1.0  
**Date:** 3 December 2026  
**Authorization:** Owner implementation prompt and `docs/tasks/P001-B-01.md` authorize this increment.  
**Status:** Implemented — resubmitted for owner verification. This is not owner acceptance.  
**Branch:** `feature/EAOS-PRODUCT-001`  
**HEAD:** `608cd1d` (`dev-003 pahse1`)  
**Recommended next increment:** P001-B-02 — Plugin Manifest and Explicit First-Party Registration

No commit and no push were made. P001-B-02 was not started.

## 1. Preflight

Repository path: `D:\GitHub\EAOS\DruChi-EAOS`.  
Branch: `feature/EAOS-PRODUCT-001`. The branch was not changed.

Working tree at start already contained P001-A and DEV-003 changes. Those files were left in place. Pre-existing tracked modifications included `README.md`, governance records, `package.json`, `pnpm-lock.yaml`, the tenant application README, `EAOS.Host/Program.cs`, and `EAOS.Host/appsettings.json`. Pre-existing untracked work included the tenant application, the development application-context contracts and host endpoint, P001-A governance, and the P001-B specification and task file.

The specification file still says implementation authorization is pending. That is the specification's own historical banner. This increment was authorized separately by the B-01 task and the owner implementation prompt. The specification file was not rewritten. No existing identity contract conflicted with the approved model, so implementation continued.

## 2. Inspection and placement

`EAOS.Contracts` is in `EAOS.sln` and already holds app-configuration and development application-context contracts. `EAOS.Core`, `EAOS.Runtime`, `EAOS.PluginPlatform`, and `EAOS.Metadata` still contain only a project file and a reserved-boundary README. They are not in the solution.

P001-B section 14 places application, instance, and plugin identity contracts in `EAOS.Contracts`. Plugin registration belongs in `EAOS.PluginPlatform` and is P001-B-02. The metadata engine belongs in `EAOS.Metadata` and is later. No product project reference was added. The new test project references only `EAOS.Contracts`.

The development application context was not extended. It remains a development fixture. Product identity is a separate contract.

Stable identities reuse `DevelopmentIdentityPolicy.IsStableIdentifier`: 3–64 lowercase letters, digits, or hyphens, with no leading hyphen. App-configuration record ids remain GUIDs and were not reused for these business identities. There is no existing semantic-version package. `System.Version` is not Semantic Versioning, so the contract contains a small Semantic Version 2.0.0 parser. No NuGet package was added.

## 3. Contracts

Namespace: `EAOS.Contracts.Identity`.

| Contract | Role |
|----------|------|
| `ApplicationDefinition` | Application id, code, name, description, definition version, status, mandatory plugins, optional plugins, capabilities, metadata namespace |
| `ApplicationInstanceIdentity` | Instance id, tenant, application, firm, instance code, status, composition version, instance metadata version, configuration version |
| `PluginIdentity` | Plugin id, code, name, description, publisher, plugin version, supported applications, EAOS contract compatibility, metadata schema compatibility |
| `SemanticVersion` and `SemanticVersionRange` | Numeric precedence and structured constraints |
| `DatabaseMigrationVersion` | Existing migration-name shape. Not a semantic version |
| `MetadataDefinitionVersion` | Distinct from schema, instance metadata, plugin, and application versions |

Publisher uses the same stable-identifier convention as other owner ids.

## 4. Identity and version invariants

- `ApplicationId` and `PluginId` do not change when the display name changes.
- Invalid or empty stable identifiers are rejected.
- Application and plugin versions must be `major.minor.patch`, with optional prerelease and build. Partial versions, leading zeros, wildcards, and migration names are rejected.
- Precedence is numeric. `1.10.0` is greater than `1.9.0`. `1.0.0-beta.11` is greater than `1.0.0-beta.2`. A prerelease is lower than its release. Build metadata does not change precedence.
- Caret and tilde ranges expand to structured bounds. A prerelease matches only when a constraint names a prerelease of that same major.minor.patch.
- Mandatory and optional plugin references are separate lists. A plugin cannot be in both, and it cannot be repeated in one list.
- An instance has exactly one tenant, one application, and one firm. The type has no setter and no member that changes those identities or the instance id.
- `ApplicationInstanceIdentityRules.EnsureDistinctDeclarations` rejects the same firm on two instances in a supplied set. Creating two objects does not throw. Database uniqueness is not claimed.
- The same application or plugin id may be declared at another version, but not with another code. That check is also set-level only.
- Version properties use different types: application definition, plugin, EAOS contract, metadata schema, metadata definition, composition, instance metadata, configuration, and database migration.
- No contract property carries a connection string, password, secret, catalog, or data source. No member reads a browser request.

## 5. Files

Created:

- `src/server/EAOS.Contracts/Identity/PlatformIdentifiers.cs`
- `src/server/EAOS.Contracts/Identity/SemanticVersioning.cs`
- `src/server/EAOS.Contracts/Identity/VersionBoundaries.cs`
- `src/server/EAOS.Contracts/Identity/ApplicationDefinitionContract.cs`
- `src/server/EAOS.Contracts/Identity/ApplicationInstanceContract.cs`
- `src/server/EAOS.Contracts/Identity/PluginIdentityContract.cs`
- `tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj`
- `tests/contracts/EAOS.Contracts.Tests/GlobalUsings.cs`
- `tests/contracts/EAOS.Contracts.Tests/SemanticVersionTests.cs`
- `tests/contracts/EAOS.Contracts.Tests/ApplicationDefinitionTests.cs`
- `tests/contracts/EAOS.Contracts.Tests/ApplicationInstanceIdentityTests.cs`
- `tests/contracts/EAOS.Contracts.Tests/PluginIdentityTests.cs`
- `docs/governance/reports/EAOS-PRODUCT-001B-01-IMPLEMENTATION-REPORT.md`

Modified:

- `src/server/EAOS.Contracts/README.md`
- `EAOS.sln` — test project added. Eighteen lines added. No existing project entry was removed.
- `docs/governance/EAOS-IMPLEMENTATION-REGISTER.md`
- `docs/governance/EAOS-CURRENT-STATE.md`
- `docs/governance/EAOS-CHANGELOG.md`

Deleted: none.

Project references changed: none on existing projects. `EAOS.Contracts.Tests` references `EAOS.Contracts` only.

## 6. Verification

```text
dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --nologo
Passed!  - Failed: 0, Passed: 57, Skipped: 0, Total: 57
```

```text
dotnet test tests/server/EAOS.AppConfiguration.UnitTests/EAOS.AppConfiguration.UnitTests.csproj --nologo
Passed!  - Failed: 0, Passed: 35, Skipped: 0, Total: 35
```

```text
dotnet build EAOS.sln --nologo
Build succeeded. 0 Warning(s). 0 Error(s). Time Elapsed 00:00:57.44
```

The solution build compiled the existing persistence and API test projects. Those tests were not executed. They require SQL Server Express and this increment does not change persistence. No TypeScript contract changed, so frontend typecheck was not run.

## 7. Known limitations

- Firm, application-code, and plugin-code uniqueness across a database is not enforced. The set helpers document that persistence must do that later.
- An existing stored instance cannot be repurposed because the contract has no mutation path. This object does not know about rows already stored.
- Version ranges are AND comparisons, caret, and tilde. Alternative ranges (`||`) are rejected. Dependency resolution is not implemented.
- `ApplicationId` is ambiguous with `System.ApplicationId` when both namespaces are imported. Call sites outside `EAOS.Contracts.Identity` need the namespace or a using alias.
- Browser authority is enforced by the absence of a request-reading member, not by new middleware.
- `DatabaseMigrationVersion` accepts the existing migration-name shape only. It does not apply migrations.

## 8. Excluded scope

Not implemented: application catalogue persistence or administration, plugin registration, discovery, dependency resolution, installation, loading, lifecycle, migration execution, database provisioning, subscription or entitlement, metadata engine, metadata validation, projections, permission evaluation, Commerce business plugins, application UI, Studio UI, production authentication, and tenant resolution.

## 9. Handoff

P001-B remains Implementing.  
P001-B-01 is Implemented and resubmitted for owner verification. It is not owner accepted.  
P001-A is Owner Accepted — 2 December 2026. Its implementation files and implementation report were not rewritten.  
P001-B-02 was not started. Owner review of B-01 is required before that task.

## 10. Owner-review corrections — 3 December 2026

The correction preflight found the same repository, branch `feature/EAOS-PRODUCT-001`, and HEAD `608cd1d`. The earlier report matches the contracts that were present. P001-A and DEV-003 files were already modified or untracked and were not edited for this correction.

| Finding | Resolution |
|---------|------------|
| A. Core components used `int` and rejected values above `Int32.MaxValue` | `SemanticVersion.Major`, `Minor`, and `Patch` are now `System.Numerics.BigInteger`. Parsing does not truncate or clamp. Caret and tilde upper bounds increment with `BigInteger` and do not overflow. |
| B. Tilde behavior for `~0.0.3` was only implied by tests | The owner confirmed a consistent next-minor upper bound on 3 December 2026. `~0.0.3` is now `>=0.0.3 <0.1.0`. The earlier `<0.0.4` special case is withdrawn. |
| C. Instance properties used generic `Code` and `Status` | `ApplicationInstanceIdentity` keeps `Id`. `Code` is `InstanceCode`. `Status` is `InstanceStatus`. `WithStatus` is `WithInstanceStatus`. Application code is `ApplicationCode`. Plugin code is `PluginCode`. |
| D. Duplicate checks used precedence and therefore ignored build metadata | The owner confirmed this on 3 December 2026. The implementation was already correct and was not changed. Exact `Equals` still includes build metadata. |
| E. Compatibility coverage was thin | Tests now cover contract rejection, schema rejection, accepted versions, prerelease acceptance and rejection, duplicate supported applications, invalid operators, inverted ranges, and large caret and tilde bounds. |

Tilde contract, owner confirmed 3 December 2026. Section 11 records the implemented rule: every tilde range ends at the next minor, so `~0.0.3` is `<0.1.0`. The `<0.0.4` special case is withdrawn. Caret rules are unchanged.

Duplicate-declaration contract, owner confirmed 3 December 2026:

- `EnsureDistinctDeclarations` treats two versions as the same when semantic precedence compares equal. This code was not changed.
- `1.0.0`, `1.0.0+build.1`, and `1.0.0+build.2` are one declaration. `1.0.0` and `1.0.1` are not.
- `SemanticVersion.Equals` still includes build metadata, so those values are not equal objects.

Public contract changes:

- `SemanticVersion.Major`, `Minor`, and `Patch` changed from `int` to `BigInteger`.
- `ApplicationInstanceIdentity.Code` became `InstanceCode`.
- `ApplicationInstanceIdentity.Status` became `InstanceStatus`.
- `WithStatus` became `WithInstanceStatus`.
- `ApplicationDefinition.Code` became `ApplicationCode`.
- `PluginIdentity.Code` became `PluginCode`.
- `Id`, `ApplicationId`, and `PluginId` were not renamed.

Files changed by the correction: the six identity sources under `src/server/EAOS.Contracts/Identity/`, the four contract test files, this report, and the three governance records. No file was deleted. No project reference was added.

Correction verification:

```text
dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --nologo
Passed!  - Failed: 0, Passed: 74, Skipped: 0, Total: 74
```

```text
dotnet test tests/server/EAOS.AppConfiguration.UnitTests/EAOS.AppConfiguration.UnitTests.csproj --nologo
Passed!  - Failed: 0, Passed: 35, Skipped: 0, Total: 35
```

```text
dotnet build EAOS.sln --nologo
Build succeeded. 0 Warning(s). 0 Error(s). Time Elapsed 00:00:42.85
```

The solution build is the analyzer pass configured by `Directory.Build.props` (`AnalysisLevel` latest). It reported no warnings. Persistence and API integration tests were compiled and not executed. They require SQL Server Express, which this correction does not change. That is an environmental boundary, not an implementation failure. No TypeScript file changed.

Remaining limitations are those in section 7. The tilde and duplicate-declaration questions are no longer open. Inverted ranges such as `>2.0.0 <1.0.0` remain valid AND constraints that match no version.

P001-B-02 was not started. No commit or push was made.

## 11. Owner-decision alignment — 3 December 2026

The owner confirmed two decisions. Duplicate-declaration behavior already matched Decision B, so that code was left unchanged. Tilde calculation was changed to match Decision A.

`TildeUpper` now always returns `major.(minor+1).0`, using `BigInteger` addition. `~0.0.3` no longer stops at `0.0.4`. Caret calculation is unchanged.

Tests assert the expanded upper-bound version, not only satisfaction. `~0.0.3` includes `0.0.3`, `0.0.3+build.1`, and `0.0.9`, and excludes `0.0.2` and `0.1.0`. `~2147483648.2147483647.2` expands to `<2147483648.2147483648.0`. Duplicate tests still reject versions that differ only by build metadata.

P001-B-01 remains implemented and resubmitted for owner verification. It is not owner accepted. P001-B remains implementing. P001-B-02 was not started.

Alignment verification:

```text
dotnet test tests/contracts/EAOS.Contracts.Tests/EAOS.Contracts.Tests.csproj --nologo
Passed!  - Failed: 0, Passed: 74, Skipped: 0, Total: 74
```

```text
dotnet test tests/server/EAOS.AppConfiguration.UnitTests/EAOS.AppConfiguration.UnitTests.csproj --nologo
Passed!  - Failed: 0, Passed: 35, Skipped: 0, Total: 35
```

```text
dotnet build EAOS.sln --nologo
Build succeeded. 0 Warning(s). 0 Error(s). Time Elapsed 00:00:11.13
```
