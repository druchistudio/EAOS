import type { RuntimeAction, RuntimeEntity, RuntimeField, RuntimeList, RuntimeRecord } from "../../../application/src/engines/types.ts";

const secretKey = /connectionstring|password|secret|credential|signingkey|configurationreference|nameprefix|connectionprofile/i;

export function omitSecrets(value: unknown): unknown {
  if (Array.isArray(value)) return value.map(omitSecrets);
  if (!value || typeof value !== "object") return value;
  const result: Record<string, unknown> = {};
  for (const [key, item] of Object.entries(value as Record<string, unknown>)) {
    if (secretKey.test(key)) continue;
    result[key] = omitSecrets(item);
  }
  return result;
}

function field(id: string, label: string, component: RuntimeField["component"] = "text", searchable = component === "text" || component === "select", modes: Partial<Pick<RuntimeField, "required" | "readOnly" | "createMode" | "editMode" | "viewMode" | "options" | "minimum" | "maximum" | "scale" | "defaultValue">> = {}): RuntimeField {
  return {
    id,
    label,
    component,
    required: modes.required ?? false,
    readOnly: modes.readOnly ?? true,
    options: modes.options ?? [],
    minimum: modes.minimum,
    maximum: modes.maximum,
    scale: modes.scale,
    defaultValue: modes.defaultValue,
    searchable,
    sortable: true,
    filterable: true,
    responsive: "always",
    createMode: modes.createMode ?? "hidden",
    editMode: modes.editMode ?? "readonly",
    viewMode: modes.viewMode ?? "readonly"
  };
}

function rowAction(id: string, label: string, confirm = false, visibleWhen?: string): RuntimeAction {
  return { id, label, commandId: id, placement: "row", modes: ["view"], confirm, visibleWhen: visibleWhen ?? null };
}

function list(columns: string[], primaryField: string, patch: Partial<RuntimeList> = {}): RuntimeList {
  return {
    columns,
    primaryField,
    defaultDirection: "asc",
    search: true,
    filter: true,
    pageSize: 25,
    rowActions: [],
    bulkActions: [],
    allowCreate: false,
    allowView: false,
    allowEdit: false,
    allowClone: false,
    allowDelete: false,
    schemaVersion: 1,
    ...patch
  };
}

function entity(id: string, name: string, description: string, fields: RuntimeField[], presentation: RuntimeList, actions: RuntimeAction[] = []): RuntimeEntity {
  return {
    id,
    pluginId: "platform-management",
    name,
    description,
    routeKeys: [],
    completeness: "operational",
    persistence: "service",
    offline: false,
    routeDefaults: {},
    fields,
    list: { ...presentation, availableColumns: presentation.availableColumns ?? fields.map((item) => item.id) },
    sections: [{ id: "record", label: name, fieldIds: fields.map((item) => item.id), actionIds: [] }],
    details: [],
    actions
  };
}

function record(id: string, values: Record<string, string | null>): RuntimeRecord {
  return { id, version: 1, values, details: {} };
}

function text(value: unknown): string {
  if (value == null) return "";
  if (Array.isArray(value)) return value.map((item) => text(item)).filter(Boolean).join(", ");
  if (typeof value === "boolean") return value ? "true" : "false";
  return String(value);
}

function money(value: unknown): string {
  if (value == null || value === "") return "";
  const amount = Number(value);
  return Number.isFinite(amount) ? amount.toFixed(2) : "";
}

const editable = { readOnly: false, required: true, createMode: "editable", editMode: "editable", viewMode: "readonly" } as const;
const identity = { readOnly: false, required: true, createMode: "editable", editMode: "readonly", viewMode: "readonly" } as const;
const createOnly = { readOnly: false, required: true, createMode: "editable", editMode: "hidden", viewMode: "readonly" } as const;

