import { normalizePath } from "./routes";

export interface HistoryAdapter {
  getPath(): string;
  push(path: string): void;
  subscribe(listener: () => void): () => void;
}

function splitLocation(input: string): { pathname: string; search: string; hash: string } {
  const hashIndex = input.indexOf("#");
  const withoutHash = hashIndex >= 0 ? input.slice(0, hashIndex) : input;
  const hash = hashIndex >= 0 ? input.slice(hashIndex) : "";
  const queryIndex = withoutHash.indexOf("?");
  const pathPart = queryIndex >= 0 ? withoutHash.slice(0, queryIndex) : withoutHash;
  const search = queryIndex >= 0 ? withoutHash.slice(queryIndex) : "";
  return { pathname: normalizePath(pathPart), search, hash };
}

export function createMemoryHistory(initialPath = "/"): HistoryAdapter {
  let path = normalizePath(initialPath);
  let search = "";
  let hash = "";
  const initial = splitLocation(initialPath);
  path = initial.pathname;
  search = initial.search;
  hash = initial.hash;
  const listeners = new Set<() => void>();
  return {
    getPath: () => path,
    push(next) {
      const parsed = splitLocation(next);
      if (parsed.pathname === path && parsed.search === search && parsed.hash === hash) return;
      path = parsed.pathname;
      search = parsed.search;
      hash = parsed.hash;
      listeners.forEach((listener) => listener());
    },
    subscribe(listener) {
      listeners.add(listener);
      return () => listeners.delete(listener);
    }
  };
}

export function createBrowserHistory(): HistoryAdapter {
  const listeners = new Set<() => void>();
  window.addEventListener("popstate", () => listeners.forEach((listener) => listener()));
  return {
    getPath: () => normalizePath(window.location.pathname),
    push(next) {
      const parsed = splitLocation(next);
      const target = `${parsed.pathname}${parsed.search}${parsed.hash}`;
      const current = `${normalizePath(window.location.pathname)}${window.location.search}${window.location.hash}`;
      if (target === current) return;
      window.history.pushState({}, "", target);
      listeners.forEach((listener) => listener());
    },
    subscribe(listener) {
      listeners.add(listener);
      return () => listeners.delete(listener);
    }
  };
}
