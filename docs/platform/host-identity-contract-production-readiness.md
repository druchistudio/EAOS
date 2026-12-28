# Host Identity Contract — Production Readiness Criteria

## Scope

The host identity contract is the additive `identity` and `capabilities` projection returned by `GET /api/v1/platform/info`. The existing `platform`, `product`, `apiVersion`, and `configurationPersistence` fields remain compatibility fields and must not be removed or silently redefined.

This contract describes the running platform host and its hosted product identity. It is not a tenant identity, customer identity, user identity, or tenant-routing mechanism.

## Current implementation baseline

- Host identity is configured through the `PlatformHost` configuration section.
- `PlatformId` and `ProductId` use lowercase ASCII identifiers with letters, digits, and single hyphens; leading, trailing, and repeated hyphens are rejected.
- `PlatformName` and `ProductName` are required display names without leading or trailing whitespace.
- Invalid values fail during platform service registration, before the host can serve requests.
- The endpoint retains the legacy response fields and adds structured identity and capability data.
- The `tenant-configuration-persistence` capability is explicitly reported as `disabled` until trusted tenant context and tenant database routing are implemented.

## Production-readiness gates

A production deployment must satisfy all of the following before this contract is treated as production-ready:

1. **Explicit deployment identity**
   - Production deployment configuration supplies the intended platform and product IDs and display names.
   - Values are reviewed against the platform's identifier registry; IDs are stable and are not recycled for a different platform or product.
   - Deployment configuration is environment-specific and is not accidentally inherited from a developer workstation or test environment.
   - Existing defaults remain a compatibility fallback only; deployment automation should set all four values explicitly.

2. **Fail-fast validation**
   - Missing, blank, malformed, non-canonical, or whitespace-padded values fail host startup.
   - Validation runs in the real service-registration path, not only when the endpoint is called.
   - Failure messages identify the relevant configuration key and do not disclose secrets.
   - Configuration binding and validation tests cover all four properties, including null/empty values where the configuration provider can produce them.

3. **Contract compatibility**
   - Legacy fields remain present with their established meanings for the current API version.
   - Structured identity is additive and has stable JSON property names and types.
   - Any future breaking change requires an explicit API version or a documented compatibility transition.
   - Consumers tolerate additive capability entries and do not assume the capability list is permanently a fixed length.

4. **Capability truthfulness**
   - A capability is advertised as enabled only when the corresponding implementation is available and operational in that host.
   - Disabled or unavailable capabilities include a stable machine-readable status and a safe, actionable reason where appropriate.
   - Capability IDs are stable identifiers, not display labels.
   - Capability state must not be inferred from product branding or configuration alone.

5. **Tenant and security boundary**
   - Host identity must not contain tenant-specific data or be used as proof of tenant authorization.
   - Tenant resolution, authorization, and database routing remain separate trusted platform responsibilities.
   - The public endpoint exposes no secrets, connection details, internal paths, or sensitive deployment metadata.

6. **Operational verification**
   - Production-like startup tests cover valid explicit configuration and each invalid configuration field.
   - HTTP integration tests verify status code, serialization, legacy-field compatibility, and configured identity projection.
   - Deployment smoke tests verify the endpoint after startup and compare identity values against the approved deployment manifest.
   - Configuration changes are deployed through the normal reviewed deployment process and are observable in deployment diagnostics without logging secrets.

7. **Governance**
   - Platform and product identifiers are registered and owned by the platform governance process.
   - Display-name changes are reviewed for downstream UI and integration impact.
   - New capabilities require an implementation owner, stable ID, status semantics, and tests before being exposed.

## Verification checklist

| Gate | Evidence required | Status |
|---|---|---|
| Identifier and display-name validation | Unit tests for all four fields and invalid-value classes | Implemented; service-registration integration coverage added, execution pending |
| Startup failure behavior | Service-registration tests prove invalid configuration fails before serving requests | Test added for all four configuration fields; execution pending |
| Additive endpoint contract | HTTP tests assert legacy fields and structured identity/capability output | Implemented |
| Production configuration explicitness | Deployment manifests set all four `PlatformHost` values | Deployment-specific; not verified in repository test suite |
| Capability truthfulness | Capability status tied to actual implementation readiness | Current tenant configuration capability remains disabled |
| Tenant/security isolation | Security review confirms host identity is not tenant identity or authorization | Pending dedicated review |
| Deployment smoke test | Production-like deployment verifies endpoint against approved manifest | Pending deployment pipeline evidence |

## Non-goals

This contract does not implement tenant context resolution, tenant database routing, tenant configuration persistence, product discovery, multi-product host selection, or runtime capability negotiation. Those require separately scoped platform work and must not be implied by the identity projection.
