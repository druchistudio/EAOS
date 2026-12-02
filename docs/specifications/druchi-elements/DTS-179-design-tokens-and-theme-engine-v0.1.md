# DTS-179 — Design Tokens and Theme Engine

**Version:** 0.1 | **Status:** Draft for owner approval  
**Parent:** EAOS-DEV-003B

## 1. Purpose
Define the EAOS-owned design-token model and deterministic runtime engine consumed by DruChi Elements and future approved consumers.

## 2. Three-layer model
| Layer | Responsibility | Examples |
|---|---|---|
| Primitive | Raw design values | palette, spacing, typography primitives, radius, elevation |
| Semantic | Intent and role | background, foreground, primary, muted, border, destructive, focus |
| Component | Component-specific contract | button height/radius, input border, table row height, card shadow |

Theme-aware components consume semantic/component tokens.

## 3. Canonical dictionary
Typed, versioned, documented and machine-validatable. Each definition records stable key, layer, type/format, purpose, required/optional status, supported contexts, default/fallback policy and compatibility/deprecation status.

EAOS v1.2 examples (illustrative, not exhaustive):
- Semantic: `--color-background`, `--color-foreground`, `--color-primary`, `--color-primary-foreground`, `--color-card`, `--color-border`, `--color-muted`, `--color-muted-foreground`, `--color-destructive`, `--color-focus-ring`, `--radius-default`, `--shadow-card`.
- Component: `--button-height`, `--button-radius`, `--button-font-size`, `--input-height`, `--input-radius`, `--table-row-height`, `--card-radius`.

Reconcile keys with existing `@eaos/design-tokens` and Button classes before freezing.

## 4. Type validation
Validate values against declared types and approved formats. Reject malformed values, unsupported units, invalid references, cycles and unknown executable constructs. No arbitrary code/expression evaluation. Exact grammar must be proposed from current stack; dependency/public contract changes need owner approval.

## 5. Resolver
- Accepts token contract version and explicit context (`admin` or `cms`).
- Resolves primitive, semantic and component relationships.
- Detects missing required tokens, invalid values, unknown references and cycles.
- Uses documented same-context fallbacks only for optional tokens.
- Never cross-falls back between Admin/CMS.
- Returns deterministic values and validation diagnostics.
- Uses same rules for preview/runtime.

## 6. Versioning
Token contract version is independent of component API version. Component compatibility metadata declares required keys and minimum token version. Breaking changes require explicit version and deprecation policy.

## 7. Isolation
No process-wide mutable active-theme singleton, global CSS injection, cross-plugin mutation, cross-context resolution or ability for theme values to override protected platform behavior.

## 8. Fallbacks
Missing/invalid required token = validation error. Missing optional token = documented fallback within the active context; fallback provenance is available in diagnostics.

## 9. Logical resolver contract
Exact TypeScript shape is subject to repository inspection and owner approval. Inputs identify token contract version, explicit context, primitive/default source, context theme values, component requirements and preview/applied mode. Outputs identify resolved values, version, context, errors/warnings, fallbacks and compatibility result.

No persistence, API, authorization or tenant configuration contract is defined here.

## 10. Required validation cases
Valid/invalid types; missing required; optional same-context fallback; unknown key/reference; cycles; unsupported version; component requiring newer version; context mismatch; preview/runtime parity.

## 11. Traceability
EAOS v1.2 §4.3–4.4; DEV-003 v0.3 §8.3. Exact precedence and canonical CSS variable representation require owner decision.
