import { describe, expect, it, vi } from "vitest";
import {
  DesktopWorkspaceAdapter,
  EntityFormService,
  InMemoryDesktopWindowPort,
  InWindowPopupHost,
  MemoryWorkspaceStateStore,
  MobileWorkspaceAdapter,
  SessionWorkspaceStateStore,
  TenantDraftStore,
  WebWorkspaceAdapter,
  assertWorkspaceUrlSafe,
  createBrowserWebTabPort,
  createTauriDesktopPort,
  draftStorageKey,
  readAuthorityFromUrl,
  resolvePresentation,
  resolveSizeProfile,
  validatePresentation,
  validateWorkspaceMessage,
  workspaceRoute,
  workspaceTargetName,
  type EntityFormPresentationMetadata,
  type TrustedWorkspaceContext,
  type WebTabPort
} from "./index";

const context: TrustedWorkspaceContext = {
  tenantId: "tenant-a",
  applicationId: "druchi-commerce",
  applicationInstanceId: "dev-commerce-north",
  userId: "user-a",
  origin: "http://localhost:5174"
};

const customer: EntityFormPresentationMetadata = {
  schemaVersion: 1,
  defaults: {
    mode: "workspace",
    chrome: { sidebar: "hidden", applicationHeader: "compact", breadcrumb: "visible", workspaceTabs: "visible" },
    window: { state: "auto", sizeProfile: "standard", rememberState: true }
  },
  create: { chrome: { informationBar: "hidden" }, window: { state: "normal", sizeProfile: "compact", width: 750, height: 550, minWidth: 600, minHeight: 450, resizable: true, rememberState: true } },
  edit: { chrome: { informationBar: "compact" } },
  view: { chrome: { informationBar: "expanded" } }
};

const product: EntityFormPresentationMetadata = {
  schemaVersion: 1,
  create: {
    mode: "workspace",
    window: { state: "normal", sizeProfile: "standard", width: 1000, height: 700 }
  }
};

const invoice: EntityFormPresentationMetadata = {
  schemaVersion: 1,
  create: {
    mode: "workspace",
    chrome: { sidebar: "hidden", applicationHeader: "compact", informationBar: "compact" },
    window: { state: "maximized", sizeProfile: "large", minWidth: 1000, minHeight: 700, resizable: true, rememberState: false },
    platformOverrides: {
      web: { window: { state: "maximized" } },
      desktop: { window: { state: "maximized", sizeProfile: "large" } },
      mobile: { mobile: { presentation: "full-screen" } }
    }
  }
};

function serviceFor(platform: "web" | "desktop" | "mobile", adapter: ConstructorParameters<typeof EntityFormService>[0]["adapter"], extras: Partial<ConstructorParameters<typeof EntityFormService>[0]> = {}) {
  return new EntityFormService({
    context,
    platform,
    adapter,
    store: extras.store ?? new MemoryWorkspaceStateStore(),
    popupHost: extras.popupHost ?? new InWindowPopupHost(),
    applicationCode: "commerce",
    metadataFor: (entityId) => (entityId === "Customer" ? customer : entityId === "Product" ? product : entityId === "SalesInvoice" ? invoice : entityId === "Unit" ? { schemaVersion: 1, create: { mode: "popup", window: { state: "normal", width: 750, height: 550 } } } : null),
    authorize: async (request) => ({ allowed: request.entityId !== "Secret" }),
    workArea: { x: 0, y: 0, width: 1600, height: 1000 },
    saveForm: async (form) => ({ recordId: form.recordId ?? "saved-1" }),
    ...extras
  });
}

