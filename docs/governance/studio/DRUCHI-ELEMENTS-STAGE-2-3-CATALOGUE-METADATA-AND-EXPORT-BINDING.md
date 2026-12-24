# DruChi Elements — Stage 2.3 Catalogue Metadata and Export Binding Verification

**Document ID:** EAOS-DRUCHI-ELEMENTS-STAGE-2-3  
**Version:** 1.0  
**Status:** Source inspection completed; documentation-only  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Base commit:** `3da845b839cf7e0985ce5176e7c4cc89f94c3c77`

## 1. Purpose and scope

This increment verifies the existing Studio-side element catalogue evidence, public export binding, metadata ownership, persistence/validation paths, and media upload boundary. It is source inspection only. No source code, tests, runtime configuration, dependencies, engine behavior or database structures were changed. No tests or builds were executed.

The review also incorporates the owner’s File Upload/Media storage portability constraint: Backblaze B2 is the initially planned storage provider, and a future provider change must be isolated to the File Upload/Media storage integration boundary rather than requiring broad frontend or backend changes.

## 2. Branch and source baseline

The branch head was fetched directly before inspection and matched:

`3da845b839cf7e0985ce5176e7c4cc89f94c3c77`

The repository tree and the following exact files were inspected on this branch:

- `src/shared/frontend/ui/src/index.ts`
- `src/shared/frontend/ui/src/file-upload.tsx`
- `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance-matrix.ts`
- `src/clients/web/druchi-studio/src/elements/file-upload.test.tsx`
- `src/clients/web/druchi-studio/src/platform/catalogueModelApi.ts`
- `docs/specifications/druchi-elements/DTS-177-druchi-elements-public-component-api.md`
- `docs/governance/studio/DRUCHI-ELEMENTS-STAGE-2-2-SOURCE-AND-TEST-VERIFICATION.md`

## 3. Catalogue implementation and metadata ownership

### 3.1 What exists

The inspected Studio elements area contains:

- `druchi-elements-compliance-matrix.ts`: a statically authored compliance/inventory matrix with rows, component IDs/names, source paths, entry point, descriptive presentation/accessibility assessments, evidence, status and gaps.
- `druchi-elements-compliance.test.ts` and `druchi-elements-boundary.test.tsx`: test sources for the compliance and boundary behavior.
- Individual element tests, including `file-upload.test.tsx`.
- Preview components for Button, DataTable and Forms.

The compliance matrix is an audit artefact. It is not evidence of a persisted, runtime-discoverable Studio component catalogue. The inspected tree and source do not establish a separate Studio element registry, catalogue persistence model, server-side catalogue CRUD API, or a runtime renderer that resolves catalogue records to component exports.

### 3.2 Avoid confusing unrelated catalogue APIs

`src/clients/web/druchi-studio/src/platform/catalogueModelApi.ts` is an API client for the platform/plugin model catalogue. Its routes are under `/api/v1/platform/catalogue/plugins` and plugin model collections. It maps plugin catalogue records and model entities. It is not a DruChi Elements component catalogue API and must not be repurposed as one without a separately approved design.

The existence of platform/plugin catalogue storage does not establish Studio element metadata persistence.

### 3.3 DTS-177 metadata intent

DTS-177 describes a future typed component metadata contract, including stable component ID, public component name, description, category, public export identifier, variants/sizes, theme tokens, responsive/accessibility notes and a property schema. It explicitly frames this as metadata for future Studio catalogue inspection and says metadata is descriptive, not an executable authorization mechanism.

DTS-177 remains a draft for owner review; its text does not prove that the proposed metadata contract has been implemented or approved.

## 4. Public export binding

### 4.1 Authoritative public boundary

The inspected root entry is:

`src/shared/frontend/ui/src/index.ts`

It explicitly exports the current public components and types from `@eaos/ui`, including `FileUpload` and its associated types. This root entry remains the authoritative public import boundary for the current element inventory.

### 4.2 Current binding evidence and gap

The compliance matrix records `entryPoint: "@eaos/ui"` and a source path for each row. It does not currently establish a machine-validated, stable mapping from a catalogue record to an exact named root export. A source path is descriptive evidence, not a safe runtime export identifier.

No arbitrary module path, dynamic import path, HTML, CSS or JavaScript should be accepted from catalogue data. Any future runtime catalogue binding must resolve only through an explicit allowlist of approved public `@eaos/ui` exports. Internal modules and foundation adapters must remain inaccessible through catalogue metadata.

### 4.3 Export disposition

- Public root exports may be catalogued by stable element ID and exact export identifier.
- Public type-only exports must not be treated as renderable components.
- Internal/non-root-exported source such as Dialog or Navigation must not be exposed merely because source files exist.
- Internal Popover/Command foundation adapters must remain internal.
- Canonical Lookup remains the sole public Lookup implementation.
- Navigation, List View, Form View and Entity Workspace engine ownership remains unchanged.

No export changes are proposed in this documentation increment.

## 5. FileUpload and media storage boundary

### 5.1 Verified current behavior

Source: `src/shared/frontend/ui/src/file-upload.tsx`.

The current FileUpload:

- Supports a single `File | null` selection or a readonly array of `File` values in multiple mode.
- Supports controlled values and existing `FieldBinding` integration.
- Publishes selected files through `onValueChange`.
- Clears the native file input after selection so the same file can be selected again.
- Supports removal from a multiple selection and clearing the selection.
- Exposes disabled, required, invalid, described-by and pending presentation/state behavior.
- Uses a polite selection status region.
- Does not read file contents, create object URLs, upload, store, delete remote media, or validate file contents server-side. Its source comment explicitly assigns server-side file validation to the consuming application.

