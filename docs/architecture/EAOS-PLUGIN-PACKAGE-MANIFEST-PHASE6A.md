# EAOS Plugin Package and Manifest Architecture — Phase 6A

**Status:** Phase 6A implementation baseline  
**Scope:** Plugin package format, manifest envelope, artifact identity and integrity, compatibility declarations, signing envelope, and package validation rules.  
**Out of scope:** Runtime discovery/loading, dependency resolution execution, package installation, lifecycle orchestration, database migration execution, SaaS UI, client update delivery, and plugin-specific implementations.

## 1. Objectives

A plugin must be independently authored, versioned, packaged, validated, published, installed and later activated without adding a project reference or a plugin-specific registration call to EAOS Host.

This phase establishes the immutable artifact contract consumed by later phases. It does not claim that the existing Host can load packages yet.

The package format must support:
- server-side executable artifacts;
- client-side web/desktop/mobile modules where supported by the client runtime;
- declarative metadata;
- tenant database migrations;
- static resources;
- optional native capability declarations, which may require a separately versioned desktop/mobile application build.

## 2. Reuse existing EAOS contracts

The repository already defines:
- `PluginIdentity` in `EAOS.Contracts.Identity`;
- `PluginManifest` and `PluginDependencyDeclaration` in `EAOS.Contracts.Plugins`;
- semantic versions and version ranges;
- supported application declarations;
- declared and required capabilities;
- database migration requirements;
- manifest distinctness rules.

These contracts remain authoritative for plugin identity and semantic compatibility. Phase 6A does not introduce a second plugin identity model or replace `PluginManifest`.

The package document is a serialized transport representation. A future package reader maps its values into the existing typed contracts and applies their validation rules. It must not deserialize arbitrary CLR type names from untrusted packages.

### Version dimensions are independent

| Version | Meaning |
|---|---|
| `packageFormatVersion` | Format of the archive and its package envelope |
| `plugin.version` | Publisher's plugin release version (SemVer 2.0.0) |
| `plugin.contractCompatibility` | Supported EAOS contract-version range |
| `plugin.metadataSchemaCompatibility` | Supported metadata-schema version range |
| `plugin.supportedApplications[].versionRange` | Supported application-definition version range |
| `plugin.dependencies[].versionRange` | Required plugin version range |
| `plugin.databaseRequirements[]` | Declared database migration versions |

A package-format version is not a plugin version, metadata schema version, or a new manifest-document schema version.

## 3. Canonical archive layout

The distributable file extension is `.eaospkg`. It is a ZIP archive with a deterministic, case-sensitive, POSIX-style entry layout:

```text
<plugin-id>-<plugin-version>.eaospkg
├── plugin.manifest.json
├── signature.json
└── artifacts/
    ├── server/
    │   └── <assembly-and-dependencies>
    ├── client/
    │   └── <client-module-bundles>
    ├── metadata/
    │   └── <metadata-documents>
    ├── migrations/
    │   └── <migration-files>
    └── resources/
        └── <static-resources>
```

Only directories needed by declared artifacts are included. Empty directories have no semantic meaning. The manifest is at the archive root and is named exactly `plugin.manifest.json`.

### Required archive files

- `plugin.manifest.json`: canonical package manifest.
- `signature.json`: detached signature envelope over the exact UTF-8 bytes of `plugin.manifest.json`.

The manifest contains the SHA-256 digest and byte length of every payload artifact. Therefore the signature authenticates the manifest and, transitively, the listed artifact bytes. The signature file itself is excluded from the signed payload to avoid a self-reference.

## 4. Manifest document

The JSON Schema at `schemas/plugin-package-manifest.schema.json` is normative for the package envelope.

Top-level fields:
- `packageFormatVersion`: currently `1.0`.
- `plugin`: stable identity, publisher, plugin version and compatibility declarations.
- `dependencies`: required plugin identities and semantic version ranges.
- `declaredCapabilities` / `requiredCapabilities`: capability declarations already represented by EAOS contracts.
- `databaseRequirements`: migration version identifiers.
- `artifacts`: immutable package payload descriptors.

Every artifact descriptor includes:
- stable artifact ID unique within the package;
- artifact kind and target runtime;
- safe archive-relative path;
- media type;
- byte length;
- lowercase SHA-256 digest;
- optional logical entry-point identifier.

Artifact paths are not URLs, filesystem paths, assembly load instructions or database object names. They are paths inside the package only.

## 5. Artifact kinds and runtime targets

| Kind | Target | Purpose |
|---|---|---|
| `server-assembly` | `server` | Server plugin implementation |
| `client-module` | `web`, `desktop`, `mobile` | Downloadable client module supported by the installed client runtime |
| `metadata-document` | `metadata` | Declarative metadata consumed by existing EAOS metadata infrastructure |
| `database-migration` | `migration` | Versioned tenant database migration payload |
| `resource` | `resource` | Static resource referenced by an allowed plugin artifact |

