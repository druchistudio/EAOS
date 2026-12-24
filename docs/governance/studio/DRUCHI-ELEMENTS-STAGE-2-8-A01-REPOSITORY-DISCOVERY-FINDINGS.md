# Stage 2.8 Batch A — A-01 Repository Discovery and Integration-Point Findings

**Task:** A-01 — Repository discovery and integration-point confirmation  
**Status:** Completed; Batch A implementation paused at the A-01 stop gate  
**Repository:** `druchistudio/EAOS`  
**Branch:** `EAOS-DruChi-Studio-Stage-2`  
**Verified starting commit:** `fd3847e4d3f92fe56b25b825bcd3fc142615af23`

## 1. Purpose

A-01 requires identifying the existing DruChi Studio element catalogue consumer, metadata schema, persistence boundary and rendering/preview resolver before creating or modifying runtime catalogue infrastructure.

## 2. Findings

### 2.1 Public UI package

- `src/shared/frontend/ui/src/index.ts` is the explicit root export surface for `@eaos/ui`.
- It exports the existing public rendered controls and composition components, as well as types, hooks, providers and constants.
- `src/shared/frontend/ui/package.json` defines separate package subpaths including `./treatment`, `./navigation`, `./layout`, `./pagination`, `./runtime`, `./admin-experience` and `./user-settings`.
- The root public value-export inventory is protected by `src/clients/web/druchi-studio/src/elements/druchi-elements-boundary.test.tsx`.
- The current compliance test checks the root package export surface and the structured compliance matrix.

### 2.2 Studio compliance inventory

- `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance-matrix.ts` defines `ComplianceRow`, status vocabulary, non-element value exports, excluded package entries and a descriptive component compliance matrix.
- `src/clients/web/druchi-studio/src/elements/druchi-elements-compliance.test.ts` validates this matrix against package exports and a generated architecture markdown document.
- No runtime catalogue record model, persistent element registry, component resolver or builder consumer was identified in the inspected Studio source tree.
- The compliance matrix must remain an audit artifact; it must not be repurposed as runtime catalogue state.

### 2.3 Existing Studio catalogue API

- `src/clients/web/druchi-studio/src/platform/catalogueModelApi.ts` lists platform plugin catalogue records and plugin model/entity records through `/api/v1/platform/catalogue/plugins` and plugin model routes.
- Its `CataloguePluginRecord` and `CataloguePlugin` concern plugin registration/authoring metadata, not DruChi Elements public component metadata.
- Reusing or extending this API for UI component resolution would conflate plugin catalogue and UI element catalogue responsibilities. No such change is justified by the current evidence.

### 2.4 Preview and consumer coverage

- The inspected Studio element files include Button, DataTable and Forms preview components and tests.
- These are focused demonstrations/tests, not evidence of a general-purpose persisted catalogue, runtime resolver or visual builder component picker.
- The inspected Studio source tree contains theme builder, Visual Treatment and platform/plugin authoring workspaces, but no verified general DruChi Elements runtime catalogue consumer.

### 2.5 Existing specification

- `docs/specifications/druchi-elements/DTS-177-druchi-elements-public-component-api.md` remains Draft for owner review.
- DTS-177 provides public API principles and a metadata direction but does not establish a current runtime catalogue implementation or an approved persistence/resolver integration point.
- The Stage 2.8 proposed metadata schema is therefore a planning proposal, not an existing contract to extend.

## 3. A-01 conclusion

**No existing runtime DruChi Elements catalogue consumer, element metadata persistence boundary or generic element resolution/preview integration point was verified in the current Studio source tree.**

The following are verified and must be preserved:

1. `@eaos/ui` root export boundary.
2. Existing compliance matrix as descriptive audit metadata.
3. Plugin catalogue/model API as a separate plugin/entity authoring concern.
4. Existing focused preview components and tests.
5. Visual Treatment as a separate package subsystem.

## 4. Stop-gate decision

The Stage 2.8 plan explicitly requires work to stop if the actual catalogue consumer, persistence and resolver ownership are unclear. Creating a new runtime registry, persistence store, API, renderer or builder integration at this point would invent architecture rather than extend an established boundary.

Accordingly:

- A-01 is complete as a discovery task.
- A-02 through A-12 are paused and have not been implemented.
- No source, tests, exports, package manifests, dependencies, configuration or runtime behavior were changed.
- No registry, metadata persistence model, API or renderer was created.
- No tests/builds were run.

## 5. Required Owner direction to resume

The Owner must choose the intended product scope before further implementation:

1. **Catalogue foundation only:** authorize a new, bounded, in-memory/static public-export catalogue contract in DruChi Studio, with no persistence, API or renderer; or
2. **Full runtime catalogue:** provide/approve the intended builder/catalogue consumer and its ownership/persistence/rendering boundary, then authorize integration; or
3. **Defer runtime catalogue:** retain the existing compliance matrix and public export tests only until a DruChi Studio builder/catalogue feature is scheduled.

The default safe recommendation is option 1 only if a catalogue foundation is required immediately. It should not be expanded into persistence or rendering without a separate approved task.

**A-01 result:** Discovery complete; implementation paused at the documented stop gate pending Owner direction.