The existing tests cover single/multiple selection, replacement, removal, binding, incompatible values, required/disabled/invalid/pending states, form validation integration and keyboard access. Test files were inspected; tests were not executed in this stage.

### 5.2 Architectural decision to preserve

File selection and media persistence are separate responsibilities. Do not turn the low-level FileUpload primitive into a Backblaze-specific control.

The intended boundary is:

```text
DruChi Elements FileUpload / Media
  ├── Selection, validation feedback, preview and progress UI
  └── Stable media service contract
        └── Provider adapter
              └── Backblaze B2 (initial provider)
```

The component and its consumer-facing contracts must not expose Backblaze SDK request/response types, bucket names, credentials, provider-specific object keys or provider-specific error payloads.

### 5.3 Provider-neutral contract

When upload/media behavior is implemented, keep a stable provider-neutral contract for the operations actually required by the product, such as:

- Upload a selected media asset.
- Obtain controlled access/preview information for an existing asset.
- Delete or detach an asset according to the application’s media lifecycle policy.
- Read provider-neutral media metadata and a stable media identifier.
- Report progress and normalized errors.

The exact contract and lifecycle semantics must be established from the existing media policy and current backend architecture before implementation. This report does not invent endpoint names, database schema, retention rules, file-size limits, MIME allowlists or public/private access policy.

Provider credentials and privileged storage operations must remain server-side. The frontend must not receive Backblaze application keys or other storage secrets. The server-side adapter should own provider-specific API/SDK calls and translate them to the stable media contract.

### 5.4 Provider replacement requirement

Backblaze B2 is the initial planned provider. If the storage provider changes, the intended change surface is the File Upload/Media storage integration adapter and its provider configuration. The public UI contract, consuming forms, unrelated frontend components, application engines and unrelated backend services must not require provider-specific rewrites.

A provider change may require deployment configuration and a controlled migration of existing media objects/metadata. That operational migration is distinct from changing the application-wide frontend/backend architecture.

### 5.5 Current status

The current FileUpload is selection-only. The inspected source does not demonstrate a Backblaze B2 adapter, an upload service contract, upload API, media metadata persistence or a complete media-management subsystem. These are not assumed to exist.

## 6. Persistence and validation findings

- The Studio compliance matrix is source-controlled TypeScript data; no persistence path is present in the inspected matrix.
- The inspected `catalogueModelApi.ts` persists/reads plugin model authoring data through platform catalogue endpoints, not DruChi Elements metadata.
- The inspected DTS-177 defines a proposed metadata contract but does not implement persistence or validation.
- The current FileUpload delegates form validation to existing form state/consumer validators and does not perform server-side file validation or upload.
- No verified Studio element catalogue persistence or validation path was identified in the inspected files/tree.

Therefore, no existing persistence layer should be modified or reused speculatively for element catalogue records.

## 7. Findings and decisions

| Area | Finding | Decision |
|---|---|---|
| Studio element inventory | Compliance matrix and preview/test sources exist | Treat matrix as audit metadata, not a runtime registry |
| Plugin catalogue API | Existing API is for plugin/model authoring | Do not repurpose for UI element catalogue |
| Metadata contract | DTS-177 describes future metadata but remains draft | Do not claim implemented/approved |
| Public export boundary | Explicit `@eaos/ui` root exports exist | Bind future records only to allowlisted root exports |
| Internal components | Some source modules are not root exports | Keep internal unless separately reviewed/approved |
| FileUpload | Client-side file selection only | Preserve selection primitive; do not couple it to B2 |
| Media storage | No B2 adapter/service/persistence verified | Treat as a future isolated integration increment |
| Provider portability | Owner requires provider replacement isolation | Keep provider-specific code behind a media adapter |
| Engine ownership | Existing engine boundaries remain | No engine changes in this workstream |
| Tests | Relevant test sources exist | No pass claim; no tests executed |

## 8. Minimal correction assessment

No code or metadata correction is justified by the evidence gathered in this increment.

The next implementation proposal, if authorized, should first define and validate the smallest element metadata/export binding contract within the existing DruChi Elements ownership boundary. It must not create a second registry, expose arbitrary module paths, or reuse plugin catalogue APIs as an unreviewed shortcut.

The FileUpload/Media storage adapter should be handled as a separately scoped increment after the existing media policy and backend ownership are verified. Backblaze B2 should be the initial adapter, behind a provider-neutral contract. It should not be introduced by changing unrelated UI components or application engines.

## 9. Non-regression constraints

- Do not change EAOS Core/shared UI or engines outside explicit owner-approved scope.
- Preserve canonical Lookup and internal foundation boundaries.
- Preserve DataTable behavior and optimizations.
- Preserve Form View lifecycle, validation and hydration contracts.
- Preserve Navigation, List View and Entity Workspace ownership.
- Do not add storage credentials to frontend configuration.
- Do not allow catalogue metadata to execute arbitrary imports or markup.
- Do not claim Backblaze integration exists until implemented and verified.
- Do not claim tests/builds pass without execution or CI evidence.

## 10. Change record

Documentation only. No source code, public exports, tests, API endpoints, persistence models, migrations, dependencies, configuration, engine behavior or runtime behavior were changed. No tests or builds were executed.
