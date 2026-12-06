import React, { useEffect, useMemo, useState } from "react";
import type { HistoryAdapter } from "./history";
import { matchRoute, type AppRoute } from "./routes";

interface RouterValue {
  readonly path: string;
  readonly route: AppRoute;
  readonly navigate: (path: string) => void;
}

const RouterContext = React.createContext<RouterValue | null>(null);

export function Router({ history, children }: { history: HistoryAdapter; children: React.ReactNode }) {
  const [path, setPath] = useState(() => history.getPath());
  useEffect(() => history.subscribe(() => setPath(history.getPath())), [history]);
  const navigate = React.useCallback((next: string) => history.push(next), [history]);
  const route = useMemo(() => matchRoute(path), [path]);
  const value = useMemo(() => ({ path, route, navigate }), [path, route, navigate]);
  return <RouterContext.Provider value={value}>{children}</RouterContext.Provider>;
}

export function useRouter(): RouterValue {
  const value = React.useContext(RouterContext);
  if (value === null) throw new Error("Application router is missing.");
  return value;
}

export function Link({ to, children, className, current = false }: { to: string; children: React.ReactNode; className?: string; current?: boolean }) {
  const { navigate } = useRouter();
  return (
    <a
      href={to}
      className={current ? [className, "is-active"].filter(Boolean).join(" ") : className}
      aria-current={current ? "page" : undefined}
      onClick={(event) => {
        if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.altKey || event.ctrlKey || event.shiftKey) return;
        event.preventDefault();
        navigate(to);
      }}
    >
      {children}
    </a>
  );
}
