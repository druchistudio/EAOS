import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { clearSmpSession, restoreSmpSession, smpUserId } from "./SmpSignIn";

describe("verified SMP session identity", () => {
  beforeEach(() => {
    sessionStorage.clear();
    sessionStorage.setItem("eaos.smp.identity.access", "signed-access-token");
  });

  afterEach(() => {
    clearSmpSession();
    vi.unstubAllGlobals();
  });

  it("stores the user ID returned by the authenticated SMP session endpoint", async () => {
    vi.stubGlobal("fetch", vi.fn(async () => new Response(
      JSON.stringify({ userId: "smp-operator-42" }),
      { status: 200, headers: { "Content-Type": "application/json" } }
    )));

    await expect(restoreSmpSession("https://eaos.example")).resolves.toBe("authenticated");
    expect(smpUserId()).toBe("smp-operator-42");
  });

  it("does not retain an identity when the session is rejected", async () => {
    sessionStorage.setItem("eaos.smp.identity.user-id", "stale-user");
    vi.stubGlobal("fetch", vi.fn(async () => new Response(null, { status: 401 })));

    await expect(restoreSmpSession("https://eaos.example")).resolves.toBe("signed-out");
    expect(smpUserId()).toBeNull();
  });
});
