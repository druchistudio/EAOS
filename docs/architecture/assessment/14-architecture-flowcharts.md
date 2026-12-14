# 14 — Architecture Flowcharts

These diagrams describe the source that was inspected. They are not the target architecture. Dashed notes mark a gap that the code leaves open. No runtime trace was captured.

## System context

```mermaid
flowchart LR
  subgraph clients [Clients]
    App["@eaos/application"]
    Studio["@eaos/druchi-studio"]
    Desktop["tauri-shell README"]
    Mobile["capacitor-shell README"]
  end

  subgraph shared [Shared frontend]
    UI["@eaos/ui"]
    Kit["identity-ui-kit"]
    WS["entity-workspace"]
  end

  Host["EAOS.Host"]
  SaaS["EAOS.SaaSManagement.Host"]

  subgraph data [SQL Server]
    CP["SaaSManagementDB\ncontrol + smp_identity + saas"]
    Tenant["EAOS_app_tenant_instance\nplatform + identity + p_*"]
  end

  App --> UI
  App --> Kit
  App --> WS
  Studio --> UI
  Studio --> Kit
  Studio --> WS
  App --> Host
  Studio --> Host
  Studio --> SaaS
  Host --> CP
  Host --> Tenant
  SaaS --> CP
  Desktop -.-> App
  Mobile -.-> App
```

`EAOS.Core`, `EAOS.Metadata`, and `EAOS.Runtime` are omitted because they have no types on this path.

## Tenant provisioning

```mermaid
flowchart TD
  A["POST /onboarding/tenants"] --> B["Insert string tenant in control.Tenant"]
  B --> C["POST quote"]
  C --> D["POST pay\nstore proof file\nstate UnderVerification"]
  D --> E{"VerifyPayment"}
  E -->|"header permission + actor"| F["checkout.Paid = true"]
  E -->|"header missing"| X["403 payment-forbidden"]
  F --> G["POST provision"]
  G --> H{"Mode"}
  H -->|"AutomaticDatabase"| I["CREATE DATABASE\nEAOS_app_tenant_instance"]
  H -->|"PreCreatedDatabase"| J["database-awaiting-creation"]
  I --> K["schema platform"]
  K --> L["schema identity"]
  L --> M["schema p_plugin\nRecord plus catalogue or inventory tables"]
  M --> N["Instance status ready\ndomain row"]
  N --> O{"Catalog missing later"}
  O -->|"yes"| P["RecoveryRequired\nno recreate"]
```

The verify step trusts headers. That is ISS-001, not a recommended design.

## Application runtime

```mermaid
flowchart TD
  R["HTTP request"] --> H{"Host header"}
  H -->|"product apex"| Root["product-root\nno tenant"]
  H -->|"domain row ready"| Inst["Instance resolution\nstring tenant and instance\nstored database name"]
  H -->|"unknown"| Deny["not an instance"]
  Inst --> API{"Route family"}
  API -->|"/identity/login"| SQL["identity schema\nPasswordHasher\nopaque session"]
  API -->|"/runtime or /commerce"| JSON["access-control.json\nAuthorizationEvaluator"]
  JSON --> Meta["RuntimeMetadataResolver\npermission and entitlement"]
  Meta --> Data{"Entity"}
  Data -->|"catalogue or inventory"| Tables["plugin tables"]
  Data -->|"other"| Rec["generic Record"]
  Tables --> Page["RuntimeListEngine\nin-memory page"]
  Rec --> Page
  SQL -.->|"token not accepted here"| JSON
```

## Metadata execution

```mermaid
flowchart LR
  subgraph authoring [Studio authoring]
    Form["Entity authoring UI"]
    Contract["MetadataSchemaValidator\nEntityPayload"]
    File["plugin JSON file"]
  end

  subgraph runtime [Application runtime]
    Seed["RuntimePluginMetadata"]
    Table["control.PluginMetadata"]
    Bind["RuntimeMetadataCatalogue.Bind"]
    Resolve["RuntimeMetadataResolver"]
    Screen["MenuEngine\nListViewEngine\nFormViewEngine"]
  end

  Form --> Contract --> File
  Seed --> Table --> Bind --> Resolve --> Screen
  File -.->|"not read by the screen"| Screen
```

