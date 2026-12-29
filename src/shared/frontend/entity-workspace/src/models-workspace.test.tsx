import { fireEvent, render, screen, within } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import {
  DesktopWorkspaceAdapter,
  EntityFormService,
  InMemoryDesktopWindowPort,
  InWindowPopupHost,
  MemoryWorkspaceStateStore,
  MobileWorkspaceAdapter,
  WebWorkspaceAdapter,
  WorkspaceShell,
  createTauriDesktopPort,
  resolvePresentation,
  useWorkspaceSnapshot,
  validatePresentation,
  workspaceRoute,
  workspaceTargetName,
  type EntityFormPresentationMetadata,
  type PresentationPlatform,
  type TrustedWorkspaceContext,
  type WorkspaceContainerAdapter
} from "./index";
import { useState } from "react";

const MODELS_WORKSPACE_ENTITY_ID = "Models";
const MODELS_STABLE_ENTITY_ID = "models";
const STUDIO_ENTITY_AUTHORING_ID = "studio-entity-authoring";
const modelsFormPresentation: EntityFormPresentationMetadata = {
  schemaVersion: 1,
  create: fixtureOperation("hidden", "hidden"),
  edit: fixtureOperation("compact", "collapsible")
};
function formPresentationForEntity(entityId: string): EntityFormPresentationMetadata | null {
  return entityId === MODELS_WORKSPACE_ENTITY_ID || entityId === MODELS_STABLE_ENTITY_ID || entityId === STUDIO_ENTITY_AUTHORING_ID
    ? modelsFormPresentation
    : null;
}
function fixtureOperation(informationBar: "hidden" | "compact", mobileInformationBar: "hidden" | "collapsible") {
  return {
    mode: "workspace" as const,
    target: "auto" as const,
    reusePolicy: "reuse-workspace" as const,
    chrome: { sidebar: "hidden" as const, applicationHeader: "compact" as const, informationBar, breadcrumb: "visible" as const, workspaceTabs: "visible" as const },
    window: { state: "maximized" as const, sizeProfile: "large" as const, resizable: true, rememberState: false },
    mobile: { presentation: "full-screen" as const, informationBar: mobileInformationBar, actions: "sticky-bottom" as const },
    platformOverrides: { mobile: { chrome: { breadcrumb: "hidden" as const, workspaceTabs: "hidden" as const } } }
  };
}


const context: TrustedWorkspaceContext = {
  tenantId: "tenant-a",
  applicationId: "druchi-commerce",
  applicationInstanceId: "dev-commerce-north",
  userId: "user-a",
  origin: "http://localhost:5174"
};

function serviceFor(
  platform: PresentationPlatform,
  adapter: WorkspaceContainerAdapter,
  extras: Partial<ConstructorParameters<typeof EntityFormService>[0]> = {}
) {
  return new EntityFormService({
    context,
    platform,
    adapter,
    store: extras.store ?? new MemoryWorkspaceStateStore(),
    popupHost: extras.popupHost ?? new InWindowPopupHost(),
    applicationCode: "commerce",
    metadataFor: formPresentationForEntity,
    authorize: async (request) => ({ allowed: request.entityId !== "Secret", reason: request.entityId === "Secret" ? "denied" : undefined }),
    workArea: { x: 0, y: 0, width: 1920, height: 1080 },
    saveForm: async (form) => ({ recordId: form.recordId ?? "model-saved" }),
    ...extras
  });
}

