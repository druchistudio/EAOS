import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { Button } from "@eaos/ui";
import ButtonPreview from "./ButtonPreview";

describe("Button preview", () => {
  it("renders the public Button variants and sizes", () => {
    render(<ButtonPreview />);

    expect(Button).toEqual(expect.any(Function));
    for (const [variant, label] of [
      ["default", "Default"],
      ["secondary", "Secondary"],
      ["outline", "Outline"],
      ["ghost", "Ghost"]
    ] as const) {
      const button = screen.getByRole("button", { name: label });
      expect(button.getAttribute("data-variant")).toBe(variant);
      expect(button.getAttribute("data-size")).toBe("md");
      expect(button.className).toContain("focus-visible:ring-2");
    }

    expect(screen.getByRole("button", { name: "Medium" }).className.split(/\s+/)).toContain("min-h-9");
    expect(screen.getByRole("button", { name: "Small" }).getAttribute("data-size")).toBe("sm");
    expect(screen.getByRole("button", { name: "Medium" }).getAttribute("data-size")).toBe("md");
    expect(screen.getByRole("button", { name: "Large" }).getAttribute("data-size")).toBe("lg");
    for (const label of ["Small", "Medium", "Large"]) {
      expect(screen.getByRole("button", { name: label }).getAttribute("data-variant")).toBe("default");
    }
  });

  it("updates the click count and ignores the disabled button", async () => {
    const user = userEvent.setup();
    render(<ButtonPreview />);
    const disabled = screen.getByRole("button", { name: "Disabled" });
    expect(disabled.hasAttribute("disabled")).toBe(true);

    await user.click(disabled);
    expect(screen.getByText("Clicks: 0")).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "Count clicks" }));
    expect(screen.getByText("Clicks: 1")).toBeTruthy();
  });

  it("moves keyboard focus onto a Button that keeps the focus-visible class", async () => {
    const user = userEvent.setup();
    render(<ButtonPreview />);
    await user.tab();
    const focused = document.activeElement;
    expect(focused).toBe(screen.getByRole("button", { name: "Default" }));
    expect(focused?.className).toContain("focus-visible:ring-2");
  });

  it("renders the same public Button in isolated admin and cms roots", () => {
    render(<ButtonPreview />);
    expect(screen.getByRole("heading", { name: "Button Preview" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Default" }).className).toContain("bg-primary");

    const admin = themedRoot("admin");
    const cms = themedRoot("cms");
    const adminButton = screen.getByRole("button", { name: "Admin primary" });
    const cmsButton = screen.getByRole("button", { name: "CMS primary" });

    expect(adminButton.tagName).toBe("BUTTON");
    expect(cmsButton.tagName).toBe("BUTTON");
    expect(adminButton.getAttribute("data-variant")).toBe("default");
    expect(cmsButton.getAttribute("data-variant")).toBe("default");
    expect(adminButton.className).toContain("bg-primary");
    expect(adminButton.className).toContain("focus-visible:ring-2");
    expect(cmsButton.className).toContain("focus-visible:ring-2");
    expect(admin.contains(adminButton)).toBe(true);
    expect(cms.contains(cmsButton)).toBe(true);
    expect(admin.contains(cmsButton)).toBe(false);

    expect(admin.style.getPropertyValue("--color-primary").trim()).toBe("#2563eb");
    expect(admin.style.getPropertyValue("--color-accent").trim()).toBe("#14b8a6");
    expect(admin.style.getPropertyValue("--color-background").trim()).toBe("#f5f7fb");
    expect(admin.style.getPropertyValue("--color-surface").trim()).toBe("#ffffff");
    expect(admin.style.getPropertyValue("--tw-ring-color").trim()).toBe("#2563eb");
    expect(cms.style.getPropertyValue("--color-primary").trim()).toBe("#7c3aed");
    expect(cms.style.getPropertyValue("--color-accent").trim()).toBe("#c2410c");
    expect(cms.style.getPropertyValue("--color-background").trim()).toBe("#fdf4ff");
    expect(cms.style.getPropertyValue("--color-surface").trim()).toBe("#fff7ed");
    expect(cms.style.getPropertyValue("--tw-ring-color").trim()).toBe("#7c3aed");
    expect(screen.getByText("Accent #14b8a6")).toBeTruthy();
    expect(screen.getByText("Accent #c2410c")).toBeTruthy();
    expect(screen.getByText("Surface #ffffff")).toBeTruthy();
    expect(screen.getByText("Surface #fff7ed")).toBeTruthy();
    expect(admin.style.getPropertyValue("--eaos-type-scale").trim()).toBe("1");
    expect(cms.style.getPropertyValue("--eaos-type-scale").trim()).toBe("1");
  });

  it("shows all eight scales from the provider, with admin and cms able to differ", () => {
    render(<ButtonPreview />);
    for (const id of ["xxs", "xs", "sm", "md", "lg", "xl", "xxl", "xxxl"]) {
      expect(screen.getByRole("button", { name: `Admin ${id}` })).toBeTruthy();
      expect(screen.getByRole("button", { name: `CMS ${id}` })).toBeTruthy();
    }

    const adminLarge = scaleRoot("admin", "xxxl");
    const cmsSmall = scaleRoot("cms", "xxs");
    expect(adminLarge.style.getPropertyValue("--eaos-type-scale").trim()).toBe("1.6");
    expect(cmsSmall.style.getPropertyValue("--eaos-type-scale").trim()).toBe("0.8");
    expect(adminLarge.textContent).toContain("Active scale 1.6");
    expect(cmsSmall.textContent).toContain("Active scale 0.8");
    expect(adminLarge.querySelector("style")?.textContent).toContain("calc(1rem * var(--eaos-type-scale))");
  });
});

function scaleRoot(context: "admin" | "cms", id: string): HTMLElement {
  const sample = document.querySelector(`[data-scale-context="${context}"] [data-scale-sample="${id}"]`);
  const root = sample?.closest("[data-theme]");
  if (!(root instanceof HTMLElement)) throw new Error(`Missing ${context} ${id} scale root`);
  return root;
}

function themedRoot(context: "admin" | "cms"): HTMLElement {
  const root = document.querySelector(`[data-theme="${context}"]`);
  if (!(root instanceof HTMLElement)) throw new Error(`Missing ${context} root`);
  return root;
}
