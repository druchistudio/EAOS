import { afterEach, describe, expect, it, vi } from "vitest";
import { render, screen } from "@testing-library/react";
import App from "../App";

function json(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), { status, headers: { "content-type": "application/json" } });
}

describe("SMP plugin registry administration", () => {
  afterEach(() => {
    sessionStorage.clear();
    vi.unstubAllGlobals();
    vi.unstubAllEnvs();
    window.history.replaceState(null, "", "/");
  });

  it("requires an authenticated SMP session and loads the release registry", async () => {
    vi.stubEnv("VITE_EAOS_ENTRY", "smp");
    sessionStorage.setItem("eaos.smp.identity.access", "opaque-smp-access-token");
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      if (url.endsWith("/api/v1/platform/identity/smp/session")) {
        expect(new Headers(init?.headers).get("Authorization")).toBe("Bearer opaque-smp-access-token");
        return json({ status: "authenticated", roles: ["ADMIN"] });
      }
      if (url.endsWith("/api/v1/platform/registry/releases")) {
        expect(new Headers(init?.headers).get("Authorization")).toBe("Bearer opaque-smp-access-token");
        return json({ items: [] });
      }
      return json({ detail: "Unexpected request" }, 404);
    });
    vi.stubGlobal("fetch", fetchMock);
    window.history.replaceState(null, "", "/plugin-registry");
    render(<App />);
    expect(await screen.findByRole("heading", { name: "Plugin Package Registry" })).toBeTruthy();
    expect(await screen.findByText("No plugin releases have been registered.")).toBeTruthy();
    expect(fetchMock).toHaveBeenCalled();
  });
});