describe("presentation metadata", () => {
  it("rejects unsupported schema, secrets, and invalid targets", () => {
    const diagnostics = validatePresentation({
      schemaVersion: 2,
      extensions: { accessToken: "secret" },
      create: { platformOverrides: { web: { target: "sdi" } }, mobile: { informationBar: "expanded" } }
    });
    expect(diagnostics.map((item) => item.code)).toContain("unsupported-schema");
    expect(diagnostics.some((item) => item.path.includes("accessToken"))).toBe(true);
    expect(diagnostics.some((item) => item.path.includes("target"))).toBe(true);
  });

  it("keeps popup sizing off and resolves create, edit, and platform overrides", () => {
    const popup = resolvePresentation({
      operation: "create",
      platform: "desktop",
      entity: { schemaVersion: 1, create: { mode: "popup", window: { width: 750, height: 550, state: "normal" } } },
      workArea: { x: 0, y: 0, width: 1600, height: 1000 }
    });
    expect(popup.mode).toBe("popup");
    expect(popup.windowSizingApplied).toBe(false);
    expect(popup.width).toBe(0);
    expect(popup.contentWidth).toBe(0);
    expect(popup.attemptsBrowserResize).toBe(false);
    expect(popup.metadataGrantsPermission).toBe(false);

    const create = resolvePresentation({ operation: "create", platform: "web", entity: customer, workArea: { x: 0, y: 0, width: 1440, height: 900 } });
    const edit = resolvePresentation({ operation: "edit", platform: "web", entity: customer, workArea: { x: 0, y: 0, width: 1440, height: 900 } });
    expect(create.informationBar).toBe("hidden");
    expect(create.informationBarSource).toBe("operation");
    expect(edit.informationBar).toBe("compact");
    expect(create.sidebar).toBe("hidden");
    expect(create.layout).toBe("constrained");

    const web = resolvePresentation({ operation: "create", platform: "web", entity: invoice, workArea: { x: 0, y: 0, width: 1440, height: 900 } });
    const desktop = resolvePresentation({ operation: "create", platform: "desktop", entity: invoice, workArea: { x: 0, y: 0, width: 1920, height: 1080 } });
    expect(web.layout).toBe("fill");
    expect(web.attemptsBrowserResize).toBe(false);
    expect(web.width).toBe(0);
    expect(desktop.maximized).toBe(true);
    expect(desktop.windowSizingApplied).toBe(true);
  });

  it("resolves auto profiles from layout complexity and rejects off-screen remembered state", () => {
    expect(resolveSizeProfile("auto", { visibleFieldCount: 40, tabCount: 1, sectionCount: 1, childGridCount: 0, transactionLayout: false, simultaneousPanelCount: 1 })).toBe("standard");
    expect(resolveSizeProfile("auto", { visibleFieldCount: 2, tabCount: 1, sectionCount: 1, childGridCount: 1, transactionLayout: false, simultaneousPanelCount: 1 })).toBe("large");
    const restored = resolvePresentation({
      operation: "create",
      platform: "desktop",
      entity: { schemaVersion: 1, create: { mode: "workspace", window: { state: "remember", sizeProfile: "auto", rememberState: true } } },
      complexity: { visibleFieldCount: 2, tabCount: 1, sectionCount: 1, childGridCount: 0, transactionLayout: false, simultaneousPanelCount: 1 },
      workArea: { x: 0, y: 0, width: 1600, height: 1000 },
      remembered: { maximized: false, x: 40, y: 40, width: 800, height: 600 }
    });
    expect(restored.rememberedStateRestored).toBe(true);
    expect(restored.width).toBe(800);
    const offscreen = resolvePresentation({
      operation: "create",
      platform: "desktop",
      entity: { schemaVersion: 1, create: { mode: "workspace", window: { state: "remember", sizeProfile: "auto", rememberState: true } } },
      complexity: { visibleFieldCount: 2, tabCount: 1, sectionCount: 1, childGridCount: 0, transactionLayout: false, simultaneousPanelCount: 1 },
      workArea: { x: 0, y: 0, width: 1600, height: 1000 },
      remembered: { maximized: false, x: 2000, y: 40, width: 800, height: 600 }
    });
    expect(offscreen.rememberedStateRestored).toBe(false);
    expect(offscreen.width).toBe(750);
  });
});

