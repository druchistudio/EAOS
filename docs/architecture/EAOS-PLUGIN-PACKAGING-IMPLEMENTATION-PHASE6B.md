# EAOS Plugin Package Tooling — Phase 6B

**Status:** Implementation and GitHub Actions validation passed.  
**Branch:** feature/EAOS-PLUGIN-PACKAGE-VALIDATION-PHASE6B

## 1. Deliverables

| Component | Location | Responsibility |
|---|---|---|
| Package library | src/server/EAOS.PluginPackaging | Manifest validation, package assembly, signing, archive validation |
| CLI | src/server/EAOS.PluginPackaging.Tool | Local pack and verify commands |
| Tests | tests/server/EAOS.PluginPackaging.Tests | Package round-trip, trust failure, undeclared files, path traversal, signature tampering |
| CI | .github/workflows/eaos-phase6b-validation.yml | Restore, solution build and package test suite |

The library references EAOS.Contracts and maps manifest values into the existing typed PluginIdentity, PluginManifest, dependency, capability, migration and compatibility contracts. It does not create a parallel plugin identity model.

## 2. Supported signature algorithms

- **Ed25519** — implemented through NSec.Cryptography.
- **ECDSA-P256-SHA256** — implemented with .NET cryptography APIs; keys must be P-256.
- **RSA-PSS-SHA256** — implemented with .NET cryptography APIs; keys must be at least 3072 bits.

The package envelope signs the exact UTF-8 bytes of plugin.manifest.json. The signature envelope includes the SHA-256 digest of those exact bytes. The manifest contains each payload artifact's SHA-256 digest and byte length.

The package tooling does not trust a key included by a package. Verification requires an externally supplied publisher-key resolver keyed by publisher ID, key ID and algorithm. The in-memory resolver is a local/test adapter, not a production trust store. Production key enrollment, authorization, rotation and revocation remain registry trust services.

## 3. Build a package

The manifest's artifact paths are relative to the supplied artifact root. For example, a manifest path of artifacts/metadata/category.json is read from:

~~~text
<artifact-root>/artifacts/metadata/category.json
~~~

Example:

~~~powershell
dotnet run --project src/server/EAOS.PluginPackaging.Tool -- pack docs/architecture/examples/route-sales.plugin.manifest.json ./plugin-output ./dist/route-sales-1.0.0.eaospkg druchi-publisher-2026 Ed25519 ./secrets/publisher-private.pem
~~~

The builder recalculates each artifact's byte length and SHA-256, writes those values into the manifest, validates the resulting manifest against EAOS contracts, signs the exact manifest bytes and creates the package. It does not publish or install the package.

The output directory is created when needed. The package is written to a temporary file and atomically moved into its destination.

## 4. Verify a package

The verifier requires a trusted public key supplied independently from the package:

~~~powershell
dotnet run --project src/server/EAOS.PluginPackaging.Tool -- verify ./dist/route-sales-1.0.0.eaospkg druchi druchi-publisher-2026 Ed25519 ./trusted-keys/druchi-publisher-public.pem
~~~

The CLI uses the in-memory resolver to bind the supplied public key to the expected publisher, key ID and algorithm. The reusable library exposes IPluginPublisherKeyResolver so the registry can later supply a durable, policy-enforcing implementation.

## 5. Validation and security controls

The validator currently enforces:
- exact root manifest and signature file names;
- strict JSON property handling for manifest and signature envelopes;
- supported package-format version;
- EAOS typed identity, SemVer range, dependency, capability and migration validation;
- stable artifact IDs, unique IDs and case-insensitive path collision rejection;
- artifact-kind, target and package-directory alignment;
- relative POSIX paths under artifacts/, rejecting traversal, drive prefixes, backslashes and control characters;
- publisher signature and signed-manifest digest verification;
- exact artifact size and SHA-256 checks;
- rejection of undeclared payload files;
- entry-count, compressed-package, per-entry and expanded-size limits;
- compression-ratio limits;
- rejection of directory entries, symbolic links and non-regular Unix archive entries;
- bounded streaming reads to prevent an entry from expanding beyond its declared length or configured limit.

Limits are centralized on PluginPackageValidator and can be tuned through a later platform configuration contract. Current defaults are 512 entries, 256 MiB compressed package size, 512 MiB expanded package size, and 128 MiB per artifact.

## 6. Deliberate boundaries

Phase 6B does not:
- load or execute assemblies;
- scan plugin directories or perform dynamic assembly loading;
- change Host registration or FirstPartyPluginRegistry;
- persist packages to a registry or write SaaSManagementDB rows;
- resolve plugin dependencies or select application composition;
- grant subscription entitlement or activate an application instance;
- apply database migrations or provision tenants;
- install client modules into web, Tauri or mobile runtimes.

Those operations require later, separately governed registry, discovery, composition, lifecycle and provisioning phases. A successful verify result means the package is structurally valid and signed by a key trusted by the resolver supplied to that validation call. It is not an installation or runtime approval.

## 7. Phase 6B acceptance

- [x] Reusable .NET 10 package library.
- [x] CLI package builder and verifier.
- [x] Existing EAOS plugin identity and manifest contracts reused.
- [x] Artifact hashes and lengths generated by the builder.
- [x] Ed25519, ECDSA P-256 and RSA-PSS signature operations.
- [x] External publisher-key resolver boundary.
- [x] Archive path, integrity, size and compression checks.
- [x] Unit tests for round-trip, untrusted key, undeclared payload, traversal and tampered manifest.
- [x] Projects added to EAOS.sln.
- [x] Dedicated GitHub Actions workflow added.
- [x] CI restore/build/test run completed successfully (GitHub Actions run 50640260229).
- [ ] Owner's local Windows/.NET 10 verification completed.

## 8. Next phase

Phase 6C should implement the package registry boundary: publisher trust records, immutable release persistence, package upload/download, package digest uniqueness, release status and audit events. Registry acceptance must call this validator before storing a release. It must still remain separate from plugin installation, composition and runtime loading.


## 9. CI evidence

GitHub Actions run: https://github.com/druchistudio/EAOS/actions/runs/50640260229

- Restore: succeeded.
- Full solution Release build: succeeded.
- Plugin package tests: 10 passed, 0 failed, 0 skipped.
- Existing unrelated repository analyzer/compiler warnings remain; no Phase 6B build errors remain.

The CI run validates the repository snapshot on this branch. Owner-side Windows/.NET 10 execution remains a separate verification step.
