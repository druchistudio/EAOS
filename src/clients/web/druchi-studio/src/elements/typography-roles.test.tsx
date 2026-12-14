import { existsSync, readFileSync } from "node:fs";
import { resolve } from "node:path";
import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import {
  ROLE_SIZE_REM,
  TYPOGRAPHY_ROLE_IDS,
  effectiveFontSize,
  effectiveLineHeight,
  resolveRole,
  type ThemeAppearanceProfile,
  type TypographyRoleId
} from "@eaos/design-tokens";
import { Button, DataTable, Input, Label, ThemeProvider } from "@eaos/ui";
import { createDefaultThemeDefinition } from "@eaos/ui/treatment";

const scales = [0.8, 1, 1.2, 1.5, 2, 3] as const;

function appearance(mode: "light" | "dark", scale = 1): ThemeAppearanceProfile {
  return { ...createDefaultThemeDefinition().appearances[mode], typographyScale: scale };
}

function roleSize(profile: ThemeAppearanceProfile, id: TypographyRoleId): string {
  const role = resolveRole(profile, id);
  if (!role) throw new Error(`Missing ${id}`);
  return effectiveFontSize(role.size, profile.typographyScale);
}

describe("typography role consumption", () => {
  it("resolves every role, follows inheritance to the ancestor, and falls back when a role is absent", () => {
    const light = appearance("light");
    for (const id of TYPOGRAPHY_ROLE_IDS) {
      expect(resolveRole(light, id)?.id).toBeTruthy();
      expect(light.roles[id]).toBeTruthy();
    }
    const input = resolveRole(light, "input-text");
    expect(input?.id).toBe("primary-content-text");
    expect(input?.size).toBe("md");
    const label = resolveRole(light, "form-label-text");
    expect(label?.id).toBe("form-label-text");
    expect(label?.size).toBe("md");
    expect(label?.fontWeight).toBe(500);

    const drifted: ThemeAppearanceProfile = {
      ...light,
      roles: {
        ...light.roles,
        "input-text": { ...light.roles["input-text"], size: "xl" }
      }
    };
    expect(roleSize(drifted, "input-text")).toBe(effectiveFontSize("md", 1));

    const missing = {
      ...light,
      roles: { ...light.roles }
    };
    delete (missing.roles as Partial<typeof missing.roles>)["input-text"];
    expect(resolveRole(missing, "input-text")).toBeNull();
  });

  it("publishes the same role sizes for light and dark and keeps admin and cms roots apart", () => {
    const light = appearance("light", 1.5);
    const dark = appearance("dark", 1.5);
    render(
      <ThemeProvider context="admin" appearance={light}>
        <Input aria-label="Admin field" value="" />
        <ThemeProvider context="cms" appearance={dark}>
          <Input aria-label="CMS field" value="" />
        </ThemeProvider>
      </ThemeProvider>
    );
    const admin = document.querySelector("[data-theme='admin']");
    const cms = document.querySelector("[data-theme='cms']");
    expect(admin).toBeTruthy();
    expect(cms).toBeTruthy();
    expect(admin?.getAttribute("style")).toContain(`--eaos-role-input-text-size: ${roleSize(light, "input-text")}`);
    expect(cms?.getAttribute("style")).toContain(`--eaos-role-input-text-size: ${roleSize(dark, "input-text")}`);
    expect(admin?.getAttribute("style")).not.toContain("--eaos-role-input-text-size: 9rem");
    expect(document.querySelectorAll("[data-theme='admin']")).toHaveLength(1);
    expect(document.querySelectorAll("[data-theme='cms']")).toHaveLength(1);
  });

  it("does not let a nested provider inherit another context's role sizes", () => {
    render(
      <ThemeProvider context="admin" appearance={appearance("light", 1.5)}>
        <ThemeProvider context="cms" typographyScale={1}>
          <Input aria-label="Nested" value="" />
        </ThemeProvider>
      </ThemeProvider>
    );
    const cms = document.querySelector("[data-theme='cms']");
    expect(cms?.getAttribute("style")).toContain("--eaos-type-scale: 1");
    expect(cms?.getAttribute("style")).toContain("--eaos-role-input-text-size: 1rem");
    expect(cms?.getAttribute("style")).not.toContain("--eaos-role-input-text-size: 1.5rem");
    const admin = document.querySelector("[data-theme='admin']");
    expect(admin?.getAttribute("style")).toContain("--eaos-role-input-text-size: 1.5rem");
  });

  it("scales font size only and leaves the other role metrics unchanged", () => {
    for (const scale of scales) {
      const profile = appearance("light", scale);
      const { unmount } = render(
        <ThemeProvider context="admin" appearance={profile}>
          <span>Scale</span>
        </ThemeProvider>
      );
      const root = document.querySelector("[data-theme='admin']");
      const style = root?.getAttribute("style") ?? "";
      expect(style).toContain(`--eaos-type-scale: ${scale}`);
      expect(style).toContain(`--eaos-role-input-text-size: ${effectiveFontSize("md", scale)}`);
      expect(style).toContain(`--eaos-role-form-label-text-size: ${effectiveFontSize("md", scale)}`);
      expect(style).toContain(`--eaos-role-page-header-text-size: ${effectiveFontSize("xl", scale)}`);
      expect(style).toContain(`--eaos-role-button-text-size: ${effectiveFontSize("sm", scale)}`);
      expect(style).toContain(`--eaos-role-table-header-text-size: ${effectiveFontSize("sm", scale)}`);
      expect(style).toContain(`--eaos-role-table-cell-text-size: ${effectiveFontSize("md", scale)}`);
      expect(style).toContain(`--eaos-role-tab-text-size: ${effectiveFontSize("md", scale)}`);
      expect(style).toContain(`--eaos-role-navigation-text-size: ${effectiveFontSize("md", scale)}`);
      expect(style).toContain("--eaos-role-input-text-line-height: 1.5");
      expect(style).toContain("--eaos-role-input-text-weight: 400");
      expect(style).toContain("--eaos-role-form-label-text-weight: 500");
      expect(style).toContain("--eaos-role-input-text-spacing: 0em");
      expect(style).toContain("--eaos-role-input-text-transform: none");
      expect(style).toContain("--eaos-role-button-text-line-height: 1.4");
      expect(effectiveLineHeight(1.5, scale)).toBe(1.5);
      expect(effectiveLineHeight("1.5rem", scale)).toBe(`${Math.round(1.5 * scale * 1000) / 1000}rem`);
      if (scale === 1) {
        expect(style).toContain(`--eaos-role-input-text-size: ${ROLE_SIZE_REM.md}rem`);
        expect(style).toContain(`--eaos-role-form-label-text-size: ${ROLE_SIZE_REM.md}rem`);
      }
      unmount();
    }
  });

  it("points shared controls at their roles and falls back to body type without an appearance", () => {
    render(
      <ThemeProvider context="admin" appearance={appearance("light", 1.5)}>
        <Label htmlFor="name">Name</Label>
        <Input id="name" value="Harbor" />
        <Button type="button">Save</Button>
        <DataTable
          label="Applications"
          data={[{ id: "one", name: "Harbor" }]}
          getRowId={(row) => row.id}
          columns={[{ id: "name", header: "Name", accessor: (row) => row.name }]}
        />
        <nav>Navigation sample</nav>
      </ThemeProvider>
    );
    expect(screen.getByText("Name", { selector: "label" }).getAttribute("style")).toContain("--eaos-role-form-label-text-size");
    expect(document.getElementById("name")?.getAttribute("style")).toContain("--eaos-role-input-text-size");
    expect(screen.getByRole("button", { name: "Save" }).getAttribute("style")).toContain("--eaos-button-text-size");
    expect(screen.getByRole("columnheader", { name: "Name" }).getAttribute("style")).toContain("--eaos-role-table-header-text-size");
    expect(screen.getByRole("cell", { name: "Harbor" }).getAttribute("style")).toContain("--eaos-role-table-cell-text-size");
    expect(screen.getByRole("navigation", { name: "Pagination" }).getAttribute("style")).toContain("--eaos-role-caption-text-size");
    expect(document.querySelector("[data-theme='admin'] style")?.textContent).toContain("placeholder-text-size");
  });

  it("uses the body variable when the provider has no appearance", () => {
    render(
      <ThemeProvider context="admin" typographyScale={1.5}>
        <Input aria-label="Plain" value="" />
      </ThemeProvider>
    );
    const input = screen.getByLabelText("Plain");
    expect(input.getAttribute("style")).toContain("var(--eaos-role-input-text-size, var(--eaos-font-body, 1rem))");
    const root = document.querySelector("[data-theme='admin']");
    expect(root?.getAttribute("style")).toContain("--eaos-font-body: 1.5rem");
    expect(root?.getAttribute("style")).toContain("--eaos-role-input-text-size: 1.5rem");
    expect(root?.getAttribute("style")).toContain("--eaos-role-form-label-text-weight: inherit");
  });

  it("keeps shell geometry independent of the typography scale", () => {
    const shellPath = [
      resolve(process.cwd(), "../../../shared/frontend/ui/src/universal-admin-shell.css"),
      resolve(process.cwd(), "src/shared/frontend/ui/src/universal-admin-shell.css")
    ].find((candidate) => existsSync(candidate));
    const pagePath = [
      resolve(process.cwd(), "src/layout/admin-layout.css"),
      resolve(process.cwd(), "src/clients/web/druchi-studio/src/layout/admin-layout.css")
    ].find((candidate) => existsSync(candidate));
    if (!shellPath || !pagePath) throw new Error("Missing shell or page CSS");
    const shell = readFileSync(shellPath, "utf8");
    const page = readFileSync(pagePath, "utf8");
    expect(shell).toContain("flex: 0 0 48px");
    expect(shell).toContain("height: 48px");
    expect(shell).toContain("height: 32px");
    expect(shell).toContain("flex: 0 0 28px");
    expect(shell).toContain("height: 28px");
    expect(shell).toContain("width: 320px");
    expect(shell).toContain("100dvh");
    expect(shell).toContain("var(--eaos-role-navigation-text-size");
    expect(shell).toContain("var(--eaos-role-placeholder-text-size");
    expect(page).toContain("var(--eaos-role-section-description-text-size");
    expect(page).not.toContain("flex: 0 0 48px");
    expect(shell).not.toMatch(/width:\s*calc\([^)]*eaos-type-scale/);
    expect(shell).not.toMatch(/height:\s*calc\([^)]*eaos-type-scale/);
    expect(page).not.toMatch(/width:\s*calc\([^)]*eaos-type-scale/);
    expect(page).not.toMatch(/height:\s*calc\([^)]*eaos-type-scale/);
  });
});
