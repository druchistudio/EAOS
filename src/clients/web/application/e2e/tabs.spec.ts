import { expect, test } from "@playwright/test";
import { openHarness } from "./helpers";

test.describe("Tabs", () => {
  test.beforeEach(async ({ page }) => {
    await openHarness(page);
  });

  test("associates the selected tab with its panel and keeps instance IDs unique", async ({ page }) => {
    const account = page.getByRole("tab", { name: "Account" });
    const alpha = page.getByRole("tab", { name: "Alpha" });
    await expect(account).toHaveAttribute("aria-selected", "true");
    const panelId = await account.getAttribute("aria-controls");
    expect(panelId).toBeTruthy();
    await expect(page.locator(`#${panelId}`)).toHaveText("Account panel");
    expect(await account.getAttribute("id")).not.toBe(await alpha.getAttribute("id"));
    expect(panelId).not.toBe(await alpha.getAttribute("aria-controls"));
  });

  test("moves horizontally with arrows, Home, and End", async ({ page }) => {
    const account = page.getByRole("tab", { name: "Account" });
    await account.focus();
    await page.keyboard.press("ArrowRight");
    await expect(page.getByRole("tab", { name: "Security" })).toBeFocused();
    await expect(page.getByRole("tab", { name: "Security" })).toHaveAttribute("aria-selected", "true");
    await expect(page.getByRole("tabpanel", { name: "Security" })).toHaveText("Security panel");
    await page.keyboard.press("End");
    await expect(page.getByRole("tab", { name: "Notifications" })).toBeFocused();
    await page.keyboard.press("Home");
    await expect(account).toBeFocused();
    await page.keyboard.press("ArrowLeft");
    await expect(page.getByRole("tab", { name: "Notifications" })).toBeFocused();
  });

  test("moves vertically with ArrowDown and ArrowUp", async ({ page }) => {
    const one = page.getByRole("tab", { name: "One" });
    await one.focus();
    await page.keyboard.press("ArrowDown");
    await expect(page.getByRole("tab", { name: "Two" })).toBeFocused();
    await expect(page.getByRole("tabpanel", { name: "Two" })).toHaveText("Second vertical panel");
    await page.keyboard.press("ArrowUp");
    await expect(one).toBeFocused();
    await page.keyboard.press("End");
    await expect(page.getByRole("tab", { name: "Three" })).toBeFocused();
  });
});
