import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import App from "../App";
import { ModelsWorkspace } from "./EntityAuthoring";
import { StudioAuthoringWorkspace } from "./StudioAuthoringWorkspace";
import type { AuthoringEntity, CataloguePlugin, DefineEntityInput } from "./platformAuthoringApi";
import { InMemoryDesktopWindowPort } from "@eaos/entity-workspace";
import { launchStudioEntityAuthoring, resetStudioAuthoringWorkspaceState } from "./studioAuthoringLaunch";

const plugin: CataloguePlugin = {
  revision: 1,
  savedAtUtc: "2026-12-03T17:15:00Z",
  status: "Active",
  pluginId: "product-catalogue",
  pluginCode: "catalogue",
  name: "Product Catalogue",
  description: "Catalogue plugin",
  publisherId: "druchi",
  version: "1.0.0",
  contractCompatibility: "^1.0.0",
  schemaCompatibility: "^1.0.0",
  supportedApplications: [],
  dependencies: [],
  declaredCapabilities: [],
  requiredCapabilities: [],
  databaseRequirements: []
};

const product: AuthoringEntity = {
  definitionId: "product-definition",
  entityId: "product",
  name: "Product",
  description: "Sellable item",
  pluginId: "product-catalogue",
  namespace: "product-catalogue",
  schemaVersion: "1.0.0",
  definitionVersion: "1.0.0",
  fields: [{
    declarationId: "product-name",
    fieldId: "name",
    displayLabel: "Name",
    dataType: "Text",
    required: true,
    nullable: false,
    financial: false
  }]
};

const invoice: AuthoringEntity = {
  ...product,
  definitionId: "invoice-definition",
  entityId: "invoice",
  name: "Invoice",
  description: "Billing document",
  fields: [{ ...product.fields[0], declarationId: "invoice-number", fieldId: "number", displayLabel: "Number" }]
};

function renderModels(entities: AuthoringEntity[], onSave: (input: DefineEntityInput) => Promise<boolean> = async () => true) {
  return render(<ModelsWorkspace
    plugins={[plugin]}
    pluginLoad="ready"
    busy={false}
    diagnostics={[]}
    onList={async () => entities}
    onSave={async (_pluginId, input) => onSave(input)}
    onDelete={async () => true}
  />);
}

async function fillCreate(user: ReturnType<typeof userEvent.setup>, panel: HTMLElement) {
  await user.type(within(panel).getByLabelText("Entity name"), "Widget");
  await user.type(within(panel).getByLabelText("Entity code"), "widget");
  await user.type(within(panel).getByLabelText("Definition id"), "widget-definition");
  await user.click(within(panel).getByRole("button", { name: "Add Field" }));
  const fieldDialog = await screen.findByRole("dialog", { name: "Add Field" });
  await user.type(within(fieldDialog).getByLabelText("Field name"), "name");
  await user.type(within(fieldDialog).getByLabelText("Declaration id"), "widget-name");
  await user.type(within(fieldDialog).getByLabelText("Display label"), "Name");
  await user.click(within(fieldDialog).getByRole("button", { name: "Save Field" }));
}