export const managementLists = {
  applications: entity(
    "smp.applications",
    "Registered applications",
    "Registered applications from the platform catalogue. Authoring drafts stay on the workbench below.",
    [field("name", "Application"), field("code", "Application code"), field("version", "Version"), field("status", "Status"), field("summary", "Summary")],
    list(["name", "code", "version", "status"], "name", { mobileSecondary: ["code", "version"], mobileStatus: ["status"], groupable: ["status"], defaultSort: "name", allowView: true, rowActions: ["view"] })
  ),
  plugins: entity(
    "smp.plugins",
    "Registered plugins",
    "Registered plugins from the platform catalogue. Plugin authoring below is unchanged.",
    [field("name", "Plugin name"), field("id", "Plugin ID"), field("version", "Version"), field("publisher", "Publisher"), field("category", "Category"), field("status", "Status"), field("price", "Pricing"), field("dependencies", "Dependencies"), field("description", "Description"), field("migration", "Migration")],
    list(["name", "id", "version", "publisher", "category", "status", "price", "dependencies"], "name", { mobileSecondary: ["id", "version"], mobileStatus: ["status"], mobileValue: "price", groupable: ["status", "category", "publisher"], defaultSort: "name", allowView: true, rowActions: ["view"] })
  ),
  payments: entity(
    "smp.payments",
    "Payment verification",
    "Offline payments awaiting review. Verification stays on the payment record.",
    [field("paymentId", "Payment reference"), field("tenantName", "Tenant"), field("applicationCode", "Application"), field("invoiceNumber", "Invoice reference"), field("amount", "Amount", "decimal", false), field("currencyCode", "Currency"), field("state", "Payment status"), field("submittedAtUtc", "Payment date"), field("statusLabel", "Verification status"), field("methodName", "Method"), field("instanceId", "Instance"), field("planName", "Plan")],
    list(["paymentId", "tenantName", "applicationCode", "invoiceNumber", "amount", "currencyCode", "state", "submittedAtUtc", "statusLabel"], "paymentId", { search: false, defaultSort: "submittedAtUtc", defaultDirection: "desc", mobileSecondary: ["tenantName", "invoiceNumber"], mobileStatus: ["statusLabel"], mobileValue: "amount", groupable: ["state", "applicationCode", "currencyCode"], allowView: true, rowActions: ["view"] })
  ),
  plans: entity(
    "smp.plans",
    "Subscription plans",
    "Plan revisions do not rewrite existing subscriptions or invoices.",
    [
      field("displayName", "Plan name", "text", true, editable),
      field("applicationCode", "Application", "text", true, identity),
      field("id", "Plan code", "text", true, identity),
      field("priceAmount", "Price", "decimal", false, { ...editable, scale: 2 }),
      field("currencyCode", "Currency"),
      field("billingPeriod", "Billing period"),
      field("status", "Status", "select", true, { ...editable, defaultValue: "active", options: [{ value: "active", label: "active" }, { value: "inactive", label: "inactive" }] }),
      field("revision", "Revision", "number", false),
      field("description", "Description", "multiline", true, editable),
      field("benefits", "Benefits", "text", true, { readOnly: false, createMode: "editable", editMode: "editable", viewMode: "readonly", defaultValue: "Included capabilities" }),
      field("internalLevel", "Internal level", "number", false, { ...createOnly, minimum: 1, maximum: 9, scale: 0 })
    ],
    list(["displayName", "applicationCode", "id", "priceAmount", "billingPeriod", "status", "revision"], "displayName", { mobileSecondary: ["id", "billingPeriod"], mobileStatus: ["status"], mobileValue: "priceAmount", groupable: ["applicationCode", "billingPeriod", "status"], defaultSort: "displayName", allowCreate: true, allowView: true, allowEdit: true, rowActions: ["view", "edit"] })
  ),
  entitlements: entity(
    "smp.entitlements",
    "Feature entitlements",
    "The minimum subscription level is the configuration threshold. Customer-facing plan names stay on the plan.",
    [field("name", "Feature"), field("applicationCode", "Application"), field("pluginId", "Plugin"), field("planName", "Plan"), field("minimumLevel", "Minimum subscription level", "number", false), field("status", "Status"), field("revision", "Revision", "number", false), field("customerUpgrade", "Customer upgrade")],
    list(["name", "applicationCode", "pluginId", "planName", "minimumLevel", "status", "revision"], "name", { mobileSecondary: ["planName", "pluginId"], mobileStatus: ["status"], groupable: ["applicationCode", "pluginId", "status"], defaultSort: "name", allowView: true, rowActions: ["view"] })
  ),
  tenants: entity(
    "smp.tenants",
    "Tenants",
    "Tenant activation and suspension keep tenant records and databases.",
    [field("name", "Tenant name"), field("id", "Tenant ID"), field("status", "Status"), field("applicationCount", "Application count", "number", false), field("instanceCount", "Instance count", "number", false), field("registeredAtUtc", "Created"), field("email", "Email"), field("subscriptionStatus", "Subscription"), field("paymentStatus", "Payment"), field("provisioningStatus", "Provisioning")],
    list(["name", "id", "status", "applicationCount", "instanceCount", "registeredAtUtc"], "name", { mobileSecondary: ["id", "registeredAtUtc"], mobileStatus: ["status"], groupable: ["status"], defaultSort: "name", allowView: true, rowActions: ["view"] }),
    [rowAction("suspend", "Suspend", true, "status=active"), rowAction("activate", "Activate", true, "status=suspended")]
  ),
  instances: entity(
    "smp.instances",
    "Application instances",
    "Instance details and plugin state. Connection strings are not part of this list.",
    [field("id", "Instance"), field("tenantName", "Tenant"), field("applicationCode", "Application"), field("hostname", "Subdomain"), field("planName", "Subscription plan"), field("provisioningState", "Provisioning status"), field("status", "Instance status"), field("tenantId", "Tenant ID"), field("databaseName", "Database"), field("pluginCount", "Plugins", "number", false), field("planRevision", "Plan revision", "number", false), field("provisioningMode", "Provisioning mode"), field("databaseAvailability", "Database availability")],
    list(["id", "tenantName", "applicationCode", "hostname", "planName", "provisioningState", "status"], "id", { mobileSecondary: ["tenantName", "hostname"], mobileStatus: ["status"], groupable: ["applicationCode", "provisioningState", "status"], defaultSort: "id", allowView: true, rowActions: ["view"] })
  ),
  databases: entity(
    "smp.databases",
    "Databases",
    "Registered application databases. Credentials, connection strings, and signing keys are not shown. A missing completed database stays RecoveryRequired and is not recreated.",
    [field("databaseName", "Database name"), field("tenantName", "Tenant"), field("applicationCode", "Application"), field("instanceId", "Application instance"), field("provisioningMode", "Database mode"), field("databaseAvailability", "Verification status"), field("provisioningState", "Provisioning state"), field("error", "Error summary")],
    list(["databaseName", "tenantName", "applicationCode", "instanceId", "provisioningMode", "databaseAvailability", "provisioningState"], "databaseName", { mobileSecondary: ["tenantName", "instanceId"], mobileStatus: ["provisioningState"], groupable: ["applicationCode", "provisioningState", "databaseAvailability"], defaultSort: "databaseName", allowView: true, rowActions: ["view"] })
  ),
  provisioning: entity(
    "smp.provisioning",
    "Provisioning monitor",
    "Retry is offered only for a failed or waiting attempt. The server still decides whether the retry is eligible.",
    [field("tenantName", "Tenant"), field("applicationCode", "Application"), field("id", "Application instance"), field("databaseName", "Database"), field("provisioningState", "Provisioning state"), field("updatedAtUtc", "Updated"), field("error", "Error summary"), field("status", "Instance status"), field("hostname", "Subdomain")],
    list(["tenantName", "applicationCode", "id", "databaseName", "provisioningState", "updatedAtUtc", "error"], "id", { defaultSort: "updatedAtUtc", defaultDirection: "desc", mobileSecondary: ["tenantName", "applicationCode"], mobileStatus: ["provisioningState"], groupable: ["provisioningState", "applicationCode"], allowView: true, rowActions: ["view"] }),
    [rowAction("retry", "Retry", true, "provisioningState=Failed|provisioningState=Pending")]
  ),
  migrations: entity(
    "smp.migrations",
    "Migration history",
    "Migration history is an audit record. Opening this list does not run, reset, or rerun a migration.",
    [field("pluginId", "Plugin"), field("migrationId", "Version"), field("instanceId", "Application instance"), field("status", "Migration status"), field("startedAtUtc", "Started"), field("finishedAtUtc", "Completed"), field("error", "Error summary"), field("applicationCode", "Application"), field("tenantId", "Tenant")],
    list(["pluginId", "migrationId", "instanceId", "status", "startedAtUtc", "finishedAtUtc", "error"], "pluginId", { defaultSort: "startedAtUtc", defaultDirection: "desc", mobileSecondary: ["migrationId", "instanceId"], mobileStatus: ["status"], groupable: ["status", "pluginId"] })
  )
};

