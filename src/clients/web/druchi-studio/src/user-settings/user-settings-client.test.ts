import { describe, expect, it, vi } from "vitest";
import { createUserSettingsClient } from "@eaos/ui/user-settings";

describe("User Settings endpoint selection", () => {
  it("uses the authenticated SMP management endpoint without a runtime instance query", async () => {
    const fetchImpl = vi.fn(async (_input: RequestInfo | URL, _init?: RequestInit) =>
      new Response(JSON.stringify({ settings: [] }), { status: 200, headers: { "Content-Type": "application/json" } })
    );
    const client = createUserSettingsClient({
      hostUrl: "https://eaos.example",
      instanceId: "smp",
      applicationCode: "smp",
      endpoint: "management",
      headers: () => ({ Authorization: "Bearer verified-session-token" }),
      fetchImpl: fetchImpl as typeof fetch
    });

    await client.getAll();

    expect(fetchImpl).toHaveBeenCalledWith(
      "https://eaos.example/api/v1/platform/management/user-settings",
      expect.objectContaining({
        headers: expect.objectContaining({ Authorization: "Bearer verified-session-token" })
      })
    );
  });

  it("preserves the application-instance endpoint and application code query", async () => {
    const fetchImpl = vi.fn(async (_input: RequestInfo | URL, _init?: RequestInit) =>
      new Response(JSON.stringify({ settings: [] }), { status: 200, headers: { "Content-Type": "application/json" } })
    );
    const client = createUserSettingsClient({
      hostUrl: "https://eaos.example/",
      instanceId: "commerce-instance",
      applicationCode: "commerce",
      fetchImpl: fetchImpl as typeof fetch
    });

    await client.getAll();

    expect(fetchImpl).toHaveBeenCalledWith(
      "https://eaos.example/api/v1/platform/runtime/instances/commerce-instance/user-settings?applicationCode=commerce",
      expect.any(Object)
    );
  });
});
