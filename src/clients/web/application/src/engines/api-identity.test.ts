import { afterEach, describe, expect, it, vi } from "vitest";
import { loadRecords, RuntimeApiError } from "./api";
import { clearIdentitySession, saveIdentitySession } from "../entry/discoveryApi";
import { dismissSessionExpired, isSessionExpiryOpen, subscribeSessionExpiry } from "../entry/sessionExpiry";

afterEach(() => {
  clearIdentitySession();
  dismissSessionExpired();
  sessionStorage.clear();
  vi.unstubAllGlobals();
});

describe("runtime request identity", () => {
  it("sends the host-scoped access token and ignores another host key", async () => {
    sessionStorage.setItem("eaos.identity.access:other.example", "other-token");
    saveIdentitySession("current-token", "refresh-token");
    const fetchImpl = vi.fn(async (_input: RequestInfo | URL, init?: RequestInit) => {
      const authorization = new Headers(init?.headers).get("Authorization");
      expect(authorization).toBe("Bearer current-token");
      expect(authorization).not.toBe("Bearer other-token");
      return new Response(JSON.stringify({ items: [], total: 0, page: 1, pageSize: 25 }), {
        status: 200,
        headers: { "Content-Type": "application/json" }
      });
    });
    await loadRecords("http://localhost:5000", fetchImpl as typeof fetch, "instance-1", "commerce", "products", {});
    expect(fetchImpl).toHaveBeenCalled();
  });

  it("falls back to the development identity header when no host token exists", async () => {
    sessionStorage.setItem("eaos.identity.access:other.example", "stale-other-host");
    const fetchImpl = vi.fn(async (_input: RequestInfo | URL, init?: RequestInit) => {
      const headers = new Headers(init?.headers);
      expect(headers.get("Authorization")).toBeNull();
      expect(headers.get("X-EAOS-Development-User")).toBeTruthy();
      return new Response(JSON.stringify({ items: [], total: 0, page: 1, pageSize: 25 }), {
        status: 200,
        headers: { "Content-Type": "application/json" }
      });
    });
    await loadRecords("http://localhost:5000", fetchImpl as typeof fetch, "instance-1", "commerce", "products", {});
    expect(fetchImpl).toHaveBeenCalled();
  });

  it("notifies session expiry once for concurrent auth failures", async () => {
    const opens: boolean[] = [];
    const unsubscribe = subscribeSessionExpiry((open) => {
      if (open) opens.push(true);
    });
    const fetchImpl = vi.fn(async () => new Response(JSON.stringify({
      code: "invalid-session",
      detail: "Sign in is required."
    }), { status: 401, headers: { "Content-Type": "application/json" } }));

    const first = loadRecords("http://localhost:5000", fetchImpl as typeof fetch, "instance-1", "commerce", "products", {});
    const second = loadRecords("http://localhost:5000", fetchImpl as typeof fetch, "instance-1", "commerce", "products", {});
    await expect(first).rejects.toBeInstanceOf(RuntimeApiError);
    await expect(second).rejects.toBeInstanceOf(RuntimeApiError);
    expect(isSessionExpiryOpen()).toBe(true);
    expect(opens.length).toBe(1);
    unsubscribe();
  });
});