export type ManagementListId = keyof typeof managementLists;

export function applicationRecords(items: readonly Record<string, unknown>[]): RuntimeRecord[] {
  return items.map((item) => record(text(item.code || item.id), {
    name: text(item.name),
    code: text(item.code),
    version: text(item.version),
    status: text(item.status),
    summary: text(item.summary)
  }));
}

export function pluginRecords(items: readonly Record<string, unknown>[]): RuntimeRecord[] {
  return items.map((item) => record(text(item.id), {
    name: text(item.name),
    id: text(item.id),
    version: text(item.version),
    publisher: text(item.publisher),
    category: text(item.category),
    status: text(item.status),
    price: item.price == null || item.price === "" ? "Included" : `${money(item.price)} ${text(item.currencyCode)}`.trim(),
    dependencies: text(item.dependencies),
    description: text(item.description),
    migration: text(item.migration)
  }));
}

export function paymentRecords(items: readonly Record<string, unknown>[]): RuntimeRecord[] {
  return items.map((item) => record(text(item.paymentId), {
    paymentId: text(item.paymentId),
    tenantName: text(item.tenantName),
    applicationCode: text(item.applicationCode),
    invoiceNumber: text(item.invoiceNumber),
    amount: money(item.amount),
    currencyCode: text(item.currencyCode),
    state: text(item.state),
    submittedAtUtc: text(item.submittedAtUtc).slice(0, 10),
    statusLabel: text(item.statusLabel),
    methodName: text(item.methodName),
    instanceId: item.instanceId == null || item.instanceId === "" ? "Not provisioned" : text(item.instanceId),
    planName: text(item.planName)
  }));
}

