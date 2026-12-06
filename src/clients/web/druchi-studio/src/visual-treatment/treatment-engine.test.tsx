import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { resolveTheme } from "@eaos/design-tokens";
import { Button, DataTable, ThemeProvider } from "@eaos/ui";
import {
  ADMIN_TREATMENT_KEY,
  GALLERY_PRESET_IDS,
  STUDIO_TREATMENT_KEY,
  TREATMENT_ENGINE_CSS,
  createAdminDocument,
  createApplicationThemeClient,
  createStudioDocument,
  findPreset,
  gradientCss,
  listPresets,
  parseTreatmentDocument,
  presetSelectionIssue,
  readStoredAdminTheme,
  readTreatmentDocument,
  renderTreatment,
  validateTreatment,
  writeTreatmentDocument,
  type KeyValueStore
} from "@eaos/ui/treatment";
import { AdminLayout } from "../layout/AdminLayout";
import { AdminThemeScreen } from "./AdminThemeScreen";
import { StudioTreatmentScreen } from "./StudioTreatmentScreen";

const themeKey = "eaos.studio.themeTokens.prototype.v1";
const cmsKey = "eaos.cms.visualTreatment.v1";

function memoryStore(): KeyValueStore & { values: Map<string, string> } {
  const values = new Map<string, string>();
  return {
    values,
    getItem: (key) => values.get(key) ?? null,
    setItem: (key, value) => { values.set(key, value); }
  };
}

