import {
  isStableIdentifier,
  isTenantApplicationCode,
  type DevelopmentApplication,
  type DevelopmentCatalogue,
  type DevelopmentInstance
} from "./contracts";

const connectionMaterial = /server\s*=|password\s*=|data source\s*=|initial catalog\s*=/i;
const forbiddenKey = /^(connectionstrings?|database|catalog|password|datasource|userid)$/i;

export function parseDevelopmentCatalogue(payload: unknown): DevelopmentCatalogue {
  assertNoConnectionMaterial(payload);
  if (!isRecord(payload)) throw new Error("The development context response was not an object.");
  if (payload.resolution !== "development-only") throw new Error("The development context response was not marked development-only.");
  if (payload.authoritativeSource !== "server-configuration") throw new Error("The development context response did not name server configuration as its source.");
  if (payload.productionAuthentication !== "not-implemented") throw new Error("The development context response did not keep production authentication unimplemented.");
  const tenant = readTenant(payload.tenant);
  const applications = readApplications(payload.applications);
  assertIsolation(applications);
  return {
    resolution: "development-only",
    authoritativeSource: "server-configuration",
    productionAuthentication: "not-implemented",
    tenant,
    applications
  };
}

function readTenant(value: unknown): DevelopmentCatalogue["tenant"] {
  if (!isRecord(value) || typeof value.id !== "string" || typeof value.displayName !== "string") {
    throw new Error("The development context response did not include a server-configured tenant.");
  }
  if (!isStableIdentifier(value.id) || !isDisplayName(value.displayName)) {
    throw new Error("The development context tenant identifier was not a stable server identifier.");
  }
  return { id: value.id, displayName: value.displayName };
}

function readApplications(value: unknown): DevelopmentApplication[] {
  if (!Array.isArray(value)) throw new Error("The development context response did not include applications.");
  return value.map(readApplication);
}

function readApplication(value: unknown): DevelopmentApplication {
  if (!isRecord(value) || typeof value.code !== "string" || typeof value.name !== "string" || !Array.isArray(value.instances)) {
    throw new Error("A development application entry was incomplete.");
  }
  if (!isTenantApplicationCode(value.code) || !isDisplayName(value.name)) {
    throw new Error("A development application entry was not a known tenant application.");
  }
  if (value.businessFunctionalityImplemented !== false) {
    throw new Error("The development context claimed business functionality that this shell does not implement.");
  }
  return {
    code: value.code,
    name: value.name,
    businessFunctionalityImplemented: false,
    instances: value.instances.map(readInstance)
  };
}

function readInstance(value: unknown): DevelopmentInstance {
  if (!isRecord(value)) throw new Error("A development instance entry was incomplete.");
  const instanceId = value.instanceId;
  const firmId = value.firmId;
  const firmName = value.firmName;
  const label = value.label;
  if (typeof instanceId !== "string" || typeof firmId !== "string" || typeof firmName !== "string" || typeof label !== "string") {
    throw new Error("A development instance entry was incomplete.");
  }
  if (!isStableIdentifier(instanceId) || !isStableIdentifier(firmId) || !isDisplayName(firmName) || !isDisplayName(label)) {
    throw new Error("A development instance identifier was not a stable server identifier.");
  }
  if (value.source !== "development-fixture" || value.databaseIsolation !== "isolated-instance-database-not-provisioned") {
    throw new Error("A development instance was not labelled as an isolated development fixture.");
  }
  return {
    instanceId,
    firmId,
    firmName,
    label,
    source: "development-fixture",
    databaseIsolation: "isolated-instance-database-not-provisioned"
  };
}

function assertIsolation(applications: readonly DevelopmentApplication[]): void {
  const instances = new Set<string>();
  const firms = new Set<string>();
  const codes = new Set<string>();
  for (const application of applications) {
    if (codes.has(application.code)) throw new Error("The development context repeated an application.");
    codes.add(application.code);
    for (const instance of application.instances) {
      if (instances.has(instance.instanceId) || firms.has(instance.firmId)) {
        throw new Error("The development context crossed an application-instance boundary.");
      }
      instances.add(instance.instanceId);
      firms.add(instance.firmId);
    }
  }
}

function assertNoConnectionMaterial(value: unknown): void {
  if (typeof value === "string") {
    if (connectionMaterial.test(value)) {
      throw new Error("The development context response contained database connection material and was rejected.");
    }
    return;
  }
  if (Array.isArray(value)) {
    value.forEach(assertNoConnectionMaterial);
    return;
  }
  if (!isRecord(value)) return;
  for (const [key, child] of Object.entries(value)) {
    if (forbiddenKey.test(key.replace(/[-_\s]/g, ""))) {
      throw new Error("The development context response contained a forbidden field and was rejected.");
    }
    assertNoConnectionMaterial(child);
  }
}

function isDisplayName(value: string): boolean {
  return value.trim().length > 0 && value.trim().length <= 80 && !connectionMaterial.test(value);
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}