describe("Models presentation policy", () => {
  it("resolves create and edit independently and leaves other entities unset", () => {
    const policy = formPresentationForEntity(MODELS_WORKSPACE_ENTITY_ID);
    const stable = formPresentationForEntity(MODELS_STABLE_ENTITY_ID);
    const studio = formPresentationForEntity(STUDIO_ENTITY_AUTHORING_ID);
    expect(policy).toBe(stable);
    expect(studio).toBe(policy);
    expect(formPresentationForEntity("Customer")).toBeNull();
    expect(formPresentationForEntity("Unit")).toBeNull();
    expect(formPresentationForEntity("invoice")).toBeNull();
    expect(formPresentationForEntity("MODELS")).toBeNull();
    expect(validatePresentation(policy)).toEqual([]);
    expect(validatePresentation({ ...policy!, schemaVersion: 2 }).some((item) => item.code === "unsupported-schema")).toBe(true);
    expect(validatePresentation({
      schemaVersion: 1,
      create: { mobile: { informationBar: "expanded" } }
    }).some((item) => item.path.includes("informationBar"))).toBe(true);

    for (const operation of ["create", "edit"] as const) {
      const web = resolvePresentation({ operation, platform: "web", entity: policy, workArea: { x: 0, y: 0, width: 1920, height: 1080 } });
      const desktop = resolvePresentation({ operation, platform: "desktop", entity: policy, workArea: { x: 0, y: 0, width: 1920, height: 1080 }, remembered: { maximized: false, x: 20, y: 20, width: 800, height: 600 } });
      const mobile = resolvePresentation({ operation, platform: "mobile", entity: policy });
      expect(web.mode).toBe("workspace");
      expect(web.requestedState).toBe("maximized");
      expect(web.layout).toBe("fill");
      expect(web.target).toBe("new-tab");
      expect(web.attemptsBrowserResize).toBe(false);
      expect(web.sizeProfile).toBe("large");
      expect(web.sidebar).toBe("hidden");
      expect(web.applicationHeader).toBe("compact");
      expect(web.breadcrumb).toBe("visible");
      expect(web.workspaceTabs).toBe("visible");
      expect(web.metadataGrantsPermission).toBe(false);
      expect(desktop.maximized).toBe(true);
      expect(desktop.layout).toBe("maximized");
      expect(desktop.target).toBe("sdi");
      expect(desktop.width).toBe(1200);
      expect(desktop.height).toBe(850);
      expect(desktop.resizable).toBe(true);
      expect(desktop.rememberState).toBe(false);
      expect(desktop.rememberedStateRestored).toBe(false);
      expect(mobile.layout).toBe("fullscreen");
      expect(mobile.target).toBe("current-window");
      expect(mobile.mobilePresentation).toBe("full-screen");
      expect(mobile.mobileActions).toBe("sticky-bottom");
      expect(mobile.breadcrumb).toBe("hidden");
      expect(mobile.workspaceTabs).toBe("hidden");
      expect(mobile.width).toBe(0);
    }

    const create = resolvePresentation({ operation: "create", platform: "web", entity: policy });
    const edit = resolvePresentation({ operation: "edit", platform: "mobile", entity: policy });
    expect(create.informationBar).toBe("hidden");
    expect(create.informationBarExplicitlyHidden).toBe(true);
    expect(create.mobileInformationBar).toBe("hidden");
    expect(edit.informationBar).toBe("compact");
    expect(edit.mobileInformationBar).toBe("collapsible");
    const view = resolvePresentation({ operation: "view", platform: "desktop", entity: policy });
    expect(view.mode).toBe("popup");
    expect(view.width).toBe(0);
    const omitted = resolvePresentation({ operation: "create", platform: "web" });
    expect(omitted.mode).toBe("popup");
  });

  it("reuses one web target for independent Models forms and keeps popup behaviour", async () => {
    const names: string[] = [];
    const urls: string[] = [];
    const resizeSpy = vi.spyOn(window, "resizeTo").mockImplementation(() => undefined);
    const openSpy = vi.spyOn(window, "open").mockReturnValue({ closed: false, focus() {} } as Window);
    const popup = new InWindowPopupHost();
    const store = new MemoryWorkspaceStateStore();
    const service = serviceFor("web", new WebWorkspaceAdapter({
      open(targetName, url) {
        names.push(targetName);
        urls.push(url);
        return { blocked: false, handle: { targetName, closed: false } };
      },
      focus: () => true,
      isClosed: () => false
    }), { popupHost: popup, store });
    const saved: string[] = [];
    service.communication.subscribe((message) => {
      if (message.type === "record.saved") saved.push(`${message.payload?.entityId}:${message.payload?.recordId}`);
    });

    const created = await service.open({ applicationId: "druchi-commerce", entityId: "Models", operation: "create", initialValues: { draft: "one" } });
    const secondDraft = await service.open({ applicationId: "druchi-commerce", entityId: "Models", operation: "create", initialValues: { draft: "two" } });
    const edited = await service.open({ applicationId: "druchi-commerce", entityId: "Models", operation: "edit", recordId: "model-1", initialValues: { name: "Alpha" } });
    const sameEdit = await service.open({ applicationId: "druchi-commerce", entityId: "Models", operation: "edit", recordId: "model-1" });
    const otherEdit = await service.open({ applicationId: "druchi-commerce", entityId: "models", operation: "edit", recordId: "model-2", initialValues: { name: "Beta" } });
    const unit = await service.open({ applicationId: "druchi-commerce", entityId: "Unit", operation: "create" });

    expect(new Set(names)).toEqual(new Set([workspaceTargetName("druchi-commerce")]));
    expect(names.length).toBeGreaterThan(1);
    expect(urls.every((url) => url === workspaceRoute("commerce", "dev-commerce-north"))).toBe(true);
    expect(urls.some((url) => /token|tenant|password|secret/i.test(url))).toBe(false);
    expect(created.reusedForm).toBe(false);
    expect(secondDraft.formInstanceId).not.toBe(created.formInstanceId);
    expect(sameEdit.reusedForm).toBe(true);
    expect(sameEdit.formInstanceId).toBe(edited.formInstanceId);
    expect(unit.container).toBe("popup");
    expect(popup.opened).toHaveLength(1);
    expect(service.manager.getSnapshot().nativeWindowCount).toBe(0);
    expect(service.manager.getSnapshot().forms.map((form) => form.formInstanceId)).toEqual([
      created.formInstanceId,
      secondDraft.formInstanceId,
      edited.formInstanceId,
      otherEdit.formInstanceId
    ]);
    expect(service.manager.getSnapshot().forms[0]?.presentation.layout).toBe("fill");
    expect(service.manager.getSnapshot().forms[0]?.presentation.attemptsBrowserResize).toBe(false);

    service.manager.markDirty(created.formInstanceId, true, { draft: "one-edited" });
    service.manager.markDirty(otherEdit.formInstanceId, true, { name: "Beta-edited" });
    expect(service.manager.getSnapshot().forms.find((form) => form.formInstanceId === secondDraft.formInstanceId)?.values).toEqual({ draft: "two" });
    await service.save(edited.formInstanceId);
    expect(saved).toEqual(["Models:model-1"]);
    expect(service.manager.getSnapshot().forms.some((form) => form.formInstanceId === edited.formInstanceId)).toBe(true);
    await service.manager.saveAndClose(secondDraft.formInstanceId);
    expect(service.manager.getSnapshot().forms.map((form) => form.formInstanceId)).toEqual([
      created.formInstanceId,
      edited.formInstanceId,
      otherEdit.formInstanceId
    ]);
    expect((await service.close(created.formInstanceId)).status).toBe("confirm");
    expect(service.manager.getSnapshot().forms).toHaveLength(3);
    await service.manager.confirmGuard("discard");
    expect(service.manager.getSnapshot().forms.map((form) => form.formInstanceId)).toEqual([edited.formInstanceId, otherEdit.formInstanceId]);

    const reopened = await service.open({ applicationId: "druchi-commerce", entityId: "Models", operation: "create" });
    expect(reopened.formInstanceId).not.toBe(created.formInstanceId);
    const persisted = JSON.stringify(store.load());
    expect(persisted).not.toMatch(/accessToken|connectionString|password|secret/i);
    expect(resizeSpy).not.toHaveBeenCalled();
    expect(openSpy).not.toHaveBeenCalled();
    resizeSpy.mockRestore();
    openSpy.mockRestore();
  });

  it("requests one maximized desktop window and does not open another for the next form", async () => {
    const port = new InMemoryDesktopWindowPort();
    const service = serviceFor("desktop", new DesktopWorkspaceAdapter(port));
    await service.open({ applicationId: "druchi-commerce", entityId: "Models", operation: "create" });
    await service.open({ applicationId: "druchi-commerce", entityId: "Models", operation: "edit", recordId: "model-9" });
    const label = workspaceTargetName("druchi-commerce");
    expect(port.windows.size).toBe(1);
    expect(port.find(label)?.maximized).toBe(true);
    expect(port.find(label)?.resizable).toBe(true);
    expect(port.find(label)?.width).toBe(1200);
    expect(port.find(label)?.height).toBe(850);
    expect(service.manager.getSnapshot().nativeWindowCount).toBe(1);

    const maximizeCalls: string[] = [];
    const created: string[] = [];
    const binding = {
      label,
      focus: async () => undefined,
      setSize: async () => undefined,
      setMinSize: async () => undefined,
      setPosition: async () => undefined,
      maximize: async () => { maximizeCalls.push("maximize"); },
      unmaximize: async () => undefined,
      close: async () => undefined
    };
    const tauri = createTauriDesktopPort({
      getByLabel: async () => binding,
      create: async (record) => {
        created.push(record.label);
        return binding;
      }
    });
    const native = serviceFor("desktop", new DesktopWorkspaceAdapter(tauri));
    await native.open({ applicationId: "druchi-commerce", entityId: "Models", operation: "create" });
    await native.open({ applicationId: "druchi-commerce", entityId: "Models", operation: "edit", recordId: "model-4" });
    await Promise.resolve();
    expect(created).toEqual([]);
    await vi.waitFor(() => expect(maximizeCalls.length).toBeGreaterThan(0));
    expect(native.manager.getSnapshot().forms).toHaveLength(2);
  });

  it("keeps Models on the mobile route stack and confirms system back", async () => {
    const routes: string[] = [];
    const adapter = new MobileWorkspaceAdapter((route) => routes.push(route));
    const service = serviceFor("mobile", adapter);
    const created = await service.open({ applicationId: "druchi-commerce", entityId: "Models", operation: "create" });
    const edited = await service.open({ applicationId: "druchi-commerce", entityId: "Models", operation: "edit", recordId: "model-3" });
    expect(routes).toEqual([workspaceRoute("commerce", "dev-commerce-north")]);
    expect(adapter.nativeWindowCount).toBe(0);
    expect(adapter.stack).toEqual([created.formInstanceId, edited.formInstanceId]);
    expect(service.manager.getSnapshot().forms[0]?.presentation.layout).toBe("fullscreen");
    expect(service.manager.getSnapshot().forms[0]?.presentation.mobileInformationBar).toBe("hidden");
    expect(service.manager.getSnapshot().forms[1]?.presentation.mobileInformationBar).toBe("collapsible");
    expect(service.manager.getSnapshot().forms[1]?.presentation.mobileActions).toBe("sticky-bottom");
    service.manager.markDirty(edited.formInstanceId, true, { name: "Pending" });
    expect(await service.manager.handleSystemBack()).toBe("confirm");
    expect(adapter.stack).toHaveLength(2);
    await service.manager.confirmGuard("discard");
    expect(service.manager.getSnapshot().forms).toHaveLength(1);
    expect(service.manager.getSnapshot().forms[0]?.values).toEqual({});
  });

  it("does not open Models when authorization denies the operation", async () => {
    const service = serviceFor("web", new WebWorkspaceAdapter({ open: () => ({ blocked: true }), focus: () => false, isClosed: () => true }), {
      authorize: async () => ({ allowed: false, reason: "No production entity permission catalogue is registered." })
    });
    await expect(service.open({ applicationId: "druchi-commerce", entityId: "Models", operation: "create" })).rejects.toThrow(/permission catalogue/);
    expect(service.manager.getSnapshot().forms).toHaveLength(0);
  });
});

