# EAOS-RPT-DEV-004H

**Status:** Partial  
**Date:** 2026-12-06

The tenant application route `/applications/{code}/instances/{instanceId}/workspace` mounts `WorkspaceShell` only when the instance is in the server development catalogue. Browser `tenantId` and `access_token` query values are ignored. The instance screen links to this route. Existing launcher tests still passed (18 application tests).

Customer, Product, and Sales Invoice presentation fixtures run through `EntityFormService` in the workspace package. DruChi Commerce has no production entity definitions, entity CRUD API, or list to refresh. The workspace page therefore stays empty and does not invent those records. `record.saved` is published for a successful fixture save.

Authorization is `EntityOperationAuthorizer` plus the service `authorize` callback. There is no production permission service to attach. Draft SQL always includes `tenant_id`, and session state strips `accessToken`. No SQLite database file was opened.

Popup mode does not call the workspace adapters. Studio dialogs were not modified and were not re-run.
