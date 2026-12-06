import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { createDefaultThemeDefinition } from "@eaos/ui/treatment";
import { AdminLayout } from "../layout/AdminLayout";
import type { StudioThemeTokens } from "../layout/admin-preferences";
import { withReadableDarkProfile, cloneTheme } from "./theme-edits";
import { ThemeBuilder } from "./ThemeBuilder";

const tokens: StudioThemeTokens = {
  primary: "#2563eb",
  accent: "#14b8a6",
  surface: "#ffffff",
  background: "#f5f7fb",
  radius: "12",
  font: "Inter"
};

const definition = withReadableDarkProfile(cloneTheme(createDefaultThemeDefinition()));

function catalogue(name: string, status = "Draft", lifecycle = "Draft") {
  return {
    kind: "admin-theme-catalogue",
    tenantThemesEnabled: false,
    assignment: status === "Published" ? { themeKey: definition.themeId, versionNumber: 1, definition: { ...definition, themeName: name, status: "published" } } : null,
    items: [
      {
        themeKey: definition.themeId,
        name,
        description: "",
        lifecycle,
        applicability: "admin",
        versions: [
          {
            versionNumber: 1,
            status,
            editable: status !== "Published" && status !== "Archived",
            eTag: "\"AQIDBAUGBwg=\"",
            definition: { ...definition, themeName: name, status: status.toLowerCase() },
            validation: status === "Validated" ? { ok: true, issues: [{ path: "contrast", code: "CONTRAST_UNCLAIMED", message: "Contrast figures in the designer are not a WCAG conformance claim.", severity: "warning" }] } : null
          }
        ]
      }
    ]
  };
}

describe("theme catalogue designer", () => {
  beforeEach(() => {
    localStorage.clear();
  });

  it("saves a draft through the catalogue and restores it", async () => {
    const user = userEvent.setup();
    let stored = catalogue("EAOS Admin Default");
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      if (!url.includes("/api/v1/admin-themes")) {
        return new Response(JSON.stringify({ items: [], ownerScopes: [], page: 1, pageSize: 25, totalCount: 0 }), { status: 200, headers: { "content-type": "application/json" } });
      }
      if ((init?.method ?? "GET") === "PUT") {
        const body = JSON.parse(String(init?.body)) as { definition: { themeName: string } };
        stored = catalogue(body.definition.themeName);
      }
      return new Response(JSON.stringify(stored), { status: 200, headers: { "content-type": "application/json", etag: "\"AQIDBAUGBwg=\"" } });
    }));
    const view = render(<AdminLayout section="Theme Designer" groups={[]} onNavigate={() => undefined} tokens={tokens} saved={false} quickActions={[]}><ThemeBuilder /></AdminLayout>);
    await waitFor(() => expect(screen.getByLabelText("Version history")).toBeTruthy());
    fireEvent.change(screen.getByLabelText("Theme name"), { target: { value: "Harbor" } });
    await user.click(screen.getByRole("button", { name: "Save draft" }));
    await waitFor(() => expect(screen.getByText("Draft saved in the theme catalogue.")).toBeTruthy());
    view.unmount();
    render(<AdminLayout section="Theme Designer" groups={[]} onNavigate={() => undefined} tokens={tokens} saved={false} quickActions={[]}><ThemeBuilder /></AdminLayout>);
    await waitFor(() => expect(screen.getByLabelText("Theme name")).toHaveProperty("value", "Harbor"));
    expect(screen.getByRole("button", { name: "Publish" })).toHaveProperty("disabled", true);
    vi.unstubAllGlobals();
  });

  it("enables publish only for a validated draft and keeps the preview isolated", async () => {
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL) => {
      if (!String(input).includes("/api/v1/admin-themes")) {
        return new Response(JSON.stringify({ items: [], ownerScopes: [], page: 1, pageSize: 25, totalCount: 0 }), { status: 200, headers: { "content-type": "application/json" } });
      }
      return new Response(JSON.stringify(catalogue("EAOS Admin Default", "Validated", "Draft")), { status: 200, headers: { "content-type": "application/json" } });
    }));
    render(<AdminLayout section="Theme Designer" groups={[]} onNavigate={() => undefined} tokens={tokens} saved={false} quickActions={[]}><ThemeBuilder /></AdminLayout>);
    await waitFor(() => expect(screen.getByRole("button", { name: "Publish" })).toHaveProperty("disabled", false));
    expect(screen.getByRole("button", { name: "Archive" })).toHaveProperty("disabled", true);
    expect(screen.getAllByText(/not a WCAG conformance claim/).length).toBeGreaterThan(0);
    expect(document.querySelectorAll("[data-theme='admin']").length).toBe(2);
    vi.unstubAllGlobals();
  });
});
