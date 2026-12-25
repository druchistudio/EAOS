import type {
  UserSettingCategoryDto,
  UserSettingCollectionDto,
  UserSettingDto,
  UserSettingUpdateRequest
} from "./contracts";

export interface UserSettingsClientOptions {
  readonly hostUrl: string;
  readonly instanceId: string;
  readonly applicationCode: string;
  readonly endpoint?: "runtime" | "management";
  readonly headers?: () => Record<string, string>;
  readonly fetchImpl?: typeof fetch;
}

function settingsPath(options: Pick<UserSettingsClientOptions, "instanceId" | "applicationCode" | "endpoint">, suffix = ""): string {
  if (options.endpoint === "management") return `/api/v1/platform/management/user-settings${suffix}`;
  const query = `applicationCode=${encodeURIComponent(options.applicationCode)}`;
  return `/api/v1/platform/runtime/instances/${encodeURIComponent(options.instanceId)}/user-settings${suffix}?${query}`;
}

async function request<T>(hostUrl: string, path: string, headers: Record<string, string>, fetchImpl: typeof fetch, init?: RequestInit): Promise<T> {
  const response = await fetchImpl(`${hostUrl.replace(/\/$/, "")}${path}`, {
    ...init,
    headers: { Accept: "application/json", "Content-Type": "application/json", ...headers, ...init?.headers }
  });
  if (response.status === 204) return undefined as T;
  const body: unknown = await response.json().catch(() => ({}));
  if (!response.ok) {
    const record = typeof body === "object" && body !== null ? body as { code?: string; detail?: string; title?: string } : {};
    throw new Error(record.detail ?? record.title ?? record.code ?? "The user setting request failed.");
  }
  return body as T;
}

export function createUserSettingsClient(options: UserSettingsClientOptions) {
  const fetchImpl = options.fetchImpl ?? fetch;
  const headers = () => options.headers?.() ?? {};

  return {
    async getAll(): Promise<UserSettingCollectionDto> {
      return request(options.hostUrl, settingsPath(options), headers(), fetchImpl);
    },
    async getCategory(category: string): Promise<UserSettingCategoryDto> {
      return request(
        options.hostUrl,
        settingsPath(options, `/${encodeURIComponent(category)}`),
        headers(),
        fetchImpl
      );
    },
    async getSetting(category: string, key: string): Promise<UserSettingDto | null> {
      const path = settingsPath(
        options.instanceId,
        options.applicationCode,
        `/${encodeURIComponent(category)}/${encodeURIComponent(key)}`
      );
      const response = await fetchImpl(`${options.hostUrl.replace(/\/$/, "")}${path}`, {
        headers: { Accept: "application/json", ...headers() }
      });
      if (response.status === 404) return null;
      const body: unknown = await response.json().catch(() => ({}));
      if (!response.ok) {
        const record = typeof body === "object" && body !== null ? body as { detail?: string; title?: string } : {};
        throw new Error(record.detail ?? record.title ?? "The user setting request failed.");
      }
      return body as UserSettingDto;
    },
    async setSetting(category: string, key: string, update: UserSettingUpdateRequest): Promise<UserSettingDto> {
      return request(
        options.hostUrl,
        settingsPath(options, `/${encodeURIComponent(category)}/${encodeURIComponent(key)}`),
        headers(),
        fetchImpl,
        {
          method: "PUT",
          body: JSON.stringify({
            settingValue: update.settingValue,
            schemaVersion: update.schemaVersion ?? 1,
            expectedRowVersion: update.expectedRowVersion
          })
        }
      );
    },
    async deleteSetting(category: string, key: string): Promise<void> {
      await request(
        options.hostUrl,
        settingsPath(options, `/${encodeURIComponent(category)}/${encodeURIComponent(key)}`),
        headers(),
        fetchImpl,
        { method: "DELETE" }
      );
    },
    async deleteCategory(category: string): Promise<void> {
      await request(
        options.hostUrl,
        settingsPath(options, `/${encodeURIComponent(category)}`),
        headers(),
        fetchImpl,
        { method: "DELETE" }
      );
    }
  };
}

export type UserSettingsClient = ReturnType<typeof createUserSettingsClient>;
