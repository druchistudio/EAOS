import { ApiClient, ApiClientError, type ApiResponse } from "@eaos/api-client";

export interface AuthoringField {
  declarationId: string;
  fieldId: string;
  displayLabel: string;
  dataType: string;
  required: boolean;
  nullable: boolean;
  financial: boolean;
  defaultDeclaration?: string | null;
  calculated?: boolean;
  readOnly?: boolean;
  precision?: number | null;
  scale?: number | null;
  roundingPolicy?: string | null;
}

export interface AuthoringEntity {
  definitionId: string;
  entityId: string;
  name?: string | null;
  description?: string | null;
  pluginId: string;
  namespace: string;
  schemaVersion: string;
  definitionVersion: string;
  fields: AuthoringField[];
}

export interface AuthoringPlugin {
  pluginId: string;
  requirement: string;
  versionRange: string;
}

export interface SupportedApplication {
  applicationId: string;
  versionRange: string;
}

export interface PluginDependency {
  pluginId: string;
  versionRange: string;
}

export interface CataloguePlugin {
  revision: number;
  savedAtUtc: string;
  status: string;
  pluginId: string;
  pluginCode: string;
  name: string;
  description: string;
  publisherId: string;
  version: string;
  contractCompatibility: string;
  schemaCompatibility: string;
  supportedApplications: SupportedApplication[];
  dependencies: PluginDependency[];
  declaredCapabilities: string[];
  requiredCapabilities: string[];
  databaseRequirements: string[];
  ownershipNote?: string | null;
}

export interface UpsertPluginInput {
  pluginId: string;
  pluginCode: string;
  name: string;
  description: string;
  publisherId: string;
  version: string;
  contractCompatibility: string;
  schemaCompatibility: string;
  supportedApplications: SupportedApplication[];
  dependencies: PluginDependency[];
  declaredCapabilities: string[];
  requiredCapabilities: string[];
  databaseRequirements: string[];
}

export interface CompositionInput {
  items: AuthoringPlugin[];
}

export interface AuthoringDraft {
  lifecycle: string;
  revision: number;
  applicationId: string;
  applicationCode: string;
  name: string;
  description: string;
  version: string;
  status: string;
  metadataNamespace: string;
  plugins: AuthoringPlugin[];
  entities: AuthoringEntity[];
}

export interface AuthoringPreview {
  label: string;
  metadataExecution: boolean;
  notice: string;
  definition: AuthoringDraft;
}

export interface CreateApplicationInput {
  applicationId: string;
  applicationCode: string;
  name: string;
  description: string;
  version: string;
  metadataNamespace: string;
}

export interface DefineEntityInput {
  definitionId: string;
  entityId: string;
  name: string;
  description: string;
  pluginId: string;
  schemaVersion: string;
  definitionVersion: string;
  namespace?: string;
  owningPluginId?: string;
  browserSuppliedPluginId?: string;
  fields: Array<{
    declarationId: string;
    fieldId: string;
    displayLabel: string;
    dataType: string;
    required: boolean;
    nullable: boolean;
    financial: boolean;
    defaultDeclaration?: string;
    calculated?: boolean;
    readOnly?: boolean;
    precision?: number;
    scale?: number;
    roundingPolicy?: string;
  }>;
}

