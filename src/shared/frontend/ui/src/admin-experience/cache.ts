import { AdminExperienceError, type Conditional, type TenantAdminExperienceClient, type TenantAdminExperienceState } from "./api";

/**
 * Browser cache for the governed Admin Experience.
 *
 * - Documents live in IndexedDB. Each published version is immutable, so its key is the version id and it is never rewritten.
 * - The browser HTTP cache keeps the immutable `/documents/{versionId}` responses. The server sends `Cache-Control: immutable`.
 * - localStorage keeps small metadata only (the last ETag and time). It never keeps a document.
 * - Every key starts with the tenant, then the application, so one tenant can never read another tenant's entry.
 */

export const ADMIN_CACHE_SCHEMA = "v1";
export const ADMIN_CACHE_DATABASE = "eaos-admin-experience";
export const ADMIN_CACHE_MAX_DOCUMENTS_PER_APPLICATION = 24;

export interface AdminCacheScope {
  readonly tenantId: string;
  readonly applicationCode: string;
  readonly instanceId: string;
}

export interface CachedEntry<T = unknown> {
  readonly value: T;
  readonly storedAtUtc: string;
}

/** Async key-value store. IndexedDB backs it in the browser. */
export interface AdminDocumentStore {
  get(key: string): Promise<CachedEntry | null>;
  put(key: string, entry: CachedEntry): Promise<void>;
  delete(key: string): Promise<void>;
  keys(prefix: string): Promise<string[]>;
}

/** The part of localStorage that the cache uses. */
export interface AdminMetadataStorage {
  getItem(key: string): string | null;
  setItem(key: string, value: string): void;
  removeItem(key: string): void;
}

const part = (value: string) => encodeURIComponent(value);
const prefixOf = (scope: AdminCacheScope) => `ax:${ADMIN_CACHE_SCHEMA}:${part(scope.tenantId)}:${part(scope.applicationCode)}:`;

export const adminCacheKeys = {
  prefix: prefixOf,
  state: (scope: AdminCacheScope) => `${prefixOf(scope)}state:${part(scope.instanceId)}`,
  document: (scope: AdminCacheScope, versionId: string) => `${prefixOf(scope)}doc:${versionId}`,
  metadata: (scope: AdminCacheScope) => `${prefixOf(scope)}meta:${part(scope.instanceId)}`
};

export function createMemoryDocumentStore(): AdminDocumentStore & { readonly size: number } {
  const entries = new Map<string, CachedEntry>();
  return {
    get size() {
      return entries.size;
    },
    async get(key) {
      const entry = entries.get(key);
      return entry ? structuredClone(entry) : null;
    },
    async put(key, entry) {
      entries.set(key, structuredClone(entry));
    },
    async delete(key) {
      entries.delete(key);
    },
    async keys(prefix) {
      return [...entries.keys()].filter((key) => key.startsWith(prefix));
    }
  };
}

/** IndexedDB store. Returns null when IndexedDB is not available, for example in private windows of some browsers. */
export function createIndexedDbDocumentStore(factory: IDBFactory | undefined = typeof indexedDB === "undefined" ? undefined : indexedDB, name = ADMIN_CACHE_DATABASE): AdminDocumentStore | null {
  if (!factory) return null;
  const objectStore = "entries";
  let opened: Promise<IDBDatabase> | null = null;
  const open = () =>
    (opened ??= new Promise<IDBDatabase>((resolve, reject) => {
      const request = factory.open(name, 1);
      request.onupgradeneeded = () => request.result.createObjectStore(objectStore);
      request.onsuccess = () => resolve(request.result);
      request.onerror = () => reject(request.error ?? new Error("IndexedDB could not be opened."));
    }));
  const run = async <T>(mode: IDBTransactionMode, action: (store: IDBObjectStore) => IDBRequest<T>): Promise<T> => {
    const database = await open();
    return new Promise<T>((resolve, reject) => {
      const request = action(database.transaction(objectStore, mode).objectStore(objectStore));
      request.onsuccess = () => resolve(request.result);
      request.onerror = () => reject(request.error ?? new Error("IndexedDB request failed."));
    });
  };
  return {
    get: async (key) => ((await run("readonly", (store) => store.get(key))) as CachedEntry | undefined) ?? null,
    put: async (key, entry) => void (await run("readwrite", (store) => store.put(entry, key))),
    delete: async (key) => void (await run("readwrite", (store) => store.delete(key))),
    keys: async (prefix) => ((await run("readonly", (store) => store.getAllKeys())) as IDBValidKey[]).filter((key): key is string => typeof key === "string" && key.startsWith(prefix))
  };
}

type AssetWithDocument = { readonly versionId?: string | null; readonly document?: Record<string, unknown> | null };

function referencedDocuments(state: TenantAdminExperienceState): AssetWithDocument[] {
  return [state.effective.template, state.effective.theme, state.effective.treatment].flatMap((asset) => (asset ? [asset as AssetWithDocument] : []));
}

function stripDocuments(state: TenantAdminExperienceState): TenantAdminExperienceState {
  const strip = <T extends AssetWithDocument | null | undefined>(asset: T): T => (asset ? ({ ...asset, document: null } as T) : asset);
  return { ...state, effective: { ...state.effective, template: strip(state.effective.template), theme: strip(state.effective.theme), treatment: strip(state.effective.treatment) } };
}

export type AdminStateSource = "network" | "cache" | "none";

export interface LoadedAdminState {
  readonly state: TenantAdminExperienceState | null;
  readonly source: AdminStateSource;
  /** True when the network failed and the last known good experience is shown. */
  readonly stale: boolean;
  readonly error?: AdminExperienceError;
}

