# EAOS Development Changelog

## 2026-11-22 — Initial working project package
- Created initial monorepo layout from the approved repository structure.
- Added DruChi Studio React application shell.
- Added interactive App Configuration and Theme Designer prototype screens.
- Added shared frontend package boundaries, including `identity-ui-kit`.
- Added ASP.NET Core host project skeletons and health endpoints.
- Included available architecture, governance and Batch A–D specification source documents.
- No database, secrets or native shell binaries provisioned.

## 2026-11-22 — EAOS-DEV-002 accepted
- Owner accepted EAOS-DEV-002 based on independent verification report `EAOS-RPT-20261122-002`.
- Completed Platform App Configuration persistence in `SaaSManagementDB`, the SaaS Management API, and DruChi Studio integration.
- Independent verification confirmed the database schema and migration, API behavior, security restrictions, configuration history, frontend tests, typecheck, production build, and Studio workflows.
- Verification results: 35 unit tests passed; 7 persistence tests passed; 5 API tests passed using the existing compiled test assembly (`--no-build`); 13 frontend tests passed; frontend typecheck and production build passed.
- Non-blocking verification findings: the full solution build and normal API test rebuild were blocked by a file lock from the already-running `EAOS.Host` process; the development React StrictMode request cancellation returned HTTP 499 before a successful HTTP 200 request; expected duplicate-key conflicts produce error-level log noise; the induced browser API-failure banner was not manually verified in the browser.
- Product and Tenant configuration remain unavailable. Production sign-in, tenant database routing, secret-vault integration, Theme Designer server persistence, physical deletion, and full-width layout remain outside EAOS-DEV-002.
- No application source code or tests were changed during independent verification.
- Local verification records `verify.rpt002.api` and `verify.rpt002.studio` remain as Deprecated rows in `SaaSManagementDB`; the pre-existing `studio.theme.mode` row also remains Deprecated.
- EAOS-DEV-003 and full-width layout work were not started or authorized by this acceptance.