function ModelsHarness({ platform }: { platform: PresentationPlatform }) {
  const [service] = useState(() => serviceFor(platform, platform === "mobile" ? new MobileWorkspaceAdapter(() => undefined) : new WebWorkspaceAdapter({
    open: () => ({ blocked: false, handle: { targetName: "tab", closed: false } }),
    focus: () => true,
    isClosed: () => false
  }), {
    saveForm: async () => ({ recordId: "model-saved" })
  }));
  const snapshot = useWorkspaceSnapshot(service.manager);
  return (
    <>
      <button type="button" onClick={() => void service.open({ applicationId: "druchi-commerce", entityId: "Models", operation: "create", initialValues: { draft: "A" } })}>Open create</button>
      <button type="button" onClick={() => void service.open({ applicationId: "druchi-commerce", entityId: "Models", operation: "edit", recordId: "model-7", initialValues: { name: "Seven" } })}>Open edit</button>
      <button type="button" onClick={() => {
        const active = service.manager.getSnapshot().activeFormId;
        if (active) service.manager.markDirty(active, true, { name: "Changed" });
      }}>Mark dirty</button>
      <WorkspaceShell
        snapshot={snapshot}
        onActivate={(id) => service.manager.focus(id)}
        onCloseForm={(id) => void service.close(id)}
        onCloseWorkspace={() => service.manager.closeWorkspace()}
        onSave={(id) => void service.save(id)}
        onSaveAndClose={(id) => void service.manager.saveAndClose(id)}
        onAddAnother={(id) => void service.manager.addAnother(id)}
        onCancel={() => service.manager.cancelGuard()}
        onDiscard={() => void service.manager.confirmGuard("discard")}
        onConfirmSave={() => void service.manager.confirmGuard("save")}
        renderForm={(form) => <p>{`${form.entityId}:${form.operation}:${form.recordId ?? "new"}`}</p>}
      />
    </>
  );
}

