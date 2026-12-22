import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { AdminLayout } from "../layout/AdminLayout";
import type { StudioThemeTokens } from "../layout/admin-preferences";
import { ThemeBuilder } from "./ThemeBuilder";

const tokens: StudioThemeTokens = {
  primary: "#2563eb",
  accent: "#14b8a6",
  surface: "#ffffff",
  background: "#f5f7fb",
  radius: "12",
  font: "Inter"
};

describe("Theme Designer corrections", () => {
  beforeEach(() => {
    localStorage.clear();
    vi.restoreAllMocks();
  });

  it("rejects an invalid base without changing the stored family", () => {
    render(<ThemeBuilder />);
    const card = screen.getByRole("button", { name: "Primary" });
    const stored = card.textContent;
    fireEvent.change(screen.getByLabelText("500 hex"), { target: { value: "blue" } });
    expect(screen.getByLabelText("500 hex")).toHaveProperty("value", "blue");
    expect(screen.getByRole("button", { name: "Primary" }).textContent).toBe(stored);
    expect(screen.queryByText(/Proposed Primary family/)).toBeNull();
    expect(document.querySelector(".studio-prototype-tokens")).toBeNull();
  });

  it("shows the default status pair in Light and Dark previews", async () => {
    const user = userEvent.setup();
    render(
      <AdminLayout section="Theme Designer" groups={[]} onNavigate={() => undefined} tokens={tokens} saved={false} quickActions={[]}>
        <ThemeBuilder />
      </AdminLayout>
    );
    await user.selectOptions(screen.getByLabelText("Customize"), "Status Colors");
    expect(screen.getByLabelText("Success background hex")).toHaveProperty("value", "#117335");
    expect(screen.getByLabelText("Success foreground hex")).toHaveProperty("value", "#ffffff");
    expect(screen.getByLabelText("Warning background hex")).toHaveProperty("value", "#fbbf24");
    expect(screen.getByLabelText("Warning foreground hex")).toHaveProperty("value", "#000000");
    expect(screen.getByLabelText("Error / Danger background hex")).toHaveProperty("value", "#dc2626");
    expect(screen.getByLabelText("Info background hex")).toHaveProperty("value", "#4d53cc");
    expect(screen.getByLabelText("Info foreground hex")).toHaveProperty("value", "#ffffff");
    const editorBadge = document.querySelector(".status-colors .status-preview");
    expect(editorBadge?.getAttribute("data-contrast")).toBe("5.95");
    expect(document.querySelector("[data-status='success']")?.getAttribute("style")).toContain("rgb(17, 115, 53)");
    expect(screen.getByText(/not a WCAG conformance claim/)).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Info panel" }));
    await user.click(screen.getByRole("tab", { name: "Settings" }));
    await user.selectOptions(screen.getByLabelText("Theme Mode"), "dark");
    await user.selectOptions(screen.getByLabelText("Customize"), "Status Colors");
    expect(screen.getByLabelText("Success background hex")).toHaveProperty("value", "#117335");
    expect(screen.getByLabelText("Success foreground hex")).toHaveProperty("value", "#ffffff");
    expect(document.querySelector("[data-status='success']")?.getAttribute("style")).toContain("rgb(17, 115, 53)");
    expect(document.querySelector("[data-status='warning']")?.getAttribute("style")).toContain("rgb(251, 191, 36)");
    expect(screen.getByRole("complementary", { name: "Theme preview" }).getAttribute("data-preview-appearance")).toBe("dark");
  });

  it("blocks fallback and tenant deletion, confirms, and selects the remaining fallback", async () => {
    const user = userEvent.setup();
    const confirm = vi.spyOn(window, "confirm").mockReturnValue(false);
    render(<ThemeBuilder />);
    expect(screen.getByRole("button", { name: "Delete" })).toHaveProperty("disabled", true);
    expect(document.querySelector("[data-delete-block='true']")?.textContent).toContain("last theme");

    await user.click(screen.getByRole("button", { name: "New Theme" }));
    await user.selectOptions(screen.getByLabelText("Select theme"), "eaos-admin-default");
    expect(screen.getByRole("button", { name: "Delete" })).toHaveProperty("disabled", true);
    expect(document.querySelector("[data-delete-block='true']")?.textContent).toContain("session fallback");

    await user.selectOptions(screen.getByLabelText("Select theme"), "eaos-admin-new-2");
    expect(screen.getByRole("button", { name: "Delete" })).toHaveProperty("disabled", false);
    await user.click(screen.getByRole("button", { name: "Delete" }));
    expect(confirm).toHaveBeenCalledWith(expect.stringContaining("This removes the session draft only."));
    expect(screen.getByLabelText("Select theme")).toHaveProperty("value", "eaos-admin-new-2");

    confirm.mockReturnValue(true);
    await user.click(screen.getByRole("button", { name: "Delete" }));
    expect(screen.getByLabelText("Select theme")).toHaveProperty("value", "eaos-admin-default");
    expect(screen.queryByRole("option", { name: "New admin theme" })).toBeNull();

    await user.click(screen.getByRole("button", { name: "Export" }));
    const exported = screen.getByLabelText("Theme export").textContent ?? "";
    const tenant = exported
      .replace("\"themeId\":\"eaos-admin-default\"", "\"themeId\":\"eaos-admin-tenant-owned\"")
      .replace("\"themeName\":\"EAOS Admin Default\"", "\"themeName\":\"Tenant theme\"")
      .replace("\"ownerType\":\"eaos\"", "\"ownerType\":\"tenant\"");
    fireEvent.change(screen.getByLabelText("Theme import"), { target: { value: tenant } });
    await user.click(screen.getByRole("checkbox", { name: "Replace a theme with the same id" }));
    await user.click(screen.getByRole("button", { name: "Import theme" }));
    expect(screen.getByRole("alert").textContent).toContain("Theme imported.");
    expect(screen.getByRole("button", { name: "Delete" })).toHaveProperty("disabled", true);
    expect(document.querySelector("[data-delete-block='true']")?.textContent).toContain("Tenant-owned");
    expect(screen.getByRole("option", { name: "Tenant theme" })).toBeTruthy();
    expect(screen.getByRole("option", { name: "EAOS Admin Default" })).toBeTruthy();
  });
});