export interface PlatformAuthoringApi {
  list(signal?: AbortSignal): Promise<ApiResponse<{ items: AuthoringDraft[] }>>;
  create(input: CreateApplicationInput, signal?: AbortSignal): Promise<ApiResponse<AuthoringDraft>>;
  update(applicationId: string, input: CreateApplicationInput, signal?: AbortSignal): Promise<ApiResponse<AuthoringDraft>>;
  deleteApplication(applicationId: string, signal?: AbortSignal): Promise<ApiResponse<unknown>>;
  open(applicationId: string, signal?: AbortSignal): Promise<ApiResponse<AuthoringDraft>>;
  composition(applicationId: string, signal?: AbortSignal): Promise<ApiResponse<CompositionInput>>;
  saveComposition(applicationId: string, input: CompositionInput, signal?: AbortSignal): Promise<ApiResponse<AuthoringDraft>>;
  listPlugins(signal?: AbortSignal): Promise<ApiResponse<{ items: CataloguePlugin[] }>>;
  listAvailablePlugins(applicationId: string, signal?: AbortSignal): Promise<ApiResponse<{ items: CataloguePlugin[] }>>;
  createPlugin(input: UpsertPluginInput, signal?: AbortSignal): Promise<ApiResponse<CataloguePlugin>>;
  openPlugin(pluginId: string, signal?: AbortSignal): Promise<ApiResponse<CataloguePlugin>>;
  updatePlugin(pluginId: string, input: UpsertPluginInput, signal?: AbortSignal): Promise<ApiResponse<CataloguePlugin>>;
  deletePlugin(pluginId: string, signal?: AbortSignal): Promise<ApiResponse<unknown>>;
  listPluginEntities(pluginId: string, signal?: AbortSignal): Promise<ApiResponse<{ items: AuthoringEntity[] }>>;
  savePluginEntity(pluginId: string, input: DefineEntityInput, signal?: AbortSignal): Promise<ApiResponse<{ items: AuthoringEntity[] }>>;
  deletePluginEntity(pluginId: string, entityId: string, signal?: AbortSignal): Promise<ApiResponse<unknown>>;
  defineEntity(applicationId: string, input: DefineEntityInput, signal?: AbortSignal): Promise<ApiResponse<AuthoringDraft>>;
  preview(applicationId: string, signal?: AbortSignal): Promise<ApiResponse<AuthoringPreview>>;
}

export function createPlatformAuthoringApi(baseUrl: string, fetchImpl?: typeof fetch): PlatformAuthoringApi {
  const client = new ApiClient({ baseUrl, fetch: fetchImpl });
  return {
    list: (signal) => client.send({ method: "GET", path: "/api/v1/platform/authoring/applications", signal }),
    create: (input, signal) => client.send({ method: "POST", path: "/api/v1/platform/authoring/applications", body: input, signal }),
    update: (applicationId, input, signal) => client.send({ method: "PUT", path: applicationPath(applicationId), body: input, signal }),
    deleteApplication: (applicationId, signal) => client.send({ method: "DELETE", path: applicationPath(applicationId), signal }),
    open: (applicationId, signal) => client.send({ method: "GET", path: applicationPath(applicationId), signal }),
    composition: (applicationId, signal) => client.send({ method: "GET", path: `${applicationPath(applicationId)}/composition`, signal }),
    saveComposition: (applicationId, input, signal) => client.send({ method: "PUT", path: `${applicationPath(applicationId)}/composition`, body: input, signal }),
    listPlugins: (signal) => client.send({ method: "GET", path: "/api/v1/platform/authoring/plugins", signal }),
    listAvailablePlugins: (applicationId, signal) => client.send({ method: "GET", path: `${applicationPath(applicationId)}/available-plugins`, signal }),
    createPlugin: (input, signal) => client.send({ method: "POST", path: "/api/v1/platform/authoring/plugins", body: input, signal }),
    openPlugin: (pluginId, signal) => client.send({ method: "GET", path: pluginPath(pluginId), signal }),
    updatePlugin: (pluginId, input, signal) => client.send({ method: "PUT", path: pluginPath(pluginId), body: input, signal }),
    deletePlugin: (pluginId, signal) => client.send({ method: "DELETE", path: pluginPath(pluginId), signal }),
    listPluginEntities: (pluginId, signal) => client.send({ method: "GET", path: entityCollectionPath(pluginId), signal }),
    savePluginEntity: (pluginId, input, signal) => client.send({ method: "PUT", path: entityCollectionPath(pluginId), body: omitEmpty({ ...input, pluginId }), signal }),
    deletePluginEntity: (pluginId, entityId, signal) => client.send({ method: "DELETE", path: `${entityCollectionPath(pluginId)}/${encodeURIComponent(entityId)}`, signal }),
    defineEntity: (applicationId, input, signal) => client.send({ method: "POST", path: `${applicationPath(applicationId)}/entities`, body: omitEmpty(input), signal }),
    preview: (applicationId, signal) => client.send({ method: "GET", path: `${applicationPath(applicationId)}/preview`, signal })
  };
}

