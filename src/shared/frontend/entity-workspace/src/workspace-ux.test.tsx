import { fireEvent, render, screen } from "@testing-library/react";
import { useState } from "react";
import { describe, expect, it } from "vitest";
import { EntityFormService, InAppWorkspaceAdapter, MemoryWorkspaceStateStore, WorkspaceShell, useWorkspaceSnapshot, type TrustedWorkspaceContext } from "./index";

const context: TrustedWorkspaceContext = {
  tenantId: "tenant-a",
  applicationId: "druchi-commerce",
  applicationInstanceId: "dev-commerce-north",
  userId: "user-a",
  origin: "http://localhost:5174"
};

function Harness({ fail = false }: { fail?: boolean }) {
  const [service] = useState(() => new EntityFormService({
    context,
    platform: "web",
    adapter: new InAppWorkspaceAdapter(),
    store: new MemoryWorkspaceStateStore(),
    popupHost: { open() {}, close() {} },
    applicationCode: "commerce",
    metadataFor: () => ({
      schemaVersion: 1,
      defaults: { mode: "workspace", chrome: { sidebar: "hidden", applicationHeader: "compact", workspaceTabs: "visible", breadcrumb: "visible" } },
      create: { chrome: { informationBar: "hidden" }, window: { state: "maximized", sizeProfile: "large", width: 1200, height: 850 } },
      edit: { chrome: { informationBar: "compact" } }
    }),
    authorize: async () => ({ allowed: true }),
    workArea: { x: 0, y: 0, width: 1440, height: 900 },
    saveForm: async (form) => {
      if (fail || form.values.fail === true) throw new Error("Save failed");
      return { recordId: "saved-1" };
    }
  }));
  const snapshot = useWorkspaceSnapshot(service.manager);
  const active = snapshot.forms.find((form) => form.formInstanceId === snapshot.activeFormId);
  return (
    <>
      <button type="button" onClick={() => void service.open({
        applicationId: "druchi-commerce",
        entityId: "Customer",
        operation: "create",
        parentContext: "catalogue",
        title: "New Entity",
        initialValues: { pluginId: "catalogue", name: "Draft", fail }
      })}>Open create</button>
      <button type="button" onClick={() => void service.manager.addAnother(snapshot.activeFormId ?? "").catch(() => undefined)}>Save and New command</button>
      <p data-testid="active-values">{JSON.stringify(active?.values ?? {})}</p>
      <p data-testid="form-count">{snapshot.forms.length}</p>
      <WorkspaceShell
        snapshot={snapshot}
        onActivate={(id) => service.manager.focus(id)}
        onCloseForm={(id) => void service.close(id)}
        onCloseWorkspace={() => service.manager.closeWorkspace()}
        onSave={(id) => void service.save(id).catch(() => undefined)}
        onSaveAndClose={(id) => void service.manager.saveAndClose(id).catch(() => undefined)}
        onAddAnother={(id) => void service.manager.addAnother(id).catch(() => undefined)}
        onCancel={() => service.manager.cancelGuard()}
        onDiscard={() => void service.manager.confirmGuard("discard")}
        onConfirmSave={() => void service.manager.confirmGuard("save")}
        renderForm={(form) => <label>Customer name<input aria-label="Customer name" defaultValue={String(form.values.name ?? "")} /></label>}
      />
    </>
  );
}

describe("workspace form presentation", () => {
  it("scrolls the form above a persistent success and danger footer", async () => {
    render(<Harness />);
    fireEvent.click(screen.getByRole("button", { name: "Open create" }));
    const panel = await screen.findByRole("tabpanel", { name: "New Entity" });
    const forms = document.querySelector(".eaos-forms");
    const footer = screen.getByRole("toolbar", { name: "Entity form actions" });
    expect(forms?.contains(panel)).toBe(true);
    expect(forms?.contains(footer)).toBe(false);
    expect(document.querySelector("style")?.textContent).toContain("overflow: auto");
    expect(document.querySelector("style")?.textContent).toContain("safe-area-inset-bottom");
    expect(footer.className).toContain("eaos-action-footer");
    expect(footer.compareDocumentPosition(forms as Node) & Node.DOCUMENT_POSITION_PRECEDING).toBeTruthy();
    expect(screen.getByRole("button", { name: "Save" }).getAttribute("data-variant")).toBe("success");
    expect(screen.getByRole("button", { name: "Save and Close" }).getAttribute("data-variant")).toBe("success");
    expect(screen.getByRole("button", { name: "Save and New" }).getAttribute("data-variant")).toBe("success");
    expect(screen.getByRole("button", { name: "Cancel" }).getAttribute("data-variant")).toBe("danger");
    expect(screen.queryByText("Entity workspace")).toBeNull();
    expect(screen.queryByText("Primary actions stay available.")).toBeNull();
    expect(screen.queryByText("Create and Add Another")).toBeNull();
    expect(screen.queryByRole("navigation", { name: "Breadcrumb" })).toBeNull();
    expect(panel.textContent).not.toContain("create");
  });

  it("replaces a saved create form with a fresh draft and keeps the failed draft", async () => {
    render(<Harness />);
    fireEvent.click(screen.getByRole("button", { name: "Open create" }));
    await screen.findByRole("tabpanel", { name: "New Entity" });
    expect(screen.getByTestId("active-values").textContent).toContain("Draft");
    fireEvent.click(screen.getByRole("button", { name: "Save and New" }));
    await screen.findByText('{"pluginId":"catalogue"}');
    expect(screen.getByTestId("form-count").textContent).toBe("1");
    expect(screen.getByRole("tabpanel", { name: "New Entity" })).toBeTruthy();
    expect((screen.getByLabelText("Customer name") as HTMLInputElement).value).toBe("");
  });

  it("keeps the current form when save and new fails", async () => {
    render(<Harness fail />);
    fireEvent.click(screen.getByRole("button", { name: "Open create" }));
    await screen.findByRole("tabpanel", { name: "New Entity" });
    fireEvent.click(screen.getByRole("button", { name: "Save and New" }));
    expect((await screen.findByRole("alert")).textContent).toContain("Save failed");
    expect(screen.getByTestId("form-count").textContent).toBe("1");
    expect(screen.getByTestId("active-values").textContent).toContain("Draft");
  });
});
