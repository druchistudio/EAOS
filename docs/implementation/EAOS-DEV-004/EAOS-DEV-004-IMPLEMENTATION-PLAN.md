# EAOS-DEV-004 Implementation Plan

The plan follows the accepted specification and the repository inspection. It is recorded after the technical design and was executed in the same initiative.

1. Add optional form presentation to `EAOS.Contracts.Metadata` and validate it inside `MetadataSchemaValidator`.
2. Implement `EntityPresentationResolver` and `EntityOperationAuthorizer` in that same project.
3. Add `@eaos/entity-workspace` for identity, lifecycle, communication, persistence contracts, and `EntityFormService`.
4. Add web, desktop, mobile, and in-app adapters behind one port.
5. Add workspace shell components that use `@eaos/ui` Button and existing color variables.
6. Mount `/applications/{code}/instances/{instanceId}/workspace` in the tenant application.
7. Test contracts, the workspace package, and the tenant application.

Native Tauri and Capacitor projects stay out of this change because those directories are reserved README boundaries. Commerce production entities stay out because they are not defined.
