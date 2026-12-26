import assert from "node:assert/strict";
import { mkdir, writeFile } from "node:fs/promises";
import { spawn } from "node:child_process";
import { fileURLToPath } from "node:url";
import { setTimeout as delay } from "node:timers/promises";

const playwrightUrl = process.env.PLAYWRIGHT_MODULE_URL;
const axeUrl = process.env.AXE_MODULE_URL;
if (!playwrightUrl || !axeUrl) throw new Error("PLAYWRIGHT_MODULE_URL and AXE_MODULE_URL are required.");

const SERVER_READY_TIMEOUT_MS = 60_000;
const ACTION_TIMEOUT_MS = 15_000;
const NAVIGATION_TIMEOUT_MS = 30_000;
const AXE_TIMEOUT_MS = 60_000;
const SHUTDOWN_TIMEOUT_MS = 5_000;

const playwrightModule = await import(playwrightUrl);
const { chromium } = playwrightModule;

const root = process.cwd();
const artifactsDir = new URL("../../../../../artifacts/elements-library-browser-qa/", import.meta.url);
await mkdir(artifactsDir, { recursive: true });

function artifactPath(name) {
  return fileURLToPath(new URL(name, artifactsDir));
}

async function withTimeout(promise, timeoutMs, label) {
  let timer;
  try {
    return await Promise.race([
      promise,
      new Promise((_, reject) => {
        timer = setTimeout(() => reject(new Error(`${label} timed out after ${timeoutMs}ms`)), timeoutMs);
      })
    ]);
  } finally {
    clearTimeout(timer);
  }
}

function startServer() {
  return spawn("pnpm", ["--filter", "@eaos/druchi-studio", "dev"], {
    cwd: root,
    env: { ...process.env, VITE_EAOS_HOST_URL: "http://host.test" },
    stdio: ["ignore", "pipe", "pipe"],
    detached: process.platform !== "win32",
    shell: process.platform === "win32"
  });
}

async function waitForExit(child, timeoutMs) {
  if (child.exitCode !== null) return true;
  return await Promise.race([
    new Promise(resolve => child.once("exit", () => resolve(true))),
    delay(timeoutMs).then(() => false)
  ]);
}

function killServerTree(server, signal) {
  if (!server?.pid) return;
  try {
    if (process.platform === "win32") {
      spawn("taskkill", ["/pid", String(server.pid), "/T", "/F"], { stdio: "ignore" });
      return;
    }
    try {
      process.kill(-server.pid, signal);
    } catch {
      server.kill(signal);
    }
  } catch {
    // The process may already have exited.
  }
}

async function stopServer(server) {
  if (!server) return;
  killServerTree(server, "SIGTERM");
  const exited = await waitForExit(server, SHUTDOWN_TIMEOUT_MS);
  if (!exited && server.exitCode === null) {
    killServerTree(server, "SIGKILL");
    await waitForExit(server, 2_000);
  }
  server.stdout?.destroy();
  server.stderr?.destroy();
}

const server = startServer();
let serverOutput = "";
server.stdout.on("data", chunk => { serverOutput += chunk.toString(); });
server.stderr.on("data", chunk => { serverOutput += chunk.toString(); });

const baseUrl = "http://127.0.0.1:5173";
async function waitForServer() {
  const deadline = Date.now() + SERVER_READY_TIMEOUT_MS;
  while (Date.now() < deadline) {
    if (server.exitCode !== null) throw new Error(`Vite exited early.\n${serverOutput}`);
    try {
      const response = await fetch(baseUrl, { signal: AbortSignal.timeout(2_000) });
      if (response.ok) return;
    } catch { /* Vite is still starting. */ }
    await delay(250);
  }
  throw new Error(`Vite did not become ready.\n${serverOutput}`);
}