describe("entity form service and workspace", () => {
  it("opens customer and product forms in one web target and preserves popup behaviour", async () => {
    const names: string[] = [];
    const urls: string[] = [];
    const port: WebTabPort = {
      open(targetName, url) {
        names.push(targetName);
        urls.push(url);
        return { blocked: false, handle: { targetName, closed: false } };
      },
      focus: () => true,
      isClosed: () => false
    };
    const popup = new InWindowPopupHost();
    const openSpy = vi.spyOn(window, "open").mockReturnValue({ closed: false, focus() {} } as Window);
    const resizeSpy = vi.spyOn(window, "resizeTo").mockImplementation(() => undefined);
    const service = serviceFor("web", new WebWorkspaceAdapter(port), { popupHost: popup });
    const saved: string[] = [];
    service.communication.subscribe((message) => {
      if (message.type === "record.saved") saved.push(String(message.payload?.entityId));
    });

    const created = await service.open({ applicationId: "druchi-commerce", entityId: "Customer", operation: "create" });
    const edited = await service.open({ applicationId: "druchi-commerce", entityId: "Customer", operation: "edit", recordId: "cust-1" });
    const again = await service.open({ applicationId: "druchi-commerce", entityId: "Customer", operation: "edit", recordId: "cust-1" });
    const otherContext = await service.open({ applicationId: "druchi-commerce", entityId: "Customer", operation: "edit", recordId: "cust-1", parentContext: "invoice" });
    const productForm = await service.open({ applicationId: "druchi-commerce", entityId: "Product", operation: "create" });
    const unit = await service.open({ applicationId: "druchi-commerce", entityId: "Unit", operation: "create" });

    expect(new Set(names)).toEqual(new Set([workspaceTargetName("druchi-commerce")]));
    expect(urls.every((url) => url === workspaceRoute("commerce", "dev-commerce-north"))).toBe(true);
    expect(urls.some((url) => url.includes("token") || url.includes("tenant"))).toBe(false);
    expect(service.manager.getSnapshot().forms.map((form) => form.formInstanceId)).toEqual([created.formInstanceId, edited.formInstanceId, otherContext.formInstanceId, productForm.formInstanceId]);
    expect(again.reusedForm).toBe(true);
    expect(again.formInstanceId).toBe(edited.formInstanceId);
    expect(unit.container).toBe("popup");
    expect(popup.opened[0]).not.toHaveProperty("width");
    expect(openSpy).not.toHaveBeenCalled();
    expect(resizeSpy).not.toHaveBeenCalled();
    expect(service.manager.getSnapshot().nativeWindowCount).toBe(0);

    service.manager.markDirty(created.formInstanceId, true, { name: "North" });
    service.manager.focus(edited.formInstanceId);
    expect(service.manager.getSnapshot().forms.find((form) => form.formInstanceId === created.formInstanceId)?.values).toEqual({ name: "North" });
    await service.save(created.formInstanceId);
    expect(saved).toEqual(["Customer"]);
    expect(service.manager.getSnapshot().forms.some((form) => form.formInstanceId === created.formInstanceId)).toBe(true);
    await service.manager.saveAndClose(productForm.formInstanceId);
    expect(service.manager.getSnapshot().forms.some((form) => form.formInstanceId === productForm.formInstanceId)).toBe(false);
    expect(service.manager.getSnapshot().forms.some((form) => form.formInstanceId === edited.formInstanceId)).toBe(true);
    openSpy.mockRestore();
    resizeSpy.mockRestore();
  });

  it("falls back when the named tab is blocked and restores only authorized forms", async () => {
    const port: WebTabPort = { open: () => ({ blocked: true }), focus: () => false, isClosed: () => true };
    const store = new MemoryWorkspaceStateStore();
    const service = serviceFor("web", new WebWorkspaceAdapter(port), { store });
    const handle = await service.open({ applicationId: "druchi-commerce", entityId: "Customer", operation: "create", initialValues: { name: "Kept" } });
    expect(handle.container).toBe("in-app-fallback");
    service.manager.markDirty(handle.formInstanceId, true, { name: "Kept" });
    const failing = serviceFor("web", new WebWorkspaceAdapter(port), {
      store,
      saveForm: async () => {
        throw new Error("db down");
      }
    });
    await failing.manager.restore(async () => true);
    const restored = failing.manager.getSnapshot().forms[0];
    expect(restored?.values).toEqual({ name: "Kept" });
    await expect(failing.save(restored!.formInstanceId)).rejects.toThrow("db down");
    expect(failing.manager.getSnapshot().forms[0]?.dirty).toBe(true);
    expect(failing.manager.getSnapshot().forms[0]?.values).toEqual({ name: "Kept" });

    const next = serviceFor("web", new WebWorkspaceAdapter(port), { store });
    const result = await next.manager.restore(async (form) => form.entityId !== "Customer");
    expect(result.rejected).toHaveLength(1);
    expect(result.restored).toHaveLength(0);
  });

  it("uses one desktop window, maximizes, restores, and guards dirty close", async () => {
    const port = new InMemoryDesktopWindowPort();
    const service = serviceFor("desktop", new DesktopWorkspaceAdapter(port));
    await service.open({ applicationId: "druchi-commerce", entityId: "SalesInvoice", operation: "create" });
    await service.open({ applicationId: "druchi-commerce", entityId: "Customer", operation: "create" });
    expect(port.windows.size).toBe(1);
    const label = workspaceTargetName("druchi-commerce");
    expect(port.find(label)?.width).toBe(750);
    expect(port.find(label)?.maximized).toBe(false);
    const invoiceForm = service.manager.getSnapshot().forms[0]!;
    service.manager.focus(invoiceForm.formInstanceId);
    expect(port.find(label)?.maximized).toBe(true);
    const active = service.manager.getSnapshot().forms[1]!;
    service.manager.markDirty(active.formInstanceId, true, { name: "Ada" });
    let release: (value: { recordId: string }) => void = () => undefined;
    const slow = serviceFor("desktop", new DesktopWorkspaceAdapter(new InMemoryDesktopWindowPort()), {
      saveForm: () => new Promise((resolve) => { release = resolve; })
    });
    const opened = await slow.open({ applicationId: "druchi-commerce", entityId: "Customer", operation: "edit", recordId: "cust-9" });
    slow.manager.markDirty(opened.formInstanceId, true, { name: "Ada" });
    const pending = slow.save(opened.formInstanceId);
    expect(slow.manager.requestCloseWorkspace().status).toBe("blocked");
    release({ recordId: "cust-9" });
    await pending;
    const decision = await service.close(active.formInstanceId);
    expect(decision.status).toBe("confirm");
    expect(service.manager.getSnapshot().forms).toHaveLength(2);
    await service.manager.confirmGuard("discard");
    expect(service.manager.getSnapshot().forms).toHaveLength(1);
    expect(port.windows.size).toBe(1);
  });

  it("keeps mobile inside the current window and protects dirty back navigation", async () => {
    const routes: string[] = [];
    const adapter = new MobileWorkspaceAdapter((route) => routes.push(route));
    const service = serviceFor("mobile", adapter);
    const first = await service.open({ applicationId: "druchi-commerce", entityId: "Customer", operation: "create" });
    const second = await service.open({ applicationId: "druchi-commerce", entityId: "Product", operation: "create" });
    expect(routes).toEqual([workspaceRoute("commerce", "dev-commerce-north")]);
    expect(adapter.nativeWindowCount).toBe(0);
    expect(adapter.stack).toEqual([first.formInstanceId, second.formInstanceId]);
    expect(service.manager.getSnapshot().forms[0]?.presentation.layout).toBe("fullscreen");
    service.manager.markDirty(second.formInstanceId, true, { sku: "A" });
    expect(await service.manager.handleSystemBack()).toBe("confirm");
    expect(adapter.stack).toHaveLength(2);
    await service.manager.confirmGuard("discard");
    expect(service.manager.getSnapshot().forms).toHaveLength(1);
    expect(await service.manager.handleSystemBack()).toBe("closed-form");
    expect(service.manager.getSnapshot().forms).toHaveLength(0);
  });

  it("rejects untrusted authority, unsafe urls, and invalid workspace messages", async () => {
    const service = serviceFor("web", new WebWorkspaceAdapter({ open: () => ({ blocked: true }), focus: () => false, isClosed: () => true }));
    await expect(service.open({ applicationId: "other", entityId: "Customer", operation: "create" })).rejects.toThrow(/trusted context/);
    await expect(service.open({ applicationId: "druchi-commerce", entityId: "Secret", operation: "view", recordId: "1" })).rejects.toThrow(/grant/);
    await expect(service.open(Object.assign({ applicationId: "druchi-commerce", entityId: "Customer", operation: "edit" as const, recordId: "1" }, { tenantId: "browser" }))).rejects.toThrow(/authority/);
    expect(() => assertWorkspaceUrlSafe("/workspace?access_token=secret")).toThrow(/cannot carry/);
    expect(readAuthorityFromUrl("?tenantId=browser-tenant&access_token=secret")).toEqual({ ignored: true, tenantId: null, accessToken: null });
    const bad = validateWorkspaceMessage({ schemaVersion: 1, messageId: "m", correlationId: "c", workspaceId: "other", type: "record.saved", payload: { accessToken: "x" }, timestamp: "t" }, { expectedWorkspaceId: service.workspaceId, expectedOrigin: context.origin, actualOrigin: "https://evil.example" });
    expect(bad.ok).toBe(false);
    const received = service.communication.receive({ schemaVersion: 1, messageId: "m", correlationId: "c", workspaceId: service.workspaceId, type: "record.saved", payload: { authorized: true }, timestamp: "t" }, context.origin);
    expect(received?.type).toBe("record.saved");
    expect(service.communication.grantsAuthorization).toBe(false);
  });
});

