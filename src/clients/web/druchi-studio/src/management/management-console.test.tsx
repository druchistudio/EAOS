import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import App from "../App";

function json(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), { status, headers: { "content-type": "application/json" } });
}

afterEach(() => {
  vi.unstubAllGlobals();
  window.history.replaceState(null, "", "/");
});

describe("management console", () => {
  it("shows registered plugins and an empty tenant list from the host", async () => {
    const user = userEvent.setup();
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      expect(init?.headers).not.toHaveProperty("X-EAOS-Roles");
      if (url.includes("/api/v1/platform/authoring")) return json({ items: [] });
      if (url.endsWith("/api/v1/platform/management/plugins")) return json({ items: [{ id: "product-catalogue", name: "Product Catalogue", status: "registered" }] });
      if (url.endsWith("/api/v1/platform/management/tenants?")) return json({ items: [] });
      if (url.includes("/api/v1/app-configurations")) return json({ items: [], totalCount: 0 });
      return json({ title: "missing" }, 404);
    }));
    window.history.replaceState(null, "", "/plugins");
    render(<App />);
    expect(await screen.findByRole("heading", { name: "Registered plugins" })).toBeTruthy();
    expect(document.querySelector("[data-list-implementation='eaos-list-view-engine']")).toBeTruthy();
    expect(await screen.findByText("Product Catalogue")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "CUSTOMERS" }));
    await user.click(screen.getByRole("button", { name: "Tenants" }));
    expect(await screen.findByRole("heading", { name: "Tenants" })).toBeTruthy();
    expect(await screen.findByText("No records yet.")).toBeTruthy();
  });
});
