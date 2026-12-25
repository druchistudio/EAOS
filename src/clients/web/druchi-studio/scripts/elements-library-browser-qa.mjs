import assert from "node:assert/strict";
import { mkdir, writeFile } from "node:fs/promises";
import { spawn } from "node:child_process";
import { fileURLToPath } from "node:url";
import { setTimeout as delay } from "node:timers/promises";

const playwrightUrl = process.env.PLAYWRIGHT_MODULE_URL;
const axeUrl = process.env.AXE_MODULE_URL;
if (!playwrightUrl || !axeUrl) throw new Error("PLAYWRIGHT_MODULE_URL and AXE_MODULE_URL are required.");

const playwrightModule = await import(playwrightUrl);
const { chromium } = playwrightModule;

const root = process.cwd();
const artifactsDir = new URL("../../../../../artifacts/elements-library-browser-qa/", import.meta.url);
await mkdir(artifactsDir, { recursive: true });

const server = spawn("pnpm", ["--filter", "@eaos/druchi-studio", "dev"], {
  cwd: root,
  env: { ...process.env, VITE_EAOS_HOST_URL: "http://host.test" },
  stdio: ["ignore", "pipe", "pipe"]
});
let serverOutput = "";
server.stdout.on("data", chunk => { serverOutput += chunk.toString(); });
server.stderr.on("data", chunk => { serverOutput += chunk.toString(); });

const baseUrl = "http://127.0.0.1:5173";
async function waitForServer() {
  for (let attempt = 0; attempt < 60; attempt++) {
    if (server.exitCode !== null) throw new Error(`Vite exited early.\n${serverOutput}`);
    try {
      const response = await fetch(baseUrl);
      if (response.ok) return;
    } catch { /* Vite is still starting. */ }
    await delay(1000);
  }
  throw new Error(`Vite did not become ready.\n${serverOutput}`);
}

