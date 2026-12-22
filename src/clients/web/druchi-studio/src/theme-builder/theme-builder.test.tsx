import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { ADMIN_TREATMENT_KEY, createDefaultThemeDefinition } from "@eaos/ui/treatment";
import { AdminLayout } from "../layout/AdminLayout";
import { ADMIN_LAYOUT_PREFERENCES_KEY, type StudioThemeTokens } from "../layout/admin-preferences";
import { applyShadeFamily, generateShadeFamily, parseHex } from "./color";
import { contrastRatio } from "./contrast";
import { resolvedSemantic, setPaletteShade, withReadableDarkProfile } from "./theme-edits";
import { ThemeBuilder } from "./ThemeBuilder";

const tokens: StudioThemeTokens = {
  primary: "#2563eb",
  accent: "#14b8a6",
  surface: "#ffffff",
  background: "#f5f7fb",
  radius: "12",
  font: "Inter"
};

function renderInShell() {
  return render(
    <AdminLayout section="Theme Designer" groups={[]} onNavigate={() => undefined} tokens={tokens} saved={false} quickActions={[]}>
      <ThemeBuilder />
    </AdminLayout>
  );
}

describe("theme builder color and contrast", () => {
  it("generates a family from the base and keeps a locked shade unless overwrite is requested", () => {
    const family = generateShadeFamily("#336699");
    expect(family?.["500"]).toBe("#336699");
    expect(parseHex(family?.["50"] ?? "")).toBeTruthy();
    expect(family?.["900"]).not.toBe("#336699");
    const current = { ...family! };
    current["200"] = "#abcdef";
    const kept = applyShadeFamily(current, family!, new Set(["200"]), false);
    const replaced = applyShadeFamily(current, family!, new Set(["200"]), true);
    expect(kept["200"]).toBe("#abcdef");
    expect(replaced["200"]).toBe(family?.["200"]);
    expect(kept["500"]).toBe("#336699");
    const dark = withReadableDarkProfile(createDefaultThemeDefinition()).appearances.dark;
    expect(resolvedSemantic(dark, "background")).toBe("#0f172a");
    expect(resolvedSemantic(dark, "foreground")).toBe("#ffffff");
    expect(resolvedSemantic(createDefaultThemeDefinition().appearances.light, "foreground")).toBe("#111111");
    expect(resolvedSemantic(dark, "successBackground")).toBe("#117335");
    expect(dark.components.inputBorder).toEqual({ source: "palette", palette: "neutral", shade: "700" });
    expect(dark.components.inputBackground).not.toEqual(createDefaultThemeDefinition().appearances.light.components.inputBackground);
  });

  it("calculates WCAG ratios without changing either color", () => {
    expect(contrastRatio("#000000", "#ffffff")?.normalText).toBe("Pass");
    expect(contrastRatio("#777777", "#767676")?.normalText).toBe("Fail");
    expect(contrastRatio("blue", "#ffffff")).toBeNull();
  });

  it("edits Light without copying the shade onto Dark", () => {
    const theme = createDefaultThemeDefinition();
    const darkBefore = theme.appearances.dark.palettes.primary.shades["500"];
    const next = setPaletteShade(theme, "light", "primary", "500", "#112233");
    expect(next.appearances.light.palettes.primary.shades["500"]).toBe("#112233");
    expect(next.appearances.dark.palettes.primary.shades["500"]).toBe(darkBefore);
    expect(theme.appearances.light.palettes.primary.shades["500"]).not.toBe("#112233");
  });
});

