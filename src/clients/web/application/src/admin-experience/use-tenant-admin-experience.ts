import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import {
  AdminExperienceError,
  applyAdminExperience,
  createBrowserAdminExperienceCache,
  createTenantAdminExperienceClient,
  fallbackExperience,
  isUsableAdminState,
  type AdminExperienceCache,
  type AppliedAdminExperience,
  type TenantAdminExperienceClient,
  type TenantAdminExperienceState,
  type TenantSelectionInput,
  type TenantUpgradeInput,
  type TenantUpgradePreview
} from "@eaos/ui/admin-experience";
import { developmentIdentitySubject, identityHeaders } from "../engines/api";
import { readIdentityAccess } from "../entry/discoveryApi";

export interface TenantAdminExperience {
  readonly status: "idle" | "loading" | "ready" | "unavailable";
  readonly state: TenantAdminExperienceState | null;
  /** What the existing runtime should use. The platform fallback until a state is known. */
  readonly applied: AppliedAdminExperience;
  /** True when the server could not be reached and the last known good experience is shown. */
  readonly stale: boolean;
  readonly message: string | null;
  readonly busy: boolean;
  readonly save: (input: TenantSelectionInput) => Promise<boolean>;
  readonly restoreDefaults: () => Promise<boolean>;
  readonly previewUpgrade: (input: TenantUpgradeInput) => Promise<TenantUpgradePreview | null>;
  readonly applyUpgrade: (input: TenantUpgradeInput) => Promise<boolean>;
  readonly reload: () => void;
}

const idle: AppliedAdminExperience = fallbackExperience();

export interface UseTenantAdminExperienceOptions {
  readonly hostUrl: string;
  readonly tenantId: string | null;
  readonly applicationCode: string | null;
  readonly instanceId: string | null;
  readonly fetchImpl?: typeof fetch;
  /** Tests pass an in-memory cache. The browser cache is the default. */
  readonly cache?: AdminExperienceCache;
}

/**
 * Additive adapter. It loads the tenant's resolved Admin Experience from the Host, keeps a tenant-isolated offline copy, and returns
 * values the existing runtime already accepts. It renders nothing and changes no shell. An instance without a state resolves to the platform fallback.
 */
export function useTenantAdminExperience(options: UseTenantAdminExperienceOptions): TenantAdminExperience {
  const { hostUrl, tenantId, applicationCode, instanceId, fetchImpl, cache: suppliedCache } = options;
  // Tenant id scopes the offline cache. The Host resolves tenant membership from the bearer token and instance host.
  // Instance-host entry often has no development catalogue, so do not require catalogue tenant id to enable the client.
  const enabled = Boolean(hostUrl.trim() && applicationCode && instanceId);
  const cache = useMemo(() => suppliedCache ?? createBrowserAdminExperienceCache(), [suppliedCache]);
  const client: TenantAdminExperienceClient | null = useMemo(
    () => (enabled
      ? createTenantAdminExperienceClient(instanceId as string, applicationCode as string, {
          baseUrl: hostUrl,
          fetch: fetchImpl,
          headers: () => {
            const access = readIdentityAccess();
            return identityHeaders({
              mode: import.meta.env.PROD ? "production" : "development",
              developmentSubject: developmentIdentitySubject(),
              authorization: access ?? undefined
            });
          }
        })
      : null),
    [enabled, hostUrl, instanceId, applicationCode, fetchImpl]
  );
  const scope = useMemo(
    () => (enabled
      ? { tenantId: (tenantId && tenantId.trim()) || (instanceId as string), applicationCode: applicationCode as string, instanceId: instanceId as string }
      : null),
    [enabled, tenantId, applicationCode, instanceId]
  );

  const [state, setState] = useState<TenantAdminExperienceState | null>(null);
  const [status, setStatus] = useState<TenantAdminExperience["status"]>(enabled ? "loading" : "idle");
  const [stale, setStale] = useState(false);
  const [message, setMessage] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [source, setSource] = useState<"server" | "cache">("server");
  const [reloadToken, setReloadToken] = useState(0);
  const generation = useRef(0);

  useEffect(() => {
    if (!client || !scope) {
      setState(null);
      setStatus("idle");
      return;
    }
    const token = ++generation.current;
    setStatus("loading");
    void cache.load(client, scope).then((loaded) => {
      if (token !== generation.current) return;
      const usable = isUsableAdminState(loaded.state) ? loaded.state : null;
      setState(usable);
      setSource(loaded.source === "cache" ? "cache" : "server");
      setStale(loaded.stale);
      if (usable) {
        setStatus("ready");
        setMessage(loaded.stale ? "The platform could not be reached. Your last saved experience is shown." : null);
      } else {
        // No catalogue or no access. The runtime keeps the platform fallback. This is not an error screen.
        setStatus("unavailable");
        setMessage(loaded.error && loaded.error.status !== 404 ? loaded.error.problem.detail || loaded.error.problem.title : null);
      }
    });
    return () => { generation.current++; };
  }, [client, scope, cache, reloadToken]);

  const applied = useMemo(() => (state ? applyAdminExperience(state, source) : idle), [state, source]);

  const mutate = useCallback(async (action: (current: TenantAdminExperienceClient) => Promise<{ value: TenantAdminExperienceState }>): Promise<boolean> => {
    if (!client || !scope) return false;
    setBusy(true);
    try {
      const result = await action(client);
      if (!isUsableAdminState(result.value)) throw new Error("The platform returned an unusable response.");
      await cache.remember(scope, result.value);
      setState(result.value);
      setSource("server");
      setStale(false);
      setStatus("ready");
      setMessage(null);
      return true;
    } catch (reason) {
      if (reason instanceof AdminExperienceError && reason.isConflict) {
        setMessage("Someone else changed this. The latest settings were loaded. Review them and try again.");
        setReloadToken((value) => value + 1);
      } else if (reason instanceof AdminExperienceError) {
        setMessage(reason.problem.errors.length > 0 ? `${reason.problem.title}: ${reason.problem.errors.map((error) => error.message).join(" ")}` : reason.problem.detail || reason.problem.title);
      } else setMessage("The change was not saved.");
      return false;
    } finally {
      setBusy(false);
    }
  }, [client, scope, cache]);

  return {
    status,
    state,
    applied,
    stale,
    message,
    busy,
    save: (input) => mutate((current) => current.save(input, state?.eTag ?? null)),
    restoreDefaults: () => mutate((current) => current.restoreDefaults(state?.eTag ?? null)),
    previewUpgrade: async (input) => {
      if (!client) return null;
      try {
        return await client.previewUpgrade(input);
      } catch (reason) {
        setMessage(reason instanceof AdminExperienceError ? reason.problem.detail || reason.problem.title : "The upgrade could not be previewed.");
        return null;
      }
    },
    applyUpgrade: (input) => mutate((current) => current.applyUpgrade(input, state?.eTag ?? null)),
    reload: () => setReloadToken((value) => value + 1)
  };
}
