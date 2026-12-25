import { expect, type Page } from "@playwright/test";
import AxeBuilder from "@axe-core/playwright";

export const harnessPath = "/src/test/browser/index.html";

export async function openHarness(page: Page, theme: "light" | "dark" = "light") {
  await page.goto(`${harnessPath}?theme=${theme}`);
  await expect(page.getByRole("heading", { name: "EAOS UI primitives browser harness" })).toBeVisible();
}

export async function activeElementName(page: Page) {
  return page.evaluate(() => {
    const active = document.activeElement as HTMLElement | null;
    if (!active) return "";
    return active.getAttribute("aria-label")
      || active.textContent?.trim()
      || active.id
      || active.tagName.toLowerCase();
  });
}

export async function expectNoSeriousAxeViolations(page: Page, include?: string) {
  let builder = new AxeBuilder({ page }).withTags(["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"]);
  if (include) builder = builder.include(include);
  const results = await builder.analyze();
  const serious = results.violations.filter((violation) => violation.impact === "critical" || violation.impact === "serious");
  expect(serious, JSON.stringify(serious, null, 2)).toEqual([]);
  return results;
}

export async function focusedInside(page: Page, selector: string) {
  return page.evaluate((rootSelector) => {
    const root = document.querySelector(rootSelector);
    return Boolean(root && document.activeElement && root.contains(document.activeElement));
  }, selector);
}
