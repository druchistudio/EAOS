import { expect, test } from "@playwright/test";
import { focusedInside, openHarness } from "./helpers";

test.describe("AlertDialog", () => {
  test.beforeEach(async ({ page }) => {
    await openHarness(page);
  });

  test("exposes alertdialog semantics with title and description", async ({ page }) => {
    await page.getByRole("button", { name: "Delete record" }).click();
    const dialog = page.getByRole("alertdialog", { name: "Delete record" });
    await expect(dialog).toBeVisible();
    await expect(dialog).toHaveAccessibleDescription("This action cannot be undone.");
    expect(await focusedInside(page, "dialog[open]")).toBe(true);
  });

  test("confirms without invoking cancel", async ({ page }) => {
    await page.getByRole("button", { name: "Delete record" }).click();
    await page.getByRole("button", { name: "Delete", exact: true }).click();
    await expect(page.getByRole("alertdialog")).toHaveCount(0);
    await expect(page.getByTestId("alert-confirm-count")).toHaveText("confirm:1");
    await expect(page.getByTestId("alert-cancel-count")).toHaveText("cancel:0");
  });

  test("cancels exactly once from the cancel action", async ({ page }) => {
    await page.getByRole("button", { name: "Delete record" }).click();
    await page.getByRole("button", { name: "Keep record" }).click();
    await expect(page.getByRole("alertdialog")).toHaveCount(0);
    await expect(page.getByTestId("alert-cancel-count")).toHaveText("cancel:1");
    await expect(page.getByTestId("alert-confirm-count")).toHaveText("confirm:0");
  });

  test("cancels exactly once from Escape", async ({ page }) => {
    await page.getByRole("button", { name: "Delete record" }).click();
    await expect(page.getByRole("alertdialog", { name: "Delete record" })).toBeVisible();
    await page.keyboard.press("Escape");
    await expect(page.getByRole("alertdialog")).toHaveCount(0);
    await expect(page.getByTestId("alert-cancel-count")).toHaveText("cancel:1");
  });

  test("does not dismiss from a backdrop click", async ({ page }) => {
    await page.getByRole("button", { name: "Delete record" }).click();
    const dialog = page.getByRole("alertdialog", { name: "Delete record" });
    await expect(dialog).toBeVisible();
    await page.mouse.click(8, 8);
    await expect(dialog).toBeVisible();
    await expect(page.getByTestId("alert-cancel-count")).toHaveText("cancel:0");
  });
});
