import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { ThemeProvider, useTheme, type ThemeContextValue } from "@eaos/ui";
import type { ThemeContextName, TokenInputValue } from "@eaos/design-tokens";

const color = (value: string): TokenInputValue => ({ kind: "color", value });

const adminOverrides = {
  "color.primary": color("#2563eb"),
  "color.accent": color("#14b8a6"),
  "color.background": color("#f5f7fb"),
  "color.surface": color("#ffffff"),
  "color.focus": color("#2563eb")
};

const cmsOverrides = {
  "color.primary": color("#7c3aed"),
  "color.accent": color("#c2410c"),
  "color.background": color("#fdf4ff"),
  "color.surface": color("#fff7ed"),
  "color.focus": color("#7c3aed")
};

function Probe() {
  const theme = useTheme();
  return <span>{theme.context}:{theme.values["color.primary"]}</span>;
}

function variable(theme: ThemeContextName, name: string): string {
  const root = document.querySelector(`[data-theme="${theme}"]`);
  if (!(root instanceof HTMLElement)) throw new Error(`Missing ${theme} root`);
  return root.style.getPropertyValue(name).trim();
}

describe("Admin and CMS theme providers", () => {
  it("requires an explicit provider and does not fall back to either theme", () => {
    function Bare() {
      useTheme();
      return null;
    }
    expect(() => render(<Bare />)).toThrow(/does not fall back to the other theme/);
  });

  it("keeps admin and cms roots isolated, including when one is nested", () => {
    render(
      <ThemeProvider context="admin" contextOverrides={adminOverrides}>
        <Probe />
        <ThemeProvider context="cms" mode="preview" contextOverrides={cmsOverrides}>
          <Probe />
        </ThemeProvider>
      </ThemeProvider>
    );

    expect(screen.getByText("admin:#2563eb")).toBeTruthy();
    expect(screen.getByText("cms:#7c3aed")).toBeTruthy();
    expect(variable("admin", "--color-primary")).toBe("#2563eb");
    expect(variable("admin", "--color-accent")).toBe("#14b8a6");
    expect(variable("admin", "--color-background")).toBe("#f5f7fb");
    expect(variable("admin", "--color-surface")).toBe("#ffffff");
    expect(variable("admin", "--tw-ring-color")).toBe("#2563eb");
    expect(document.querySelector("[data-theme='admin'] style")?.textContent).toContain("#2563eb");
    expect(variable("cms", "--color-primary")).toBe("#7c3aed");
    expect(variable("cms", "--color-accent")).toBe("#c2410c");
    expect(variable("cms", "--color-background")).toBe("#fdf4ff");
    expect(variable("cms", "--color-surface")).toBe("#fff7ed");
    expect(variable("cms", "--tw-ring-color")).toBe("#7c3aed");
    expect(document.querySelector("[data-theme='cms'] style")?.textContent).toContain("#7c3aed");
    expect(document.querySelector("[data-theme='admin'] style")?.textContent).not.toContain("#7c3aed");
    expect(variable("admin", "--color-primary")).not.toBe(variable("cms", "--color-primary"));
    expect(variable("admin", "--eaos-type-scale")).toBe("1");
    expect(variable("cms", "--eaos-type-scale")).toBe("1");
    expect(variable("admin", "--eaos-font-body")).toBe("1rem");
    expect(document.querySelector("[data-theme='admin'] style")?.textContent).toContain("--eaos-font-body:1rem");
    expect(document.querySelector("[data-theme='cms'] style")?.textContent).toContain("prefers-reduced-motion: reduce");
    expect(document.querySelector("[data-theme='cms']")?.getAttribute("data-theme-mode")).toBe("preview");
  });

  it("uses the same variables for preview and applied input and ignores prototype storage", () => {
    localStorage.setItem("eaos.studio.themeTokens.prototype.v1", JSON.stringify({ primary: "#000000", accent: "#e7eefb" }));
    const { rerender } = render(
      <ThemeProvider context="cms" mode="preview" contextOverrides={cmsOverrides}>
        <Probe />
      </ThemeProvider>
    );
    const preview = variable("cms", "--color-accent");
    rerender(
      <ThemeProvider context="cms" mode="applied" contextOverrides={cmsOverrides}>
        <Probe />
      </ThemeProvider>
    );
    expect(variable("cms", "--color-accent")).toBe(preview);
    expect(variable("cms", "--color-accent")).toBe("#c2410c");
    expect(variable("cms", "--color-accent")).not.toBe("#e7eefb");
    localStorage.removeItem("eaos.studio.themeTokens.prototype.v1");
  });

  it("does not render children or foreign colors when resolution fails", () => {
    render(
      <>
        <ThemeProvider context="cms" contextOverrides={cmsOverrides}>
          <span>CMS present</span>
        </ThemeProvider>
        <ThemeProvider context={"tenant" as ThemeContextValue["context"]} contextOverrides={{ "color.primary": color("#111111") }}>
          <button type="button">Hidden</button>
        </ThemeProvider>
      </>
    );

    expect(screen.getByText("CMS present")).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Hidden" })).toBeNull();
    const invalid = document.querySelector("[data-theme-status='invalid']");
    expect(invalid?.getAttribute("data-theme")).toBe("tenant");
    expect(invalid?.textContent ?? "").not.toContain("#7c3aed");
    expect(invalid?.getAttribute("style")).toBeNull();
  });

  it("applies a different typography scale to each context without changing its colors", () => {
    render(
      <>
        <ThemeProvider context="admin" contextOverrides={adminOverrides} typographyScale={1}>
          <span>Admin scale</span>
        </ThemeProvider>
        <ThemeProvider context="cms" contextOverrides={cmsOverrides} typographyScale={1.6}>
          <span>CMS scale</span>
        </ThemeProvider>
      </>
    );

    expect(variable("admin", "--eaos-type-scale")).toBe("1");
    expect(variable("cms", "--eaos-type-scale")).toBe("1.6");
    expect(variable("admin", "--eaos-font-body")).toBe("1rem");
    expect(variable("cms", "--eaos-font-body")).toBe("1.6rem");
    expect(variable("admin", "--color-primary")).toBe("#2563eb");
    expect(variable("cms", "--color-primary")).toBe("#7c3aed");
    expect(document.querySelector("[data-theme='cms'] style")?.textContent).toContain("--eaos-font-body:1.6rem");
    expect(document.querySelector("[data-theme='admin'] style")?.textContent).not.toContain("1.6");
    expect(document.documentElement.style.fontSize).toBe("");
  });
});
