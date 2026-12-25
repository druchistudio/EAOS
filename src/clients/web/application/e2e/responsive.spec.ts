import { expect, test } from "@playwright/test";
import { openHarness } from "./helpers";

const viewports = [
  { name: "desktop", width: 1440, height: 900 },
  { name: "tablet", width: 768, height: 1024 },
  { name: "mobile", width: 390, height: 844 }
] as const;

for (const viewport of viewports) {
  test.describe(`${viewport.name} ${viewport.width}x${viewport.height}`, () => {
    test.use({ viewport: { width: viewport.width, height: viewport.height } });

    test("dialog fits the viewport and remains operable", async ({ page }) => {
      await openHarness(page);
      await page.getByRole("button", { name: "Open preferences" }).click();
      const dialog = page.getByRole("dialog", { name: "Preferences" });
      await expect(dialog).toBeVisible();
      const box = await dialog.boundingBox();
      expect(box).toBeTruthy();
      expect(box!.width).toBeLessThanOrEqual(viewport.width);
      expect(box!.x).toBeGreaterThanOrEqual(0);
      await page.getByRole("button", { name: "Save preferences" }).click();
      await expect(dialog).toBeHidden();
    });

    test("alert dialog actions remain visible", async ({ page }) => {
      await openHarness(page);
      await page.getByRole("button", { name: "Delete record" }).click();
      await expect(page.getByRole("alertdialog", { name: "Delete record" })).toBeVisible();
      await expect(page.getByRole("button", { name: "Keep record" })).toBeVisible();
      await expect(page.getByRole("button", { name: "Delete", exact: true })).toBeVisible();
    });

    test("tooltip, dropdown, tabs, and accordion remain usable", async ({ page }) => {
      await openHarness(page);
      await page.getByRole("button", { name: "Save draft" }).hover();
      await expect(page.locator(".eaos-tooltip__content").filter({ hasText: "Saves the current draft" })).toBeVisible();

      await page.locator("summary").filter({ hasText: "Actions" }).click();
      const menu = page.getByRole("menu");
      await expect(menu).toBeVisible();
      const menuBox = await menu.boundingBox();
      expect(menuBox).toBeTruthy();
      expect(menuBox!.x).toBeGreaterThanOrEqual(-1);
      await page.keyboard.press("Escape");

      await page.getByRole("tab", { name: "Security" }).click();
      await expect(page.getByRole("tabpanel", { name: "Security" })).toBeVisible();

      await page.getByRole("button", { name: "History" }).click();
      await expect(page.getByText("Recent changes appear here.")).toBeVisible();
    });

    test("focused controls show a visible outline", async ({ page }) => {
      await openHarness(page);
      const trigger = page.getByRole("tab", { name: "Account" });
      await trigger.focus();
      await page.keyboard.press("Tab");
      await page.keyboard.press("Shift+Tab");
      await expect(trigger).toBeFocused();
      const outline = await trigger.evaluate((node) => {
        const style = getComputedStyle(node);
        return { width: style.outlineWidth, style: style.outlineStyle };
      });
      expect(outline.style).not.toBe("none");
      expect(Number.parseFloat(outline.width)).toBeGreaterThan(0);
    });
  });
}

test("light and dark themes keep dialog text readable", async ({ page }) => {
  for (const theme of ["light", "dark"] as const) {
    await openHarness(page, theme);
    await page.getByRole("button", { name: "Open preferences" }).click();
    const colors = await page.getByRole("dialog", { name: "Preferences" }).evaluate((node) => {
      const style = getComputedStyle(node);
      return { color: style.color, background: style.backgroundColor };
    });
    expect(colors.color).not.toBe(colors.background);
    await page.keyboard.press("Escape");
  }
});
