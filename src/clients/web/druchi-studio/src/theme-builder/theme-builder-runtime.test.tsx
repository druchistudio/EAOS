import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";
import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it } from "vitest";
import { ADMIN_TREATMENT_KEY } from "@eaos/ui/treatment";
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

function shellRoot(): HTMLElement {
  const root = [...document.querySelectorAll("[data-theme='admin']")].find((element) => !element.closest(".admin-theme-preview"));
  if (!(root instanceof HTMLElement)) throw new Error("Missing shell theme root");
  return root;
}

function renderDesigner() {
  return render(
    <AdminLayout section="Theme Designer" groups={[]} onNavigate={() => undefined} tokens={tokens} saved={false} quickActions={[]}>
      <ThemeBuilder />
    </AdminLayout>
  );
}

describe("Theme Designer runtime integration", () => {
  beforeEach(() => {
    localStorage.clear();
  });

  it("keeps editor chrome on the runtime theme variables and leaves the preview isolated", () => {
    const css = readCss();
    expect(css).not.toContain("#172033");
    expect(css).not.toContain("#3d4d66");
    expect(css).toContain("var(--color-foreground)");
    expect(css).toContain("var(--color-surface)");
    expect(css).toContain("var(--color-muted-foreground)");
    expect(css).toContain("var(--color-input)");
    expect(css).toContain("var(--color-focus)");
    expect(css).toContain("var(--color-primary)");
    expect(css).toContain("var(--eaos-role-section-header-text-size");
    expect(css).toContain("var(--eaos-role-section-description-text-size");
    expect(css).toContain("var(--eaos-role-form-label-text-size");
    expect(css).toContain("var(--eaos-role-input-text-size");
    expect(css).toContain("var(--eaos-role-helper-text-size");
    expect(css).toContain("var(--eaos-role-tab-text-size");
    expect(css).not.toContain("calc(var(--eaos-role");
  });

  it("renders the editor inside the shell provider and keeps a Dark draft preview off the Light shell", () => {
    localStorage.setItem("eaos.studio.themeTokens.prototype.v1", "{\"primary\":\"#2563eb\"}");
    localStorage.setItem(ADMIN_TREATMENT_KEY, "{\"preset\":\"midnight-glow\"}");
    renderDesigner();
    const editor = document.querySelector(".admin-theme-editor");
    const shell = shellRoot();
    const nested = [...document.querySelectorAll("[data-theme='admin']")].filter((element) => element.closest(".admin-theme-preview"));
    expect(editor).toBeTruthy();
    expect(shell.contains(editor)).toBe(true);
    expect(nested).toHaveLength(1);
    expect(nested[0]?.contains(editor)).toBe(false);
    expect(nested[0]?.closest(".admin-theme-preview")).toBeTruthy();
    expect(document.querySelector(".admin-layout")?.getAttribute("data-appearance")).toBe("light");
    expect(shell.style.getPropertyValue("--color-background").trim()).toBe("#f5f7fb");
    expect(shell.style.getPropertyValue("--color-foreground").trim()).toBe("#111111");
    expect(document.querySelector(".admin-layout")?.getAttribute("style")).toContain("--color-foreground");

    const name = screen.getByLabelText("Theme name");
    expect(name).toHaveProperty("value", "EAOS Admin Default");
    name.focus();
    expect(document.activeElement).toBe(name);
    expect(screen.getByRole("button", { name: "Publish" })).toHaveProperty("disabled", true);
    expect(screen.queryByLabelText("Preview appearance")).toBeNull();
    expect(screen.queryByRole("button", { name: "Edit Light" })).toBeNull();

    const preview = screen.getByRole("complementary", { name: "Theme preview" });
    expect(preview.getAttribute("data-preview-appearance")).toBe("light");
    expect(preview.getAttribute("data-preview-background")).toBe("#f5f7fb");
    fireEvent.change(screen.getByLabelText("500 hex"), { target: { value: "#112233" } });
    expect(shell.style.getPropertyValue("--color-background").trim()).toBe("#f5f7fb");
    expect(document.querySelector(".admin-layout")?.getAttribute("data-appearance")).toBe("light");
    expect(document.querySelector(".admin-layout")?.getAttribute("data-runtime-mode")).toBe("light");
    expect(localStorage.getItem("theme.admin")).toBeNull();
    expect(localStorage.getItem(ADMIN_TREATMENT_KEY)).toBe("{\"preset\":\"midnight-glow\"}");
    expect(localStorage.getItem("eaos.studio.themeTokens.prototype.v1")).toBe("{\"primary\":\"#2563eb\"}");
  }, 60_000);

  it("uses the Dark draft profile on a Dark shell and leaves the runtime scale independent of the draft", async () => {
    localStorage.setItem(ADMIN_LAYOUT_PREFERENCES_KEY, JSON.stringify({
      appearanceMode: "dark",
      themeDefinitionId: "eaos-admin-default",
      typographyScale: 1.5,
      infoPanelOpen: false,
      infoPanelTab: "settings",
      sidebarCollapsed: false
    }));
    localStorage.setItem(ADMIN_TREATMENT_KEY, "{\"preset\":\"midnight-glow\"}");
    renderDesigner();
    const shell = shellRoot();
    expect(document.querySelector(".admin-layout")?.getAttribute("data-appearance")).toBe("dark");
    expect(shell.style.getPropertyValue("--color-background").trim()).toBe("#0f172a");
    expect(shell.style.getPropertyValue("--color-surface").trim()).toBe("#1e293b");
    expect(shell.style.getPropertyValue("--color-foreground").trim()).toBe("#ffffff");
    expect(shell.style.getPropertyValue("--eaos-role-form-label-text-size").trim()).toBe("1.5rem");
    expect(shell.style.getPropertyValue("--eaos-type-scale").trim()).toBe("1.5");
    const preview = screen.getByRole("complementary", { name: "Theme preview" });
    expect(preview.getAttribute("data-preview-appearance")).toBe("dark");
    expect(preview.getAttribute("data-preview-background")).toBe("#0f172a");
    expect(document.querySelector(".admin-theme-editor")?.getAttribute("data-editing")).toBe("dark");
    expect(screen.getByRole("button", { name: "Archive" })).toHaveProperty("disabled", true);

    const user = userEvent.setup();
    await user.selectOptions(screen.getByLabelText("Customize"), "Typography");
    const draftScale = document.querySelector("#type-scale");
    if (!(draftScale instanceof HTMLInputElement)) throw new Error("Missing draft typography scale");
    expect(draftScale.value).toBe("1");
    fireEvent.change(draftScale, { target: { value: "1.2" } });
    expect(draftScale.value).toBe("1.2");
    expect(shell.style.getPropertyValue("--eaos-type-scale").trim()).toBe("1.5");
    expect(shell.style.getPropertyValue("--eaos-role-form-label-text-size").trim()).toBe("1.5rem");
    expect(document.querySelector(".admin-layout")?.getAttribute("data-typography")).toBe("1.5");
    expect(localStorage.getItem(ADMIN_LAYOUT_PREFERENCES_KEY)).toContain("\"typographyScale\":1.5");
    expect(localStorage.getItem(ADMIN_TREATMENT_KEY)).toBe("{\"preset\":\"midnight-glow\"}");
    expect(localStorage.getItem("theme.admin")).toBeNull();
    expect(document.querySelectorAll("[data-theme='admin']")).toHaveLength(2);
  }, 60_000);
});
