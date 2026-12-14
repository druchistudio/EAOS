import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { effectiveFontSize, resolveRoleStyle } from "@eaos/design-tokens";
import { Button, ThemeProvider, BUTTON_COMPATIBILITY } from "@eaos/ui";
import { createDefaultThemeDefinition } from "@eaos/ui/treatment";

const geometry = { width: "0px", height: "0px", padding: "0px", borderWidth: "0px", radius: "0px" };
const color = (value: string) => ({ kind: "color" as const, value });

describe("Button semantic color and button-text role", () => {
  it("maps every variant to a semantic variable and keeps the public size API", () => {
    const { rerender } = render(<Button variant="default" size="sm">Save</Button>);
    const expected = {
      default: ["var(--color-primary)", "var(--color-primary-foreground)"],
      secondary: ["var(--color-secondary)", "var(--color-secondary-foreground)"],
      outline: ["var(--color-background)", "inherit"],
      ghost: ["transparent", "inherit"],
      success: ["var(--color-success)", "var(--color-success-foreground)"],
      danger: ["var(--color-danger)", "var(--color-danger-foreground)"]
    } as const;
    for (const [variant, [background, foreground]] of Object.entries(expected)) {
      for (const size of ["sm", "md", "lg"] as const) {
        rerender(<Button variant={variant as keyof typeof expected} size={size} className="consumer-extra">Save</Button>);
        const button = screen.getByRole("button", { name: "Save" });
        expect(button.getAttribute("data-variant")).toBe(variant);
        expect(button.getAttribute("data-size")).toBe(size);
        expect(button.className).toContain("consumer-extra");
        expect(button.style.getPropertyValue("--eaos-button-background")).toBe(background);
        expect(button.style.getPropertyValue("--eaos-button-foreground")).toBe(foreground);
        expect(button.className).not.toMatch(/#[0-9a-f]{3,8}/i);
        expect(button.style.fontSize).toBe("var(--eaos-button-text-size, 0.875rem)");
        expect(button.style.fontWeight).toBe("var(--eaos-button-text-weight, 500)");
      }
    }
    const outline = screen.getByRole("button", { name: "Save" });
    rerender(<Button variant="outline">Save</Button>);
    expect(screen.getByRole("button", { name: "Save" }).style.getPropertyValue("--eaos-button-border")).toBe("var(--color-input)");
    expect(outline).toBeTruthy();
  });

  it("resolves admin and cms colors through ThemeProvider without a hardcoded palette", () => {
    render(
      <>
        <ThemeProvider context="admin" contextOverrides={{ "color.primary": color("#112233"), "color.primaryForeground": color("#fefefe") }}>
          <Button>Admin</Button>
        </ThemeProvider>
        <ThemeProvider context="cms" contextOverrides={{ "color.primary": color("#445566"), "color.primaryForeground": color("#fafafa") }}>
          <Button>CMS</Button>
        </ThemeProvider>
      </>
    );
    const admin = themedRoot("admin");
    const cms = themedRoot("cms");
    const adminButton = screen.getByRole("button", { name: "Admin" });
    const cmsButton = screen.getByRole("button", { name: "CMS" });
    expect(admin.style.getPropertyValue("--color-primary").trim()).toBe("#112233");
    expect(admin.style.getPropertyValue("--color-primary-foreground").trim()).toBe("#fefefe");
    expect(cms.style.getPropertyValue("--color-primary").trim()).toBe("#445566");
    expect(cms.style.getPropertyValue("--color-primary-foreground").trim()).toBe("#fafafa");
    expect(adminButton.style.getPropertyValue("--eaos-button-background")).toBe("var(--color-primary)");
    expect(adminButton.style.getPropertyValue("--eaos-button-foreground")).toBe("var(--color-primary-foreground)");
    expect(adminButton.style.getPropertyValue("--tw-ring-color")).toBe("var(--color-focus, currentColor)");
    expect(cmsButton.style.getPropertyValue("--eaos-button-background")).toBe("var(--color-primary)");
    expect(admin.contains(adminButton)).toBe(true);
    expect(cms.contains(cmsButton)).toBe(true);
    expect(admin.contains(cmsButton)).toBe(false);
  });

  it("uses the button-text role and lets typographyScale change only that text size", () => {
    const appearance = createDefaultThemeDefinition().appearances.light;
    const role = resolveRoleStyle(appearance, "button-text", geometry);
    render(
      <>
        <ThemeProvider context="admin" typographyScale={1}>
          <Button size="sm">Small</Button>
          <Button size="lg">Large</Button>
        </ThemeProvider>
        <ThemeProvider context="cms" typographyScale={1.6}>
          <Button>Scaled</Button>
        </ThemeProvider>
        <ThemeProvider context="admin" appearance={{ ...appearance, typographyScale: 2 }}>
          <Button>Profile</Button>
        </ThemeProvider>
      </>
    );
    const admin = themedRoot("admin");
    const cms = document.querySelectorAll("[data-theme='cms']")[0];
    const profile = document.querySelectorAll("[data-theme='admin']")[1];
    if (!(cms instanceof HTMLElement) || !(profile instanceof HTMLElement)) throw new Error("Missing theme root");
    expect(admin.style.getPropertyValue("--eaos-button-text-size").trim()).toBe(effectiveFontSize("sm", 1));
    expect(admin.style.getPropertyValue("--eaos-button-text-weight").trim()).toBe("500");
    expect(admin.style.getPropertyValue("--eaos-button-text-line-height").trim()).toBe("1.4");
    expect(cms.style.getPropertyValue("--eaos-button-text-size").trim()).toBe(effectiveFontSize("sm", 1.6));
    expect(screen.getByRole("button", { name: "Small" }).style.fontSize).toBe(screen.getByRole("button", { name: "Large" }).style.fontSize);
    expect(screen.getByRole("button", { name: "Small" }).className).toContain("min-h-8");
    expect(screen.getByRole("button", { name: "Large" }).className).toContain("min-h-10");
    expect(role?.fontSize).toBe("0.875rem");
    expect(profile.style.getPropertyValue("--eaos-button-text-size").trim()).toBe(effectiveFontSize("sm", 2));
    expect(profile.style.getPropertyValue("--eaos-button-text-family").trim()).toBe(role?.fontFamily);
    expect(profile.style.getPropertyValue("--eaos-button-text-weight").trim()).toBe(String(role?.fontWeight));
  });

  it("keeps disabled, focus-visible, and click behavior", async () => {
    const user = userEvent.setup();
    const onClick = vi.fn();
    render(
      <>
        <Button disabled onClick={onClick}>Disabled</Button>
        <Button onClick={onClick}>Enabled</Button>
      </>
    );
    const disabled = screen.getByRole("button", { name: "Disabled" });
    const enabled = screen.getByRole("button", { name: "Enabled" });
    expect(disabled.className).toContain("disabled:pointer-events-none");
    expect(enabled.className).toContain("focus-visible:ring-2");
    expect(BUTTON_COMPATIBILITY.defaults).toEqual({ variant: "default", size: "md", type: "button" });
    await user.click(disabled);
    await user.click(enabled);
    expect(onClick).toHaveBeenCalledTimes(1);
  });
});

function themedRoot(context: "admin" | "cms"): HTMLElement {
  const root = document.querySelector(`[data-theme="${context}"]`);
  if (!(root instanceof HTMLElement)) throw new Error(`Missing ${context} root`);
  return root;
}