export function authoringErrorLines(error: unknown): Array<{ code: string; path: string; message: string }> {
  const classified = classifyAuthoringFailure(error);
  if (classified.code === "REQUEST_FAILED" && error instanceof ApiClientError && error.errors.length > 0)
    return error.errors.map(item => ({ code: item.code, path: item.field, message: item.message }));
  return [{ code: classified.code, path: "request", message: classified.message }];
}

export function classifyAuthoringFailure(error: unknown): { kind: "unavailable" | "failed"; code: string; message: string } {
  if (!(error instanceof ApiClientError))
    return { kind: "failed", code: "REQUEST_FAILED", message: "The authoring request could not be completed." };
  if (error.network)
    return { kind: "unavailable", code: "NETWORK_FAILURE", message: "EAOS.Host cannot be reached." };
  if (error.status === 404)
    return classifyNotFound(error);
  if (error.status === 401 || error.status === 403)
    return failure(error, "AUTHORIZATION_ERROR", "EAOS.Host refused the authoring request.");
  if (error.status === 409)
    return failure(error, "CONFLICT", "The authoring request conflicts with the current record.");
  if (error.status >= 500)
    return failure(error, "SERVER_ERROR", "EAOS.Host could not complete the authoring request.");
  if (error.errors.length > 0)
    return { kind: "failed", code: "REQUEST_FAILED", message: error.errors[0]?.message || error.message };
  if (error.status === 400)
    return failure(error, "REQUEST_FAILED", "EAOS.Host rejected the authoring request.");
  return failure(error, "REQUEST_FAILED", "The authoring request could not be completed.");
}

function classifyNotFound(error: ApiClientError): { kind: "failed"; code: string; message: string } {
  const classified = failure(error, "NOT_FOUND", "EAOS.Host has no matching authoring resource.");
  if (classified.code !== "NOT_FOUND" || classified.message !== "EAOS.Host has no matching authoring resource.")
    return classified;
  return {
    kind: "failed",
    code: "NOT_FOUND",
    message: "EAOS.Host returned HTTP 404 and did not include an authoring problem document."
  };
}

function failure(error: ApiClientError, fallbackCode: string, fallbackMessage: string): { kind: "failed"; code: string; message: string } {
  const genericCode = error.code === "CONFIGURATION_NOT_FOUND" || error.code === "CONFIGURATION_KEY_CONFLICT" || error.code === "REQUEST_FAILED" || error.code === "UNEXPECTED_FAILURE";
  const genericMessage = error.message === "Configuration not found" || error.message === "Configuration conflict" || error.message === "Unexpected failure" || error.message === "The request could not be completed.";
  return {
    kind: "failed",
    code: error.code && !genericCode ? error.code : fallbackCode,
    message: error.detail?.trim() || (error.message && !genericMessage ? error.message : fallbackMessage)
  };
}

function applicationPath(applicationId: string) {
  return `/api/v1/platform/authoring/applications/${encodeURIComponent(applicationId)}`;
}

function pluginPath(pluginId: string) {
  return `/api/v1/platform/authoring/plugins/${encodeURIComponent(pluginId)}`;
}

function entityCollectionPath(pluginId: string) {
  return `${pluginPath(pluginId)}/entities`;
}

function omitEmpty(input: DefineEntityInput): DefineEntityInput {
  const copy: DefineEntityInput = { ...input, fields: input.fields };
  if (!copy.namespace?.trim())
    delete copy.namespace;
  if (!copy.owningPluginId?.trim())
    delete copy.owningPluginId;
  if (!copy.browserSuppliedPluginId?.trim())
    delete copy.browserSuppliedPluginId;
  return copy;
}