describe("Models workspace chrome", () => {
  it("shows maximized web chrome, keeps save open, and closes only the selected form", async () => {
    render(<ModelsHarness platform="web" />);
    fireEvent.click(screen.getByRole("button", { name: "Open create" }));
    expect(await screen.findByRole("tabpanel", { name: /Models create/ })).toBeTruthy();
    expect(document.querySelector("[data-layout='fill']")).toBeTruthy();
    expect(document.querySelector("[data-sidebar='hidden']")).toBeTruthy();
    expect(document.querySelector("[data-header='compact']")).toBeTruthy();
    expect(screen.queryByRole("navigation", { name: "Breadcrumb" })).toBeNull();
    expect(screen.queryByRole("tablist")).toBeNull();
    expect(document.querySelector("[data-information-bar]")).toBeNull();
    expect(screen.getByRole("button", { name: "Save and New" })).toBeTruthy();

    fireEvent.click(screen.getByRole("button", { name: "Open edit" }));
    expect(await screen.findByRole("tabpanel", { name: /Models edit/ })).toBeTruthy();
    expect(screen.queryByRole("combobox", { name: "Workspace form switcher" })).toBeNull();
    expect(screen.getAllByRole("tabpanel", { hidden: true })).toHaveLength(2);
    expect(document.querySelector("[data-information-bar='compact']")).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Save and New" })).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: /^Save$/ }));
    expect(await screen.findByText("Models:edit:model-saved")).toBeTruthy();
    expect(screen.getAllByRole("tabpanel", { hidden: true })).toHaveLength(2);
    fireEvent.click(screen.getByRole("button", { name: "Save and Close" }));
    expect(await screen.findByRole("tabpanel", { name: /Models create/ })).toBeTruthy();
    expect(screen.getAllByRole("tabpanel", { hidden: true })).toHaveLength(1);
    expect(screen.queryByRole("tabpanel", { hidden: true, name: /Models edit/ })).toBeNull();
  });

  it("uses a collapsible mobile information bar and confirms a dirty close", async () => {
    render(<ModelsHarness platform="mobile" />);
    fireEvent.click(screen.getByRole("button", { name: "Open edit" }));
    expect(await screen.findByRole("tabpanel", { name: /Models edit/ })).toBeTruthy();
    expect(document.querySelector("[data-layout='fullscreen']")).toBeTruthy();
    expect(document.querySelector("[data-information-bar='collapsible']")).toBeTruthy();
    expect(screen.queryByRole("combobox", { name: "Workspace form switcher" })).toBeNull();
    expect(screen.queryByRole("tab")).toBeNull();
    fireEvent.click(screen.getByRole("button", { name: "Open create" }));
    expect(await screen.findByRole("tabpanel", { hidden: true, name: /Models create/ })).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Mark dirty" }));
    fireEvent.click(screen.getByRole("button", { name: "Cancel" }));
    const dialog = await screen.findByRole("dialog", { name: "Unsaved changes" });
    fireEvent.click(within(dialog).getByRole("button", { name: "Cancel" }));
    expect(screen.queryByRole("dialog")).toBeNull();
    expect(screen.getAllByRole("tabpanel", { hidden: true })).toHaveLength(2);
  });
});