describe("Studio Models workspace launch", () => {
  it("opens New Entity in the workspace and keeps the Models page available", async () => {
    const user = userEvent.setup();
    window.history.replaceState(null, "", "/models");
    renderModels([]);
    await user.click(screen.getByRole("button", { name: "New Entity" }));
    const panel = await screen.findByRole("tabpanel", { name: "New Entity" });
    const workspace = screen.getByRole("region", { name: "Entity workspace" });
    expect(screen.queryByRole("dialog", { name: "New Entity" })).toBeNull();
    expect(workspace.getAttribute("data-layout")).toBe("fill");
    expect(workspace.getAttribute("data-sidebar")).toBe("hidden");
    expect(workspace.getAttribute("data-header")).toBe("compact");
    expect(screen.queryByRole("navigation", { name: "Breadcrumb" })).toBeNull();
    expect(screen.queryByRole("tablist")).toBeNull();
    expect(screen.queryByText("Entity workspace")).toBeNull();
    expect(screen.queryByText("Primary actions stay available.")).toBeNull();
    expect(screen.getByRole("button", { name: "Save and New" })).toBeTruthy();
    expect(screen.getByRole("toolbar", { name: "Entity form actions" }).className).toContain("eaos-action-footer");
    expect(screen.queryByRole("region", { name: "Record information" })).toBeNull();
    expect(within(panel).getByRole("form", { name: "New Entity" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "New Entity" })).toBeTruthy();
    expect(window.location.pathname).toBe("/models");
    expect(window.location.search).toBe("");
  });

  it("loads the selected entity for Edit Entity without the legacy dialog", async () => {
    const user = userEvent.setup();
    renderModels([product]);
    await user.click(await screen.findByRole("button", { name: "Edit product" }));
    const panel = await screen.findByRole("tabpanel", { name: "Edit product" });
    expect(screen.queryByRole("dialog", { name: "Edit Entity" })).toBeNull();
    expect((within(panel).getByLabelText("Entity name") as HTMLInputElement).value).toBe("Product");
    expect(await screen.findByRole("heading", { name: "Edit - Product" })).toBeTruthy();
    await user.type(within(panel).getByLabelText("Entity name"), " renamed");
    expect(screen.getByRole("heading", { name: "Edit - Product" })).toBeTruthy();
    expect(screen.queryByRole("heading", { name: "Edit - Product renamed" })).toBeNull();
    expect((within(panel).getByLabelText("Entity code") as HTMLInputElement).value).toBe("product");
    expect((within(panel).getByLabelText("Entity code") as HTMLInputElement).disabled).toBe(true);
    expect(panel.getAttribute("data-information-bar")).toBe("compact");
    expect(panel.textContent).not.toContain("studio-entity-authoring");
    expect(screen.queryByRole("button", { name: "Save and New" })).toBeNull();
  });

  it("keeps independent drafts and edits side by side and reuses the same edit", async () => {
    const user = userEvent.setup();
    renderModels([product, invoice]);
    await user.click(screen.getByRole("button", { name: "New Entity" }));
    const created = await screen.findByRole("tabpanel", { name: "New Entity" });
    await user.type(within(created).getByLabelText("Entity name"), "Alpha draft");
    await user.click(screen.getByRole("button", { name: "New Entity" }));
    expect(screen.queryByRole("combobox", { name: "Workspace form switcher" })).toBeNull();
    const drafts = screen.getAllByRole("tabpanel", { hidden: true }).filter((panel) => panel.getAttribute("aria-label") === "New Entity");
    expect(drafts).toHaveLength(2);
    const names = drafts.map((panel) => (within(panel).getByLabelText("Entity name") as HTMLInputElement).value);
    expect(names).toContain("Alpha draft");
    expect(names).toContain("");

    await user.click(screen.getByRole("button", { name: "Edit product" }));
    const productPanel = await screen.findByRole("tabpanel", { name: "Edit product" });
    await user.type(within(productPanel).getByLabelText("Description"), " edited");
    await user.click(screen.getByRole("button", { name: "Edit invoice" }));
    const invoicePanel = await screen.findByRole("tabpanel", { name: "Edit invoice" });
    expect((within(invoicePanel).getByLabelText("Entity name") as HTMLInputElement).value).toBe("Invoice");
    await user.click(screen.getByRole("button", { name: "Edit product" }));
    expect(screen.getAllByRole("tabpanel", { hidden: true }).filter((panel) => panel.getAttribute("aria-label") === "Edit product")).toHaveLength(1);
    expect((within(screen.getByRole("tabpanel", { name: "Edit product" })).getByLabelText("Description") as HTMLInputElement).value).toContain("edited");
  });

  it("leaves the form open after save, closes only the saved form, and confirms a dirty close", async () => {
    const user = userEvent.setup();
    const saved: DefineEntityInput[] = [];
    renderModels([product], async input => {
      saved.push(input);
      return true;
    });
    await user.click(screen.getByRole("button", { name: "New Entity" }));
    const created = await screen.findByRole("tabpanel", { name: "New Entity" });
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(within(created).getByRole("list", { name: "Entity validation" }).textContent).toContain("Entity name is required");
    expect(saved).toHaveLength(0);

    await fillCreate(user, created);
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(saved.map(item => item.entityId)).toEqual(["widget"]);
    expect(screen.getByRole("tabpanel", { name: "New Entity" })).toBeTruthy();
    expect((within(created).getByLabelText("Entity code") as HTMLInputElement).disabled).toBe(true);
    expect(screen.queryByRole("dialog", { name: "Unsaved changes" })).toBeNull();

    expect(screen.getByRole("heading", { name: "New - Widget" })).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Edit product" }));
    await screen.findByRole("tabpanel", { name: "Edit product" });
    expect(await screen.findByRole("heading", { name: "Edit - Product" })).toBeTruthy();
    const savedCreate = screen.getAllByRole("tabpanel", { hidden: true }).find((panel) => panel.getAttribute("aria-label") === "New Entity");
    expect(savedCreate?.getAttribute("data-dirty")).toBe("false");
    await user.click(screen.getByRole("button", { name: "Save and Close" }));
    expect(screen.getAllByRole("tabpanel", { hidden: true }).some((panel) => panel.getAttribute("aria-label") === "Edit product")).toBe(false);
    expect(screen.getByRole("tabpanel", { name: "New Entity" })).toBeTruthy();
    expect(saved).toHaveLength(2);

    await user.type(within(screen.getByRole("tabpanel", { name: "New Entity" })).getByLabelText("Entity name"), " pending");
    expect(screen.getByRole("heading", { name: "New - Widget pending" })).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Cancel" }));
    const unsaved = screen.getByRole("dialog", { name: "Unsaved changes" });
    expect(unsaved).toBeTruthy();
    await user.click(within(unsaved).getByRole("button", { name: "Cancel" }));
    expect(screen.getByRole("tabpanel", { name: "New Entity" })).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Cancel" }));
    await user.click(screen.getByRole("button", { name: "Discard" }));
    expect(screen.queryByRole("tabpanel", { name: "New Entity" })).toBeNull();
    expect(screen.getByRole("button", { name: "New Entity" })).toBeTruthy();
  }, 45000);

  it("keeps field popups and refuses authoring without a plugin", async () => {
    const user = userEvent.setup();
    renderModels([]);
    await user.click(screen.getByRole("button", { name: "New Entity" }));
    const panel = await screen.findByRole("tabpanel", { name: "New Entity" });
    await user.click(within(panel).getByRole("button", { name: "Add Field" }));
    const fieldDialog = screen.getByRole("dialog", { name: "Add Field" });
    expect(fieldDialog.querySelector(".field-dialog-body")).toBeTruthy();
    expect(within(fieldDialog).queryByRole("button", { name: "Close" })).toBeNull();
    expect(within(fieldDialog).getByRole("button", { name: "Cancel" })).toBeTruthy();
    expect(screen.queryByRole("dialog", { name: "New Entity" })).toBeNull();

    render(<ModelsWorkspace plugins={[]} pluginLoad="ready" busy={false} diagnostics={[]} onList={async () => []} onSave={async () => false} onDelete={async () => false} />);
    expect((screen.getAllByRole("button", { name: "New Entity" }).at(-1) as HTMLButtonElement).disabled).toBe(true);
    await expect(launchStudioEntityAuthoring({ operation: "create", pluginId: " " })).rejects.toThrow(/plugin/);
  });

  it("requests a reusable named browser tab and does not resize the browser window", async () => {
    const user = userEvent.setup();
    const focus = vi.fn();
    const opened = vi.spyOn(window, "open").mockReturnValue({ closed: false, focus } as unknown as Window);
    window.history.replaceState(null, "", "/models");
    renderModels([product]);
    await user.click(screen.getByRole("button", { name: "New Entity" }));
    await user.click(screen.getByRole("button", { name: "Edit product" }));
    expect(opened).toHaveBeenCalledTimes(1);
    expect(opened).toHaveBeenCalledWith("/models/workspace", "eaos-entity-workspace:druchi-studio");
    expect(focus).toHaveBeenCalled();
    expect(screen.queryByRole("tabpanel")).toBeNull();
    expect(screen.queryByRole("dialog", { name: "New Entity" })).toBeNull();
    expect(screen.queryByRole("dialog", { name: "Edit Entity" })).toBeNull();
    expect(window.location.pathname).toBe("/models");
    const stored = localStorage.getItem("eaos.studio.entityAuthoring.opens.v1") ?? "";
    expect(stored).toContain("product-catalogue");
    expect(stored).not.toContain("access_token");
    expect(stored).not.toContain("Sellable");
    const result = await launchStudioEntityAuthoring(
      { operation: "edit", pluginId: "product-catalogue", authoredEntityId: "product" },
      { platform: "web", openWindow: () => ({ closed: false, focus() {} } as Window) }
    );
    expect(result.container).toBe("named-tab");
    expect(result.reused).toBe(true);
    expect(result.presentation.mode).toBe("workspace");
    expect(result.presentation.requestedState).toBe("maximized");
    expect(result.presentation.layout).toBe("fill");
    expect(result.presentation.sizeProfile).toBe("large");
    expect(result.presentation.attemptsBrowserResize).toBe(false);
    expect(result.presentation.width).toBe(0);
    expect(result.presentation.sidebar).toBe("hidden");
    expect(result.presentation.applicationHeader).toBe("compact");
    expect(result.url).toBe("/models/workspace");
  });

  it("reuses one maximized desktop workspace window for create and edit", async () => {
    const port = new InMemoryDesktopWindowPort();
    const environment = { platform: "desktop" as const, desktop: port };
    const created = await launchStudioEntityAuthoring({ operation: "create", pluginId: "product-catalogue" }, environment);
    const edited = await launchStudioEntityAuthoring({ operation: "edit", pluginId: "product-catalogue", authoredEntityId: "product" }, environment);
    expect(created.container).toBe("desktop");
    expect(edited.reused).toBe(true);
    expect(port.windows.size).toBe(1);
    const record = port.find("eaos-entity-workspace:druchi-studio");
    expect(record?.maximized).toBe(true);
    expect(record?.resizable).toBe(true);
    expect(record?.width).toBe(1200);
    expect(record?.height).toBe(850);
    expect(created.presentation.sizeProfile).toBe("large");
    expect(edited.presentation.sizeProfile).toBe("large");
    expect(created.presentation.layout).toBe("maximized");
    expect(window.open).not.toHaveBeenCalled();

    (window as unknown as { __TAURI_INTERNALS__?: object }).__TAURI_INTERNALS__ = {};
    const user = userEvent.setup();
    window.history.replaceState(null, "", "/models");
    renderModels([product]);
    await user.click(screen.getByRole("button", { name: "New Entity" }));
    await user.click(screen.getByRole("button", { name: "Edit product" }));
    expect(screen.queryByRole("dialog", { name: "New Entity" })).toBeNull();
    expect(screen.queryByRole("tabpanel")).toBeNull();
    expect(window.location.pathname).toBe("/models");
    expect(window.open).not.toHaveBeenCalled();
  });

  it("uses the mobile full-screen route, switcher, and information bars", async () => {
    const routes: string[] = [];
    const created = await launchStudioEntityAuthoring(
      { operation: "create", pluginId: "product-catalogue" },
      { platform: "mobile", navigate: (url) => routes.push(url) }
    );
    const edited = await launchStudioEntityAuthoring(
      { operation: "edit", pluginId: "product-catalogue", authoredEntityId: "product" },
      { platform: "mobile", navigate: (url) => routes.push(url) }
    );
    expect(created.container).toBe("current-window");
    expect(routes).toEqual(["/models/workspace", "/models/workspace"]);
    expect(created.presentation.layout).toBe("fullscreen");
    expect(edited.presentation.layout).toBe("fullscreen");
    expect(created.presentation.mobileInformationBar).toBe("hidden");
    expect(edited.presentation.mobileInformationBar).toBe("collapsible");
    expect(created.presentation.breadcrumb).toBe("hidden");
    expect(created.presentation.workspaceTabs).toBe("hidden");

    resetStudioAuthoringWorkspaceState();
    await launchStudioEntityAuthoring(
      { operation: "edit", pluginId: "product-catalogue", authoredEntityId: "product" },
      { platform: "mobile", navigate: () => undefined }
    );
    (window as unknown as { Capacitor?: object }).Capacitor = {};
    render(<StudioAuthoringWorkspace plugins={[plugin]} busy={false} diagnostics={[]} onList={async () => [product]} onSave={async () => true} />);
    const workspace = await screen.findByRole("region", { name: "Entity workspace" });
    expect(workspace.getAttribute("data-layout")).toBe("fullscreen");
    expect(workspace.getAttribute("data-sidebar")).toBe("hidden");
    expect(screen.queryByRole("navigation", { name: "Breadcrumb" })).toBeNull();
    expect(screen.queryByRole("tablist", { name: "Open forms" })).toBeNull();
    expect(screen.queryByRole("combobox", { name: "Workspace form switcher" })).toBeNull();
    expect(await screen.findByRole("heading", { name: "Edit - Product" })).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Close workspace" })).toBeNull();
    expect(screen.getByRole("tabpanel").getAttribute("data-information-bar")).toBe("collapsible");
    expect(screen.queryByRole("region", { name: "Record information" })).toBeNull();
    expect(screen.getAllByRole("tabpanel").length).toBeGreaterThan(0);
  });

  it("opens the workspace route in the same window on mobile and ignores browser authority", async () => {
    const user = userEvent.setup();
    (window as unknown as { Capacitor?: object }).Capacitor = {};
    window.history.replaceState(null, "", "/models");
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url.includes("/models")) return json({ items: [] });
      if (url.includes("/plugins")) return json({ items: [plugin] });
      return json({ items: [], ownerScopes: [], page: 1, pageSize: 25, totalCount: 0 });
    }));
    render(<App />);
    expect(await screen.findByRole("heading", { name: "Models" })).toBeTruthy();
    await waitFor(() => expect(screen.getByRole("button", { name: "New Entity" })).toHaveProperty("disabled", false), { timeout: 8000 });
    await user.click(screen.getByRole("button", { name: "New Entity" }));
    await waitFor(() => expect(window.location.pathname).toBe("/models/workspace"));
    expect(await screen.findByRole("tabpanel", { name: "New Entity" })).toBeTruthy();
    expect(screen.queryByRole("heading", { name: "Models" })).toBeNull();
    expect(screen.queryByRole("dialog", { name: "New Entity" })).toBeNull();
    window.history.back();
    expect(await screen.findByRole("heading", { name: "Models" })).toBeTruthy();
    expect(window.location.pathname).toBe("/models");

    window.history.pushState(null, "", "/models/workspace?access_token=secret-token&tenantId=evil-tenant");
    window.dispatchEvent(new PopStateEvent("popstate"));
    expect(await screen.findByRole("region", { name: "Entity workspace" })).toBeTruthy();
    expect(screen.queryByText("secret-token")).toBeNull();
    expect(screen.queryByText("evil-tenant")).toBeNull();
  });
});

function json(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), { status, headers: { "content-type": "application/json" } });
}
