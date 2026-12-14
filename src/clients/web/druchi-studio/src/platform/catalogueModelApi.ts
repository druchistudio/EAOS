import { ApiClientError, isRequestCancelled } from "@eaos/api-client";
import {
  type AuthoringEntity,
  type CataloguePlugin,
  type DefineEntityInput,
  type PluginDependency,
  type SupportedApplication
} from "./platformAuthoringApi";

const accessKey = "eaos.smp.identity.access";

interface CataloguePluginRecord {
  revision?: number;
  savedAtUtc?: string;
  status?: string;
  pluginId: string;
  pluginCode?: string;
  name: string;
  description?: string;
  publisher?: string;
  publisherId?: string;
  version?: string;
  contractCompatibility?: string;
  schemaCompatibility?: string;
  supportedApplications?: SupportedApplication[];
  applications?: string[];
  dependencies?: PluginDependency[];
  declaredCapabilities?: string[];
  requiredCapabilities?: string[];
  databaseRequirements?: string[];
  ownershipNote?: string | null;
}

export function toCataloguePlugin(item: CataloguePluginRecord): CataloguePlugin {
  const supported = Array.isArray(item.supportedApplications)
    ? item.supportedApplications
    : (item.applications ?? []).map(applicationId => ({ applicationId, versionRange: item.version ?? "" }));
  return {
    revision: item.revision ?? 0,
    savedAtUtc: item.savedAtUtc ?? "",
    status: item.status ?? "database",
    pluginId: item.pluginId,
    pluginCode: item.pluginCode ?? item.pluginId,
    name: item.name,
    description: item.description ?? "",
    publisherId: item.publisherId ?? item.publisher ?? "",
    version: item.version ?? "",
    contractCompatibility: item.contractCompatibility ?? "",
    schemaCompatibility: item.schemaCompatibility ?? "",
    supportedApplications: supported,
    dependencies: item.dependencies ?? [],
    declaredCapabilities: item.declaredCapabilities ?? [],
    requiredCapabilities: item.requiredCapabilities ?? [],
    databaseRequirements: item.databaseRequirements ?? [],
    ownershipNote: item.ownershipNote ?? null
  };
}

export function createCatalogueModelApi(baseUrl: string) {
  return {
    listPlugins: async (signal?: AbortSignal) => {
      const body = await send<{ items?: CataloguePluginRecord[] }>(baseUrl, "/api/v1/platform/catalogue/plugins", "GET", undefined, signal);
      if (!Array.isArray(body.items))
        throw new ApiClientError({ message: "EAOS.Host returned a plugin catalogue response that could not be read.", status: 200, code: "INVALID_PLUGIN_CATALOGUE", title: "Invalid catalogue" });
      return { body: { items: body.items.map(toCataloguePlugin) } };
    },
    listModels: async (pluginId: string, signal?: AbortSignal) => {
      const body = await send<{ items?: AuthoringEntity[] }>(baseUrl, modelCollectionPath(pluginId), "GET", undefined, signal);
      if (!Array.isArray(body.items))
        throw new ApiClientError({ message: "EAOS.Host returned a model catalogue response that could not be read.", status: 200, code: "INVALID_MODEL_CATALOGUE", title: "Invalid catalogue" });
      return { body: { items: body.items } };
    },
    openModel: (pluginId: string, entityId: string, signal?: AbortSignal) =>
      send<AuthoringEntity>(baseUrl, `${modelCollectionPath(pluginId)}/${encodeURIComponent(entityId)}`, "GET", undefined, signal),
    saveModel: (pluginId: string, input: DefineEntityInput, signal?: AbortSignal) =>
      send<{ items?: AuthoringEntity[] }>(baseUrl, modelCollectionPath(pluginId), "PUT", { ...input, pluginId }, signal),
    deleteModel: (pluginId: string, entityId: string, signal?: AbortSignal) =>
      send<undefined>(baseUrl, `${modelCollectionPath(pluginId)}/${encodeURIComponent(entityId)}`, "DELETE", undefined, signal)
  };
}

function modelCollectionPath(pluginId: string) {
  return `/api/v1/platform/catalogue/plugins/${encodeURIComponent(pluginId)}/models`;
}

function readAccessToken() {
  try {
    return sessionStorage.getItem(accessKey) ?? "";
  } catch {
    return "";
  }
}

async function send<T>(baseUrl: string, path: string, method: string, body: unknown, signal?: AbortSignal): Promise<T> {
  const headers: Record<string, string> = { Accept: "application/json" };
  if (body !== undefined)
    headers["Content-Type"] = "application/json";
  const token = readAccessToken();
  if (token)
    headers.Authorization = `Bearer ${token}`;
  let response: Response;
  try {
    response = await fetch(new URL(path, `${baseUrl.replace(/\/$/, "")}/`), {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
      signal
    });
  } catch (error) {
    if (isRequestCancelled(error))
      throw error;
    throw new ApiClientError({
      message: "EAOS.Host cannot be reached.",
      status: 0,
      code: "NETWORK_FAILURE",
      title: "Network failure",
      network: true
    });
  }

  if (response.status === 204)
    return undefined as T;
  const payload = await response.json().catch(() => null);
  if (response.ok)
    return payload as T;
  const problem = payload && typeof payload === "object" ? payload as { code?: string; title?: string; detail?: string; errors?: Array<{ field: string; code: string; message: string }> } : {};
  throw new ApiClientError({
    message: problem.detail || problem.title || "The request could not be completed.",
    status: response.status,
    code: problem.code || "REQUEST_FAILED",
    title: problem.title || "Request failed",
    detail: problem.detail,
    errors: problem.errors ?? []
  });
}
