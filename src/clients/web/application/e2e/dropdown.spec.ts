import { expect, test } from "@playwright/test";
import { openHarness } from "./helpers";

test.describe("DropdownMenu", () => {
  test.beforeEach(async ({ page }) => {
    await openHarness(page);
  });

  test("opens, focuses the first enabled item, and exposes menu semantics", async ({ page }) => {
    const trigger = page.locator("summary").filter({ hasText: "Actions" });
    await trigger.click();
    const menu = page.getByRole("menu");
    await expect(menu).toBeVisible();
    await expect(page.getByRole("menuitem", { name: "Rename" })).toBeFocused();
    await expect(trigger).toHaveAttribute("aria-haspopup", "menu");
    await expect(trigger).toHaveAttribute("aria-expanded", "true");
  });

  test("moves with arrows, Home, and End, skipping disabled items", async ({ page }) => {
    await page.locator("summary").filter({ hasText: "Actions" }).click();
    await expect(page.getByRole("menuitem", { name: "Rename" })).toBeFocused();
    await page.keyboard.press("ArrowDown");
    await expect(page.getByRole("menuitem", { name: "Delete" })).toBeFocused();
    await page.keyboard.press("ArrowDown");
    await expect(page.getByRole("menuitem", { name: "Rename" })).toBeFocused();
    await page.keyboard.press("End");
    await expect(page.getByRole("menuitem", { name: "Delete" })).toBeFocused();
    await page.keyboard.press("Home");
    await expect(page.getByRole("menuitem", { name: "Rename" })).toBeFocused();
    await page.keyboard.press("ArrowUp");
    await expect(page.getByRole("menuitem", { name: "Delete" })).toBeFocused();
  });

  test("activates with Enter and Space and restores trigger focus on Escape", async ({ page }) => {
    const trigger = page.locator("summary").filter({ hasText: "Actions" });
    await trigger.click();
    await page.keyboard.press("Enter");
    await expect(page.getByTestId("dropdown-selection")).toHaveText("selected:rename");
    await expect(page.getByRole("menu")).toHaveCount(0);
    await trigger.click();
    await page.keyboard.press("ArrowDown");
    await page.keyboard.press(" ");
    await expect(page.getByTestId("dropdown-selection")).toHaveText("selected:delete");
    await trigger.click();
    await page.keyboard.press("Escape");
    await expect(page.getByRole("menu")).toHaveCount(0);
    await expect(trigger).toBeFocused();
  });

  test("dismisses on outside click", async ({ page }) => {
    await page.locator("summary").filter({ hasText: "Actions" }).click();
    await expect(page.getByRole("menu")).toBeVisible();
    await page.getByRole("button", { name: "Outside target" }).click();
    await expect(page.getByRole("menu")).toHaveCount(0);
  });

  test("does not activate a disabled item", async ({ page }) => {
    await page.locator("summary").filter({ hasText: "Actions" }).click();
    const disabled = page.getByRole("menuitem", { name: "Archive" });
    await expect(disabled).toBeDisabled();
    await disabled.click({ force: true });
    await expect(page.getByTestId("dropdown-selection")).toHaveText("selected:none");
  });
});