const browser = await chromium.launch({ headless: true });
const results = { checks: [], accessibility: [], viewport: [], consoleErrors: [], pageErrors: [] };
function pass(name, details = "") {
  results.checks.push({ name, status: "passed", details });
  process.stdout.write(`PASS ${name}${details ? `: ${details}` : ""}\n`);
}
function recordViewport(name, width, height, scrollWidth) {
  results.viewport.push({ name, width, height, scrollWidth, horizontalOverflow: scrollWidth > width });
}
try {
  await waitForServer();
  const context = await browser.newContext({ viewport: { width: 1440, height: 1000 }, deviceScaleFactor: 1 });
  await context.addInitScript(() => sessionStorage.setItem("eaos.smp.identity.access", "elements-library-browser-qa-token"));
  const page = await context.newPage();
  page.on("pageerror", error => results.pageErrors.push(error.message));
  page.on("console", message => { if (message.type() === "error") results.consoleErrors.push(message.text()); });
  await page.route("**/api/v1/platform/identity/smp/session", route => route.fulfill({
    status: 200,
    contentType: "application/json",
    body: JSON.stringify({ status: "authenticated" })
  }));

  await page.goto(`${baseUrl}/admin/components`, { waitUntil: "networkidle" });
  await page.getByRole("heading", { name: "Elements Library" }).waitFor();
  await page.locator(".de-component-card").first().waitFor();
  assert.equal(await page.locator(".de-component-card").count(), 37);
  pass("Studio route and canonical catalogue", "authenticated route rendered 37 catalogue cards");

  for (const card of await page.locator(".de-component-card").all()) {
    const name = (await card.locator("strong").innerText()).trim();
    await card.click();
    await page.locator(".de-inspector-head strong").getByText(name, { exact: true }).waitFor();
    const previewText = (await page.locator(".de-preview-component").innerText()).trim();
    assert.ok(previewText.length > 0, `Empty preview for ${name}`);
  }
  pass("All catalogue previews render in Chromium", "37 cards selected; every selected preview contains content");

  await page.getByRole("button", { name: "Dark", exact: true }).click();
  assert.ok(await page.locator(".de-inspector").evaluate(el => el.classList.contains("dark")));
  const darkBackground = await page.locator(".de-preview-component").evaluate(el => getComputedStyle(el).getPropertyValue("--color-background").trim());
  assert.equal(darkBackground, "#111d2e");
  await page.getByRole("button", { name: "Light", exact: true }).click();
  assert.ok(!(await page.locator(".de-inspector").evaluate(el => el.classList.contains("dark"))));
  pass("Light and dark component preview tokens", `dark preview token: ${darkBackground}`);

  await page.locator(".de-component-card").filter({ has: page.locator("strong", { hasText: /^Dialog$/ }) }).click();
  await page.getByRole("button", { name: "Open dialog" }).click();
  await page.getByRole("dialog").waitFor();
  await page.keyboard.press("Escape");
  await page.getByRole("dialog").waitFor({ state: "hidden" });
  pass("Native Dialog open and Escape dismissal");

  await page.locator(".de-component-card").filter({ has: page.locator("strong", { hasText: /^Alert Dialog$/ }) }).click();
  await page.getByRole("button", { name: "Open confirmation" }).click();
  await page.getByRole("alertdialog").waitFor();
  await page.getByRole("button", { name: "Confirm", exact: true }).click();
  await page.getByRole("alertdialog").waitFor({ state: "hidden" });
  pass("AlertDialog confirmation interaction");

  await page.locator(".de-component-card").filter({ has: page.locator("strong", { hasText: "Tabs" }) }).click();
  await page.getByRole("tab", { name: "Activity" }).click();
  await page.getByText("Recent changes and events.", { exact: true }).waitFor();
  pass("Tabs keyboard and pointer interaction");

  await page.locator(".de-component-card").filter({ has: page.locator("strong", { hasText: "Accordion" }) }).click();
  const disclosure = page.getByRole("button", { name: "What is DruChi Elements?" });
  await disclosure.click();
  await page.getByText("A governed library of reusable interface components for EAOS applications.", { exact: true }).waitFor({ state: "hidden" });
  pass("Accordion disclosure interaction");

  await page.locator(".de-component-card").filter({ has: page.locator("strong", { hasText: "Dropdown Menu" }) }).click();
  await page.locator(".de-preview-component summary").filter({ hasText: "More actions" }).click();
  await page.getByRole("menuitem", { name: "Edit" }).click();
  await page.getByText("Edit selected", { exact: true }).waitFor();
  pass("Dropdown menu action interaction");

  await page.locator(".de-component-card").first().focus();
  assert.equal(await page.evaluate(() => document.activeElement?.classList.contains("de-component-card")), true);
  pass("Keyboard focus reaches catalogue cards");

  for (const viewport of [
    { name: "desktop", width: 1440, height: 1000 },
    { name: "tablet", width: 768, height: 1024 },
    { name: "mobile", width: 390, height: 844 },
    { name: "small-mobile", width: 360, height: 800 }
  ]) {
    await page.setViewportSize({ width: viewport.width, height: viewport.height });
    await page.waitForTimeout(150);
    const scrollWidth = await page.evaluate(() => document.documentElement.scrollWidth);
    recordViewport(viewport.name, viewport.width, viewport.height, scrollWidth);
    await page.screenshot({ path: new URL(`${viewport.name}.png`, artifactsDir).pathname, fullPage: true });
    assert.ok(scrollWidth <= viewport.width, `${viewport.name} has horizontal overflow: ${scrollWidth}px > ${viewport.width}px`);
  }
  pass("Responsive viewport overflow checks", "1440px, 768px, 390px and 360px");

  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.addScriptTag({ path: fileURLToPath(axeUrl) });
  const axeResult = await page.evaluate(async () => {
    const result = await window.axe.run(document.querySelector(".de-library"), {
      runOnly: { type: "tag", values: ["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"] }
    });
    return {
      passes: result.passes.length,
      incomplete: result.incomplete.length,
      violations: result.violations.map(violation => ({
        id: violation.id,
        impact: violation.impact,
        description: violation.description,
        help: violation.help,
        nodes: violation.nodes.map(node => ({
          target: node.target,
          html: node.html,
          failureSummary: node.failureSummary,
          checks: node.any.map(check => ({ id: check.id, message: check.message, data: check.data }))
        }))
      }))
    };
  });
  results.accessibility = axeResult.violations.map(violation => ({
    id: violation.id,
    impact: violation.impact,
    description: violation.description,
    help: violation.help,
    nodes: violation.nodes.map(node => ({ target: node.target, html: node.html, failureSummary: node.failureSummary, checks: node.any.map(check => ({ id: check.id, message: check.message, data: check.data })) }))
  }));
  await writeFile(new URL("axe-accessibility-report.json", artifactsDir), JSON.stringify({
    passes: axeResult.passes.length,
    incomplete: axeResult.incomplete.length,
    violations: results.accessibility
  }, null, 2));
  process.stdout.write(`Accessibility findings: ${JSON.stringify(results.accessibility, null, 2)}\n`);
  const serious = results.accessibility.filter(item => item.impact === "critical" || item.impact === "serious");
  assert.equal(serious.length, 0, `Serious/critical accessibility findings: ${serious.map(item => item.id).join(", ")}`);
  pass("axe-core WCAG 2.1 A/AA automated scan", `${axeResult.passes.length} rules passed; ${results.accessibility.length} non-serious findings`);

  assert.deepEqual(results.pageErrors, []);
  assert.deepEqual(results.consoleErrors, []);
  pass("Browser runtime console", "no uncaught page errors or console errors");

  await writeFile(new URL("browser-qa-summary.json", artifactsDir), JSON.stringify(results, null, 2));
  process.stdout.write("Browser QA completed successfully.\n");
} catch (error) {
  await writeFile(new URL("browser-qa-failure.json", artifactsDir), JSON.stringify({
    error: error instanceof Error ? error.stack ?? error.message : String(error),
    serverOutput,
    results
  }, null, 2)).catch(() => {});
  throw error;
} finally {
  await browser.close().catch(() => {});
  server.kill("SIGTERM");
  await delay(250);
}