export interface AdminExperienceCache {
  /** Network first. On a network or server failure the last known good state is returned. A 401, 403, or 404 clears the cache for this scope. */
  load(client: Pick<TenantAdminExperienceClient, "getState">, scope: AdminCacheScope): Promise<LoadedAdminState>;
  /** Stores a state that the caller got from a save, restore, or upgrade. */
  remember(scope: AdminCacheScope, state: TenantAdminExperienceState): Promise<void>;
  readCached(scope: AdminCacheScope): Promise<TenantAdminExperienceState | null>;
  /** Removes everything for one application of one tenant. */
  clear(scope: AdminCacheScope): Promise<void>;
  lastEtag(scope: AdminCacheScope): string | null;
}

export function createAdminExperienceCache(options: { documents: AdminDocumentStore; metadata?: AdminMetadataStorage | null; now?: () => Date }): AdminExperienceCache {
  const { documents } = options;
  const metadata = options.metadata ?? null;
  const now = options.now ?? (() => new Date());

  async function remember(scope: AdminCacheScope, state: TenantAdminExperienceState) {
    // The state in the cache must belong to the scope that asked for it.
    if (state.tenantId !== scope.tenantId || state.applicationCode !== scope.applicationCode) return;
    const stamp = now().toISOString();
    for (const asset of referencedDocuments(state)) {
      if (!asset.versionId || !asset.document) continue;
      const key = adminCacheKeys.document(scope, asset.versionId);
      if (await documents.get(key)) continue; // A published version never changes, so an existing entry stays.
      await documents.put(key, { value: asset.document, storedAtUtc: stamp });
    }
    await documents.put(adminCacheKeys.state(scope), { value: stripDocuments(state), storedAtUtc: stamp });
    metadata?.setItem(adminCacheKeys.metadata(scope), JSON.stringify({ eTag: state.eTag, catalogueETag: state.catalogueETag ?? null, storedAtUtc: stamp }));
    await prune(scope, new Set(referencedDocuments(state).map((asset) => asset.versionId).filter((id): id is string => !!id)));
  }

  async function prune(scope: AdminCacheScope, keep: ReadonlySet<string>) {
    const prefix = `${adminCacheKeys.prefix(scope)}doc:`;
    const keys = await documents.keys(prefix);
    if (keys.length <= ADMIN_CACHE_MAX_DOCUMENTS_PER_APPLICATION) return;
    const entries = await Promise.all(keys.map(async (key) => ({ key, entry: await documents.get(key) })));
    const removable = entries.filter(({ key }) => !keep.has(key.slice(prefix.length))).sort((a, b) => (a.entry?.storedAtUtc ?? "").localeCompare(b.entry?.storedAtUtc ?? ""));
    for (const { key } of removable.slice(0, keys.length - ADMIN_CACHE_MAX_DOCUMENTS_PER_APPLICATION)) await documents.delete(key);
  }

  async function readCached(scope: AdminCacheScope): Promise<TenantAdminExperienceState | null> {
    const entry = await documents.get(adminCacheKeys.state(scope));
    const state = entry?.value as TenantAdminExperienceState | undefined;
    if (!state || state.tenantId !== scope.tenantId || state.applicationCode !== scope.applicationCode) return null;
    // A document that cannot be found means the cached experience is incomplete. The platform fallback is safer than a partial theme.
    const hydrate = async <T extends AssetWithDocument | null | undefined>(asset: T): Promise<T | "missing"> => {
      if (!asset || !asset.versionId) return asset;
      const stored = await documents.get(adminCacheKeys.document(scope, asset.versionId));
      return stored ? ({ ...asset, document: stored.value as Record<string, unknown> } as T) : "missing";
    };
    const template = await hydrate(state.effective.template);
    const theme = await hydrate(state.effective.theme);
    const treatment = await hydrate(state.effective.treatment);
    if (template === "missing" || theme === "missing" || treatment === "missing") return null;
    return { ...state, effective: { ...state.effective, template, theme, treatment } };
  }

  async function clear(scope: AdminCacheScope) {
    for (const key of await documents.keys(adminCacheKeys.prefix(scope))) await documents.delete(key);
    metadata?.removeItem(adminCacheKeys.metadata(scope));
  }

  return {
    remember,
    readCached,
    clear,
    lastEtag(scope) {
      try {
        const parsed = JSON.parse(metadata?.getItem(adminCacheKeys.metadata(scope)) ?? "null") as { eTag?: string | null } | null;
        return parsed?.eTag ?? null;
      } catch {
        return null;
      }
    },
    async load(client, scope): Promise<LoadedAdminState> {
      let result: Conditional<TenantAdminExperienceState>;
      try {
        result = await client.getState();
      } catch (error) {
        if (!(error instanceof AdminExperienceError)) throw error;
        if (error.status === 401 || error.status === 403 || error.status === 404) {
          await clear(scope); // Access ended. A cached copy must not outlive it.
          return { state: null, source: "none", stale: false, error };
        }
        const cached = await readCached(scope).catch(() => null);
        return cached ? { state: cached, source: "cache", stale: true, error } : { state: null, source: "none", stale: false, error };
      }
      const state: TenantAdminExperienceState = { ...result.value, eTag: result.value.eTag ?? result.eTag };
      await remember(scope, state).catch(() => undefined); // A cache write failure never blocks the experience.
      return { state, source: "network", stale: false };
    }
  };
}

/** Browser defaults: IndexedDB for documents and localStorage for small metadata. Falls back to memory when IndexedDB is missing. */
export function createBrowserAdminExperienceCache(): AdminExperienceCache {
  const documents = createIndexedDbDocumentStore() ?? createMemoryDocumentStore();
  const metadata = typeof localStorage === "undefined" ? null : localStorage;
  return createAdminExperienceCache({ documents, metadata });
}