describe("Theme Builder session", () => {
  it("previews a draft without writing theme.admin or the treatment store", async () => {
    const user = userEvent.setup();
    localStorage.clear();
    render(<ThemeBuilder />);
    expect(screen.getByRole("heading", { name: "Theme Designer" })).toBeTruthy();
    const shade = screen.getByLabelText("500 hex");
    await user.clear(shade);
    await user.type(shade, "#112233");
    expect(screen.getByRole("button", { name: "Preview save" })).toBeTruthy();
    expect(localStorage.getItem(ADMIN_TREATMENT_KEY)).toBeNull();
    expect(localStorage.getItem("theme.admin")).toBeNull();
    expect(screen.getByRole("button", { name: "Publish" })).toHaveProperty("disabled", true);
  });

  it("shows the Dark profile in the preview without changing Light", async () => {
    const user = userEvent.setup();
    renderInShell();
    const preview = screen.getByRole("complementary", { name: "Theme preview" });
    expect(preview.getAttribute("data-preview-appearance")).toBe("light");
    const lightBackground = preview.getAttribute("data-preview-background");
    const shade = screen.getByLabelText("500 hex");
    await user.clear(shade);
    await user.type(shade, "#abcdef");
    await user.click(screen.getByRole("button", { name: "Info panel" }));
    await user.click(screen.getByRole("tab", { name: "Settings" }));
    await user.selectOptions(screen.getByLabelText("Theme Mode"), "dark");
    expect(preview.getAttribute("data-preview-appearance")).toBe("dark");
    expect(preview.getAttribute("data-preview-background")).toBe("#0f172a");
    expect(screen.getByLabelText("500 hex")).toHaveProperty("value", expect.not.stringContaining("#abcdef"));
    await user.selectOptions(screen.getByLabelText("Theme Mode"), "light");
    expect(preview.getAttribute("data-preview-background")).toBe(lightBackground);
    expect((screen.getByLabelText("500 hex") as HTMLInputElement).value).toBe("#abcdef");
  });

  it("resolves System from the device preference", () => {
    vi.stubGlobal("matchMedia", (query: string) => ({ matches: query.includes("dark"), media: query, addEventListener() {}, removeEventListener() {}, dispatchEvent() { return false; } }));
    localStorage.setItem(ADMIN_LAYOUT_PREFERENCES_KEY, JSON.stringify({ appearanceMode: "system", themeDefinitionId: "eaos-admin-default", typographyScale: 1 }));
    renderInShell();
    expect(screen.getByRole("complementary", { name: "Theme preview" }).getAttribute("data-preview-appearance")).toBe("dark");
    expect(screen.queryByLabelText("Preview appearance")).toBeNull();
    vi.unstubAllGlobals();
  });

  it("updates the Light preview from a color edit and leaves the Dark profile unchanged", async () => {
    const user = userEvent.setup();
    renderInShell();
    await user.selectOptions(screen.getByLabelText("Customize"), "Semantic Colors");
    fireEvent.change(screen.getByLabelText("background hex"), { target: { value: "#123456" } });
    const preview = screen.getByRole("complementary", { name: "Theme preview" });
    expect(preview.getAttribute("data-preview-background")).toBe("#123456");
    expect(screen.getByLabelText("background hex")).toHaveProperty("value", "#123456");
    expect(screen.getByText(/Current #123456\. Explicit color/)).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Info panel" }));
    await user.click(screen.getByRole("tab", { name: "Settings" }));
    await user.selectOptions(screen.getByLabelText("Theme Mode"), "dark");
    expect(preview.getAttribute("data-preview-background")).toBe("#0f172a");
    await user.selectOptions(screen.getByLabelText("Customize"), "Semantic Colors");
    expect(screen.getByLabelText("background hex")).not.toHaveProperty("value", "#123456");
    await user.selectOptions(screen.getByLabelText("Theme Mode"), "light");
    expect(preview.getAttribute("data-preview-background")).toBe("#123456");
  }, 60_000);

  it("shows labelled controls, contrast warnings, and keeps draft actions off the stored themes", async () => {
    const user = userEvent.setup();
    localStorage.setItem("eaos.studio.themeTokens.prototype.v1", "{\"primary\":\"#2563eb\"}");
    localStorage.setItem(ADMIN_TREATMENT_KEY, "{\"preset\":\"midnight-glow\"}");
    render(<ThemeBuilder />);
    expect(screen.getByLabelText("Theme name")).toHaveProperty("value", "EAOS Admin Default");
    expect(document.querySelector(".admin-theme-editor")).toBeTruthy();
    expect(screen.getByRole("complementary", { name: "Theme preview" }).getAttribute("data-preview-appearance")).toBe("light");
    await user.selectOptions(screen.getByLabelText("Customize"), "Validation and Accessibility");
    expect(screen.getByText("Contrast calculator for this profile. This is not a WCAG conformance claim.")).toBeTruthy();
    expect(screen.getAllByText(/Warning ACTIVE_STEP_UNRESOLVED/).length).toBeGreaterThan(0);
    expect(screen.getByRole("columnheader", { name: "Ratio" })).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Clone" }));
    expect(screen.getByRole("option", { name: "EAOS Admin Default copy" })).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Reset" }));
    expect(screen.getByLabelText("Theme name")).toHaveProperty("value", "EAOS Admin Default copy");
    expect(localStorage.getItem("theme.admin")).toBeNull();
    expect(localStorage.getItem(ADMIN_TREATMENT_KEY)).toBe("{\"preset\":\"midnight-glow\"}");
    expect(localStorage.getItem("eaos.studio.themeTokens.prototype.v1")).toBe("{\"primary\":\"#2563eb\"}");
  });

  it("shows the selected typography role in the live sample", async () => {
    const user = userEvent.setup();
    render(<ThemeBuilder />);
    await user.selectOptions(screen.getByLabelText("Customize"), "Typography");
    fireEvent.change(screen.getByLabelText("Font family"), { target: { value: "Georgia, serif" } });
    expect(screen.getByText("Sample of page-header-text").style.fontFamily).toContain("Georgia");
    expect(screen.getByText(/inheritance link to application-name-text/)).toBeTruthy();
  });

  it("rejects a malformed import and does not replace the draft", async () => {
    const user = userEvent.setup();
    render(<ThemeBuilder />);
    await user.click(screen.getByRole("button", { name: "Import" }));
    fireEvent.change(screen.getByLabelText("Theme import"), { target: { value: "{" } });
    await user.click(screen.getByRole("button", { name: "Import theme" }));
    expect(screen.getByRole("alert").textContent).toContain("not JSON");
    expect(screen.getByLabelText("Theme export").textContent).toContain("eaos-admin-default");
  });
});
