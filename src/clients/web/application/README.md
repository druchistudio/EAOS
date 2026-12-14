# Tenant Application Client

Separate React application for tenant-facing EAOS applications. Tenant identity, authentication, sessions, tokens, and authorization stay separate from the SaaS Management Platform.

## EAOS-PRODUCT-001A

This client is the application launcher and shell:

- DruChi Commerce and DruChi Academy are application entries.
- DruChi Studio opens the existing Studio origin and is not embedded here.
- Firm and application-instance choices are limited to the development catalogue returned by `EAOS.Host`.
- The browser does not supply an authoritative tenant id, instance id, role, permission, subscription level, or database connection string.
- Production sign-in uses the OpenID Connect settings in `Identity` on EAOS.Host: `Authority`, `Audience`, and `ClientId`. No client secret is stored in the repository. The API validates bearer tokens with the platform JWT handler.
- `X-EAOS-Development-User` is accepted only while the host environment is Development. The Vite development client sends `VITE_EAOS_DEVELOPMENT_USER`, or `dev-operator` when that setting is omitted. An empty value is not sent. The header carries a subject identifier and cannot carry roles, permissions, a tenant, or a subscription. A production build does not send it. A stored access token, when present in `sessionStorage` as `eaos.session.access-token`, is sent as a bearer token instead.

## Local development

- Tenant application: `pnpm --filter @eaos/application dev` at `http://127.0.0.1:5174`.
- DruChi Studio remains `pnpm dev` at port `5173`.
- Development context API: `GET http://localhost:5000/api/v1/development/application-context` from `dotnet run --project src/server/EAOS.Host`.

`VITE_EAOS_HOST_URL` and `VITE_STUDIO_URL` are build-time development origins. They are not tenant or database identifiers.