export function planRecords(items: readonly Record<string, unknown>[]): RuntimeRecord[] {
  return items.map((item) => record(text(item.id), {
    displayName: text(item.displayName),
    applicationCode: text(item.applicationCode),
    id: text(item.id),
    priceAmount: money(item.priceAmount),
    currencyCode: text(item.currencyCode),
    billingPeriod: text(item.billingPeriod),
    status: text(item.status),
    revision: text(item.revision),
    description: text(item.description),
    benefits: text(item.benefits),
    internalLevel: text(item.internalLevel)
  }));
}

export function entitlementRecords(items: readonly Record<string, unknown>[]): RuntimeRecord[] {
  return items.flatMap((plan) => {
    const features = Array.isArray(plan.features) ? plan.features : [];
    return features.map((feature) => {
      const row = feature as Record<string, unknown>;
      return record(`${text(plan.id)}:${text(row.id)}`, {
        name: text(row.name),
        applicationCode: text(plan.applicationCode),
        pluginId: text(row.pluginId),
        planName: text(plan.displayName),
        minimumLevel: text(row.internalMinimumLevel),
        status: row.enabled === false ? "disabled" : "enabled",
        revision: text(plan.revision),
        customerUpgrade: text(row.customerUpgrade)
      });
    });
  });
}

export function tenantRecords(items: readonly Record<string, unknown>[]): RuntimeRecord[] {
  return items.map((item) => record(text(item.id), {
    name: text(item.name),
    id: text(item.id),
    status: text(item.status),
    applicationCount: text(item.applicationCount),
    instanceCount: text(item.instanceCount),
    registeredAtUtc: text(item.registeredAtUtc),
    email: text(item.email),
    subscriptionStatus: text(item.subscriptionStatus),
    paymentStatus: text(item.paymentStatus),
    provisioningStatus: text(item.provisioningStatus)
  }));
}

export function instanceRecords(items: readonly Record<string, unknown>[]): RuntimeRecord[] {
  return items.map((item) => record(text(item.id), {
    id: text(item.id),
    tenantName: text(item.tenantName),
    applicationCode: text(item.applicationCode),
    hostname: text(item.hostname),
    planName: text(item.planName),
    provisioningState: text(item.provisioningState),
    status: text(item.status),
    tenantId: text(item.tenantId),
    databaseName: text(item.databaseName),
    pluginCount: text(item.pluginCount),
    planRevision: text(item.planRevision),
    provisioningMode: text(item.provisioningMode),
    databaseAvailability: text(item.databaseAvailability),
    updatedAtUtc: text(item.updatedAtUtc),
    error: text(item.provisioningError)
  }));
}

export function databaseRecords(items: readonly Record<string, unknown>[]): RuntimeRecord[] {
  return items.map((item) => record(text(item.databaseName || item.instanceId), {
    databaseName: text(item.databaseName),
    tenantName: text(item.tenantName),
    applicationCode: text(item.applicationCode),
    instanceId: text(item.instanceId),
    provisioningMode: text(item.provisioningMode),
    databaseAvailability: text(item.databaseAvailability),
    provisioningState: text(item.provisioningState),
    error: text(item.error)
  }));
}

export function migrationRecords(items: readonly Record<string, unknown>[]): RuntimeRecord[] {
  return items.map((item) => record(`${text(item.instanceId)}:${text(item.pluginId)}:${text(item.migrationId)}`, {
    pluginId: text(item.pluginId),
    migrationId: text(item.migrationId),
    instanceId: text(item.instanceId),
    status: text(item.status),
    startedAtUtc: text(item.startedAtUtc),
    finishedAtUtc: text(item.finishedAtUtc),
    error: text(item.error),
    applicationCode: text(item.applicationCode),
    tenantId: text(item.tenantId)
  }));
}

export function recordsFor(section: ManagementListId, items: readonly Record<string, unknown>[]): RuntimeRecord[] {
  switch (section) {
    case "applications": return applicationRecords(items);
    case "plugins": return pluginRecords(items);
    case "payments": return paymentRecords(items);
    case "plans": return planRecords(items);
    case "entitlements": return entitlementRecords(items);
    case "tenants": return tenantRecords(items);
    case "instances": return instanceRecords(items);
    case "databases": return databaseRecords(items);
    case "provisioning": return instanceRecords(items);
    case "migrations": return migrationRecords(items);
  }
}
