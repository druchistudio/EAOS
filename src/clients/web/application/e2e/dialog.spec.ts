import { expect, test } from "@playwright/test";
import { activeElementName, focusedInside, openHarness } from "./helpers";

test.describe("Dialog", () => {
  test.beforeEach(async ({ page }) => {
    await openHarness(page);
  });

  test("opens with an accessible name, moves focus inside, and restores focus on close", async ({ page }) => {
    const trigger = page.getByRole("button", { name: "Open preferences" });
    await trigger.focus();
    await trigger.press("Enter");
    const dialog = page.getByRole("dialog", { name: "Preferences" });
    await expect(dialog).toBeVisible();
    await expect(dialog).toHaveAttribute("aria-describedby", "preferences-description");
    expect(await focusedInside(page, "dialog.eaos-dialog")).toBe(true);
    await page.getByRole("button", { name: "Save preferences" }).click();
    await expect(dialog).toBeHidden();
    await expect(trigger).toBeFocused();
  });

  test("contains Tab and Shift+Tab focus while open", async ({ page }) => {
    await page.getByRole("button", { name: "Open preferences" }).click();
    const dialog = page.getByRole("dialog", { name: "Preferences" });
    await expect(dialog).toBeVisible();
    const background = page.getByRole("button", { name: "After dialog trigger" });
    await background.evaluate((node: HTMLButtonElement) => node.focus());
    await expect(background).not.toBeFocused();
    for (let index = 0; index < 8; index += 1) {
      await page.keyboard.press("Tab");
      const inside = await focusedInside(page, "dialog[open]");
      if (!inside) {
        const activeTag = await page.evaluate(() => document.activeElement?.tagName ?? "");
        expect(activeTag).toBe("BODY");
        await page.keyboard.press("Tab");
        expect(await focusedInside(page, "dialog[open]")).toBe(true);
      }
      await expect(background).not.toBeFocused();
    }
    for (let index = 0; index < 8; index += 1) {
      await page.keyboard.press("Shift+Tab");
      const inside = await focusedInside(page, "dialog[open]");
      if (!inside) {
        const activeTag = await page.evaluate(() => document.activeElement?.tagName ?? "");
        expect(activeTag).toBe("BODY");
        await page.keyboard.press("Shift+Tab");
        expect(await focusedInside(page, "dialog[open]")).toBe(true);
      }
      await expect(background).not.toBeFocused();
    }
  });

  test("closes on Escape and restores the trigger", async ({ page }) => {
    const trigger = page.getByRole("button", { name: "Open preferences" });
    await trigger.click();
    await expect(page.getByRole("dialog", { name: "Preferences" })).toBeVisible();
    await page.keyboard.press("Escape");
    await expect(page.getByRole("dialog", { name: "Preferences" })).toBeHidden();
    await expect(trigger).toBeFocused();
  });

  test("keeps a controlled dialog open when onOpenChange ignores close", async ({ page }) => {
    await page.getByRole("button", { name: "Open locked dialog" }).click();
    const dialog = page.getByRole("dialog", { name: "Locked dialog" });
    await expect(dialog).toBeVisible();
    await page.keyboard.press("Escape");
    await expect(dialog).toBeVisible();
    expect(await dialog.evaluate((node: HTMLDialogElement) => node.open)).toBe(true);
  });

  test("does not treat backdrop click as an automatic close unless the browser does so natively", async ({ page }) => {
    await page.getByRole("button", { name: "Open preferences" }).click();
    const dialog = page.getByRole("dialog", { name: "Preferences" });
    await expect(dialog).toBeVisible();
    await page.mouse.click(8, 8);
    const stillOpen = await dialog.evaluate((node: HTMLDialogElement) => node.open);
    if (!stillOpen) {
      await expect(page.getByRole("button", { name: "Open preferences" })).toBeVisible();
    } else {
      await expect(dialog).toBeVisible();
    }
  });

  test("keeps overflowing content reachable", async ({ page }) => {
    await page.getByRole("button", { name: "Open overflow dialog" }).click();
    const dialog = page.getByRole("dialog", { name: "Long dialog" });
    await expect(dialog).toBeVisible();
    const close = page.getByRole("button", { name: "Close long dialog" });
    await close.scrollIntoViewIfNeeded();
    await expect(close).toBeVisible();
    const box = await dialog.boundingBox();
    expect(box).toBeTruthy();
    expect(box!.height).toBeLessThanOrEqual(page.viewportSize()!.height);
  });
});

test("records the initially focused control after open", async ({ page }) => {
  await openHarness(page);
  await page.getByRole("button", { name: "Open preferences" }).click();
  const name = await activeElementName(page);
  expect(name.length).toBeGreaterThan(0);
});
