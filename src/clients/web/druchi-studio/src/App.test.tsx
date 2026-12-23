import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import App from "./App";

const themeKey = "eaos.studio.themeTokens.prototype.v1";
const configurationKey = "eaos.studio.appConfiguration.prototype.v1";

function emptyPage() {
  return {
    items: [],
    ownerScopes: [
      { ownerType: "Platform", enabled: true },
      { ownerType: "Product", enabled: false, unavailableReason: "Product configuration is not enabled." },
      { ownerType: "Tenant", enabled: false, unavailableReason: "Tenant configuration is not enabled." }
    ],
    page: 1,
    pageSize: 25,
    totalCount: 0
  };
}

describe("DruChi Studio shell", () => {
  beforeEach(() => {
    localStorage.clear();
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url.includes("/api/v1/platform/identity/smp/session"))
        return new Response("{}", { status: 200 });
      if (!url.includes("/api/v1/app-configurations"))
        throw new Error(`Unexpected request ${url}`);
      return new Response(JSON.stringify(emptyPage()), { status: 200, headers: { "content-type": "application/json" } });
    }));
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it("keeps Overview and Theme Designer available without AppConfiguration localStorage", async () => {
    const user = userEvent.setup();
    const storedPrototype = "{\"primary\":\"#abcdef\",\"accent\":\"#14b8a6\",\"surface\":\"#ffffff\",\"background\":\"#f5f7fb\",\"radius\":\"12\",\"font\":\"Inter\"}";
    localStorage.setItem(themeKey, storedPrototype);
    sessionStorage.setItem("eaos.smp.identity.access", "test-access-token");
    window.history.replaceState(null, "", "/admin");
    render(<App />);
    expect(screen.getByRole("heading", { name: "Good morning, Admin" })).toBeTruthy();
    expect(screen.queryByText("DruChi Commerce")).toBeNull();
    expect(screen.queryByText("app.displayName")).toBeNull();
    expect(localStorage.getItem(configurationKey)).toBeNull();

    await user.click(screen.getByRole("button", { name: "PLATFORM" }));
    await user.click(screen.getByRole("button", { name: "Components" }));
    expect(screen.getByRole("heading", { name: "Button Preview" })).toBeTruthy();
    expect(screen.getByRole("heading", { name: "Forms Preview" })).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "WORKSPACE" }));
    await user.click(screen.getByRole("button", { name: "Theme Designer" }));
    expect(screen.getByRole("heading", { name: "Theme Designer" })).toBeTruthy();
    expect(screen.queryByText("Studio shell prototype tokens")).toBeNull();
    expect(document.querySelector(".studio-prototype-tokens")).toBeNull();
    expect(screen.queryByText("Primary color")).toBeNull();
    expect(screen.queryByText("Accent color")).toBeNull();
    expect(screen.queryByText("Surface color")).toBeNull();
    expect(screen.queryByText("Page background")).toBeNull();
    expect(screen.queryByRole("button", { name: "Reset to defaults" })).toBeNull();
    expect(screen.queryByLabelText("Preview appearance")).toBeNull();
    expect(screen.getByRole("complementary", { name: "Theme preview" })).toBeTruthy();
    fireEvent.change(screen.getByLabelText("Theme name"), { target: { value: "Harbor" } });
    fireEvent.change(screen.getByLabelText("500 hex"), { target: { value: "#112233" } });
    expect(screen.getByText(/Id eaos-admin-default/)).toBeTruthy();
    expect(localStorage.getItem(themeKey)).toBe(storedPrototype);
    expect(localStorage.getItem(configurationKey)).toBeNull();

    await user.click(screen.getByRole("button", { name: "Overview" }));
    expect(screen.getByRole("heading", { name: "Good morning, Admin" })).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "App Configuration" }));
    expect(await screen.findByRole("heading", { name: "App Configuration" })).toBeTruthy();
    expect(localStorage.getItem(configurationKey)).toBeNull();
    expect(screen.queryByRole("button", { name: /Delete/ })).toBeNull();
  }, 60_000);
});
