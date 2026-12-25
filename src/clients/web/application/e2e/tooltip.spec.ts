import { expect, test } from "@playwright/test";
import { openHarness } from "./helpers";

test.describe("Tooltip", () => {
  test.beforeEach(async ({ page }) => {
    await openHarness(page);
  });

  test("associates tooltip content with the trigger", async ({ page }) => {
    const trigger = page.getByRole("button", { name: "Save draft" });
    const describedBy = await trigger.getAttribute("aria-describedby");
    expect(describedBy).toBeTruthy();
    const tooltip = page.locator(`[id="${describedBy!.split(" ")[0]}"]`);
    await expect(tooltip).toHaveAttribute("role", "tooltip");
    await expect(tooltip).toHaveText("Saves the current draft");
  });

  test("shows on keyboard focus and hides when focus leaves", async ({ page }) => {
    await page.getByRole("button", { name: "Before tooltip" }).focus();
    await page.keyboard.press("Tab");
    const trigger = page.getByRole("button", { name: "Save draft" });
    await expect(trigger).toBeFocused();
    const tooltip = page.getByRole("tooltip", { name: "Saves the current draft" }).or(page.locator(".eaos-tooltip__content").filter({ hasText: "Saves the current draft" }));
    await expect(tooltip).toBeVisible();
    await page.keyboard.press("Tab");
    await expect(page.getByText("Focusable help")).toBeFocused();
    await expect(tooltip).toBeHidden();
  });

  test("does not trap keyboard navigation", async ({ page }) => {
    await page.getByRole("button", { name: "Save draft" }).focus();
    await page.keyboard.press("Shift+Tab");
    await expect(page.getByRole("button", { name: "Before tooltip" })).toBeFocused();
    await page.keyboard.press("Tab");
    await expect(page.getByRole("button", { name: "Save draft" })).toBeFocused();
    await page.keyboard.press("Tab");
    await expect(page.getByText("Focusable help")).toBeFocused();
  });

  test("shows on pointer hover", async ({ page }) => {
    const tooltip = page.locator(".eaos-tooltip__content").filter({ hasText: "Saves the current draft" });
    await expect(tooltip).toBeHidden();
    await page.getByRole("button", { name: "Save draft" }).hover();
    await expect(tooltip).toBeVisible();
    await page.getByRole("button", { name: "After tooltip" }).hover();
    await expect(tooltip).toBeHidden();
  });
});
