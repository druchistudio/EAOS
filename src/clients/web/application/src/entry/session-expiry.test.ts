import { afterEach, describe, expect, it } from "vitest";
import {
  captureReturnPath,
  clearReturnPath,
  dismissSessionExpired,
  isSafeReturnPath,
  isSessionAuthFailure,
  isSessionExpiryOpen,
  notifySessionExpired,
  subscribeSessionExpiry,
  takeReturnPath
} from "./sessionExpiry";

afterEach(() => {
  dismissSessionExpired();
  clearReturnPath();
});

describe("session expiry single-flight", () => {
  it("opens once for concurrent notifications", () => {
    const seen: boolean[] = [];
    const unsubscribe = subscribeSessionExpiry((open) => seen.push(open));
    notifySessionExpired();
    notifySessionExpired();
    notifySessionExpired();
    expect(isSessionExpiryOpen()).toBe(true);
    expect(seen.filter((value) => value).length).toBe(1);
    dismissSessionExpired();
    expect(isSessionExpiryOpen()).toBe(false);
    unsubscribe();
  });

  it("treats only auth session codes as expiry", () => {
    expect(isSessionAuthFailure(401, "invalid-session")).toBe(true);
    expect(isSessionAuthFailure(401, "Unauthenticated")).toBe(true);
    expect(isSessionAuthFailure(401, "session-expired")).toBe(true);
    expect(isSessionAuthFailure(403, "forbidden")).toBe(false);
    expect(isSessionAuthFailure(401, "invalid-credentials")).toBe(false);
    expect(isSessionAuthFailure(500, "invalid-session")).toBe(false);
  });
});

describe("return path safety", () => {
  it("accepts internal routes and rejects open redirects", () => {
    expect(isSafeReturnPath("/app/products/edit/123?tab=inventory")).toBe(true);
    expect(isSafeReturnPath("/applications/commerce/instances/dev/app/products")).toBe(true);
    expect(isSafeReturnPath("https://evil.example/phish")).toBe(false);
    expect(isSafeReturnPath("//evil.example/phish")).toBe(false);
    expect(isSafeReturnPath("\\/evil")).toBe(false);
    expect(isSafeReturnPath("javascript:alert(1)")).toBe(false);
  });

  it("stores and consumes a safe return path once", () => {
    captureReturnPath("/app/products/edit/123?tab=inventory#details");
    expect(takeReturnPath()).toBe("/app/products/edit/123?tab=inventory#details");
    expect(takeReturnPath()).toBeNull();
  });

  it("drops unsafe stored return paths", () => {
    sessionStorage.setItem("eaos.session.return-path", "https://evil.example");
    expect(takeReturnPath()).toBeNull();
  });
});
