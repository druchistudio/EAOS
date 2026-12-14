# EAOS-IDENTITY-001 Implementation Report

**Date:** 2026-12-09  
**Status:** Blocked — incompatible identity schema was not applied  
**Launch-pad status:** Implemented — Pending Owner Review, unchanged  
**This task is not Implemented — Pending Owner Review.** The completion criteria are not met.

## Architecture inspected

- `docs/governance/EAOS-Identity-Role-Authorization-and-Shared-Login-Kit.md`
- Reference ADR-0006, Application-Owned Identity, and ADR-0015, Platform-Hosted Application Identity, under `DruChi EAOS Ref`
- `druchi-platform-identity-guide.md` in that reference tree
- This repository’s ADR register, where ADR-0006 and ADR-0015 mean Tauri and local SQLite
- Active host identity, authorization, provisioning, and the shared UI packages
- Reference `EAOS.Identity` and `DruChi.Identity`, including `DruChiIdentityDbContext` and `EaosIdentitySeeder`

## Existing functionality reused

Nothing new was integrated. The active OTP discovery, bearer sessions, host resolution, permission catalogue, and SQL Server provisioning were left in place.

## ASP.NET Core Identity integration

Not performed.

The specification requires the existing `DruChi.Platform/DruChi.Identity` host. That project is not in this solution. Copying it would create a new host in this repository and would pull a PostgreSQL EF model, `Guid` tenant ids, and a seeder that sets and resets passwords. Those conflict with SQL Server instance databases, string tenant ids, hostname resolution, and the rule against hard-coded or retried passwords.

That schema change was stopped for owner approval. See the compatibility plan in `EAOS-IDENTITY-001-REPOSITORY-ASSESSMENT.md`.

## Database and migration changes

None. No tenant database, control-plane database, or `access-control.json` file was modified. No EF migration was added.

## Initial administrator provisioning

Not performed. Trusted per-instance administrator contacts were not available as identity usernames, and no contact or password was invented. The live access user remains `dev-operator` with no email, mobile, or password.

## Role catalogue and permission mapping

Not seeded. Existing permissions stay in `PermissionCatalogue`. Commerce and Academic business-role names were not written into a database. Academic permissions beyond `class.read`, `class.create`, and `class.update` are not defined, so they were not invented.

## Shared Login Component Kit

Not created. `@eaos/identity-ui-kit` remains a package-name export. A login screen without an identity host would not authenticate.

## Commerce, Academic, and SAP Platform integration

Not changed. Commerce and Academic still share the web application. SMP remains a separate employee application. Their identity stores were not merged.

## Web and native authentication

Unchanged.

- A product root still opens registration.
- A valid instance host still opens email/mobile discovery.
- An invalid host still shows Address not available.
- Desktop/Mobile OTP endpoints were not removed.

## Test results

No new tests were added. Existing suites were not re-run because no source file changed.

## Security review

No password store, token scheme, or authorization rule was weakened. No default password was introduced. The historical seeder was not imported because it would reset passwords and invent a mobile number.

## Known gaps

Every completion criterion that depends on ASP.NET Core Identity, role seeding, the shared login kit, and web username/password login remains open. OTP discovery remains the only interactive authentication path.

## Git status

Branch `feature/EAOS-PRODUCT-001`, HEAD `943de9f6672cefe90da2a97ef45fcf8d0e581330`. No commit, push, merge, or staging was performed. Source files were not modified. The new files are this report, the repository assessment, and the verification report.