describe("desktop binding, session restore, and draft isolation", () => {
  it("focuses an existing Tauri label instead of creating a second window", async () => {
    const created: string[] = [];
    const binding = { label: "eaos-entity-workspace:druchi-commerce", focus: async () => undefined, setSize: async () => undefined, setMinSize: async () => undefined, setPosition: async () => undefined, maximize: async () => undefined, unmaximize: async () => undefined, close: async () => undefined };
    const port = createTauriDesktopPort({
      getByLabel: async () => binding,
      create: async (record) => {
        created.push(record.label);
        return binding;
      }
    });
    port.create({ label: binding.label, focused: true, maximized: false, x: 0, y: 0, width: 750, height: 550, minWidth: 600, minHeight: 450, resizable: true, closed: false });
    port.create({ label: binding.label, focused: true, maximized: false, x: 0, y: 0, width: 1000, height: 700, minWidth: 700, minHeight: 500, resizable: true, closed: false });
    await Promise.resolve();
    expect(created).toEqual([]);
  });

  it("stores workspace state without tokens and scopes draft SQL to the tenant", () => {
    const storage = new Map<string, string>();
    const session = new SessionWorkspaceStateStore({
      getItem: (key) => storage.get(key) ?? null,
      setItem: (key, value) => void storage.set(key, value)
    }, "ws:tenant-a");
    session.save({
      schemaVersion: 1,
      workspaceId: "ws:tenant-a",
      tenantId: "tenant-a",
      applicationId: "druchi-commerce",
      applicationInstanceId: "dev-commerce-north",
      activeFormId: null,
      forms: [],
      remembered: {},
      ...({ accessToken: "secret" } as object)
    });
    expect(JSON.stringify([...storage.values()])).not.toContain("secret");
    const sql: string[] = [];
    const drafts = new TenantDraftStore({
      run: (statement) => sql.push(statement),
      get: (statement) => {
        sql.push(statement);
        return null;
      }
    }, { tenantId: "tenant-a", userId: "user-a", applicationInstanceId: "dev-commerce-north" });
    drafts.put("form-1", "{\"name\":\"Ada\"}");
    drafts.get("form-1");
    expect(sql[0]).toContain("tenant_id");
    expect(sql[1]).toContain("tenant_id = @tenant");
    expect(draftStorageKey("tenant-a", "user-a", "dev-commerce-north", "form-1")).not.toBe(draftStorageKey("tenant-b", "user-a", "dev-commerce-north", "form-1"));
  });

  it("reuses a named browser target through the browser port", () => {
    const opened: string[] = [];
    const handle = { closed: false, focus() {} } as Window;
    const port = createBrowserWebTabPort((url, target) => {
      opened.push(`${target}|${url}`);
      return handle;
    });
    expect(port.open("eaos-entity-workspace:druchi-commerce", workspaceRoute("commerce", "dev-commerce-north")).blocked).toBe(false);
    expect(port.open("eaos-entity-workspace:druchi-commerce", workspaceRoute("commerce", "dev-commerce-north")).blocked).toBe(false);
    expect(opened).toHaveLength(1);
    const blocked = createBrowserWebTabPort(() => null);
    expect(blocked.open("eaos-entity-workspace:druchi-commerce", "/applications/commerce/instances/dev-commerce-north/workspace").blocked).toBe(true);
  });
});
