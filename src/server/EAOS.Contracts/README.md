# EAOS.Contracts

Versioned API and integration contracts for the modular monolith. This project does not implement persistence, authentication, plugin loading, or metadata execution.

- `AppConfiguration` — platform app-configuration API contracts.
- `ApplicationContext` — development-only application context.
- `Identity` — application, application-instance, and plugin identity contracts.
- `Plugins` — plugin manifest, dependency, and instance-composition contracts. Registration lives in `EAOS.PluginPlatform`. Resolution does not.
