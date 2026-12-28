import { describe, expect, it, vi } from "vitest";
import { applicationThemeLabel, createApplicationThemeClient, isApplicationThemeCode } from "@eaos/ui/treatment";

describe("generic application theme client", () => {
  it("accepts stable application codes without a first-party product allowlist", () => {
    expect(isApplicationThemeCode("inventory-pro")).toBe(true);
    expect(isApplicationThemeCode("commerce")).toBe(true);
    expect(isApplicationThemeCode("Invalid Code")).toBe(false);
    expect(isApplicationThemeCode("inventory--pro")).toBe(false);
    expect(isApplicationThemeCode("inventory-")).toBe(false);
  });

  it("uses an application-supplied display name rather than a product-specific shared mapping", () => {
    expect(applicationThemeLabel("inventory-pro")).toBe("inventory-pro");
    expect(applicationThemeLabel("inventory-pro", "Inventory Pro")).toBe("Inventory Pro");
  });

  it("loads themes for an application code not known to the shared UI package", async () => {
    const fetchImpl = vi.fn(async () => new Response(JSON.stringify({ items: [] }), {
      status: 200,
      headers: { "Content-Type": "application/json" }
    }));
    const client = createApplicationThemeClient("http://localhost:5088", fetchImpl as typeof fetch);

    await expect(client.load("inventory-pro")).resolves.toEqual({ status: "missing" });
    expect(fetchImpl).toHaveBeenCalledOnce();
  });
});
