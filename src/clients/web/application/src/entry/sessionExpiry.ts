/**
 * Single-flight session-expiry UI and safe return-path handling.
 * Concurrent auth failures share one dialog; return destinations stay internal.
 */

const RETURN_PATH_KEY = "eaos.session.return-path";

export type SessionExpiryListener = (open: boolean) => void;

let expiryOpen = false;
const listeners = new Set<SessionExpiryListener>();

export function isSessionExpiryOpen(): boolean {
  return expiryOpen;
}

export function subscribeSessionExpiry(listener: SessionExpiryListener): () => void {
  listeners.add(listener);
  listener(expiryOpen);
  return () => {
    listeners.delete(listener);
  };
}

export function notifySessionExpired(): void {
  if (expiryOpen) return;
  expiryOpen = true;
  listeners.forEach((listener) => listener(true));
}

export function dismissSessionExpired(): void {
  if (!expiryOpen) return;
  expiryOpen = false;
  listeners.forEach((listener) => listener(false));
}

/** Only same-origin application paths. Rejects protocol-relative and absolute URLs. */
export function isSafeReturnPath(path: string): boolean {
  const trimmed = path.trim();
  if (!trimmed.startsWith("/")) return false;
  if (trimmed.startsWith("//")) return false;
  if (trimmed.includes("://")) return false;
  if (trimmed.includes("\\")) return false;
  if (/[\u0000-\u001f]/.test(trimmed)) return false;
  return true;
}

export function captureReturnPath(path = `${window.location.pathname}${window.location.search}${window.location.hash}`): void {
  if (!isSafeReturnPath(path)) return;
  try {
    sessionStorage.setItem(RETURN_PATH_KEY, path);
  } catch {
    /* session storage can be unavailable */
  }
}

export function takeReturnPath(): string | null {
  try {
    const path = sessionStorage.getItem(RETURN_PATH_KEY);
    if (path) sessionStorage.removeItem(RETURN_PATH_KEY);
    if (path && isSafeReturnPath(path)) return path;
    return null;
  } catch {
    return null;
  }
}

export function clearReturnPath(): void {
  try {
    sessionStorage.removeItem(RETURN_PATH_KEY);
  } catch {
    /* session storage can be unavailable */
  }
}

export function isSessionAuthFailure(status: number, code: string): boolean {
  if (status !== 401) return false;
  return code === "invalid-session"
    || code === "session-expired"
    || code === "Unauthenticated"
    || code === "SessionEnded"
    || code === "account-inactive"
    || code === "account-locked";
}
