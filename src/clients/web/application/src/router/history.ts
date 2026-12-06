import { normalizePath } from "./routes";

export interface HistoryAdapter {
  getPath(): string;
  push(path: string): void;
  subscribe(listener: () => void): () => void;
}

export function createMemoryHistory(initialPath = "/"): HistoryAdapter {
  let path = normalizePath(initialPath);
  const listeners = new Set<() => void>();
  return {
    getPath: () => path,
    push(next) {
      const normalized = normalizePath(next);
      if (normalized === path) return;
      path = normalized;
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
      const normalized = normalizePath(next);
      if (normalized === normalizePath(window.location.pathname)) return;
      window.history.pushState({}, "", normalized);
      listeners.forEach((listener) => listener());
    },
    subscribe(listener) {
      listeners.add(listener);
      return () => listeners.delete(listener);
    }
  };
}
