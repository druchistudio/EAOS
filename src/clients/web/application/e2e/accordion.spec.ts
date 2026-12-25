import { expect, test } from "@playwright/test";
import { openHarness } from "./helpers";

test.describe("Accordion", () => {
  test.beforeEach(async ({ page }) => {
    await openHarness(page);
  });

  test("toggles a single uncontrolled item with Enter and Space", async ({ page }) => {
    const details = page.getByRole("button", { name: "Details" });
    const history = page.getByRole("button", { name: "History" });
    await expect(details).toHaveAttribute("aria-expanded", "true");
    await expect(page.getByRole("region", { name: "Details" })).toBeVisible();
    await history.focus();
    await page.keyboard.press("Enter");
    await expect(history).toHaveAttribute("aria-expanded", "true");
    await expect(details).toHaveAttribute("aria-expanded", "false");
    await expect(page.getByText("More information about this record.")).toBeHidden();
    await history.press(" ");
    await expect(history).toHaveAttribute("aria-expanded", "false");
  });

  test("allows multiple expansion", async ({ page }) => {
    const one = page.getByRole("button", { name: "Multiple one" });
    const two = page.getByRole("button", { name: "Multiple two" });
    await expect(one).toHaveAttribute("aria-expanded", "true");
    await two.click();
    await expect(one).toHaveAttribute("aria-expanded", "true");
    await expect(two).toHaveAttribute("aria-expanded", "true");
    await one.click();
    await expect(one).toHaveAttribute("aria-expanded", "false");
    await expect(two).toHaveAttribute("aria-expanded", "true");
  });

  test("honours controlled value changes", async ({ page }) => {
    const trigger = page.getByRole("button", { name: "Controlled item" });
    await expect(trigger).toHaveAttribute("aria-expanded", "false");
    await trigger.click();
    await expect(trigger).toHaveAttribute("aria-expanded", "true");
    await expect(page.getByText("Controlled accordion content")).toBeVisible();
  });

  test("keeps wrapped and nested composition accessible", async ({ page }) => {
    const wrapped = page.getByRole("button", { name: "Wrapped trigger" });
    await expect(wrapped).toHaveAttribute("aria-expanded", "false");
    await wrapped.click();
    await expect(wrapped).toHaveAttribute("aria-expanded", "true");
    await expect(page.getByText("Wrapped composition content")).toBeVisible();

    await page.getByRole("button", { name: "Nested parent" }).click();
    const child = page.getByRole("button", { name: "Nested child" });
    await child.click();
    await expect(child).toHaveAttribute("aria-expanded", "true");
    await expect(page.getByText("Nested child content")).toBeVisible();
  });
});
