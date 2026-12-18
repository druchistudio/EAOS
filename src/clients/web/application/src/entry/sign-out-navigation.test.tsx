import { afterEach, describe, expect, it, vi } from "vitest";
import { clearIdentitySession, saveIdentitySession } from "./discoveryApi";
import { signOutApplication } from "../shell/application-identity";
import { readActiveUser, signOutLocal } from "../engines/authorization";

afterEach(() => {
  clearIdentitySession();
  signOutLocal();
  sessionStorage.clear();
});

describe("sign out navigation", () => {
  it("clears the host session and navigates to the application home path", async () => {
    saveIdentitySession("access-token", "refresh-token");
    const navigate = vi.fn();
    const fetchImpl = vi.fn(async () => new Response(JSON.stringify({}), {
      status: 200,
      headers: { "Content-Type": "application/json" }
    }));

    await signOutApplication("http://localhost:5000", fetchImpl as typeof fetch, navigate);

    expect(sessionStorage.getItem(`eaos.identity.access:${window.location.host}`)).toBeNull();
    expect(sessionStorage.getItem(`eaos.identity.refresh:${window.location.host}`)).toBeNull();
    expect(readActiveUser()).toBeNull();
    expect(navigate).toHaveBeenCalledWith("/");
    expect(fetchImpl).toHaveBeenCalled();
  });

  it("still navigates home when the logout API fails", async () => {
    saveIdentitySession("access-token", "refresh-token");
    const navigate = vi.fn();
    const fetchImpl = vi.fn(async () => new Response(JSON.stringify({
      code: "request-failed",
      detail: "logout failed"
    }), { status: 500, headers: { "Content-Type": "application/json" } }));

    await signOutApplication("http://localhost:5000", fetchImpl as typeof fetch, navigate);

    expect(sessionStorage.getItem(`eaos.identity.access:${window.location.host}`)).toBeNull();
    expect(navigate).toHaveBeenCalledWith("/");
    expect(sessionStorage.getItem("eaos.session.sign-out-notice")).toMatch(/logout failed|Sign out/);
  });
});
