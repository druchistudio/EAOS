import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";
import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { PALETTE_IDS, SHADE_KEYS } from "@eaos/design-tokens";
import { AdminLayout } from "../layout/AdminLayout";
import { ADMIN_LAYOUT_PREFERENCES_KEY, type StudioThemeTokens } from "../layout/admin-preferences";
import { ThemeBuilder } from "./ThemeBuilder";

const tokens: StudioThemeTokens = {
  primary: "#2563eb",
  accent: "#14b8a6",
  surface: "#ffffff",
  background: "#f5f7fb",
  radius: "12",
  font: "Inter"
};

function readCss(): string {
  const candidates = [
    resolve(process.cwd(), "src/theme-builder/theme-builder.css"),
    resolve(process.cwd(), "src/clients/web/druchi-studio/src/theme-builder/theme-builder.css")
  ];
  const found = candidates.find((candidate) => existsSync(candidate));
  if (!found) throw new Error("Missing theme-builder.css");
  return readFileSync(found, "utf8");
}

function inputValue(label: string): string {
  const field = screen.getByLabelText(label);
  if (!(field instanceof HTMLInputElement)) throw new Error(`${label} is not an input`);
  return field.value;
}

function renderWorkbench() {
  return render(
    <AdminLayout section="Theme Designer" groups={[]} onNavigate={() => undefined} tokens={tokens} saved={false} quickActions={[]}>
      <ThemeBuilder />
    </AdminLayout>
  );
}