Native Tauri commands, native libraries, OS entitlements and mobile platform extensions are not treated as ordinary downloadable client modules. A plugin that requires them must declare the native requirement in a later, versioned capability contract and be distributed through a compatible signed application release. Phase 6A does not permit packages to silently replace native application binaries.

## 6. Signature envelope and trust

`signature.json` contains:
- signature envelope format version;
- signature algorithm identifier;
- trusted publisher key identifier;
- signature bytes encoded as Base64;
- signed content identifier (the SHA-256 digest of the exact manifest bytes).

The algorithm and key policy are controlled by EAOS platform trust configuration, not selected freely by a plugin package. The registry must verify publisher authorization and key validity before accepting a release. A valid cryptographic signature alone does not grant a plugin permission to execute.

Key rotation and revocation are registry trust operations. The package must not carry a self-authorizing public key.

## 7. Package validation requirements

A future package reader/validator must reject a package before installation when any of these checks fail:

1. Unsupported package format version.
2. Missing or duplicate required archive entries.
3. Duplicate artifact IDs or duplicate/colliding archive paths.
4. Absolute paths, drive-qualified paths, backslashes, parent traversal (`..`), empty path segments, control characters, or paths escaping the archive root.
5. Unlisted payload files, missing declared artifacts, or a declared artifact with a mismatched byte length or SHA-256 digest.
6. Invalid plugin/publisher/application/capability identifiers.
7. Invalid SemVer values or invalid semantic version ranges.
8. Duplicate dependency, capability, migration, or supported-application declarations.
9. Unsupported artifact kind/runtime combinations.
10. Entry points that do not refer to an artifact in the same package.
11. Invalid, untrusted, revoked, or unauthorized publisher signature.
12. Archive bombs, excessive entry counts, excessive expanded size, or disallowed compression characteristics, according to platform-configured limits.
13. Symlinks, hard links, device entries, or other non-regular archive entries.
14. Conflicting plugin identity/version declarations already present in the registry.

Validation must be deterministic and must not execute package code, run migrations, resolve tenant-specific data, or modify SaaSManagementDB.

## 8. Immutability and release identity

A published release is immutable. The release identity is:
- stable plugin ID;
- exact plugin version, including build metadata where the existing contract distinguishes exact identity;
- package SHA-256 digest.

A publisher must publish a new plugin version for changed content. The registry must reject replacing the bytes of an already published release. Build metadata does not change semantic precedence, consistent with existing EAOS version rules, but exact package identity remains digest-addressed.

The package filename is informative only. Registry identity and integrity are determined from the validated manifest and digest, never from a filename.

## 9. Separation of concerns

The package manifest is a publisher declaration. It does not:
- grant subscription entitlement;
- add a plugin to an application composition;
- activate a plugin for an application instance;
- provision a tenant database;
- create SaaSManagementDB catalogue rows by itself;
- register a plugin in the process;
- authorize a user;
- define a tenant database connection;
- carry secrets or environment-specific configuration.

Those actions belong to later registry, composition, provisioning, runtime and authorization phases.

The existing stores remain distinct:
- `control.PluginMetadataDefinition`: canonical authoring metadata;
- `control.PluginMetadata`: runtime plugin contribution records.

A package may contain metadata documents, but their publication and projection into these stores are controlled by later platform workflows. Phase 6A does not alter either table.

## 10. Example release

The example at `docs/architecture/examples/route-sales.plugin.manifest.json` demonstrates a declarative Route Sales release. Its hashes and signature are illustrative placeholders and must not be accepted as a publishable package.

## 11. Phase 6A acceptance criteria

- [x] Existing EAOS identity, manifest, dependency and compatibility contracts are reused rather than duplicated.
- [x] Package archive layout and required root files are specified.
- [x] Package-format version is distinct from plugin and compatibility versions.
- [x] Server, client, metadata, migration and resource artifact categories are specified.
- [x] Artifact path, size and SHA-256 integrity requirements are specified.
- [x] Detached publisher signature envelope and trust requirements are specified.
- [x] Archive safety and deterministic validation requirements are specified.
- [x] Immutable release identity is specified.
- [x] Subscription, composition, activation and provisioning are explicitly outside the manifest's authority.
- [ ] Executable package builder and validator implementation.
- [ ] Automated schema/contract tests and CI validation.

The last two items are intentionally implementation work for the package tooling/registry phase. Phase 6A establishes the package and manifest architecture; it does not claim that publishing or loading is operational yet.

## 12. Next phase

Phase 6B should implement the package builder, schema validation, archive inspection, digest verification, publisher signature verification, and registry-facing package validation against this specification. No Host plugin-specific reference or registration call is permitted.
