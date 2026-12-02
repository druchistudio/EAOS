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
    render(<App />);
    expect(screen.getByRole("heading", { name: "Good morning, Admin" })).toBeTruthy();
    expect(screen.queryByText("DruChi Commerce")).toBeNull();
    expect(screen.queryByText("app.displayName")).toBeNull();
    expect(localStorage.getItem(configurationKey)).toBeNull();

    await user.click(screen.getByRole("button", { name: "Components" }));
    expect(screen.getByRole("heading", { name: "Button Preview" })).toBeTruthy();
    expect(screen.getByRole("heading", { name: "Forms Preview" })).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "Theme Designer" }));
    expect(screen.getByRole("heading", { name: "Theme Designer" })).toBeTruthy();
    await waitFor(() => expect(localStorage.getItem(themeKey)).toContain("\"primary\":\"#2563eb\""));
    const color = document.querySelector<HTMLInputElement>("input[type='color']");
    expect(color).toBeTruthy();
    fireEvent.change(color!, { target: { value: "#112233" } });
    await waitFor(() => expect(localStorage.getItem(themeKey)).toContain("#112233"));
    expect(localStorage.getItem(configurationKey)).toBeNull();

    await user.click(screen.getByRole("button", { name: "Overview" }));
    expect(screen.getByRole("heading", { name: "Good morning, Admin" })).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "App Configuration" }));
    expect(await screen.findByRole("heading", { name: "App Configuration" })).toBeTruthy();
    expect(localStorage.getItem(configurationKey)).toBeNull();
    expect(screen.queryByRole("button", { name: /Delete/ })).toBeNull();
  });
});
