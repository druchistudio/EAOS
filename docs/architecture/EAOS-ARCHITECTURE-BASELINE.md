# EAOS Architecture Baseline

**Baseline:** EAOS v1.2 (v1.2 addendum to v1.1)  
**Development state:** Greenfield implementation started from owner direction on 22 November 2026.

## Product and platform direction
- EAOS is a plugin-first, metadata-driven enterprise application platform.
- Initial backend deployment is a modular monolith.
- Backend: ASP.NET Core / .NET 10.
- Frontend: React + TypeScript, Vite, shadcn/ui foundation and Tailwind CSS.
- Desktop: Tauri 2.
- Mobile: Tauri 2 with Capacitor, following the approved architecture.
- Initial server database: SQL Server Express.
- Local-first desktop/mobile storage: SQLite, isolated by tenant/product/device.
- One monorepo, canonical documentation under `docs/`, one root .NET solution and pnpm workspace.
- Separate web clients: SaaS Management Platform, DruChi Studio and tenant application.
- Separate SMP and tenant identity/security boundaries.
- Product name: DruChi Studio.

## Approved repository structure
See `docs/architecture/EAOS-REPOSITORY-STRUCTURE.md` for the authoritative tree and directory ownership.

## Implementation interpretation
The owner has directed development to begin using the approved architecture and requirements, with working increments delivered for inspection and customization. Pending detailed design items are resolved as implementation tasks arise without creating competing architecture baselines.
