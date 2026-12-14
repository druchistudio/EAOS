import { fireEvent, render, screen, within } from "@testing-library/react";
import { useState } from "react";
import { describe, expect, it } from "vitest";
import { EntityFormService, InAppWorkspaceAdapter, MemoryWorkspaceStateStore, WorkspaceShell, useWorkspaceSnapshot, type TrustedWorkspaceContext } from "./index";
import { workspaceActionTitle } from "./ui/shell";

const context: TrustedWorkspaceContext = {
  tenantId: "tenant-a",
  applicationId: "druchi-commerce",
  applicationInstanceId: "dev-commerce-north",
  userId: "user-a",
  origin: "http://localhost:5174"
};

function Harness() {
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
      create: { chrome: { informationBar: "hidden" }, window: { state: "normal", sizeProfile: "compact", width: 750, height: 550 } },
      edit: { chrome: { informationBar: "compact" } }
    }),
    authorize: async () => ({ allowed: true }),
    workArea: { x: 0, y: 0, width: 1440, height: 900 },
    saveForm: async () => ({ recordId: "cust-1" })
  }));
  const snapshot = useWorkspaceSnapshot(service.manager);
  return (
    <>
      <button type="button" onClick={() => void service.open({ applicationId: "druchi-commerce", entityId: "Customer", operation: "create" })}>Open create</button>
      <button type="button" onClick={() => void service.open({ applicationId: "druchi-commerce", entityId: "Customer", operation: "edit", recordId: "cust-1" })}>Open edit</button>
      <button type="button" onClick={() => {
        const active = service.manager.getSnapshot().activeFormId;
        if (active) service.manager.markDirty(active, true, { name: "Ada" });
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
        renderForm={(form) => <p>{form.entityId}</p>}
      />
    </>
  );
}

describe("workspace titles", () => {
  it("uses the operation and entity name", () => {
    expect(workspaceActionTitle("create", "Order")).toBe("New - Order");
    expect(workspaceActionTitle("edit", "Product")).toBe("Edit - Product");
    expect(workspaceActionTitle("view", "Product")).toBe("View - Product");
    expect(workspaceActionTitle("create", "   ")).toBe("New");
  });
});

describe("workspace shell", () => {
  it("shows metadata chrome, keeps both forms, and confirms a dirty close", async () => {
    render(<Harness />);
    expect(screen.getByText(/No production entity definitions/)).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Open create" }));
    expect(await screen.findByRole("tabpanel", { name: /Customer create/ })).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Open edit" }));
    expect(await screen.findByRole("tabpanel", { name: /Customer edit/ })).toBeTruthy();
    expect(screen.queryByRole("combobox", { name: "Workspace form switcher" })).toBeNull();
    expect(screen.queryByRole("button", { name: "Close workspace" })).toBeNull();
    expect(screen.getByRole("heading", { name: "Edit" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Close Entity Workspace" }).getAttribute("data-variant")).toBe("danger");
    expect(screen.getAllByRole("tabpanel", { hidden: true })).toHaveLength(2);
    expect(screen.queryByRole("tablist")).toBeNull();
    expect(screen.queryByRole("navigation", { name: "Breadcrumb" })).toBeNull();
    expect(document.querySelector("[data-information-bar='compact']")).toBeTruthy();
    expect(document.querySelector("[data-sidebar='hidden']")).toBeTruthy();
    expect(document.querySelector("[data-header='compact']")).toBeTruthy();
    expect(document.querySelector("[data-layout='constrained']")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Mark dirty" }));
    fireEvent.click(screen.getByRole("button", { name: "Close Entity Workspace" }));
    fireEvent.click(within(screen.getByRole("dialog", { name: "Close workspace" })).getByRole("button", { name: "Cancel" }));
    expect(screen.getAllByRole("tabpanel", { hidden: true })).toHaveLength(2);
    fireEvent.click(screen.getByRole("button", { name: "Cancel" }));
    const dialog = screen.getByRole("dialog", { name: "Unsaved changes" });
    fireEvent.click(within(dialog).getByRole("button", { name: "Cancel" }));
    expect(screen.queryByRole("dialog")).toBeNull();
    expect(screen.getAllByRole("tabpanel", { hidden: true })).toHaveLength(2);
  });
});
