import { expect, test } from "@playwright/test";
import { expectNoSeriousAxeViolations, openHarness } from "./helpers";

test.describe("axe-core scans", () => {
  test("closed harness has no serious WCAG violations", async ({ page }) => {
    await openHarness(page);
    await expectNoSeriousAxeViolations(page);
  });

  test("open dialog has no serious WCAG violations", async ({ page }) => {
    await openHarness(page);
    await page.getByRole("button", { name: "Open preferences" }).click();
    await expect(page.getByRole("dialog", { name: "Preferences" })).toBeVisible();
    await expectNoSeriousAxeViolations(page);
  });

  test("open alert dialog has no serious WCAG violations", async ({ page }) => {
    await openHarness(page);
    await page.getByRole("button", { name: "Delete record" }).click();
    await expect(page.getByRole("alertdialog", { name: "Delete record" })).toBeVisible();
    await expectNoSeriousAxeViolations(page);
  });

  test("visible tooltip has no serious WCAG violations", async ({ page }) => {
    await openHarness(page);
    await page.getByRole("button", { name: "Save draft" }).focus();
    await expect(page.locator(".eaos-tooltip__content").filter({ hasText: "Saves the current draft" })).toBeVisible();
    await expectNoSeriousAxeViolations(page);
  });

  test("open dropdown has no serious WCAG violations", async ({ page }) => {
    await openHarness(page);
    await page.locator("summary").filter({ hasText: "Actions" }).click();
    await expect(page.getByRole("menu")).toBeVisible();
    await expectNoSeriousAxeViolations(page);
  });

  test("alternate selected tabs have no serious WCAG violations", async ({ page }) => {
    await openHarness(page);
    await page.getByRole("tab", { name: "Security" }).click();
    await expect(page.getByRole("tab", { name: "Security" })).toHaveAttribute("aria-selected", "true");
    await expectNoSeriousAxeViolations(page);
  });

  test("expanded and collapsed accordion states have no serious WCAG violations", async ({ page }) => {
    await openHarness(page);
    await expectNoSeriousAxeViolations(page, "section[aria-labelledby='accordion-heading']");
    await page.getByRole("button", { name: "History" }).click();
    await expect(page.getByRole("button", { name: "History" })).toHaveAttribute("aria-expanded", "true");
    await expectNoSeriousAxeViolations(page, "section[aria-labelledby='accordion-heading']");
  });

  test("dark theme open dialog has no serious WCAG violations", async ({ page }) => {
    await openHarness(page, "dark");
    await page.getByRole("button", { name: "Open preferences" }).click();
    await expect(page.getByRole("dialog", { name: "Preferences" })).toBeVisible();
    const results = await expectNoSeriousAxeViolations(page);
    expect(results.violations.filter((violation) => violation.id === "color-contrast")).toEqual([]);
  });
});