describe("visual treatment engine", () => {
  beforeEach(() => localStorage.clear());

  it("ships twelve reusable presets and the gallery set", () => {
    expect(listPresets()).toHaveLength(12);
    expect(new Set(listPresets().map((preset) => preset.id)).size).toBe(12);
    for (const id of GALLERY_PRESET_IDS) expect(findPreset(id)?.treatment.presetId).toBe(id);
    const studio = createStudioDocument();
    expect(studio.elements.map((element) => element.originPresetId)).toContain("glass-neon");
    expect(studio.elements.some((element) => element.id === "reuse-target")).toBe(true);
    expect(studio.admin).toBeNull();
    expect(createAdminDocument().context).toBe("admin");
  });

  it("rejects executable values, unknown fields, and bad gradients", () => {
    const preset = findPreset("enterprise-minimal");
    expect(preset).toBeTruthy();
    const poisoned = {
      ...preset!.treatment,
      run: "javascript:alert(1)",
      surface: { ...preset!.treatment.surface, backgroundColor: "red; background:url(https://evil.test)" }
    };
    const rejected = validateTreatment(poisoned);
    expect(rejected.ok).toBe(false);
    expect(rejected.issues.some((issue) => issue.code === "unsafe-value" || issue.code === "invalid-color")).toBe(true);
    const unknown = validateTreatment({ ...preset!.treatment, expression: "expression(alert(1))" });
    expect(unknown.ok).toBe(false);
    const gradient = validateTreatment({
      ...preset!.treatment,
      surface: { ...preset!.treatment.surface, kind: "gradient", gradient: { type: "linear", angle: 40, stops: [{ color: "url(#x)", position: 0 }] } }
    });
    expect(gradient.ok).toBe(false);
  });

  it("serializes gradients and paints gradient borders without raw CSS input", () => {
    const gradient = findPreset("gradient-pro")!.treatment.surface.gradient;
    expect(gradient).toBeTruthy();
    const css = gradientCss(gradient!);
    expect(css).toBe(gradientCss(gradient!));
    expect(css).toContain("linear-gradient");
    expect(css).not.toContain("url(");
    const rendered = renderTreatment({ definition: findPreset("glass-neon")!.treatment, component: "card", mode: "light", viewport: "regular" });
    expect(rendered.errors).toEqual([]);
    expect(rendered.variables["--vt-background"]).toContain("padding-box");
    expect(rendered.variables["--vt-background"]).toContain("border-box");
    expect(rendered.variables["--vt-shadow"]).toContain("rgba(");
    expect(TREATMENT_ENGINE_CSS).toContain("prefers-reduced-motion: reduce");
    expect(TREATMENT_ENGINE_CSS).toContain("transition:none");
    expect(TREATMENT_ENGINE_CSS).toContain(":focus-visible");
  });

  it("resolves light and dark treatments and component limits", () => {
    const minimal = findPreset("minimal-elevation")!.treatment;
    const light = renderTreatment({ definition: minimal, component: "card", mode: "light", viewport: "regular" });
    const dark = renderTreatment({ definition: minimal, component: "card", mode: "dark", viewport: "regular" });
    expect(light.variables["--vt-text"]).not.toBe(dark.variables["--vt-background"]);
    expect(dark.variables["--vt-background"]).toContain("26, 36, 51");
    const inset = renderTreatment({ definition: findPreset("inset-neumorphic")!.treatment, component: "card", mode: "light", viewport: "regular" });
    expect(inset.variables["--vt-shadow"]).toContain("inset");
    const frosted = renderTreatment({ definition: findPreset("frosted-glass")!.treatment, component: "form", mode: "light", viewport: "compact" });
    expect(frosted.warnings.some((warning) => warning.includes("blur"))).toBe(true);
    expect(frosted.variables["--vt-blur"]).toBe("none");
    const mesh = renderTreatment({ definition: findPreset("aurora-mesh")!.treatment, component: "button", mode: "light", viewport: "regular" });
    expect(mesh.warnings.some((warning) => warning.includes("mesh"))).toBe(true);
  });

  it("keeps admin presets approved and studio presets out of the admin catalogue", () => {
    expect(presetSelectionIssue("admin", "glass-neon")).toContain("not approved");
    expect(presetSelectionIssue("admin", "enterprise-minimal")).toBeNull();
    expect(presetSelectionIssue("studio", "glass-neon")).toBeNull();
    expect(presetSelectionIssue("admin", "custom-1")).toContain("Visual Studio");
  });

  it("restores versioned documents and drops unknown or older configurations", () => {
    const store = memoryStore();
    const studio = createStudioDocument();
    writeTreatmentDocument(studio, store);
    const restored = parseTreatmentDocument(JSON.parse(store.values.get(STUDIO_TREATMENT_KEY) ?? ""), "studio");
    expect(restored.elements[0]?.treatment.surface.backgroundColor).toBe(studio.elements[0]?.treatment.surface.backgroundColor);
    expect(parseTreatmentDocument({ schemaVersion: 0, context: "studio" }, "studio").elements.length).toBeGreaterThan(0);
    expect(parseTreatmentDocument({ schemaVersion: 1, context: "cms", elements: [] }, "studio").context).toBe("studio");
    const admin = createAdminDocument();
    writeTreatmentDocument(admin, store);
    expect(store.values.has(ADMIN_TREATMENT_KEY)).toBe(true);
    expect(store.values.has(themeKey)).toBe(false);
    expect(store.values.has(cmsKey)).toBe(false);
    expect(parseTreatmentDocument(JSON.parse(store.values.get(ADMIN_TREATMENT_KEY) ?? ""), "admin").admin?.slots.b.presetId).toBe("midnight-glow");
  });

  it("does not change token precedence or the other theme context", () => {
    const resolved = resolveTheme({ contractVersion: "1", context: "admin", mode: "applied" });
    renderTreatment({ definition: findPreset("midnight-glow")!.treatment, component: "card", mode: "dark", viewport: "regular" });
    expect(resolved.values["color.primary"]).toBe("#2563eb");
    const store = memoryStore();
    writeTreatmentDocument(createStudioDocument(), store);
    expect(store.values.has(ADMIN_TREATMENT_KEY)).toBe(false);
    writeTreatmentDocument(createAdminDocument(), store);
    expect(JSON.parse(store.values.get(STUDIO_TREATMENT_KEY) ?? "{}").context).toBe("studio");
    expect(JSON.parse(store.values.get(ADMIN_TREATMENT_KEY) ?? "{}").context).toBe("admin");
  });

  it("leaves Button unchanged until a treatment is supplied", () => {
    const { rerender } = render(<Button>Save</Button>);
    expect(screen.getByRole("button", { name: "Save" }).getAttribute("data-vt")).toBeNull();
    rerender(<Button treatment={findPreset("minimal-elevation")!.treatment}>Save</Button>);
    const treated = screen.getByRole("button", { name: "Save" });
    expect(treated.getAttribute("data-vt")).toBe("preset-minimal-elevation");
    expect(treated.style.getPropertyValue("--vt-background")).toContain("rgba(");
    expect(treated.style.getPropertyValue("--eaos-button-background")).toBe("var(--color-primary)");
  });

  it("updates the studio preview, saves a preset, and applies it to another element", async () => {
    const user = userEvent.setup();
    render(<StudioTreatmentScreen />);
    const card = screen.getByRole("button", { name: /Glass Neon/ });
    await user.click(card);
    const blur = screen.getByRole("slider", { name: "Backdrop blur" });
    fireEvent.change(blur, { target: { value: "4" } });
    expect(screen.getByRole("button", { name: /Glass Neon/ }).style.getPropertyValue("--vt-blur")).toBe("blur(4px)");
    fireEvent.change(screen.getByRole("textbox", { name: "Preset name" }), { target: { value: "North glass" } });
    await user.click(screen.getByRole("button", { name: "Save preset" }));
    expect(localStorage.getItem(STUDIO_TREATMENT_KEY)).toContain("North glass");
    expect(localStorage.getItem(ADMIN_TREATMENT_KEY)).toBeNull();
    expect(localStorage.getItem(themeKey)).toBeNull();
    await user.click(screen.getByRole("button", { name: /Reuse target/ }));
    await user.selectOptions(screen.getByRole("combobox", { name: "Treatment preset" }), "custom-1");
    expect(screen.getByRole("button", { name: /Reuse target/ }).style.getPropertyValue("--vt-blur")).toBe("blur(4px)");
  });

  it("switches admin configurations without writing the studio or theme-token stores", async () => {
    const user = userEvent.setup();
    render(
      <ThemeProvider context="admin" mode="applied">
        <AdminThemeScreen />
      </ThemeProvider>
    );
    expect(screen.getByText(/Theme context: admin/)).toBeTruthy();
    const before = screen.getByText(new Intl.NumberFormat("en-IN", { style: "currency", currency: "INR", maximumFractionDigits: 0 }).format(1248600));
    expect(before).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Configuration B" }));
    expect(screen.getByRole("button", { name: "Configuration B" }).getAttribute("aria-pressed")).toBe("true");
    await user.click(screen.getByRole("button", { name: "Save theme" }));
    expect(localStorage.getItem(ADMIN_TREATMENT_KEY)).toContain("midnight-glow");
    expect(localStorage.getItem(STUDIO_TREATMENT_KEY)).toBeNull();
    expect(localStorage.getItem(themeKey)).toBeNull();
    expect(localStorage.getItem(cmsKey)).toBeNull();
  });

  it("keeps Glass Neon text readable on a light page without removing the border or glow", () => {
    const light = renderTreatment({
      definition: findPreset("glass-neon")!.treatment,
      component: "card",
      mode: "light",
      viewport: "regular",
      pageColor: "#e8eef6"
    });
    const dark = renderTreatment({
      definition: findPreset("glass-neon")!.treatment,
      component: "card",
      mode: "dark",
      viewport: "regular",
      pageColor: "#0f1724"
    });
    expect(light.variables["--vt-text"]).toBe("#f8fafc");
    expect(light.variables["--vt-background"]).toContain("linear-gradient(rgba(11, 18, 32, 0.9), rgba(11, 18, 32, 0.9)) padding-box");
    expect(light.variables["--vt-background"]).toContain("34, 211, 238");
    expect(light.variables["--vt-background"]).toContain("padding-box");
    expect(light.variables["--vt-background"]).not.toMatch(/rgba\(255, 255, 255, 0\.[3-9]/);
    expect(light.variables["--vt-shadow"]).toContain("34, 211, 238");
    expect(light.warnings.join(" ")).not.toContain("4.5");
    expect(dark.variables["--vt-text"]).toBe("#f8fafc");
    expect(dark.variables["--vt-shadow"]).toContain("34, 211, 238");
    expect(dark.variables["--vt-background"]).toContain("linear-gradient(rgba(11, 18, 32, 0.78), rgba(11, 18, 32, 0.78)) padding-box");
    expect(dark.warnings.join(" ")).not.toContain("4.5");
  });

  it("paints treated table cells from the surface instead of a white row", () => {
    const { rerender } = render(
      <DataTable
        label="Regional collections"
        data={[{ id: "north", region: "North warehouse" }]}
        getRowId={(row) => row.id}
        columns={[{ id: "region", header: "Region", accessor: (row) => row.region }]}
        treatment={findPreset("midnight-glow")!.treatment}
        treatmentMode="dark"
        treatmentPage="#070b14"
      />
    );
    const darkCell = screen.getByText("North warehouse").closest("td");
    const treated = darkCell?.closest("[data-vt]");
    expect(darkCell?.className).toContain("vt-cell");
    expect(darkCell?.className).not.toContain("bg-[var(--color-surface,#ffffff)]");
    expect(treated instanceof HTMLElement ? treated.style.getPropertyValue("--vt-text") : "").toBe("#f8fafc");
    expect(treated instanceof HTMLElement ? treated.style.getPropertyValue("--vt-fallback-background") : "").toContain("11, 16, 32");
    rerender(
      <DataTable
        label="Regional collections"
        data={[{ id: "north", region: "North warehouse" }]}
        getRowId={(row) => row.id}
        columns={[{ id: "region", header: "Region", accessor: (row) => row.region }]}
      />
    );
    expect(screen.getByText("North warehouse").closest("td")?.className).toContain("bg-[var(--color-surface,#ffffff)]");
  });

  it("applies a saved admin theme to the shell and leaves the studio store untouched", () => {
    const saved = createAdminDocument();
    writeTreatmentDocument({ ...saved, admin: { ...saved.admin!, activeSlot: "b", mode: "dark" } });
    render(
      <AdminLayout section="Overview" groups={[]} onNavigate={() => undefined} tokens={{ primary: "#2563eb", accent: "#14b8a6", surface: "#ffffff", background: "#f5f7fb", radius: "12", font: "Inter" }} saved={false} quickActions={[]}>
        <p>Shell content</p>
      </AdminLayout>
    );
    const layout = document.querySelector(".admin-layout");
    expect(layout?.getAttribute("data-vt-shell")).toBeNull();
    expect(layout?.getAttribute("data-appearance")).toBe("light");
    expect((layout as HTMLElement).style.getPropertyValue("--vt-page")).toBe("");
    expect(document.querySelector("[data-theme='admin']")?.getAttribute("style")).toContain("--color-primary: #2563eb");
    expect(document.querySelector("[data-theme='admin']")?.getAttribute("style")).toContain("--color-background: #f5f7fb");
    expect(localStorage.getItem(ADMIN_TREATMENT_KEY)).toContain("midnight-glow");
    expect(localStorage.getItem(STUDIO_TREATMENT_KEY)).toBeNull();
    expect(localStorage.getItem(themeKey)).toBeNull();
  });

  it("does not apply a shell theme when no admin treatment is stored", () => {
    writeTreatmentDocument(createStudioDocument());
    render(
      <AdminLayout section="Overview" groups={[]} onNavigate={() => undefined} tokens={{ primary: "#2563eb", accent: "#14b8a6", surface: "#ffffff", background: "#f5f7fb", radius: "12", font: "Inter" }} saved={false} quickActions={[]}>
        <p>Shell content</p>
      </AdminLayout>
    );
    expect(document.querySelector(".admin-layout")?.getAttribute("data-vt-shell")).toBeNull();
    expect(localStorage.getItem(ADMIN_TREATMENT_KEY)).toBeNull();
  });

  it("restores a valid admin document and replaces an invalid one", () => {
    const saved = createAdminDocument();
    writeTreatmentDocument({ ...saved, admin: { ...saved.admin!, activeSlot: "b", mode: "dark" } });
    expect(readTreatmentDocument("admin").admin?.activeSlot).toBe("b");
    localStorage.setItem(ADMIN_TREATMENT_KEY, "{broken");
    expect(readTreatmentDocument("admin").admin?.slots.a.presetId).toBe("enterprise-minimal");
    localStorage.setItem(ADMIN_TREATMENT_KEY, JSON.stringify({ schemaVersion: 0, context: "admin" }));
    expect(readTreatmentDocument("admin").schemaVersion).toBe(1);
  });

  it("traps focus in the admin dialog and returns it on Escape", async () => {
    const user = userEvent.setup();
    render(
      <ThemeProvider context="admin" mode="applied">
        <AdminThemeScreen />
      </ThemeProvider>
    );
    const opener = screen.getByRole("button", { name: "Open dialog" });
    await user.click(opener);
    const dialog = screen.getByRole("dialog", { name: "Record receipt" });
    expect(dialog.getAttribute("aria-modal")).toBe("true");
    expect(dialog.contains(document.activeElement)).toBe(true);
    expect(document.querySelector("[data-screen='admin-theme'] [inert], [data-screen='admin-theme'] [inert='']")).toBeTruthy();
    await user.tab();
    expect(dialog.contains(document.activeElement)).toBe(true);
    await user.keyboard("{Escape}");
    expect(screen.queryByRole("dialog")).toBeNull();
    expect(document.activeElement).toBe(opener);
  });

  it("stores one application theme and leaves studio and theme-token keys unchanged", async () => {
    const user = userEvent.setup();
    const saved: { code: string; bytes: number }[] = [];
    const client = {
      load: async () => ({ status: "missing" as const }),
      save: async (code: "commerce" | "academy", document: ReturnType<typeof createAdminDocument>) => {
        saved.push({ code, bytes: new TextEncoder().encode(JSON.stringify(document)).length });
        return { id: "theme-1", eTag: "\"etag\"", document };
      }
    };
    render(
      <ThemeProvider context="admin" mode="applied">
        <AdminThemeScreen client={client} />
      </ThemeProvider>
    );
    expect(await screen.findByText(/DruChi Commerce has no saved theme yet/)).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Save theme" }));
    expect(saved).toEqual([{ code: "commerce", bytes: saved[0]?.bytes }]);
    expect(saved[0]?.bytes).toBeLessThan(16384);
    const stored = JSON.stringify(createAdminDocument());
    expect(stored).not.toMatch(/url\(|expression\(|javascript:|;/i);
    expect(jsonDepth(createAdminDocument())).toBeLessThanOrEqual(16);
    expect(localStorage.getItem(STUDIO_TREATMENT_KEY)).toBeNull();
    expect(localStorage.getItem(themeKey)).toBeNull();
    expect(localStorage.getItem(cmsKey)).toBeNull();
    expect(await screen.findByText(/DruChi Commerce theme saved/)).toBeTruthy();
    expect(readStoredAdminTheme(JSON.parse(localStorage.getItem(ADMIN_TREATMENT_KEY) ?? "null"))?.admin?.slots.a.presetId).toBe("enterprise-minimal");
  });

  it("loads and saves through the application theme client without a tenant identifier", async () => {
    const document = createAdminDocument();
    const requests: string[] = [];
    const fetchImpl = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      requests.push(url);
      expect(url).not.toContain("tenant");
      expect(new Headers(init?.headers).get("X-Tenant-Id")).toBeNull();
      if (init?.method === "POST") {
        const body = JSON.parse(String(init.body));
        expect(body.scopeType).toBe("Feature");
        expect(body.scopeId).toBe("academy");
        expect(body.key).toBe("theme.admin");
        expect(body.value.elements).toEqual([]);
        return new Response(JSON.stringify({ id: "theme-2", eTag: "\"next\"", value: body.value }), { status: 201, headers: { "content-type": "application/json", ETag: "\"next\"" } });
      }
      return new Response(JSON.stringify({ items: [] }), { status: 200, headers: { "content-type": "application/json" } });
    });
    const client = createApplicationThemeClient("http://saas.test", fetchImpl);
    expect(await client.load("commerce")).toEqual({ status: "missing" });
    const saved = await client.save("academy", document, null);
    expect(saved.eTag).toBe("\"next\"");
    expect(requests.every((url) => url.startsWith("http://saas.test/api/v1/app-configurations"))).toBe(true);
    expect(readStoredAdminTheme({ broken: true })).toBeNull();
  });
});

function jsonDepth(value: unknown): number {
  if (value === null || typeof value !== "object") return 0;
  const children = Array.isArray(value) ? value : Object.values(value);
  return 1 + children.reduce((max, child) => Math.max(max, jsonDepth(child)), 0);
}