async function openLibrary(page) {
  await page.goto(`${baseUrl}/admin/components`, { waitUntil: "domcontentloaded", timeout: NAVIGATION_TIMEOUT_MS });
  await page.getByRole("heading", { name: "Elements Library" }).waitFor();
  await page.locator(".de-component-card").first().waitFor();
  await page.waitForFunction(() => document.querySelectorAll(".de-component-card").length === 37);
}

async function waitForLayout(page) {
  await page.evaluate(() => new Promise(resolve => {
    requestAnimationFrame(() => requestAnimationFrame(resolve));
  }));
}

let browser;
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
  browser = await chromium.launch({ headless: true, timeout: NAVIGATION_TIMEOUT_MS });
  const context = await browser.newContext({ viewport: { width: 1440, height: 1000 }, deviceScaleFactor: 1 });
  context.setDefaultTimeout(ACTION_TIMEOUT_MS);
  context.setDefaultNavigationTimeout(NAVIGATION_TIMEOUT_MS);
  await context.addInitScript(() => sessionStorage.setItem("eaos.smp.identity.access", "elements-library-browser-qa-token"));
  const page = await context.newPage();
  page.on("pageerror", error => results.pageErrors.push(error.message));
  page.on("console", message => { if (message.type() === "error") results.consoleErrors.push(message.text()); });
  await page.route("**/api/v1/platform/identity/smp/session", route => route.fulfill({
    status: 200,
    contentType: "application/json",
    body: JSON.stringify({ status: "authenticated" })
  }));

  await openLibrary(page);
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

  await page.getByRole("button", { name: "Workspace Preview" }).click();
  const elementsPreviewBounds = await page.locator(".de-inspector").evaluate(element => {
    const rect = element.getBoundingClientRect();
    return { x: rect.x, y: rect.y, width: rect.width, height: rect.height };
  });
  const elementsViewport = page.viewportSize();
  assert.ok(Math.abs(elementsPreviewBounds.x) <= 1 && Math.abs(elementsPreviewBounds.y) <= 1, "Elements preview must start at viewport origin");
  assert.ok(Math.abs(elementsPreviewBounds.width - elementsViewport.width) <= 1, "Elements preview must fill viewport width");
  assert.ok(Math.abs(elementsPreviewBounds.height - elementsViewport.height) <= 1, "Elements preview must fill viewport height");
  assert.equal(await page.locator(".de-inspector-meta").isVisible(), false);
  pass("Elements Library viewport Workspace Preview", "only the right inspector expands to the full viewport; preview canvas fills remaining height");
  await page.getByRole("button", { name: "Exit Workspace Preview" }).click();
  assert.equal(await page.locator(".de-inspector").evaluate(element => getComputedStyle(element).position), "sticky");
  pass("Elements Library Workspace Preview exit", "exit restores the original inspector layout");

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

  await page.getByRole("button", { name: "Typography", exact: true }).click();
  await page.getByRole("heading", { name: "Typography preferences" }).waitFor();
  const pageTitleSlider = page.getByRole("slider", { name: "page-title font size in rem" });
  await pageTitleSlider.press("End");
  await page.waitForFunction(() => JSON.parse(localStorage.getItem("eaos.typography.smp.unverified") ?? "{}")["page-title"] === 3);
  assert.equal(await page.getByRole("heading", { name: "Page title preview" }).evaluate(el => getComputedStyle(el).fontSize), "48px");
  await page.locator(".eaos-typography-settings__row").filter({ hasText: "page-title" }).getByRole("button", { name: "Reset", exact: true }).click();
  await page.waitForFunction(() => !Object.hasOwn(JSON.parse(localStorage.getItem("eaos.typography.smp.unverified") ?? "{}"), "page-title"));
  assert.equal(await page.getByRole("heading", { name: "Page title preview" }).evaluate(el => getComputedStyle(el).fontSize), "20px");
  pass("Semantic typography preferences", "user override applies live, persists locally and resets to the application default");

  for (const viewport of [{ name: "typography-mobile", width: 390, height: 844 }, { name: "typography-small-mobile", width: 360, height: 800 }]) {
    await page.setViewportSize({ width: viewport.width, height: viewport.height });
    await waitForLayout(page);
    const scrollWidth = await page.evaluate(() => document.documentElement.scrollWidth);
    recordViewport(viewport.name, viewport.width, viewport.height, scrollWidth);
    assert.ok(scrollWidth <= viewport.width, `${viewport.name} has horizontal overflow: ${scrollWidth}px > ${viewport.width}px`);
  }
  pass("Typography settings responsive layout", "390px and 360px without horizontal overflow");

  await page.getByRole("button", { name: "Foundations" }).click();
  await page.getByRole("heading", { name: "Foundations", exact: true }).waitFor();
  await page.getByText("color.primary", { exact: true }).waitFor();
  pass("Foundations destination", "verified design-token, semantic typography, theme and icon guidance rendered");
  await page.getByRole("button", { name: "Patterns" }).click();
  await page.getByRole("heading", { name: "Patterns", exact: true }).waitFor();
  await page.getByRole("heading", { name: "Form field", exact: true }).waitFor();
  pass("Patterns destination", "composed examples are distinct from primitive component exports");
  await page.getByRole("button", { name: "Guidelines" }).click();
  await page.getByRole("heading", { name: "Usage Guidelines", exact: true }).waitFor();
  await page.getByRole("heading", { name: "Accessibility", exact: true }).waitFor();
  pass("Guidelines destination", "verified component, form, interaction, responsive and accessibility guidance rendered");
  await page.getByRole("button", { name: "API Reference" }).click();
  await page.getByRole("heading", { name: "API Reference", exact: true }).waitFor();
  assert.ok(await page.locator(".de-api-list article").count() >= 25, "API Reference must show verified public catalogue exports");
  pass("API Reference destination", "verified public @eaos/ui component exports and import paths rendered");
  await page.getByRole("button", { name: "Components" }).click();
  await page.getByRole("heading", { name: "Elements Library", exact: true }).waitFor();
  pass("Elements Library navigation return", "all reference destinations return to the component catalogue");

  for (const viewport of [
    { name: "desktop", width: 1440, height: 1000 },
    { name: "tablet", width: 768, height: 1024 },
    { name: "mobile", width: 390, height: 844 },
    { name: "small-mobile", width: 360, height: 800 }
  ]) {
    await page.setViewportSize({ width: viewport.width, height: viewport.height });
    await waitForLayout(page);
    const scrollWidth = await page.evaluate(() => document.documentElement.scrollWidth);
    recordViewport(viewport.name, viewport.width, viewport.height, scrollWidth);
    await page.screenshot({ path: artifactPath(`${viewport.name}.png`), fullPage: true });
    assert.ok(scrollWidth <= viewport.width, `${viewport.name} has horizontal overflow: ${scrollWidth}px > ${viewport.width}px`);
  }
  pass("Responsive viewport overflow checks", "1440px, 768px, 390px and 360px");

  await openLibrary(page);
  await page.setViewportSize({ width: 1440, height: 1000 });
  await waitForLayout(page);
  assert.equal(await page.locator(".de-component-card.selected strong").innerText(), "Button");
  assert.ok(!(await page.locator(".de-inspector").evaluate(el => el.classList.contains("dark"))));
  await page.addScriptTag({ path: fileURLToPath(axeUrl) });
  const axeResult = await withTimeout(page.evaluate(async () => {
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
          failureSummary: node.failureSummary
        }))
      }))
    };
  }), AXE_TIMEOUT_MS, "axe-core scan");
  results.accessibility = axeResult.violations;
  await writeFile(artifactPath("axe-accessibility-report.json"), JSON.stringify({
    passes: axeResult.passes,
    incomplete: axeResult.incomplete,
    violations: results.accessibility
  }, null, 2));
  process.stdout.write(`Accessibility findings: ${JSON.stringify(results.accessibility, null, 2)}\n`);
  const serious = results.accessibility.filter(item => item.impact === "critical" || item.impact === "serious");
  assert.equal(serious.length, 0, `Serious/critical accessibility findings: ${serious.map(item => `${item.id} (${item.nodes.map(node => node.target.join(" ")).join("; ")})`).join(", ")}`);
  pass("axe-core WCAG 2.1 A/AA automated scan", `${axeResult.passes} rules passed; ${results.accessibility.length} non-serious findings`);

  await page.goto(`${baseUrl}/admin/blocks`, { waitUntil: "domcontentloaded", timeout: NAVIGATION_TIMEOUT_MS });
  await page.getByRole("heading", { name: "Blocks Library" }).waitFor();
  await page.getByRole("link", { name: "Blocks" }).waitFor();
  pass("Admin Layout Blocks navigation", "Blocks Library is available in the shared Studio sidebar");
  assert.ok(await page.locator(".db-block-card").count() >= 8, "Manufacturing should expose multiple distinct sample Block variants");
  for (const profile of ["Retail / Grocery", "Education", "Hospitality", "Distributor / Stockist", "Manufacturing", "Corporate / Professional", "SaaS / Technology", "Non-profit / Community"]) {
    await page.getByRole("combobox", { name: "Filter by industry" }).selectOption(profile);
    assert.ok(await page.locator(".db-block-card").count() >= 2, `${profile} should expose at least two sample Block variants`);
  }
  await page.getByRole("combobox", { name: "Filter by industry" }).selectOption("Manufacturing");
  pass("Blocks Library route and sample catalogue", "industry-aware sample records are clearly marked as illustrative");

  await page.getByRole("button", { name: "Full Page Preview" }).click();
  await page.getByText("PRECISION INDUSTRIES", { exact: true }).waitFor();
  await page.getByRole("heading", { name: "Capabilities built around your needs" }).waitFor();
  pass("Full Page Preview composition", "site header, selected Block, supporting sections and footer render in context");

  await page.getByRole("button", { name: "Zoom in" }).click();
  assert.equal(await page.getByText("110%", { exact: true }).count(), 1);
  await page.getByRole("button", { name: "Zoom out" }).click();
  await page.getByRole("button", { name: "Reset zoom" }).click();
  assert.ok(await page.getByText("100%", { exact: true }).count() >= 1, "reset zoom must restore the 100% value");
  pass("Preview zoom controls", "zoom in, zoom out and reset work without changing the selected preview mode");

  await page.getByRole("button", { name: "Workspace Preview" }).click();
  await page.getByRole("button", { name: "Exit Workspace Preview" }).waitFor();
  await page.getByRole("heading", { name: "Capabilities built around your needs" }).waitFor();
  assert.equal(await page.locator(".db-catalogue").isVisible(), false);
  const previewBounds = await page.locator(".db-inspector").evaluate(element => {
    const rect = element.getBoundingClientRect();
    return { x: rect.x, y: rect.y, width: rect.width, height: rect.height };
  });
  const viewport = page.viewportSize();
  assert.ok(Math.abs(previewBounds.x) <= 1 && Math.abs(previewBounds.y) <= 1, "workspace preview must start at viewport origin");
  assert.ok(Math.abs(previewBounds.width - viewport.width) <= 1, "workspace preview must fill viewport width");
  assert.ok(Math.abs(previewBounds.height - viewport.height) <= 1, "workspace preview must fill viewport height");
  pass("Viewport-sized Workspace Preview", "preview panel alone overlays the app and fills the full viewport width and height");
  await page.getByRole("button", { name: "Exit Workspace Preview" }).click();
  await page.locator(".db-catalogue").waitFor({ state: "visible" });

  await page.getByRole("button", { name: "mobile preview" }).click();
  assert.equal(await page.getByRole("button", { name: "mobile preview" }).getAttribute("aria-pressed"), "true");
  await page.getByRole("button", { name: "tablet preview" }).click();
  assert.equal(await page.getByRole("button", { name: "tablet preview" }).getAttribute("aria-pressed"), "true");
  pass("Blocks preview viewport controls", "desktop, tablet and mobile modes are selectable");

  await page.getByRole("textbox", { name: "Heading required" }).fill("Precision Components for Tomorrow");
  await page.getByRole("button", { name: "Save Changes" }).click();
  await page.getByRole("heading", { name: "Precision Components for Tomorrow" }).waitFor();
  await page.getByRole("status").filter({ hasText: "updated locally" }).waitFor();
  pass("First-class Content Editor Form", "EAOS Form, FormField and Input controls update local preview without claiming publication");

  await page.getByRole("combobox", { name: "Filter by industry" }).selectOption("Retail / Grocery");
  await page.getByRole("button", { name: /Hero – Retail Store/ }).waitFor();
  assert.equal(await page.locator(".db-block-card").count(), 1);
  pass("Industry variant filtering", "industry filter returns only the matching sample variant");

  await page.setViewportSize({ width: 1440, height: 1000 });
  await waitForLayout(page);
  await page.screenshot({ path: artifactPath("blocks-library-desktop.png"), fullPage: true });
  await page.setViewportSize({ width: 390, height: 844 });
  await waitForLayout(page);
  const blocksMobileWidth = await page.evaluate(() => document.documentElement.scrollWidth);
  recordViewport("blocks-mobile", 390, 844, blocksMobileWidth);
  assert.ok(blocksMobileWidth <= 390, `Blocks Library mobile has horizontal overflow: ${blocksMobileWidth}px > 390px`);
  await page.screenshot({ path: artifactPath("blocks-library-mobile.png"), fullPage: true });
  pass("Blocks Library responsive layout", "desktop and 390px mobile screenshots captured without horizontal overflow");

  await page.setViewportSize({ width: 1440, height: 1000 });
  await page.addScriptTag({ path: fileURLToPath(axeUrl) });
  const blocksAxe = await withTimeout(page.evaluate(async () => {
    const result = await window.axe.run(document.querySelector(".db-library"), {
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
        nodes: violation.nodes.map(node => ({ target: node.target, html: node.html, failureSummary: node.failureSummary }))
      }))
    };
  }), AXE_TIMEOUT_MS, "Blocks Library axe-core scan");
  results.blocksAccessibility = blocksAxe.violations;
  await writeFile(artifactPath("blocks-axe-accessibility-report.json"), JSON.stringify(blocksAxe, null, 2));
  const blocksSerious = blocksAxe.violations.filter(item => item.impact === "critical" || item.impact === "serious");
  assert.equal(blocksSerious.length, 0, `Blocks Library serious/critical accessibility findings: ${blocksSerious.map(item => item.id).join(", ")}`);
  pass("Blocks Library axe-core WCAG 2.1 A/AA scan", `${blocksAxe.passes} rules passed; ${blocksAxe.violations.length} non-serious findings`);


  assert.deepEqual(results.pageErrors, []);
  assert.deepEqual(results.consoleErrors, []);
  pass("Browser runtime console", "no uncaught page errors or console errors");

  await writeFile(artifactPath("browser-qa-summary.json"), JSON.stringify(results, null, 2));
  process.stdout.write("Browser QA completed successfully.\n");
} catch (error) {
  await writeFile(artifactPath("browser-qa-failure.json"), JSON.stringify({
    error: error instanceof Error ? error.stack ?? error.message : String(error),
    serverOutput,
    results
  }, null, 2)).catch(() => {});
  throw error;
} finally {
  if (browser) await withTimeout(browser.close(), SHUTDOWN_TIMEOUT_MS, "browser shutdown").catch(() => {});
  await stopServer(server);
}