Catalogue model save is a third writer: it mutates runtime JSON and rebinds. It is not shown as the authoring file path.

## Plugin lifecycle

```mermaid
flowchart TD
  Seed["CatalogueSeed\ncontrol.Plugin"] --> Reg["PlatformCatalogue\nModuleManifest list"]
  Reg --> Life["ModuleLifecycle\nin memory on the singleton"]
  Reg --> Sql["InstancePlugin / PluginIds\ncontrol plane"]
  Life --> Act["activate / deactivate"]
  Act --> Sql
  Sql --> Mig["OnboardingService SQL\np_plugin schema"]
  Life -->|"process restart"| Empty["empty lifecycle"]
  Sql -->|"survives restart"| Sql
  Empty --> Launch["launch reads memory"]
  Sql --> Records["record APIs read PluginIds"]
```

`FirstPartyPluginRegistry` is used by Studio validation and is not in this loop.

## Authentication

```mermaid
flowchart TD
  subgraph smp [SMP boundary]
    SL["POST /identity/smp/login"] --> SU["smp_identity.AspNetUsers"]
    SU --> SS["smp_identity.AuthenticationSession"]
    SS --> MG["Management routes\nRequireSmpAdministrator"]
  end

  subgraph inst [Instance boundary]
    IL["POST /identity/login"] --> IU["identity.AspNetUsers\nfiltered by tenant and instance"]
    IU --> IS["identity.AuthenticationSession"]
    IU -->|"ChangePasswordAtFirstLogin"| CH["restricted token"]
  end

  subgraph runtime [Runtime principal]
    OB["OIDC bearer if authority set"] --> DEM["DemandInstance"]
    DISC["discovery session hash"] --> DEM
    DEM --> AC["access-control.json"]
  end

  IS -.->|"not accepted"| DEM
  Pay["Payment routes"] --> HDR["X-EAOS-Platform-Permission\nX-EAOS-Platform-Actor"]
```

## Subscription enforcement

```mermaid
flowchart TD
  Q["Quote"] --> Lines["plan + included + ala-carte + dependency"]
  Lines --> Pay["Payment UnderVerification"]
  Pay --> Ver["Paid flag"]
  Ver --> Prov["Provision plugins\nmandatory always included"]
  Prov --> Inst["instance.NumericLevel"]
  Inst --> On["DemandInstance\nlive level, permissions, plugin ids"]
  On --> Menu["Runtime menu and entity filter"]
  Inst --> Snap["Signed snapshot\nExpiresAt = now + window"]
  Snap --> Off["Client guard and AuthorizationEvaluator\nonly when expired or grace fields are set"]
  On -->|"does not set snapshot expiry fields"| Live["online decision ignores snapshot clock"]
  PlanClock["BillingPeriod stored"] -.->|"no date check"| On
```

## Offline synchronization

```mermaid
flowchart TD
  Manifest["Module manifest\noperatesOffline false"] --> No["No offline catalogue engine"]
  Web["Browser InstanceDatabaseSet"] --> Mem["in-memory Map"]
  Sqlite["LocalInstanceDatabase"] --> File["instanceId.sqlite\nsync tables"]
  File -.->|"not constructed from Program.cs"| Host["EAOS.Host"]
  UI["RuntimeScreen enqueue"] --> Replay["POST commands/replay"]
  Replay --> Host
  Tauri["Tauri and Android stores"] --> Throw["set throws\nassurance unavailable"]
  Snap["Entitlement snapshot"] --> Guard["guardStoredEntitlement\nbefore client writes"]
```

## List presentation

```mermaid
flowchart TD
  API["GET records\nserver page"] --> Engine["ListViewEngine"]
  Engine --> Q{"matchMedia\nmax-width 800px"}
  Q -->|"no"| Table["DataTable from @eaos/ui"]
  Q -->|"yes"| Cards["CardList\ndata-list-implementation=eaos-list-cards"]
```

Studio admin layout uses a separate 900px breakpoint and is not this flowchart.
