import React, {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode
} from "react";
import { createUserSettingsClient, type UserSettingsClient } from "./client";
import {
  APPEARANCE_SETTING_KEYS,
  INTERFACE_ZOOM,
  USER_SETTING_CATEGORIES,
  normalizeInterfaceZoom,
  type UserSettingDto
} from "./contracts";
import {
  appearanceFromSettings,
  clearCachedUserSettings,
  getSettingValue,
  readCachedUserSettings,
  USER_SETTINGS_EVENT,
  writeCachedUserSettings,
  type UserSettingsScope
} from "./store";

export type UserSettingMutationStatus = "clean" | "dirty" | "saving" | "saved" | "error";

export interface SetSettingOptions {
  /** Delay before the PUT is sent. UI/cache update immediately. Latest value wins. */
  readonly persistDelayMs?: number;
}

export interface UserSettingsProviderProps {
  readonly scope: UserSettingsScope;
  readonly hostUrl: string;
  readonly headers?: () => Record<string, string>;
  readonly fetchImpl?: typeof fetch;
  readonly enabled?: boolean;
  readonly endpoint?: "runtime" | "management";
  readonly children: ReactNode;
}

export interface UserSettingsContextValue {
  readonly scope: UserSettingsScope;
  readonly enabled: boolean;
  readonly settings: readonly UserSettingDto[];
  readonly loading: boolean;
  readonly error: string | null;
  readonly saving: boolean;
  readonly appearanceMode: "light" | "dark" | "system";
  readonly themeId: string;
  readonly typographyScale: number;
  readonly interfaceZoom: number;
  readonly adminLayout: string | null;
  getSetting(category: string, key: string, fallback?: unknown): unknown;
  getCategory(category: string): readonly UserSettingDto[];
  getAll(): readonly UserSettingDto[];
  /** True while a newer local edit has not been confirmed by the server. */
  isDirty(category: string, key: string): boolean;
  getMutationStatus(category: string, key: string): UserSettingMutationStatus;
  setSetting(category: string, key: string, value: unknown, options?: SetSettingOptions): Promise<void>;
  deleteSetting(category: string, key: string): Promise<void>;
  resetSetting(category: string, key: string): Promise<void>;
  refresh(): Promise<void>;
}

const UserSettingsContext = createContext<UserSettingsContextValue | null>(null);

function settingIdentity(category: string, key: string): string {
  return `${category}\u0000${key}`;
}

interface PendingMutation {
  readonly generation: number;
  readonly value: unknown;
  readonly baseline: UserSettingDto | null;
  readonly status: "dirty" | "saving" | "error";
  readonly error?: string;
}

function mergeSettings(
  current: readonly UserSettingDto[],
  incoming: readonly UserSettingDto[],
  pending: ReadonlyMap<string, PendingMutation>,
  keyEpoch: ReadonlyMap<string, number>,
  epochSnapshot: ReadonlyMap<string, number>
): UserSettingDto[] {
  const byKey = new Map<string, UserSettingDto>();
  for (const item of incoming) {
    const id = settingIdentity(item.category, item.settingKey);
    if (pending.has(id)) continue;
    // A local edit (or confirmed save) happened after this hydration started.
    if ((keyEpoch.get(id) ?? 0) !== (epochSnapshot.get(id) ?? 0)) continue;
    byKey.set(id, item);
  }
  for (const item of current) {
    const id = settingIdentity(item.category, item.settingKey);
    if (pending.has(id) || (keyEpoch.get(id) ?? 0) !== (epochSnapshot.get(id) ?? 0) || !byKey.has(id)) {
      byKey.set(id, item);
    }
  }
  return [...byKey.values()];
}

function anySaving(pending: ReadonlyMap<string, PendingMutation>): boolean {
  for (const item of pending.values()) {
    if (item.status === "saving") return true;
  }
  return false;
}

