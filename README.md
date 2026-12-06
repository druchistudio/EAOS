# EAOS — Initial Working Project

This is the initial greenfield working source package for EAOS, prepared for opening in Cursor.

## Approved baseline
- React + TypeScript + Vite frontend
- ASP.NET Core / .NET 10 backend direction
- SQL Server Express as the initial server database edition
- Tauri 2 desktop shell
- Tauri 2 + Capacitor mobile shell
- One monorepo, one root .NET solution, pnpm workspace
- Separate SaaS Management Platform, DruChi Studio and tenant application clients
- Shared frontend packages and DruChi Elements boundary
- Product name: DruChi Studio

## First working increment included
- DruChi Studio React application shell
- Sidebar navigation and working Dashboard / Options / Theme Designer screens
- Theme token editor with live preview
- AppConfiguration prototype editor with add/edit/delete, scope, type and value
- Browser-local prototype persistence so settings survive page refreshes
- ASP.NET Core host project skeletons and health endpoint
- Shared frontend package boundaries
- Approved architecture, governance and Batch A–D source documents

The current configuration screen is an interactive frontend prototype. Its persistence adapter is intentionally local to the browser until the approved server-side AppConfiguration contracts and database integration are wired into the host. It does not claim to be connected to SQL Server yet.

## Open in Cursor
1. Extract the ZIP.
2. Open the extracted `EAOS-Initial-Working-Project` folder in Cursor.
3. Open the integrated terminal at the repository root.
4. Install pnpm if needed, then run `pnpm install`.
5. Run `pnpm dev` to start DruChi Studio.

## Commands
- `pnpm install` — install workspace packages.
- `pnpm dev` — start DruChi Studio at `http://localhost:5173`.
- `pnpm dev:application` — start the tenant application at `http://127.0.0.1:5174`.
- `dotnet run --project src/server/EAOS.Host` — start the development application-context host at `http://localhost:5000`.
- `pnpm build` — build frontend workspaces.
- `dotnet build EAOS.sln` — build the .NET solution (requires .NET 10 SDK).

## Tenant application
The tenant application is separate from DruChi Studio. Commerce and Academy select a development firm and application instance. Studio opens in its own application. Production authentication and tenant resolution are not implemented.

## Notes
- Exact toolchain patch versions are not pinned in this initial package; the approved repository baseline explicitly leaves them to the toolchain setup task.
- The mobile Tauri 2 + Capacitor arrangement remains the approved direction; native integration is represented by its reserved project boundary and will be built in its dedicated client task.
- No database has been created and no credentials or secrets are included.
- See `docs/governance/EAOS-CURRENT-STATE.md` for the implementation state and next work item.