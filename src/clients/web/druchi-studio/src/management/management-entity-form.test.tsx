import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { formPresentationForEntity, resolvePresentation } from "@eaos/entity-workspace";
import { ManagementConsole } from "./ManagementConsole";
import { managementLists } from "./managementLists";

function json(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), { status, headers: { "content-type": "application/json" } });
}

const plan = {
  id: "commerce-growth",
  applicationCode: "commerce",
  displayName: "Growth",
  description: "Growth plan",
  priceAmount: 20,
  currencyCode: "USD",
  billingPeriod: "month",
  status: "active",
  revision: 2,
  internalLevel: 3,
  benefits: ["Included capabilities"]
};

afterEach(() => {
  vi.unstubAllGlobals();
});

describe("SMP plan form presentation", () => {
  it("keeps the plan list independent and opens edit through the shared form engine as a popup", async () => {
    const user = userEvent.setup();
    const calls: { url: string; method: string }[] = [];
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? "GET";
      calls.push({ url, method });
      if (url.includes("/lists/") && method === "GET") return json({ preference: null });
      if (url.endsWith("/plans?") || url.includes("/plans?")) return json({ items: [plan] });
      if (method === "PUT" && url.endsWith("/plans/commerce-growth")) return json({ id: plan.id, revision: 3 });
      return json({ title: "missing" }, 404);
    }));

    expect(formPresentationForEntity(managementLists.plans.id)).toBeNull();
    expect(resolvePresentation({ operation: "edit", platform: "web", entity: formPresentationForEntity(managementLists.plans.id) }).mode).toBe("popup");

    render(<ManagementConsole section="Plans" />);
    expect(await screen.findByRole("table", { name: "Subscription plans" })).toBeTruthy();
    expect(document.querySelector("[data-list-implementation='eaos-list-view-engine']")).toBeTruthy();
    expect(screen.queryByRole("heading", { name: "Plan revision" })).toBeNull();
    expect(screen.queryByRole("dialog")).toBeNull();

    const search = screen.getByRole("textbox", { name: "Search rows" });
    await user.type(search, "Growth");
    await user.click(screen.getByRole("button", { name: "Actions" }));
    await user.click(screen.getByRole("menuitem", { name: "Edit" }));

    const dialog = await screen.findByRole("dialog", { name: "Subscription plans" });
    expect(dialog.getAttribute("data-presentation")).toBe("popup");
    expect(dialog.querySelector("[data-engine='form'][data-entity='smp.plans'][data-mode='edit']")).toBeTruthy();
    expect(screen.queryByRole("heading", { name: "Plan revision" })).toBeNull();
    expect(screen.getByRole("table", { name: "Subscription plans" })).toBeTruthy();
    expect((search as HTMLInputElement).value).toBe("Growth");

    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(calls.some((call) => call.method === "PUT" && call.url.endsWith("/plans/commerce-growth"))).toBe(true);
    expect(await screen.findByText("Plan revision saved. Existing subscriptions were not rewritten.")).toBeTruthy();
    expect(screen.queryByRole("dialog")).toBeNull();
    expect((search as HTMLInputElement).value).toBe("Growth");
  });
});
