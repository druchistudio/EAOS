# EAOS-DEV-004 API

Plugins call `EntityFormService` from `@eaos/entity-workspace`. The caller does not choose a browser tab or a native window.

```typescript
await entityFormService.open({
  applicationId: "druchi-commerce",
  entityId: "Customer",
  operation: "edit",
  recordId: customerId
});
```

`open` returns `{ formInstanceId, workspaceId, container, reusedForm }`. `container` is `popup`, `workspace`, or `in-app-fallback`.

`close`, `save`, and `focus` address one form instance. Save stays on the form. Save and Close closes that internal form only. A dirty close returns a confirmation guard. A save already in progress blocks close.

The service rejects a request whose `applicationId` does not match the trusted context, a browser-supplied `tenantId` or `accessToken`, and an authorization callback that returns denied. Presentation metadata cannot grant permission.

Workspace messages use schema version 1 and the event names in the architecture specification. `record.saved` notifies the parent. A message payload cannot carry tokens, and receiving a message does not authorize the caller.