export function UserSettingsProvider({
  scope,
  hostUrl,
  headers,
  fetchImpl,
  enabled = true,
  endpoint = "runtime",
  children
}: UserSettingsProviderProps) {
  const clientRef = useRef<UserSettingsClient>(createUserSettingsClient({
    hostUrl,
    instanceId: scope.instanceId,
    applicationCode: scope.applicationCode,
    endpoint,
    headers,
    fetchImpl
  }));
  const settingsRef = useRef<readonly UserSettingDto[]>(readCachedUserSettings(scope)?.settings ?? []);
  const pendingRef = useRef<Map<string, PendingMutation>>(new Map());
  const persistTimersRef = useRef<Map<string, ReturnType<typeof setTimeout>>>(new Map());
  const persistWaitersRef = useRef<Map<string, Array<{ resolve: () => void; reject: (reason: unknown) => void; generation: number }>>>(new Map());
  const persistChainRef = useRef<Map<string, Promise<void>>>(new Map());
  const keyEpochRef = useRef<Map<string, number>>(new Map());
  const writingRef = useRef(false);
  const hydrateGenerationRef = useRef(0);
  const [settings, setSettingsState] = useState<readonly UserSettingDto[]>(() => settingsRef.current);
  const [pendingVersion, setPendingVersion] = useState(0);
  const [loading, setLoading] = useState(enabled);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const scopeKey = `${scope.userId}|${scope.applicationCode}|${scope.instanceId}`;

  const setSettings = useCallback((next: readonly UserSettingDto[] | ((current: readonly UserSettingDto[]) => readonly UserSettingDto[])) => {
    setSettingsState((current) => {
      const resolved = typeof next === "function" ? next(current) : next;
      settingsRef.current = resolved;
      writingRef.current = true;
      try {
        writeCachedUserSettings(scope, resolved);
      } finally {
        writingRef.current = false;
      }
      return resolved;
    });
  }, [scope]);

  const bumpPending = useCallback(() => {
    setPendingVersion((value) => value + 1);
    setSaving(anySaving(pendingRef.current));
  }, []);

  // Keep the client eager so the first setSetting cannot run before useEffect mounts it
  // (that previously cleared pending and let hydration reapply stale server values).
  clientRef.current = createUserSettingsClient({
    hostUrl,
    instanceId: scope.instanceId,
    applicationCode: scope.applicationCode,
    headers,
    fetchImpl
  });

  const applyHydratedSettings = useCallback((incoming: readonly UserSettingDto[], epochSnapshot: ReadonlyMap<string, number>) => {
    setSettings((current) => mergeSettings(current, incoming, pendingRef.current, keyEpochRef.current, epochSnapshot));
  }, [setSettings]);

  const refresh = useCallback(async () => {
    if (!enabled) {
      setLoading(false);
      return;
    }
    const hydrateGeneration = ++hydrateGenerationRef.current;
    const epochSnapshot = new Map(keyEpochRef.current);
    setLoading(true);
    try {
      const result = await clientRef.current!.getAll();
      if (!Array.isArray(result?.settings))
        throw new Error("User settings response was invalid.");
      if (hydrateGeneration !== hydrateGenerationRef.current) return;
      applyHydratedSettings(result.settings, epochSnapshot);
      setError(null);
    } catch (reason) {
      if (hydrateGeneration !== hydrateGenerationRef.current) return;
      if (pendingRef.current.size === 0) {
        const cached = readCachedUserSettings(scope);
        if (cached) applyHydratedSettings(cached.settings, epochSnapshot);
      }
      setError(reason instanceof Error ? reason.message : "User settings could not be loaded.");
    } finally {
      if (hydrateGeneration === hydrateGenerationRef.current) setLoading(false);
    }
  }, [enabled, scope, applyHydratedSettings]);

  useEffect(() => {
    for (const timer of persistTimersRef.current.values()) clearTimeout(timer);
    persistTimersRef.current.clear();
    persistWaitersRef.current.clear();
    pendingRef.current = new Map();
    keyEpochRef.current = new Map();
    bumpPending();
    const cached = readCachedUserSettings(scope);
    settingsRef.current = cached?.settings ?? [];
    setSettingsState(settingsRef.current);
    void refresh();
  }, [scopeKey, refresh, scope, bumpPending]);

  useEffect(() => {
    function onChange(event: Event) {
      if (writingRef.current) return;
      const detail = (event as CustomEvent<UserSettingsScope>).detail;
      if (detail && (detail.userId !== scope.userId || detail.instanceId !== scope.instanceId || detail.applicationCode !== scope.applicationCode))
        return;
      const cached = readCachedUserSettings(scope);
      if (!cached) return;
      applyHydratedSettings(cached.settings, new Map(keyEpochRef.current));
    }
    window.addEventListener(USER_SETTINGS_EVENT, onChange);
    return () => window.removeEventListener(USER_SETTINGS_EVENT, onChange);
  }, [scope, applyHydratedSettings]);

  useEffect(() => () => {
    for (const timer of persistTimersRef.current.values()) clearTimeout(timer);
    persistTimersRef.current.clear();
  }, []);

  const upsertLocal = useCallback((next: UserSettingDto) => {
    setSettings((current) => {
      const without = current.filter((item) => !(item.category === next.category && item.settingKey === next.settingKey));
      return [...without, next];
    });
  }, [setSettings]);

  const removeLocal = useCallback((category: string, key: string) => {
    setSettings((current) => current.filter((item) => !(item.category === category && item.settingKey === key)));
  }, [setSettings]);

  const isDirty = useCallback((category: string, key: string) => {
    void pendingVersion;
    return pendingRef.current.has(settingIdentity(category, key));
  }, [pendingVersion]);

  const getMutationStatus = useCallback((category: string, key: string): UserSettingMutationStatus => {
    void pendingVersion;
    const pending = pendingRef.current.get(settingIdentity(category, key));
    if (!pending) return "clean";
    if (pending.status === "saving") return "saving";
    if (pending.status === "error") return "error";
    return "dirty";
  }, [pendingVersion]);

  const settleWaiters = useCallback((id: string, generation: number, error?: unknown) => {
    const waiters = persistWaitersRef.current.get(id) ?? [];
    const remaining: typeof waiters = [];
    for (const waiter of waiters) {
      if (waiter.generation !== generation) {
        remaining.push(waiter);
        continue;
      }
      if (error) waiter.reject(error);
      else waiter.resolve();
    }
    if (remaining.length > 0) persistWaitersRef.current.set(id, remaining);
    else persistWaitersRef.current.delete(id);
  }, []);

  const persistGeneration = useCallback(async (category: string, key: string) => {
    const id = settingIdentity(category, key);

    // Always persist the tip of the pending queue so older in-flight work cannot
    // leave the server on a superseded value.
    while (true) {
      const tip = pendingRef.current.get(id);
      if (!tip || tip.status === "error") return;

      const { generation, value, baseline } = tip;

      if (!enabled) {
        pendingRef.current.delete(id);
        bumpPending();
        setError(null);
        settleWaiters(id, generation);
        return;
      }

      pendingRef.current.set(id, { generation, value, baseline, status: "saving" });
      bumpPending();
      try {
        const saved = await clientRef.current.setSetting(category, key, {
          settingValue: value,
          schemaVersion: 1,
          expectedRowVersion: baseline?.rowVersion || undefined
        });
        if (!saved?.settingKey) throw new Error("User setting response was invalid.");

        const latest = pendingRef.current.get(id);
        if (!latest || latest.generation !== generation) {
          // A newer edit arrived while this PUT was in flight. Carry the confirmed
          // row version forward so the next serialized write does not 409, then loop.
          if (latest) {
            pendingRef.current.set(id, {
              ...latest,
              baseline: {
                ...(latest.baseline ?? saved),
                id: saved.id,
                rowVersion: saved.rowVersion,
                createdAt: saved.createdAt,
                updatedAt: saved.updatedAt
              }
            });
            bumpPending();
          }
          settleWaiters(id, generation);
          continue;
        }

        pendingRef.current.delete(id);
        bumpPending();
        upsertLocal(saved);
        setError(null);
        settleWaiters(id, generation);
        return;
      } catch (reason) {
        const latest = pendingRef.current.get(id);
        if (!latest || latest.generation !== generation) {
          settleWaiters(id, generation);
          continue;
        }
        const message = reason instanceof Error ? reason.message : "The setting could not be saved.";
        // Keep the user's latest value visible; mark error instead of silently restoring baseline.
        pendingRef.current.set(id, { generation, value, baseline, status: "error", error: message });
        bumpPending();
        setError(message);
        settleWaiters(id, generation, reason instanceof Error ? reason : new Error(message));
        return;
      }
    }
  }, [bumpPending, enabled, settleWaiters, upsertLocal]);

  const enqueuePersist = useCallback((category: string, key: string) => {
    const id = settingIdentity(category, key);
    const previous = persistChainRef.current.get(id) ?? Promise.resolve();
    const next = previous.catch(() => undefined).then(() => persistGeneration(category, key));
    persistChainRef.current.set(id, next);
    return next;
  }, [persistGeneration]);

  const setSetting = useCallback(async (category: string, key: string, value: unknown, options?: SetSettingOptions) => {
    const id = settingIdentity(category, key);
    const existing = settingsRef.current.find((item) => item.category === category && item.settingKey === key) ?? null;
    const previous = pendingRef.current.get(id);
    const baseline = previous?.status === "error" ? previous.baseline : (previous?.baseline ?? existing);
    const generation = (previous?.generation ?? 0) + 1;
    keyEpochRef.current.set(id, (keyEpochRef.current.get(id) ?? 0) + 1);
    pendingRef.current.set(id, { generation, value, baseline, status: "dirty" });
    bumpPending();

    const optimistic: UserSettingDto = {
      id: existing?.id ?? baseline?.id ?? 0,
      userId: scope.userId,
      category,
      settingKey: key,
      settingValue: value,
      schemaVersion: 1,
      createdAt: existing?.createdAt ?? baseline?.createdAt ?? new Date().toISOString(),
      updatedAt: new Date().toISOString(),
      rowVersion: existing?.rowVersion ?? baseline?.rowVersion ?? ""
    };
    upsertLocal(optimistic);

    const delay = options?.persistDelayMs ?? 0;
    const previousTimer = persistTimersRef.current.get(id);
    if (previousTimer) clearTimeout(previousTimer);

    return new Promise<void>((resolve, reject) => {
      const existingWaiters = persistWaitersRef.current.get(id) ?? [];
      for (const waiter of existingWaiters) {
        if (waiter.generation < generation) waiter.resolve();
      }
      persistWaitersRef.current.set(id, [{ resolve, reject, generation }]);

      const run = () => {
        persistTimersRef.current.delete(id);
        void enqueuePersist(category, key);
      };

      if (delay <= 0) {
        run();
        return;
      }
      persistTimersRef.current.set(id, setTimeout(run, delay));
    });
  }, [bumpPending, enqueuePersist, scope.userId, upsertLocal]);

  const deleteSetting = useCallback(async (category: string, key: string) => {
    const id = settingIdentity(category, key);
    const timer = persistTimersRef.current.get(id);
    if (timer) {
      clearTimeout(timer);
      persistTimersRef.current.delete(id);
    }
    const existing = settingsRef.current.find((item) => item.category === category && item.settingKey === key) ?? null;
    const generation = (pendingRef.current.get(id)?.generation ?? 0) + 1;
    pendingRef.current.set(id, { generation, value: undefined, baseline: existing, status: "saving" });
    bumpPending();
    try {
      await clientRef.current!.deleteSetting(category, key);
      const latest = pendingRef.current.get(id);
      if (!latest || latest.generation !== generation) return;
      pendingRef.current.delete(id);
      bumpPending();
      removeLocal(category, key);
      setError(null);
    } catch (reason) {
      const latest = pendingRef.current.get(id);
      if (!latest || latest.generation !== generation) return;
      const message = reason instanceof Error ? reason.message : "The setting could not be deleted.";
      pendingRef.current.set(id, { generation, value: existing?.settingValue, baseline: existing, status: "error", error: message });
      bumpPending();
      setError(message);
      throw reason instanceof Error ? reason : new Error(message);
    }
  }, [bumpPending, removeLocal]);

  const resetSetting = useCallback(async (category: string, key: string) => {
    await deleteSetting(category, key);
  }, [deleteSetting]);

  const appearance = appearanceFromSettings(settings);

  const value = useMemo<UserSettingsContextValue>(() => ({
    scope,
    enabled,
    settings,
    loading,
    error,
    saving,
    appearanceMode: appearance.appearanceMode,
    themeId: appearance.themeId,
    typographyScale: appearance.typographyScale,
    interfaceZoom: appearance.interfaceZoom,
    adminLayout: appearance.adminLayout,
    getSetting(category, key, fallback) {
      const found = getSettingValue(settings, category, key);
      return found === undefined ? fallback : found;
    },
    getCategory(category) {
      return settings.filter((item) => item.category === category);
    },
    getAll() {
      return settings;
    },
    isDirty,
    getMutationStatus,
    setSetting,
    deleteSetting,
    resetSetting,
    refresh
  }), [
    scope,
    enabled,
    settings,
    loading,
    error,
    saving,
    appearance,
    isDirty,
    getMutationStatus,
    setSetting,
    deleteSetting,
    resetSetting,
    refresh,
    pendingVersion
  ]);

  return <UserSettingsContext.Provider value={value}>{children}</UserSettingsContext.Provider>;
}

export function useUserSettings(): UserSettingsContextValue {
  const value = useContext(UserSettingsContext);
  if (!value) throw new Error("useUserSettings requires UserSettingsProvider.");
  return value;
}

export function useUserSettingsOptional(): UserSettingsContextValue | null {
  return useContext(UserSettingsContext);
}

/** Clears cached settings for the previous identity. Call on logout or account switch. */
export function clearUserSettingsCache(scope?: UserSettingsScope): void {
  clearCachedUserSettings(scope);
}

export function defaultInterfaceZoom(): number {
  return INTERFACE_ZOOM.defaultValue;
}

export { USER_SETTING_CATEGORIES, APPEARANCE_SETTING_KEYS, normalizeInterfaceZoom };
