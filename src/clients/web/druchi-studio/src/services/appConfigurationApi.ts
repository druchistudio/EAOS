import { ApiClient, type ApiResponse } from "@eaos/api-client";

export const scopeTypes = ["Application", "Module", "Feature", "Plugin"] as const;
export const valueTypes = ["String", "Boolean", "Integer", "Decimal", "DateTime", "Json", "SecretReference"] as const;
export const configurationStatuses = ["Active", "Deprecated"] as const;

export type ScopeType = (typeof scopeTypes)[number];
export type ValueType = (typeof valueTypes)[number];
export type ConfigurationStatus = (typeof configurationStatuses)[number];

export interface OwnerScopeCapability {
  ownerType: string;
  enabled: boolean;
  unavailableReason?: string | null;
}

export interface AppConfigurationRecord {
  id: string;
  ownerType: string;
  scopeType: ScopeType;
  scopeId?: string | null;
  key: string;
  valueType: ValueType;
  value?: unknown;
  secretReferenceConfigured: boolean;
  schemaVersion: number;
  status: ConfigurationStatus;
  eTag: string;
  label: string;
  description?: string | null;
  category?: string | null;
  updatedAtUtc: string;
}

export interface AppConfigurationPage {
  items: AppConfigurationRecord[];
  ownerScopes: OwnerScopeCapability[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface AppConfigurationQuery {
  search?: string;
  scopeType?: ScopeType | "";
  status?: ConfigurationStatus | "All" | "";
  page?: number;
  pageSize?: number;
  signal?: AbortSignal;
}

export interface AppConfigurationWrite {
  scopeType: ScopeType;
  scopeId?: string;
  key: string;
  valueType: ValueType;
  value?: unknown;
  schemaVersion: number;
  label: string;
  description?: string;
  category?: string;
}

export interface AppConfigurationApi {
  getConfigurations(query?: AppConfigurationQuery): Promise<ApiResponse<AppConfigurationPage>>;
  getConfiguration(id: string, signal?: AbortSignal): Promise<ApiResponse<AppConfigurationRecord>>;
  createConfiguration(payload: AppConfigurationWrite, signal?: AbortSignal): Promise<ApiResponse<AppConfigurationRecord>>;
  updateConfiguration(id: string, payload: AppConfigurationWrite, etag: string, signal?: AbortSignal): Promise<ApiResponse<AppConfigurationRecord>>;
  deprecateConfiguration(id: string, etag: string, signal?: AbortSignal): Promise<ApiResponse<AppConfigurationRecord>>;
}

const collectionPath = "/api/v1/app-configurations";

export function createAppConfigurationApi(client: ApiClient): AppConfigurationApi {
  return {
    getConfigurations(query = {}) {
      return client.send<AppConfigurationPage>({
        method: "GET",
        path: collectionPath,
        signal: query.signal,
        query: {
          search: query.search?.trim() || undefined,
          scopeType: query.scopeType || undefined,
          status: query.status || undefined,
          page: query.page,
          pageSize: query.pageSize
        }
      }).then(withRecordEtagPage);
    },
    getConfiguration(id, signal) {
      return client.send<AppConfigurationRecord>({
        method: "GET",
        path: `${collectionPath}/${id}`,
        signal
      }).then(withRecordEtag);
    },
    createConfiguration(payload, signal) {
      return client.send<AppConfigurationRecord>({
        method: "POST",
        path: collectionPath,
        body: toRequestBody(payload),
        signal
      }).then(withRecordEtag);
    },
    updateConfiguration(id, payload, etag, signal) {
      return client.send<AppConfigurationRecord>({
        method: "PUT",
        path: `${collectionPath}/${id}`,
        body: toRequestBody(payload),
        ifMatch: etag,
        signal
      }).then(withRecordEtag);
    },
    deprecateConfiguration(id, etag, signal) {
      return client.send<AppConfigurationRecord>({
        method: "POST",
        path: `${collectionPath}/${id}/deprecate`,
        ifMatch: etag,
        signal
      }).then(withRecordEtag);
    }
  };
}

export function createStudioAppConfigurationApi(baseUrl: string, fetchImpl?: typeof fetch): AppConfigurationApi {
  return createAppConfigurationApi(new ApiClient({ baseUrl, fetch: fetchImpl }));
}

function toRequestBody(payload: AppConfigurationWrite): Record<string, unknown> {
  const body: Record<string, unknown> = {
    scopeType: payload.scopeType,
    key: payload.key,
    valueType: payload.valueType,
    schemaVersion: payload.schemaVersion,
    label: payload.label
  };
  if (payload.scopeType !== "Application" && payload.scopeId)
    body.scopeId = payload.scopeId;
  if (payload.valueType !== "SecretReference")
    body.value = payload.value;
  if (payload.description)
    body.description = payload.description;
  if (payload.category)
    body.category = payload.category;
  return body;
}

function withRecordEtag(response: ApiResponse<AppConfigurationRecord>): ApiResponse<AppConfigurationRecord> {
  const etag = response.etag || response.body?.eTag;
  return {
    ...response,
    etag,
    body: response.body ? { ...response.body, eTag: etag || response.body.eTag } : response.body
  };
}

function withRecordEtagPage(response: ApiResponse<AppConfigurationPage>): ApiResponse<AppConfigurationPage> {
  return response;
}

export function displayConfigurationValue(record: Pick<AppConfigurationRecord, "value" | "valueType" | "secretReferenceConfigured">): string {
  if (record.secretReferenceConfigured || record.valueType === "SecretReference")
    return "Secret reference configured";
  if (record.value === undefined || record.value === null)
    return "";
  if (typeof record.value === "string")
    return record.value;
  if (typeof record.value === "boolean")
    return record.value ? "true" : "false";
  return JSON.stringify(record.value);
}

export function publicConfigurationError(detail?: string): string | undefined {
  if (!detail)
    return undefined;
  if (/secretref:|password|connection string|stack trace|sql exception/i.test(detail))
    return undefined;
  return detail;
}
