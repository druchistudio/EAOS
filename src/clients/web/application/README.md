# Tenant Application Client

Separate React application for tenant-facing EAOS applications. Tenant identity, authentication, sessions, tokens, and authorization stay separate from the SaaS Management Platform.

## EAOS-PRODUCT-001A

This client is the application launcher and shell:

- DruChi Commerce and DruChi Academy are application entries.
- DruChi Studio opens the existing Studio origin and is not embedded here.
- Firm and application-instance choices are limited to the development catalogue returned by `EAOS.Host`.
- The browser does not supply an authoritative tenant id, instance id, or database connection string.
- Production authentication and tenant resolution are not implemented.

## Local development

- Tenant application: `pnpm --filter @eaos/application dev` at `http://127.0.0.1:5174`.
- DruChi Studio remains `pnpm dev` at port `5173`.
- Development context API: `GET http://localhost:5000/api/v1/development/application-context` from `dotnet run --project src/server/EAOS.Host`.

`VITE_EAOS_HOST_URL` and `VITE_STUDIO_URL` are build-time development origins. They are not tenant or database identifiers.
