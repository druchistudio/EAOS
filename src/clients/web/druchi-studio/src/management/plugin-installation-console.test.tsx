import { afterEach, describe, expect, it, vi } from "vitest";
import { render, screen, waitFor } from "@testing-library/react";
import App from "../App";

function json(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), { status, headers: { "content-type": "application/json" } });
}

describe("SMP plugin installation management", () => {
  afterEach(() => {
    sessionStorage.clear();
    vi.unstubAllGlobals();
    vi.unstubAllEnvs();
    window.history.replaceState(null, "", "/");
  });

  it("loads ready application instances and published releases with the SMP bearer session", async () => {
    vi.stubEnv("VITE_EAOS_ENTRY", "smp");
    sessionStorage.setItem("eaos.smp.identity.access", "opaque-smp-access-token");
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      expect(new Headers(init?.headers).get("Authorization")).toBe("Bearer opaque-smp-access-token");
      if (url.endsWith("/api/v1/platform/identity/smp/session"))
        return json({ status: "authenticated", roles: ["ADMIN"] });
      if (url.endsWith("/api/v1/platform/management/instances"))
        return json({ items: [{ id: "commerce-instance-1", applicationCode: "commerce", tenantName: "Test Tenant", status: "ready", provisioningState: "Completed" }] });
      if (url.endsWith("/api/v1/platform/registry/releases"))
        return json({ items: [{ releaseId: "release-1", pluginId: "gst", pluginName: "GST", version: "1.0.0", publisherId: "druchi", status: "Published", packageSha256: "a".repeat(64) }] });
      if (url.endsWith("/api/v1/platform/management/instances/commerce-instance-1"))
        return json({ summary: { id: "commerce-instance-1", applicationCode: "commerce", tenantName: "Test Tenant", status: "ready", provisioningState: "Completed" }, plugins: [{ id: "gst", name: "GST", version: "1.0.0", selected: true, installed: true, active: true }] });
      if (url.includes("/api/v1/platform/installation/records?instanceId="))
        return json({ items: [] });
      return json({ detail: "Unexpected request" }, 404);
    });
    vi.stubGlobal("fetch", fetchMock);
    window.history.replaceState(null, "", "/plugin-installation");
    render(<App />);
    expect(await screen.findByRole("heading", { name: "Plugin Installation" })).toBeTruthy();
    expect(await screen.findByText(/Test Tenant · commerce/)).toBeTruthy();
    expect(await screen.findByText("No plugin installation records for this application instance.")).toBeTruthy();
    await waitFor(() => expect(fetchMock).toHaveBeenCalled());
  });
});