describe("Theme Designer workbench", () => {
  beforeEach(() => {
    localStorage.clear();
  });

  it("uses a compact header, one action bar, and independent 36/64 panels", () => {
    const css = readCss();
    expect(css).toContain("36fr");
    expect(css).toContain("64fr");
    expect(css).toContain("overflow: auto");
    expect(css).toContain("grid-template-columns: 1fr");
    render(<ThemeBuilder />);
    const heading = screen.getByRole("heading", { name: "Theme Designer" });
    expect(heading.closest(".theme-designer-heading")).toBeTruthy();
    expect(document.querySelector(".theme-designer-page .eyebrow")).toBeNull();
    expect(document.querySelector(".theme-action-bar")).toBeTruthy();
    expect(screen.getByRole("button", { name: "Save theme" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Save draft" })).toBeTruthy();
    const editor = document.querySelector(".theme-editor-panel");
    const preview = document.querySelector(".theme-preview-panel");
    expect(editor).toBeTruthy();
    expect(preview).toBeTruthy();
    expect(editor?.parentElement).toBe(preview?.parentElement);
    expect(document.querySelector("[data-workbench='36-64']")).toBeTruthy();
    expect(screen.queryByLabelText("Preview appearance")).toBeNull();
    expect(document.querySelectorAll("[data-theme='admin']")).toHaveLength(1);
  });

  it("edits the theme name without changing the definition id and creates a distinct draft", async () => {
    const user = userEvent.setup();
    render(<ThemeBuilder />);
    const name = screen.getByLabelText("Theme name");
    await user.clear(name);
    await user.type(name, "Harbor");
    expect(screen.getByText(/Id eaos-admin-default/)).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Export" }));
    expect(screen.getByLabelText("Theme export").textContent).toContain("\"themeId\":\"eaos-admin-default\"");
    expect(screen.getByLabelText("Theme export").textContent).toContain("Harbor");
    await user.click(screen.getByRole("button", { name: "New Theme" }));
    expect(screen.getByRole("option", { name: "New admin theme" })).toBeTruthy();
    expect(screen.getByText(/Id eaos-admin-new-/)).toBeTruthy();
    expect(screen.queryByText(/Id eaos-admin-default/)).toBeNull();
  });

  it("keeps five families with ten shades and regenerates only the selected family", async () => {
    const user = userEvent.setup();
    render(<ThemeBuilder />);
    const family = (label: string) => {
      const card = screen.getAllByRole("button", { name: label }).find((button) => button.classList.contains("palette-card"));
      if (!card) throw new Error(`Missing ${label} palette`);
      return card;
    };
    for (const label of ["Primary", "Secondary", "Accent", "Neutral", "Highlight"]) family(label);
    expect(PALETTE_IDS).toEqual(["primary", "secondary", "accent", "neutral", "custom"]);
    expect(SHADE_KEYS).toHaveLength(10);
    expect(screen.getAllByLabelText(/hex$/)).toHaveLength(10);
    const secondary = family("Secondary");
    await user.click(secondary);
    const secondaryBase = inputValue("500 hex");
    await user.click(family("Primary"));
    const primaryOthers = SHADE_KEYS.filter((shade) => shade !== "500").map((shade) => inputValue(`${shade} hex`));
    fireEvent.click(screen.getByLabelText("Keep shade 200"));
    fireEvent.change(screen.getByLabelText("500 hex"), { target: { value: "#336699" } });
    expect(screen.getByText(/Proposed Primary family/)).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Apply generated shades" }));
    expect(screen.getByLabelText("500 hex")).toHaveProperty("value", "#336699");
    expect(inputValue("200 hex")).toBe(primaryOthers[SHADE_KEYS.filter((shade) => shade !== "500").indexOf("200")]);
    expect(inputValue("900 hex")).not.toBe("#336699");
    await user.click(family("Secondary"));
    expect(inputValue("500 hex")).toBe(secondaryBase);
  });

  it("keeps status colors separate and shows them in the draft preview only", async () => {
    const user = userEvent.setup();
    renderWorkbench();
    const shellBackground = document.querySelector(".admin-layout")?.getAttribute("style");
    await user.selectOptions(screen.getByLabelText("Customize"), "Status Colors");
    expect(screen.getByRole("heading", { name: "Status colors" })).toBeTruthy();
    expect(screen.queryByLabelText("500 hex")).toBeNull();
    fireEvent.change(screen.getByLabelText("Success background hex"), { target: { value: "#117335" } });
    const badge = document.querySelector("[data-status='success']");
    expect(badge?.getAttribute("style")).toContain("rgb(17, 115, 53)");
    expect(document.querySelector(".admin-layout")?.getAttribute("style")).toBe(shellBackground);
    expect(localStorage.getItem("theme.admin")).toBeNull();
  });

  it("follows Settings Theme Mode for the editor and the preview", async () => {
    const user = userEvent.setup();
    renderWorkbench();
    expect(document.querySelector(".admin-theme-editor")?.getAttribute("data-editing")).toBe("light");
    expect(screen.getByRole("complementary", { name: "Theme preview" }).getAttribute("data-preview-appearance")).toBe("light");
    await user.click(screen.getByRole("button", { name: "Info panel" }));
    await user.click(screen.getByRole("tab", { name: "Settings" }));
    await user.selectOptions(screen.getByLabelText("Theme Mode"), "dark");
    expect(document.querySelector(".admin-layout")?.getAttribute("data-appearance")).toBe("dark");
    expect(document.querySelector(".admin-theme-editor")?.getAttribute("data-editing")).toBe("dark");
    expect(screen.getByRole("complementary", { name: "Theme preview" }).getAttribute("data-preview-background")).toBe("#0f172a");
    expect(screen.queryByLabelText("Preview appearance")).toBeNull();
    expect(document.querySelectorAll("[data-theme='admin']")).toHaveLength(2);
  });

  it("preserves an edit when the customization group changes", async () => {
    const user = userEvent.setup();
    render(<ThemeBuilder />);
    fireEvent.change(screen.getByLabelText("500 hex"), { target: { value: "#445566" } });
    await user.selectOptions(screen.getByLabelText("Customize"), "Typography");
    expect(screen.queryByLabelText("500 hex")).toBeNull();
    await user.selectOptions(screen.getByLabelText("Customize"), "Brand Palettes");
    expect(screen.getByLabelText("500 hex")).toHaveProperty("value", "#445566");
    expect(screen.getByLabelText("Select theme")).toHaveProperty("value", "eaos-admin-default");
  });
});
