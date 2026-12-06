import React, { useCallback, useEffect, useState } from "react";
import { ApiClientError } from "@eaos/api-client";
import type { DevelopmentCatalogue } from "./contracts";
import { loadDevelopmentContext } from "./load-development-context";

export interface ApplicationContextValue {
  readonly status: "loading" | "ready" | "error";
  readonly catalogue: DevelopmentCatalogue | null;
  readonly message: string | null;
  readonly reload: () => void;
}

const ApplicationContext = React.createContext<ApplicationContextValue | null>(null);

export function ApplicationContextProvider({
  hostUrl,
  fetchImpl,
  children
}: {
  hostUrl: string;
  fetchImpl?: typeof fetch;
  children: React.ReactNode;
}) {
  const [reloadToken, setReloadToken] = useState(0);
  const [value, setValue] = useState<Omit<ApplicationContextValue, "reload">>({
    status: "loading",
    catalogue: null,
    message: null
  });
  const reload = useCallback(() => setReloadToken((token) => token + 1), []);

  useEffect(() => {
    let cancelled = false;
    setValue({ status: "loading", catalogue: null, message: null });
    loadDevelopmentContext({ hostUrl, fetchImpl })
      .then((catalogue) => {
        if (!cancelled) setValue({ status: "ready", catalogue, message: null });
      })
      .catch((error: unknown) => {
        if (!cancelled) setValue({ status: "error", catalogue: null, message: messageFrom(error) });
      });
    return () => {
      cancelled = true;
    };
  }, [hostUrl, fetchImpl, reloadToken]);

  const provided = React.useMemo<ApplicationContextValue>(() => ({ ...value, reload }), [value, reload]);
  return <ApplicationContext.Provider value={provided}>{children}</ApplicationContext.Provider>;
}

export function useApplicationContext(): ApplicationContextValue {
  const value = React.useContext(ApplicationContext);
  if (value === null) throw new Error("Application context is missing.");
  return value;
}

function messageFrom(error: unknown): string {
  if (error instanceof ApiClientError) return error.detail || error.message;
  if (error instanceof Error) return error.message;
  return "The development application context could not be loaded.";
}
