import { render, screen, waitFor, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import App from "../App";
import { selectedApplicationStorageKey } from "./eaosHostConfig";
import { PlatformWorkbench } from "./PlatformWorkbench";

const requests: Array<{ url: string; method: string; body?: unknown }> = [];
let drafts: Array<Record<string, unknown>> = [];
let plugins: Array<Record<string, unknown>> = [];
let entities = new Map<string, Array<Record<string, unknown>>>();
let blockDelete = false;
let entityPutOverrides: Array<"network" | "missing" | "rejected" | "conflict" | "server"> = [];

function workbenchChoice(name: RegExp) {
  return screen.findByRole("button", { name: (accessibleName) => name.test(accessibleName) && accessibleName.includes("druchi-") });
}

function json(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), { status, headers: { "content-type": status >= 400 ? "application/problem+json" : "application/json" } });
}

describe("Platform workbench", () => {
  afterEach(() => {
    requests.length = 0;
    drafts = [];
    plugins = [];
    entities = new Map();
    blockDelete = false;
    entityPutOverrides = [];
    vi.unstubAllGlobals();
    localStorage.clear();
    sessionStorage.removeItem(selectedApplicationStorageKey);
  });

  it("opens the plugin catalogue before any application exists and authors through the host", async () => {
    const user = userEvent.setup();
    installFetch();
    render(<App />);

    await user.click(screen.getByRole("button", { name: "PLATFORM" }));
    await user.click(screen.getByRole("button", { name: "Plugins" }));
    expect(screen.getByRole("heading", { name: "Plugins" })).toBeTruthy();
    expect(await screen.findByText("No plugin has been saved in the catalogue.")).toBeTruthy();
    await user.type(screen.getByLabelText("Plugin id"), "sample-plugin-alpha");
    await user.type(screen.getByLabelText("Plugin code"), "catalogue");
    await user.type(screen.getByLabelText("Plugin name"), "Sample Plugin Alpha");
    await user.type(screen.getByLabelText("Supported application id"), "druchi-commerce");
    await user.click(screen.getByRole("button", { name: "Save plugin" }));
    await screen.findByText(/Saved sample plugin sample-plugin-alpha/);
    expect(requests.some(item => item.method === "POST" && item.url.endsWith("/plugins"))).toBe(true);
    expect(requests.some(item => item.url.includes("/applications/") && item.url.endsWith("/plugins"))).toBe(false);

    await user.click(await screen.findByRole("button", { name: "View sample-plugin-alpha" }));
    expect(await screen.findByRole("heading", { name: "Plugin details" })).toBeTruthy();
    expect(requests.some(item => item.method === "GET" && item.url.endsWith("/plugins/sample-plugin-alpha"))).toBe(true);
    await user.click(screen.getByRole("button", { name: "Edit sample-plugin-alpha" }));
    expect(screen.getByRole("heading", { name: "Edit plugin" })).toBeTruthy();
    expect((screen.getByLabelText("Plugin id") as HTMLInputElement).disabled).toBe(true);

    await user.click(screen.getByRole("button", { name: "Applications" }));
    await user.click(screen.getByRole("button", { name: "New Application" }));
    await user.type(screen.getByLabelText("Application id"), "druchi-commerce");
    await user.type(screen.getByLabelText("Application code"), "commerce");
    await user.type(screen.getByLabelText("Application name"), "DruChi Commerce");
    await user.type(screen.getByLabelText("Metadata namespace"), "druchi-commerce");
    await user.click(screen.getByRole("button", { name: "Create Application" }));
    await screen.findByText(/Saved draft druchi-commerce/);
    expect(screen.getByRole("heading", { name: "DruChi Commerce - Plugin Composition" })).toBeTruthy();
    await user.selectOptions(screen.getByLabelText("Sample plugin"), "sample-plugin-alpha");
    await user.click(screen.getByRole("button", { name: "Add to composition" }));
    await screen.findByText(/Composed sample-plugin-alpha/);

    await user.click(screen.getByRole("button", { name: "Models" }));
    expect(screen.queryByText(/Compose a plugin into this application/)).toBeNull();
    expect(await screen.findByText("Plugin: Sample Plugin Alpha")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "New Entity" }));
    const entityDialog = await screen.findByRole("tabpanel", { name: "New Entity" });
    await user.type(within(entityDialog).getByLabelText("Entity name"), "Product");
    await user.type(within(entityDialog).getByLabelText("Entity code"), "product");
    await user.type(within(entityDialog).getByLabelText("Definition id"), "product-definition");
    await user.click(within(entityDialog).getByRole("button", { name: "Add Field" }));
    const fieldDialog = await screen.findByRole("dialog", { name: "Add Field" });
    await user.type(within(fieldDialog).getByLabelText("Field name"), "name");
    await user.type(within(fieldDialog).getByLabelText("Declaration id"), "product-name");
    await user.type(within(fieldDialog).getByLabelText("Display label"), "Name");
    await user.click(within(fieldDialog).getByRole("button", { name: "Save Field" }));
    await user.click(screen.getByRole("button", { name: "Save" }));
    await screen.findByText(/Saved entity product/);
    expect(requests.some(item => item.method === "PUT" && item.url.endsWith("/plugins/sample-plugin-alpha/models"))).toBe(true);

    expect(screen.queryByRole("button", { name: "Metadata" })).toBeNull();
    window.history.pushState(null, "", "/metadata");
    window.dispatchEvent(new PopStateEvent("popstate"));
    expect(await screen.findByRole("heading", { name: "Metadata" })).toBeTruthy();
    expect(screen.getAllByText(/Nothing here is executed/).length).toBeGreaterThan(0);
    expect(screen.queryByText(/Open an application draft/)).toBeNull();
    await user.click(screen.getByRole("button", { name: "Open Models" }));
    expect(await screen.findByRole("heading", { name: "Models" })).toBeTruthy();
    expect(window.location.pathname).toBe("/models");

    await user.click(screen.getByRole("button", { name: "Preview" }));
    expect(await screen.findByRole("heading", { name: "Design-time preview" })).toBeTruthy();
    expect(screen.getByText("Metadata execution is off")).toBeTruthy();
    expect(screen.getByText("Name")).toBeTruthy();
    expect(localStorage.getItem("eaos.studio.platformAuthoring.v1")).toBeNull();
  }, 120000);

  it("keeps one sample plugin composed into two applications and blocks deletion while referenced", async () => {
    const user = userEvent.setup();
    plugins = [cataloguePlugin()];
    drafts = [savedDraft("druchi-commerce", "DruChi Commerce"), savedDraft("druchi-academy", "DruChi Academy")];
    installFetch();
    render(<App />);
    await user.click(screen.getByRole("button", { name: "PLATFORM" }));
    await user.click(screen.getByRole("button", { name: "Applications" }));
    await user.click(await workbenchChoice(/DruChi Commerce/));
    await user.selectOptions(screen.getByLabelText("Sample plugin"), "sample-plugin-alpha");
    await user.click(screen.getByRole("button", { name: "Add to composition" }));
    await screen.findByText(/Composed sample-plugin-alpha into druchi-commerce/);
    await user.click(await workbenchChoice(/DruChi Academy/));
    await user.selectOptions(screen.getByLabelText("Sample plugin"), "sample-plugin-alpha");
    await user.click(screen.getByRole("button", { name: "Add to composition" }));
    await screen.findByText(/Composed sample-plugin-alpha into druchi-academy/);
    await user.click(await workbenchChoice(/DruChi Commerce/));
    const compositionPuts = () => requests.filter(item => item.method === "PUT" && item.url.includes("/composition")).length;
    const putsBeforeRemove = compositionPuts();
    await user.click(screen.getByRole("button", { name: "Remove sample-plugin-alpha" }));
    const removeDialog = await screen.findByRole("dialog", { name: "Remove Plugin" });
    expect(compositionPuts()).toBe(putsBeforeRemove);
    await user.type(within(removeDialog).getByLabelText("Confirm plugin ID"), "sample-plugin-alpha");
    await user.click(within(removeDialog).getByRole("button", { name: "Remove Plugin" }));
    await screen.findByText(/Removed sample-plugin-alpha from druchi-commerce/);
    expect(screen.queryByRole("dialog", { name: "Remove Plugin" })).toBeNull();
    expect(plugins).toHaveLength(1);
    const academy = drafts.find(item => item.applicationId === "druchi-academy") as { plugins: Array<{ pluginId: string }> };
    expect(academy.plugins.map(item => item.pluginId)).toEqual(["sample-plugin-alpha"]);

    blockDelete = true;
    await user.click(screen.getByRole("button", { name: "Plugins" }));
    await user.click(await screen.findByRole("button", { name: "Delete sample-plugin-alpha" }));
    await user.click(screen.getByRole("button", { name: "Confirm delete" }));
    const diagnostics = await screen.findByRole("list", { name: "Authoring diagnostics" });
    expect(diagnostics.textContent).toContain("PLUGIN_IN_USE");
    expect(screen.getByRole("button", { name: "Delete sample-plugin-alpha" })).toBeTruthy();
    expect(plugins).toHaveLength(1);
  }, 45000);

  it("keeps field edits local until the entity is saved and rejects a duplicate field name", async () => {
    const user = userEvent.setup();
    plugins = [cataloguePlugin()];
    installFetch();
    render(<PlatformWorkbench section="Models" hostUrl="http://host.test" />);
    expect(await screen.findByText("Plugin: Sample Plugin Alpha")).toBeTruthy();
    const pluginSelect = screen.getByLabelText("Select plugin") as HTMLSelectElement;
    expect(pluginSelect.getAttribute("style")).toContain("--eaos-role-form-label-text-size");
    expect(pluginSelect.options[0]?.getAttribute("style")).toContain("--eaos-role-form-label-text-size");
    expect(screen.queryByText(/Compose a plugin into this application/)).toBeNull();
    await user.click(screen.getByRole("button", { name: "New Entity" }));
    const entityDialog = await screen.findByRole("tabpanel", { name: "New Entity" });
    await user.click(within(entityDialog).getByRole("button", { name: "Add Field" }));
    let fieldDialog = await screen.findByRole("dialog", { name: "Add Field" });
    await user.type(within(fieldDialog).getByLabelText("Field name"), "price");
    await user.type(within(fieldDialog).getByLabelText("Declaration id"), "product-price");
    await user.type(within(fieldDialog).getByLabelText("Display label"), "Price");
    await user.selectOptions(within(fieldDialog).getByLabelText("Data type"), "Decimal");
    await user.click(within(fieldDialog).getByRole("checkbox", { name: "Financial" }));
    expect(within(fieldDialog).getByRole("checkbox", { name: "Financial" }).closest("label")?.getAttribute("style")).toContain("--eaos-role-form-label-text-size");
    await user.click(within(fieldDialog).getByRole("button", { name: "Save Field" }));
    expect(within(entityDialog).getByText("price")).toBeTruthy();

    await user.click(within(entityDialog).getByRole("button", { name: "Clone field" }));
    fieldDialog = await screen.findByRole("dialog", { name: "Add Field" });
    expect((within(fieldDialog).getByLabelText("Field name") as HTMLInputElement).value).toBe("price-copy");
    expect((within(fieldDialog).getByLabelText("Field name") as HTMLInputElement).value).not.toBe("price");
    await user.clear(within(fieldDialog).getByLabelText("Field name"));
    await user.type(within(fieldDialog).getByLabelText("Field name"), "price");
    await user.click(within(fieldDialog).getByRole("button", { name: "Save Field" }));
    expect(within(fieldDialog).getByRole("list", { name: "Field validation" }).textContent).toContain("Field name must be unique");
    await user.click(within(fieldDialog).getByRole("button", { name: "Cancel" }));
    expect(screen.queryByRole("dialog", { name: "Add Field" })).toBeNull();
    expect(within(entityDialog).queryByText("price-copy")).toBeNull();

    await user.click(within(entityDialog).getByRole("button", { name: "Edit field" }));
    fieldDialog = await screen.findByRole("dialog", { name: "Edit Field" });
    await user.selectOptions(within(fieldDialog).getByLabelText("Data type"), "Text");
    expect(within(fieldDialog).getByText(/Financial applies only to Decimal/)).toBeTruthy();
    expect(within(fieldDialog).getByRole("button", { name: "Save Field" })).toHaveProperty("disabled", true);
    await user.click(within(fieldDialog).getByRole("button", { name: "Clear incompatible values" }));
    await user.click(within(fieldDialog).getByRole("button", { name: "Save Field" }));
    expect(within(entityDialog).getAllByText("Text").length).toBeGreaterThan(0);

    expect(within(entityDialog).getByRole("button", { name: "Edit field" })).toHaveProperty("title", "Edit field");
    expect(within(entityDialog).getByRole("button", { name: "Clone field" })).toHaveProperty("title", "Clone field");
    expect(within(entityDialog).getByRole("button", { name: "Delete field" }).textContent).toBe("Delete");
    expect(within(entityDialog).queryByRole("button", { name: "Delete price" })).toBeNull();
    await user.click(within(entityDialog).getByRole("button", { name: "Delete field" }));
    const deleteField = await screen.findByRole("dialog", { name: "Delete Field" });
    await user.type(within(deleteField).getByLabelText("Confirm field name"), "price");
    await user.click(within(deleteField).getByRole("button", { name: "Delete Field" }));
    expect(within(entityDialog).queryByText("price")).toBeNull();
    expect(requests.some(item => item.method !== "GET" && item.url.includes("/entities"))).toBe(false);

    await user.click(screen.getByRole("button", { name: "Cancel" }));
    await user.click(await screen.findByRole("button", { name: "Discard" }));
    expect(screen.queryByRole("tabpanel", { name: "New Entity" })).toBeNull();
    expect(screen.queryByRole("dialog", { name: "New Entity" })).toBeNull();
    expect(screen.getByText("This plugin does not own any entities.")).toBeTruthy();
  }, 45000);

  it("requires an entity name and edits that name without changing the code or definition", async () => {
    const user = userEvent.setup();
    plugins = [cataloguePlugin()];
    entities.set("sample-plugin-alpha", [{
      definitionId: "legacy-definition",
      entityId: "legacy-item",
      pluginId: "sample-plugin-alpha",
      namespace: "sample-plugin-alpha",
      schemaVersion: "1.0.0",
      definitionVersion: "1.0.0",
      fields: [{ declarationId: "legacy-note", fieldId: "note", displayLabel: "Note", dataType: "Text", required: true, nullable: false, financial: false }]
    }]);
    installFetch();
    render(<PlatformWorkbench section="Models" hostUrl="http://host.test" />);
    expect((await screen.findAllByText("legacy-item")).length).toBeGreaterThan(0);
    const legacyCells = screen.getAllByRole("cell", { name: "legacy-item" });
    expect(legacyCells).toHaveLength(2);

    await user.click(screen.getByRole("button", { name: "New Entity" }));
    let entityDialog = await screen.findByRole("tabpanel", { name: "New Entity" });
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(within(entityDialog).getByRole("list", { name: "Entity validation" }).textContent).toContain("Entity name is required");
    expect(requests.some(item => item.method === "PUT")).toBe(false);
    await user.type(within(entityDialog).getByLabelText("Entity name"), "  Product  ");
    await user.type(within(entityDialog).getByLabelText("Entity code"), "product");
    await user.type(within(entityDialog).getByLabelText("Definition id"), "product-definition");
    await user.type(within(entityDialog).getByLabelText("Description"), "Product master data");
    await user.click(within(entityDialog).getByRole("button", { name: "Add Field" }));
    let fieldDialog = await screen.findByRole("dialog", { name: "Add Field" });
    await user.type(within(fieldDialog).getByLabelText("Field name"), "sku");
    await user.type(within(fieldDialog).getByLabelText("Declaration id"), "product-sku");
    await user.type(within(fieldDialog).getByLabelText("Display label"), "SKU");
    await user.click(within(fieldDialog).getByRole("button", { name: "Save Field" }));
    await user.click(within(entityDialog).getByRole("button", { name: "Add Field" }));
    fieldDialog = await screen.findByRole("dialog", { name: "Add Field" });
    await user.type(within(fieldDialog).getByLabelText("Field name"), "title");
    await user.type(within(fieldDialog).getByLabelText("Declaration id"), "product-title");
    await user.type(within(fieldDialog).getByLabelText("Display label"), "Title");
    await user.click(within(fieldDialog).getByRole("button", { name: "Save Field" }));
    await user.click(screen.getByRole("button", { name: "Save" }));
    await screen.findByText(/Saved entity product/);
    const created = requests.filter(item => item.method === "PUT").at(-1)?.body as { name: string; entityId: string; definitionId: string; fields: Array<{ fieldId: string }> };
    expect(created.name).toBe("Product");
    expect(created.entityId).toBe("product");
    expect(created.definitionId).toBe("product-definition");
    expect(created.fields.map(field => field.fieldId)).toEqual(["sku", "title"]);
    expect(screen.getByRole("cell", { name: "Product" })).toBeTruthy();
    expect(screen.getByRole("cell", { name: "product" })).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "Edit product" }));
    entityDialog = await screen.findByRole("tabpanel", { name: "Edit product" });
    expect((within(entityDialog).getByLabelText("Entity name") as HTMLInputElement).value).toBe("Product");
    expect((within(entityDialog).getByLabelText("Entity code") as HTMLInputElement).disabled).toBe(true);
    expect((within(entityDialog).getByLabelText("Definition id") as HTMLInputElement).disabled).toBe(true);
    await user.clear(within(entityDialog).getByLabelText("Entity name"));
    await user.type(within(entityDialog).getByLabelText("Entity name"), "Sample Plugin Beta Product");
    await user.click(screen.getByRole("button", { name: "Save" }));
    await screen.findByText(/Saved entity product/);
    const renamed = requests.filter(item => item.method === "PUT").at(-1)?.body as { name: string; entityId: string; definitionId: string; fields: Array<{ fieldId: string; declarationId: string }> };
    expect(renamed.name).toBe("Sample Plugin Beta Product");
    expect(renamed.entityId).toBe("product");
    expect(renamed.definitionId).toBe("product-definition");
    expect(renamed.fields.map(field => field.declarationId)).toEqual(["product-sku", "product-title"]);
    expect(screen.getByRole("cell", { name: "Sample Plugin Beta Product" })).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "Edit legacy-item" }));
    entityDialog = await screen.findByRole("tabpanel", { name: "Edit legacy-item" });
    expect((within(entityDialog).getByLabelText("Entity name") as HTMLInputElement).value).toBe("");
    expect((within(entityDialog).getByLabelText("Entity code") as HTMLInputElement).value).toBe("legacy-item");
    const putsBeforeLegacy = requests.filter(item => item.method === "PUT").length;
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(within(entityDialog).getByRole("list", { name: "Entity validation" }).textContent).toContain("Entity name is required");
    expect(requests.filter(item => item.method === "PUT").length).toBe(putsBeforeLegacy);
    await user.type(within(entityDialog).getByLabelText("Entity name"), "Legacy Item");
    await user.click(screen.getByRole("button", { name: "Save" }));
    await screen.findByText(/Saved entity legacy-item/);
    const legacy = requests.filter(item => item.method === "PUT").at(-1)?.body as { name: string; entityId: string; definitionId: string };
    expect(legacy.name).toBe("Legacy Item");
    expect(legacy.entityId).toBe("legacy-item");
    expect(legacy.definitionId).toBe("legacy-definition");
  }, 45000);

  it("keeps the entity form when the host cannot be reached and retries the same fields", async () => {
    const user = userEvent.setup();
    plugins = [cataloguePlugin()];
    entityPutOverrides = ["network", "missing", "rejected", "conflict", "server"];
    installFetch();
    render(<PlatformWorkbench section="Models" hostUrl="http://127.0.0.1:5000" />);
    expect(await screen.findByText("Plugin: Sample Plugin Alpha")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "New Entity" }));
    const entityDialog = await screen.findByRole("tabpanel", { name: "New Entity" });
    await user.type(within(entityDialog).getByLabelText("Entity name"), "Product");
    await user.type(within(entityDialog).getByLabelText("Entity code"), "product");
    await user.type(within(entityDialog).getByLabelText("Definition id"), "product-definition");
    await user.click(within(entityDialog).getByRole("button", { name: "Add Field" }));
    const fieldDialog = await screen.findByRole("dialog", { name: "Add Field" });
    await user.type(within(fieldDialog).getByLabelText("Field name"), "name");
    await user.type(within(fieldDialog).getByLabelText("Declaration id"), "product-name");
    await user.type(within(fieldDialog).getByLabelText("Display label"), "Name");
    await user.click(within(fieldDialog).getByRole("button", { name: "Save Field" }));

    await user.click(screen.getByRole("button", { name: "Save" }));
    expect((await within(entityDialog).findAllByText("EAOS.Host cannot be reached.")).length).toBeGreaterThan(0);
    expect((within(entityDialog).getByLabelText("Entity name") as HTMLInputElement).value).toBe("Product");
    expect((within(entityDialog).getByLabelText("Entity code") as HTMLInputElement).value).toBe("product");
    expect(within(entityDialog).getByText("name")).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(await within(entityDialog).findByText("EAOS.Host returned HTTP 404 and did not include an authoring problem document.")).toBeTruthy();
    expect(within(entityDialog).queryByText("EAOS.Host cannot be reached.")).toBeNull();

    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(await within(entityDialog).findByText("Field name must be a stable identifier.")).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(await within(entityDialog).findByText("The entity id is already saved.")).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(await within(entityDialog).findByText("The entity store could not be written.")).toBeTruthy();
    expect(screen.getByRole("tabpanel", { name: "New Entity" })).toBeTruthy();
    expect(screen.queryByRole("dialog", { name: "New Entity" })).toBeNull();

    await user.click(screen.getByRole("button", { name: "Save" }));
    await screen.findByText(/Saved entity product/);
    expect(screen.getByRole("tabpanel", { name: "New Entity" })).toBeTruthy();
    expect(screen.queryByRole("dialog", { name: "New Entity" })).toBeNull();
    expect(screen.getAllByText("product").length).toBeGreaterThan(0);
    const save = requests.filter(item => item.method === "PUT" && item.url === "http://127.0.0.1:5000/api/v1/platform/catalogue/plugins/sample-plugin-alpha/models");
    expect(save).toHaveLength(6);
    const savedBody = save[5]?.body as { name: string; entityId: string; definitionId: string; fields: Array<{ fieldId: string }> };
    expect(savedBody.fields.map(field => field.fieldId)).toEqual(["name"]);
    expect(savedBody.name).toBe("Product");
    expect(savedBody.entityId).toBe("product");
    expect(savedBody.definitionId).toBe("product-definition");
  }, 45000);

  it("names a missing host address without claiming the draft lives in the browser", () => {
    render(<PlatformWorkbench section="Applications" hostUrl="" />);
    expect(screen.getByText(/Set VITE_EAOS_HOST_URL to the EAOS.Host address/)).toBeTruthy();
    expect(screen.queryByText(/stored in this browser/)).toBeNull();
  });

  it("rejects an invalid host address", () => {
    render(<PlatformWorkbench section="Plugins" hostUrl="ftp://files.example" />);
    expect(screen.getByText(/not a valid http\(s\) address/)).toBeTruthy();
    expect(screen.queryByText(/stored in this browser/)).toBeNull();
  });

  it("shows the create-draft state when the host has no application draft", async () => {
    installFetch();
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    expect(await screen.findByText("No application draft is saved on EAOS.Host. Create one here.")).toBeTruthy();
    expect(screen.getByRole("button", { name: "New Application" })).toBeTruthy();
    expect(screen.getByRole("heading", { name: "Plugin Composition" })).toBeTruthy();
    expect(screen.queryByRole("heading", { name: "New application definition" })).toBeNull();
    expect(screen.queryByRole("dialog")).toBeNull();
    expect(screen.queryByText(/stored in this browser/)).toBeNull();
    expect(localStorage.getItem("eaos.studio.platformAuthoring.v1")).toBeNull();
  });

  it("creates an application from the header dialog and keeps a failed attempt open", async () => {
    const user = userEvent.setup();
    installFetch();
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    expect(await screen.findByRole("button", { name: "New Application" })).toBeTruthy();
    expect(screen.queryByLabelText("Application id")).toBeNull();
    expect(screen.getByRole("heading", { name: "Plugin Composition" })).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "New Application" }));
    const dialog = await screen.findByRole("dialog", { name: "New Application" });
    expect(dialog.textContent).toContain("Define a new application for EAOS.");
    expect(screen.getByLabelText("Application id")).toBeTruthy();
    expect(screen.getByLabelText("Application code")).toBeTruthy();
    expect(screen.getByLabelText("Application name")).toBeTruthy();
    expect(screen.getByLabelText("Version")).toBeTruthy();
    expect(screen.getByLabelText("Metadata namespace")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Cancel" }));
    expect(screen.queryByRole("dialog")).toBeNull();
    expect(requests.some(item => item.method === "POST")).toBe(false);

    await user.click(screen.getByRole("button", { name: "New Application" }));
    await user.type(screen.getByLabelText("Application id"), "stale-id");
    await user.keyboard("{Escape}");
    expect(screen.queryByRole("dialog")).toBeNull();
    await user.click(screen.getByRole("button", { name: "New Application" }));
    expect((screen.getByLabelText("Application id") as HTMLInputElement).value).toBe("");

    await user.type(screen.getByLabelText("Application id"), "studio-probe");
    await user.type(screen.getByLabelText("Application code"), "probe");
    await user.type(screen.getByLabelText("Application name"), "Studio Probe");
    await user.type(screen.getByLabelText("Metadata namespace"), "studio-probe");
    await user.click(screen.getByRole("button", { name: "Create Application" }));
    expect(await screen.findByRole("button", { name: /Studio Probe/ })).toBeTruthy();
    expect(screen.queryByRole("dialog")).toBeNull();
    expect(screen.getByRole("heading", { name: "Studio Probe - Plugin Composition" })).toBeTruthy();
    expect(requests.some(item => item.method === "POST" && item.url.endsWith("/applications"))).toBe(true);
  });

  it("dismisses a success banner without reloading or changing the draft", async () => {
    const user = userEvent.setup();
    drafts = [savedDraft("studio-probe", "Studio Probe")];
    installFetch();
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    await user.click(await screen.findByRole("button", { name: /Studio Probe/ }));
    await user.click(screen.getByRole("button", { name: "Edit Application" }));
    await user.clear(screen.getByLabelText("Application name"));
    await user.type(screen.getByLabelText("Application name"), "Studio Probe Edited");
    await user.click(screen.getByRole("button", { name: "Save Application" }));
    expect(await screen.findByText("Saved draft Studio Probe Edited, revision 2.")).toBeTruthy();
    const requestsBeforeDismiss = requests.length;
    await user.click(screen.getByRole("button", { name: "Dismiss message" }));
    expect(screen.queryByText("Saved draft Studio Probe Edited, revision 2.")).toBeNull();
    expect(screen.getByRole("heading", { name: "Studio Probe Edited - Plugin Composition" })).toBeTruthy();
    expect(requests).toHaveLength(requestsBeforeDismiss);

    await user.click(screen.getByRole("button", { name: "Edit Application" }));
    expect((screen.getByLabelText("Application name") as HTMLInputElement).value).toBe("Studio Probe Edited");
    await user.clear(screen.getByLabelText("Application name"));
    await user.type(screen.getByLabelText("Application name"), "Studio Probe Again");
    await user.click(screen.getByRole("button", { name: "Save Application" }));
    expect(await screen.findByText("Saved draft Studio Probe Again, revision 3.")).toBeTruthy();
  });

  it("highlights the selected draft and updates the composition heading", async () => {
    const user = userEvent.setup();
    drafts = [savedDraft("druchi-commerce", "DruChi Commerce"), savedDraft("druchi-academy", "DruChi Academy")];
    installFetch();
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    await user.click(await screen.findByRole("button", { name: /DruChi Academy/ }));
    expect(screen.getByRole("button", { name: /DruChi Academy/ }).getAttribute("aria-current")).toBe("true");
    expect(screen.getByRole("button", { name: /DruChi Academy/ }).textContent).toContain("Selected");
    expect(screen.getByRole("button", { name: /DruChi Commerce/ }).getAttribute("aria-current")).toBeNull();
    expect(screen.getByRole("heading", { name: "DruChi Academy - Plugin Composition" })).toBeTruthy();
    expect(screen.getByRole("heading", { name: "Selected Plugins" })).toBeTruthy();
    expect(screen.getByRole("heading", { name: "Add Plugin" })).toBeTruthy();

    await user.click(screen.getByRole("button", { name: /DruChi Commerce/ }));
    expect(screen.getByRole("button", { name: /DruChi Commerce/ }).getAttribute("aria-current")).toBe("true");
    expect(screen.getByRole("button", { name: /DruChi Academy/ }).getAttribute("aria-current")).toBeNull();
    expect(screen.getByRole("heading", { name: "DruChi Commerce - Plugin Composition" })).toBeTruthy();
    expect(screen.getByRole("heading", { name: "Applications" }).textContent).toBe("Applications");
  });

  it("restores the selected highlight after remounting", async () => {
    drafts = [savedDraft("druchi-commerce", "DruChi Commerce"), savedDraft("druchi-academy", "DruChi Academy")];
    sessionStorage.setItem(selectedApplicationStorageKey, "druchi-commerce");
    installFetch();
    const first = render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    expect((await screen.findByRole("button", { name: /DruChi Commerce/ })).getAttribute("aria-current")).toBe("true");
    first.unmount();
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    expect((await screen.findByRole("button", { name: /DruChi Commerce/ })).getAttribute("aria-current")).toBe("true");
    expect(screen.getByRole("button", { name: /DruChi Academy/ }).getAttribute("aria-current")).toBeNull();
    expect(screen.getByRole("heading", { name: "DruChi Commerce - Plugin Composition" })).toBeTruthy();
  });

  it("edits the selected draft in place and keeps a rejected edit open", async () => {
    const user = userEvent.setup();
    drafts = [
      savedDraft("druchi-commerce", "DruChi Commerce", [{ pluginId: "sample-plugin-alpha", requirement: "Mandatory", versionRange: "^1.0.0" }]),
      savedDraft("druchi-academy", "DruChi Academy")
    ];
    installFetch();
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    await user.click(await screen.findByRole("button", { name: /DruChi Commerce/ }));
    await user.click(screen.getByRole("button", { name: "Edit Application" }));
    const dialog = await screen.findByRole("dialog", { name: "Edit Application" });
    expect(dialog.textContent).toContain("Update the selected application definition.");
    expect((screen.getByLabelText("Application id") as HTMLInputElement).disabled).toBe(true);
    expect((screen.getByLabelText("Application id") as HTMLInputElement).value).toBe("druchi-commerce");
    expect((screen.getByLabelText("Application name") as HTMLInputElement).value).toBe("DruChi Commerce");
    await user.clear(screen.getByLabelText("Application name"));
    await user.type(screen.getByLabelText("Application name"), "Commerce Temporary");
    await user.click(screen.getByRole("button", { name: "Cancel" }));
    expect(screen.queryByRole("dialog")).toBeNull();
    expect(requests.some(item => item.method === "PUT" && item.url.endsWith("/applications/druchi-commerce"))).toBe(false);
    expect(screen.getByRole("heading", { name: "DruChi Commerce - Plugin Composition" })).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "Edit Application" }));
    await user.clear(screen.getByLabelText("Application name"));
    await user.type(screen.getByLabelText("Application name"), "Commerce Draft");
    await user.click(screen.getByRole("button", { name: "Save Application" }));
    expect(await screen.findByRole("heading", { name: "Commerce Draft - Plugin Composition" })).toBeTruthy();
    expect(screen.queryByRole("dialog")).toBeNull();
    expect(screen.getAllByRole("button", { name: /Commerce Draft/ })).toHaveLength(1);
    expect(screen.getByRole("button", { name: /DruChi Academy/ })).toBeTruthy();
    const update = requests.find(item => item.method === "PUT" && item.url.endsWith("/applications/druchi-commerce"));
    expect(update?.body).toMatchObject({ applicationId: "druchi-commerce", name: "Commerce Draft" });
  });

  it("keeps an edit dialog open when the host rejects a code collision", async () => {
    const user = userEvent.setup();
    drafts = [savedDraft("druchi-commerce", "DruChi Commerce"), savedDraft("druchi-academy", "DruChi Academy")];
    installFetch();
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    await user.click(await screen.findByRole("button", { name: /DruChi Commerce/ }));
    await user.click(screen.getByRole("button", { name: "Edit Application" }));
    await user.clear(screen.getByLabelText("Application code"));
    await user.type(screen.getByLabelText("Application code"), "academy");
    await user.click(screen.getByRole("button", { name: "Save Application" }));
    expect(await screen.findByText("An application code cannot be declared for a different application id.")).toBeTruthy();
    expect(screen.getByRole("dialog", { name: "Edit Application" })).toBeTruthy();
    expect((screen.getByLabelText("Application code") as HTMLInputElement).value).toBe("academy");
    expect(screen.getByRole("button", { name: /DruChi Commerce/ })).toBeTruthy();
  });

  it("requires the exact application name before deleting only that draft", async () => {
    const user = userEvent.setup();
    drafts = [savedDraft("druchi-commerce", "DruChi Commerce"), savedDraft("druchi-academy", "DruChi Academy")];
    installFetch();
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    await user.click(await screen.findByRole("button", { name: /DruChi Commerce/ }));
    await user.click(screen.getByRole("button", { name: "Delete Application" }));
    const dialog = await screen.findByRole("dialog", { name: "Delete Application" });
    expect(dialog.textContent).toContain("You are about to permanently delete this application draft. This action cannot be undone.");
    expect(dialog.textContent).toContain("DruChi Commerce");
    const confirm = within(dialog).getByLabelText("Confirm application name");
    const remove = within(dialog).getByRole("button", { name: "Delete Application" });
    expect((remove as HTMLButtonElement).disabled).toBe(true);
    await user.type(confirm, "druchi commerce");
    expect((remove as HTMLButtonElement).disabled).toBe(true);
    await user.clear(confirm);
    await user.type(confirm, "  DruChi Commerce  ");
    expect((within(dialog).getByRole("button", { name: "Delete Application" }) as HTMLButtonElement).disabled).toBe(false);
    await user.clear(confirm);
    await user.type(confirm, "DruChi Academy");
    await user.keyboard("{Enter}");
    expect(requests.some(item => item.method === "DELETE")).toBe(false);
    expect(screen.getByRole("dialog")).toBeTruthy();
    await user.click(within(dialog).getByRole("button", { name: "Cancel" }));
    expect(screen.queryByRole("dialog")).toBeNull();
    expect(screen.getByRole("button", { name: /DruChi Commerce/ })).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "Delete Application" }));
    const confirmDialog = await screen.findByRole("dialog", { name: "Delete Application" });
    await user.type(within(confirmDialog).getByLabelText("Confirm application name"), "DruChi Commerce");
    await user.click(within(confirmDialog).getByRole("button", { name: "Delete Application" }));
    expect(await screen.findByText("Deleted application draft DruChi Commerce.")).toBeTruthy();
    expect(screen.queryByRole("button", { name: /DruChi Commerce/ })).toBeNull();
    expect(screen.getByRole("button", { name: /DruChi Academy/ }).getAttribute("aria-current")).toBeNull();
    expect(screen.getByRole("heading", { name: "Plugin Composition" })).toBeTruthy();
    expect(requests.filter(item => item.method === "DELETE")).toHaveLength(1);
  });

  it("requires the exact plugin id before removing it from one application", async () => {
    const user = userEvent.setup();
    drafts = [
      savedDraft("studio-probe", "Studio Probe", [
        { pluginId: "sample-plugin-alpha", requirement: "Optional", versionRange: "^1.0.0" },
        { pluginId: "sample-plugin-zeta", requirement: "Mandatory", versionRange: "^1.0.0" }
      ]),
      savedDraft("druchi-academy", "DruChi Academy", [
        { pluginId: "sample-plugin-alpha", requirement: "Optional", versionRange: "^1.0.0" }
      ])
    ];
    plugins = [
      cataloguePlugin(),
      cataloguePlugin({ pluginId: "sample-plugin-zeta", pluginCode: "sample-plugin-zeta", name: "Sample Plugin Zeta", supportedApplications: [{ applicationId: "studio-probe", versionRange: "^1.0.0" }] })
    ];
    installFetch();
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    await user.click(await screen.findByRole("button", { name: /Studio Probe/ }));
    expect(screen.getByRole("button", { name: "Remove sample-plugin-alpha" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Remove sample-plugin-zeta" })).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "Remove sample-plugin-alpha" }));
    const dialog = await screen.findByRole("dialog", { name: "Remove Plugin" });
    expect(dialog.querySelector(".destructive-dialog-title")?.textContent).toContain("Remove Plugin");
    expect(dialog.textContent).toContain("This will remove the plugin from this application's composition.");
    expect(dialog.textContent).toContain("sample-plugin-alpha");
    expect(dialog.textContent).toContain("Type the plugin ID to confirm");
    expect(requests.filter(item => item.method === "PUT" && item.url.includes("/composition"))).toHaveLength(0);

    const input = within(dialog).getByLabelText("Confirm plugin ID") as HTMLInputElement;
    const confirm = within(dialog).getByRole("button", { name: "Remove Plugin" }) as HTMLButtonElement;
    expect(confirm.disabled).toBe(true);
    await user.type(input, "product-catalog");
    expect(confirm.disabled).toBe(true);
    await user.clear(input);
    await user.type(input, "Product-Catalogue");
    expect((within(dialog).getByRole("button", { name: "Remove Plugin" }) as HTMLButtonElement).disabled).toBe(true);
    await user.keyboard("{Enter}");
    expect(requests.filter(item => item.method === "PUT" && item.url.includes("/composition"))).toHaveLength(0);
    expect(screen.getByRole("dialog", { name: "Remove Plugin" })).toBeTruthy();

    await user.clear(input);
    await user.type(input, "  sample-plugin-alpha  ");
    expect((within(dialog).getByRole("button", { name: "Remove Plugin" }) as HTMLButtonElement).disabled).toBe(false);
    await user.click(within(dialog).getByRole("button", { name: "Cancel" }));
    expect(screen.queryByRole("dialog")).toBeNull();
    expect(requests.filter(item => item.method === "PUT" && item.url.includes("/composition"))).toHaveLength(0);
    expect(screen.getByRole("button", { name: "Remove sample-plugin-alpha" })).toBeTruthy();
    expect(screen.getByRole("button", { name: "Remove sample-plugin-zeta" })).toBeTruthy();

    await user.click(screen.getByRole("button", { name: "Remove sample-plugin-alpha" }));
    const confirmDialog = await screen.findByRole("dialog", { name: "Remove Plugin" });
    await user.type(within(confirmDialog).getByLabelText("Confirm plugin ID"), "sample-plugin-alpha");
    await user.click(within(confirmDialog).getByRole("button", { name: "Remove Plugin" }));
    expect(await screen.findByText(/Removed sample-plugin-alpha from studio-probe/)).toBeTruthy();
    expect(screen.queryByRole("dialog")).toBeNull();
    expect(screen.queryByRole("button", { name: "Remove sample-plugin-alpha" })).toBeNull();
    expect(screen.getByRole("button", { name: "Remove sample-plugin-zeta" })).toBeTruthy();
    const probe = drafts.find(item => item.applicationId === "studio-probe") as { plugins: Array<{ pluginId: string }> };
    const academy = drafts.find(item => item.applicationId === "druchi-academy") as { plugins: Array<{ pluginId: string }> };
    expect(probe.plugins.map(item => item.pluginId)).toEqual(["sample-plugin-zeta"]);
    expect(academy.plugins.map(item => item.pluginId)).toEqual(["sample-plugin-alpha"]);
    expect(plugins.map(item => item.pluginId)).toEqual(["sample-plugin-alpha", "sample-plugin-zeta"]);
    expect(requests.filter(item => item.method === "DELETE")).toHaveLength(0);
    expect(requests.filter(item => item.method === "PUT" && /\/plugins\/[^/]+$/.test(item.url))).toHaveLength(0);
  });

  it("keeps a rejected plugin removal open and leaves a mandatory membership in place", async () => {
    const user = userEvent.setup();
    drafts = [savedDraft("studio-probe", "Studio Probe", [{ pluginId: "sample-plugin-alpha", requirement: "Mandatory", versionRange: "^1.0.0" }])];
    plugins = [cataloguePlugin({ supportedApplications: [{ applicationId: "studio-probe", versionRange: "^1.0.0" }] })];
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? "GET";
      if (url.includes("/composition") && method === "PUT")
        return json({
          title: "Authoring rejected",
          detail: "The draft was not saved.",
          errors: [{ field: "composition", code: "InvalidCombination", message: "Plugin sample-plugin-alpha does not declare support for studio-probe 1.0.0." }]
        }, 400);
      if (url.endsWith("/plugins") || url.includes("/available-plugins"))
        return json({ items: plugins });
      return json({ items: drafts });
    }));
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    expect(await screen.findByRole("heading", { name: "Studio Probe - Plugin Composition" })).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Remove sample-plugin-alpha" }));
    const dialog = await screen.findByRole("dialog", { name: "Remove Plugin" });
    await user.type(within(dialog).getByLabelText("Confirm plugin ID"), "sample-plugin-alpha");
    await user.click(within(dialog).getByRole("button", { name: "Remove Plugin" }));
    expect(await screen.findByText("Plugin sample-plugin-alpha does not declare support for studio-probe 1.0.0.")).toBeTruthy();
    expect(screen.getByRole("dialog", { name: "Remove Plugin" })).toBeTruthy();
    expect((screen.getByLabelText("Confirm plugin ID") as HTMLInputElement).value).toBe("sample-plugin-alpha");
    expect(document.querySelector(".plugin-requirement")?.textContent).toBe("Mandatory");
    expect(screen.getByRole("button", { name: "Remove sample-plugin-alpha" })).toBeTruthy();
    expect(screen.queryByText(/Removed sample-plugin-alpha/)).toBeNull();
    expect(plugins).toHaveLength(1);
  });

  it("submits plugin removal once while the composition request is in progress", async () => {
    let release: ((response: Response) => void) | undefined;
    let compositionPuts = 0;
    drafts = [savedDraft("studio-probe", "Studio Probe", [{ pluginId: "sample-plugin-alpha", requirement: "Optional", versionRange: "^1.0.0" }])];
    plugins = [cataloguePlugin({ supportedApplications: [{ applicationId: "studio-probe", versionRange: "^1.0.0" }] })];
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? "GET";
      if (url.includes("/composition") && method === "PUT") {
        compositionPuts += 1;
        return new Promise<Response>(resolve => { release = resolve; });
      }
      if (url.endsWith("/plugins") || url.includes("/available-plugins"))
        return json({ items: plugins });
      if (url.endsWith("/applications") && method === "GET")
        return json({ items: drafts });
      throw new Error(`Unexpected request ${method} ${url}`);
    }));
    const user = userEvent.setup();
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    await user.click(await screen.findByRole("button", { name: "Remove sample-plugin-alpha" }));
    const dialog = await screen.findByRole("dialog", { name: "Remove Plugin" });
    await user.type(within(dialog).getByLabelText("Confirm plugin ID"), "sample-plugin-alpha");
    const form = dialog.querySelector("form");
    expect(form).toBeTruthy();
    form?.dispatchEvent(new Event("submit", { bubbles: true, cancelable: true }));
    form?.dispatchEvent(new Event("submit", { bubbles: true, cancelable: true }));
    expect(compositionPuts).toBe(1);
    await waitFor(() => expect((within(dialog).getByRole("button", { name: "Remove Plugin" }) as HTMLButtonElement).disabled).toBe(true));
    form?.dispatchEvent(new Event("submit", { bubbles: true, cancelable: true }));
    expect(compositionPuts).toBe(1);
    const kept = drafts[0];
    release?.(json({ ...kept, plugins: [] }));
    expect(await screen.findByText(/Removed sample-plugin-alpha from studio-probe/)).toBeTruthy();
    expect(screen.queryByRole("dialog")).toBeNull();
  });

  it("keeps the delete dialog open when the host refuses the deletion", async () => {
    const user = userEvent.setup();
    drafts = [savedDraft("druchi-commerce", "DruChi Commerce")];
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? "GET";
      if (method === "DELETE")
        return json({ code: "AUTHORING_STORE_FAILED", title: "Authoring store failed", detail: "EAOS.Host could not read or write the authoring draft." }, 500);
      if (url.endsWith("/plugins") || url.includes("/available-plugins"))
        return json({ items: [] });
      return json({ items: drafts });
    }));
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    expect(await screen.findByRole("heading", { name: "DruChi Commerce - Plugin Composition" })).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Delete Application" }));
    const dialog = await screen.findByRole("dialog", { name: "Delete Application" });
    await user.type(within(dialog).getByLabelText("Confirm application name"), "DruChi Commerce");
    await user.click(within(dialog).getByRole("button", { name: "Delete Application" }));
    expect(await screen.findByText("EAOS.Host could not read or write the authoring draft.")).toBeTruthy();
    expect(screen.getByRole("dialog", { name: "Delete Application" })).toBeTruthy();
    expect((screen.getByLabelText("Confirm application name") as HTMLInputElement).value).toBe("DruChi Commerce");
    expect(screen.getByRole("button", { name: /DruChi Commerce/ })).toBeTruthy();
  });

  it("separates a long plugin id from its requirement and version range", async () => {
    const pluginId = "sample-plugin-alpha-with-a-very-long-identifier-that-must-wrap";
    drafts = [savedDraft("druchi-commerce", "DruChi Commerce", [{ pluginId, requirement: "Mandatory", versionRange: "^1.0.0" }])];
    installFetch();
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    expect(await screen.findByRole("heading", { name: "Selected Plugins" })).toBeTruthy();
    const id = screen.getByText(pluginId);
    const requirement = screen.getByText("Mandatory");
    const range = screen.getByText("^1.0.0");
    expect(id.className).toContain("plugin-id");
    expect(requirement.className).toContain("plugin-requirement");
    expect(range.className).toContain("plugin-range");
    expect(id.parentElement?.textContent).toContain(`${pluginId} Mandatory`);
    expect(id.parentElement?.textContent).toContain("^1.0.0");
    expect(screen.getByRole("heading", { name: "Add Plugin" })).toBeTruthy();
  });

  it("keeps the dialog open when required application fields are rejected", async () => {
    const user = userEvent.setup();
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? "GET";
      if (method === "POST" && url.endsWith("/applications"))
        return json({ title: "Authoring rejected", detail: "The draft was not saved.", errors: [{ field: "applicationId", code: "Required", message: "Application id is required." }] }, 400);
      if (method === "GET" && (url.endsWith("/plugins") || url.includes("/available-plugins")))
        return json({ items: [] });
      return json({ items: [] });
    }));
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    await user.click(await screen.findByRole("button", { name: "New Application" }));
    await user.click(screen.getByRole("button", { name: "Create Application" }));
    expect(await screen.findByText("Application id is required.")).toBeTruthy();
    expect(screen.getByRole("dialog", { name: "New Application" })).toBeTruthy();
    expect((screen.getByLabelText("Version") as HTMLInputElement).value).toBe("1.0.0");
  });

  it("keeps the new application dialog open when the host rejects the definition", async () => {
    const user = userEvent.setup();
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? "GET";
      if (url.endsWith("/applications") && method === "POST")
        return json({ code: "AUTHORING_STORE_FAILED", title: "Authoring store failed", detail: "EAOS.Host could not write the application draft." }, 500);
      if ((url.endsWith("/plugins") || url.includes("/available-plugins")) && method === "GET")
        return json({ items: [] });
      if (url.endsWith("/applications") && method === "GET")
        return json({ items: [] });
      throw new Error(`Unexpected request ${method} ${url}`);
    }));
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    await screen.findByText("No application draft is saved on EAOS.Host. Create one here.");
    await user.click(screen.getByRole("button", { name: "New Application" }));
    await user.type(screen.getByLabelText("Application id"), "druchi-commerce");
    await user.type(screen.getByLabelText("Application name"), "DruChi Commerce");
    await user.click(screen.getByRole("button", { name: "Create Application" }));
    const diagnostics = await screen.findByRole("list", { name: "Authoring diagnostics" });
    expect(diagnostics.textContent).toContain("AUTHORING_STORE_FAILED");
    expect(screen.getByRole("dialog", { name: "New Application" })).toBeTruthy();
    expect((screen.getByLabelText("Application id") as HTMLInputElement).value).toBe("druchi-commerce");
    expect((screen.getByLabelText("Application name") as HTMLInputElement).value).toBe("DruChi Commerce");
    expect(screen.queryByText(/stored in this browser/)).toBeNull();
  });

  it("does not report a network failure as a missing browser draft", async () => {
    vi.stubGlobal("fetch", vi.fn(async () => {
      throw new TypeError("offline");
    }));
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    expect((await screen.findAllByText("EAOS.Host cannot be reached.")).length).toBeGreaterThan(0);
    expect(screen.queryByText(/No application draft is saved on EAOS.Host/)).toBeNull();
    expect(screen.queryByText(/stored in this browser/)).toBeNull();
  });

  it("does not treat an unreadable draft payload as an empty draft", async () => {
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url.endsWith("/plugins") || url.includes("/available-plugins"))
        return json({ items: [] });
      return json({ items: { applicationId: "not-a-list" } });
    }));
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    expect((await screen.findAllByText("EAOS.Host returned an application draft response that could not be read.")).length).toBeGreaterThan(0);
    expect(screen.queryByText(/No application draft is saved on EAOS.Host/)).toBeNull();
  });

  it("restores the selected application and its composition from the host after remounting", async () => {
    const user = userEvent.setup();
    drafts = [
      savedDraft("druchi-commerce", "DruChi Commerce", [{ pluginId: "sample-plugin-alpha", requirement: "Mandatory", versionRange: "^1.0.0" }]),
      savedDraft("druchi-academy", "DruChi Academy")
    ];
    plugins = [cataloguePlugin()];
    installFetch();
    const first = render(<App />);
    await user.click(screen.getByRole("button", { name: "PLATFORM" }));
    await user.click(screen.getByRole("button", { name: "Applications" }));
    await user.click(await workbenchChoice(/DruChi Commerce/));
    expect(sessionStorage.getItem(selectedApplicationStorageKey)).toBe("druchi-commerce");
    expect(localStorage.getItem("eaos.studio.platformAuthoring.v1")).toBeNull();
    first.unmount();

    render(<App />);
    await user.click(screen.getByRole("button", { name: "Plugins" }));
    expect(await screen.findByRole("heading", { name: "Plugin catalogue" })).toBeTruthy();
    expect(screen.queryByText(/Plugins loaded for/)).toBeNull();
    expect(screen.queryByText(/Mandatory · sample-plugin-alpha/)).toBeNull();
    expect(sessionStorage.getItem(selectedApplicationStorageKey)).toBe("druchi-commerce");
  });

  it("requests the configured host and restores drafts after the connection returns", async () => {
    let failures = 0;
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (failures < 2) {
        failures += 1;
        throw new TypeError("Failed to fetch");
      }
      if (url.endsWith("/plugins") || url.includes("/available-plugins"))
        return json({ items: [cataloguePlugin()] });
      return json({
        items: [
          savedDraft("druchi-academy", "DruChi Academy"),
          savedDraft("druchi-commerce", "DruChi Commerce")
        ]
      });
    }));
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" reconnectDelayMs={20} />);
    expect((await screen.findAllByText("EAOS.Host cannot be reached.")).length).toBeGreaterThan(0);
    expect(await screen.findByRole("button", { name: /DruChi Commerce/ })).toBeTruthy();
    expect(screen.getByRole("button", { name: /DruChi Academy/ })).toBeTruthy();
    expect(screen.queryByText("NETWORK_FAILURE")).toBeNull();
    const urls = vi.mocked(fetch).mock.calls.map(call => String(call[0]));
    expect(urls).toContain("http://host.test/api/v1/platform/authoring/applications");
    expect(urls.some(url => url.includes("/api/v1/platform/authoring/plugins") || url.includes("/available-plugins"))).toBe(true);
  });

  it("loads the Add Plugin catalogue from the application available-plugins route", async () => {
    drafts = [savedDraft("druchi-commerce", "DruChi Commerce")];
    plugins = [cataloguePlugin({ pluginId: "sample-plugin-iota", pluginCode: "sample-plugin-iota", name: "Sample Plugin Iota", supportedApplications: [{ applicationId: "commerce", versionRange: "^1.0.0" }] })];
    installFetch();
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    expect(await screen.findByRole("heading", { name: "DruChi Commerce - Plugin Composition" })).toBeTruthy();
    expect(await screen.findByRole("option", { name: "Sample Plugin Iota · sample-plugin-iota" })).toBeTruthy();
    expect(requests.some(item => item.method === "GET" && item.url === "http://host.test/api/v1/platform/authoring/applications/druchi-commerce/available-plugins")).toBe(true);
  });

  it("keeps a typed application when the host cannot be reached", async () => {
    const user = userEvent.setup();
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      const method = init?.method ?? "GET";
      if (method === "GET" && (url.endsWith("/plugins") || url.includes("/available-plugins")))
        return json({ items: [] });
      if (method === "GET" && url.endsWith("/applications"))
        return json({ items: [] });
      throw new TypeError("Failed to fetch");
    }));
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" reconnectDelayMs={60000} />);
    await screen.findByText("No application draft is saved on EAOS.Host. Create one here.");
    await user.click(screen.getByRole("button", { name: "New Application" }));
    await user.type(screen.getByLabelText("Application id"), "druchi-commerce");
    await user.type(screen.getByLabelText("Application name"), "DruChi Commerce");
    await user.click(screen.getByRole("button", { name: "Create Application" }));
    expect((await screen.findAllByText("EAOS.Host cannot be reached.")).length).toBeGreaterThan(0);
    expect((screen.getByLabelText("Application id") as HTMLInputElement).value).toBe("druchi-commerce");
    expect((screen.getByLabelText("Application name") as HTMLInputElement).value).toBe("DruChi Commerce");
  });

  it("classifies HTTP 404 and HTTP 500 separately from a network failure", async () => {
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url.endsWith("/plugins") || url.includes("/available-plugins"))
        return json({ items: [] });
      return json({ code: "APPLICATION_NOT_FOUND", title: "Application draft not found", detail: "No authoring draft is saved for this application id." }, 404);
    }));
    const missing = render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    expect(await screen.findByText("APPLICATION_NOT_FOUND")).toBeTruthy();
    expect(screen.getByText("EAOS.Host could not load the application draft.")).toBeTruthy();
    expect(screen.getByText("No authoring draft is saved for this application id.")).toBeTruthy();
    expect(screen.queryByText("EAOS.Host cannot be reached.")).toBeNull();
    missing.unmount();

    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url.includes("/available-plugins"))
        return new Response(null, { status: 404 });
      if (url.endsWith("/plugins"))
        return json({ items: [] });
      if (url.endsWith("/applications"))
        return json({ items: [savedDraft("druchi-commerce", "DruChi Commerce")] });
      return json(savedDraft("druchi-commerce", "DruChi Commerce"));
    }));
    const unmatched = render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    expect(await screen.findByText("EAOS.Host returned HTTP 404 and did not include an authoring problem document.")).toBeTruthy();
    expect(screen.getByText("Plugin composition catalogue could not be loaded.")).toBeTruthy();
    expect(screen.getByText("NOT_FOUND")).toBeTruthy();
    expect(screen.queryByText("EAOS.Host has no matching authoring resource.")).toBeNull();
    unmatched.unmount();

    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url.endsWith("/plugins"))
        return json({ code: "AUTHORING_STORE_FAILED", title: "Authoring store failed", detail: "EAOS.Host could not read or write the authoring draft." }, 500);
      return json({ items: [] });
    }));
    render(<PlatformWorkbench section="Plugins" hostUrl="http://host.test" />);
    expect(await screen.findByText("The plugin catalogue could not be loaded.")).toBeTruthy();
    expect(screen.queryByText("Plugin composition unavailable.")).toBeNull();
    expect(screen.queryByText(/Plugins loaded for/)).toBeNull();
    expect(screen.queryByText("NETWORK_FAILURE")).toBeNull();
  });

  it("treats an unreadable response body as invalid data", async () => {
    vi.stubGlobal("fetch", vi.fn(async () => new Response("not-json", { status: 200, headers: { "content-type": "application/json" } })));
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" />);
    expect((await screen.findAllByText("EAOS.Host returned an application draft response that could not be read.")).length).toBeGreaterThan(0);
    expect(screen.queryByText("NETWORK_FAILURE")).toBeNull();
  });

  it("shows loading, then a network failure, then loading again without the old failure", async () => {
    let mode: "wait" | "fail" | "hang" = "wait";
    let release = () => {};
    const gate = new Promise<void>(resolve => { release = resolve; });
    vi.stubGlobal("fetch", vi.fn(async () => {
      if (mode === "wait")
        await gate;
      if (mode !== "hang")
        throw new TypeError("offline");
      return new Promise(() => undefined);
    }));
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" reconnectDelayMs={400} />);
    expect(screen.getByText("Loading application draft...")).toBeTruthy();
    expect(screen.queryByText("NETWORK_FAILURE")).toBeNull();
    mode = "fail";
    release();
    expect((await screen.findAllByText("EAOS.Host cannot be reached.")).length).toBeGreaterThan(0);
    expect(screen.queryByText("Loading application draft...")).toBeNull();
    mode = "hang";
    expect(await screen.findByText("Loading application draft...")).toBeTruthy();
    expect(screen.queryByText("EAOS.Host cannot be reached.")).toBeNull();
    expect(screen.queryByText("NETWORK_FAILURE")).toBeNull();
  });

  it("shows the current network failure after another retry fails", async () => {
    let mode: "fail" | "hang" = "fail";
    const rejects: Array<(reason: unknown) => void> = [];
    vi.stubGlobal("fetch", vi.fn(async () => {
      if (mode === "hang")
        return new Promise((_resolve, reject) => { rejects.push(reject); });
      throw new TypeError("offline");
    }));
    render(<PlatformWorkbench section="Plugins" hostUrl="http://host.test" reconnectDelayMs={200} />);
    expect((await screen.findAllByText("EAOS.Host cannot be reached.")).length).toBeGreaterThan(0);
    mode = "hang";
    expect(await screen.findByText("Loading the plugin catalogue.")).toBeTruthy();
    expect(screen.queryByText("NETWORK_FAILURE")).toBeNull();
    expect(screen.queryByText("EAOS.Host cannot be reached.")).toBeNull();
    mode = "fail";
    rejects.splice(0).forEach(reject => reject(new TypeError("offline")));
    expect((await screen.findAllByText("EAOS.Host cannot be reached.")).length).toBeGreaterThan(0);
    expect(screen.queryByText("Loading application context.")).toBeNull();
  });

  it("keeps a loaded draft when a later refresh cannot reach the host", async () => {
    let applicationReads = 0;
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url.endsWith("/plugins") || url.includes("/available-plugins"))
        return json({ items: [] });
      applicationReads += 1;
      if (applicationReads === 1)
        return json({ items: [savedDraft("druchi-commerce", "DruChi Commerce")] });
      throw new TypeError("offline");
    }));
    render(<PlatformWorkbench section="Applications" hostUrl="http://host.test" reconnectDelayMs={60000} />);
    expect(await screen.findByRole("button", { name: /DruChi Commerce/ })).toBeTruthy();
    expect((await screen.findAllByText("EAOS.Host cannot be reached.")).length).toBeGreaterThan(0);
    expect(screen.getByRole("button", { name: /DruChi Commerce/ })).toBeTruthy();
    expect(screen.queryByText("Loading application draft...")).toBeNull();
    expect(screen.queryByText("No application draft is saved on EAOS.Host. Create one here.")).toBeNull();
  });

  it("loads models from the catalogue API and shows the owning application", async () => {
    const calls: string[] = [];
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      calls.push(url);
      if (url.endsWith("/api/v1/platform/catalogue/plugins"))
        return json({
          items: [{
            pluginId: "sample-plugin-alpha",
            name: "Sample Plugin Alpha",
            description: "Products",
            publisher: "DruChi",
            version: "1.0.0",
            applications: ["commerce"],
            ownershipNote: "Catalogue owns product records."
          }]
        });
      if (url.endsWith("/api/v1/platform/catalogue/plugins/sample-plugin-alpha/models"))
        return json({
          items: [{
            definitionId: "sample-plugin-alpha.product",
            entityId: "sample-plugin-alpha.product",
            name: "Catalogue product",
            description: "Persisted product",
            pluginId: "sample-plugin-alpha",
            namespace: "sample-plugin-alpha",
            schemaVersion: "1",
            definitionVersion: "1",
            fields: [{ declarationId: "sku", fieldId: "sku", displayLabel: "SKU", dataType: "Text", required: true, nullable: false, financial: false }]
          }]
        });
      return json({ title: "Unexpected", detail: "Unexpected request" }, 500);
    }));
    render(<PlatformWorkbench section="Models" hostUrl="http://host.test" />);
    expect(await screen.findByText("Catalogue product")).toBeTruthy();
    expect(screen.getAllByText("sample-plugin-alpha.product").length).toBeGreaterThan(0);
    expect(screen.getByText("Applications: commerce")).toBeTruthy();
    expect(screen.getByText("Catalogue owns product records.")).toBeTruthy();
    expect(calls.some(url => url.endsWith("/api/v1/platform/catalogue/plugins/sample-plugin-alpha/models"))).toBe(true);
    expect(calls.some(url => url.includes("/authoring/plugins/") && url.includes("/entities"))).toBe(false);
  });

  it("shows a model load error without a stand-in entity", async () => {
    vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url.endsWith("/api/v1/platform/catalogue/plugins"))
        return json({
          items: [{ pluginId: "sample-plugin-alpha", name: "Sample Plugin Alpha", description: "", publisher: "DruChi", version: "1.0.0", applications: ["commerce"] }]
        });
      if (url.includes("/models"))
        return json({ title: "Catalogue models rejected", detail: "The model catalogue could not be read." }, 500);
      return json({ title: "Unexpected", detail: "Unexpected request" }, 500);
    }));
    render(<PlatformWorkbench section="Models" hostUrl="http://host.test" />);
    expect(await screen.findByText("The entities for this plugin could not be loaded.")).toBeTruthy();
    expect(screen.queryByText("Catalogue product")).toBeNull();
    expect(screen.queryByText("sample-plugin-alpha.product")).toBeNull();
    expect(screen.queryByText("This plugin does not own any entities.")).toBeNull();
  });
});

function installFetch(entityResponse?: () => Response) {
  vi.stubGlobal("fetch", vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
    const url = String(input);
    const method = init?.method ?? "GET";
    const body = init?.body ? JSON.parse(String(init.body)) as unknown : undefined;
    requests.push({ url, method, body });
    if (url.includes("/api/v1/app-configurations"))
      return json({ items: [], ownerScopes: [], page: 1, pageSize: 25, totalCount: 0 });
    const entityRoute = url.match(/\/plugins\/([^/]+)\/(?:entities|models)(?:\/([^/?]+))?$/);
    if (entityRoute && method === "GET")
      return json({ items: entities.get(decodeURIComponent(entityRoute[1])) ?? [] });
    if (entityRoute && method === "PUT") {
      const override = entityPutOverrides.shift();
      if (override === "network")
        throw new TypeError("Failed to fetch");
      if (override === "missing")
        return new Response(null, { status: 404 });
      if (override === "rejected")
        return json({ title: "Authoring rejected", detail: "The entity was not saved.", errors: [{ field: "fields[0].fieldId", code: "InvalidIdentifier", message: "Field name must be a stable identifier." }] }, 400);
      if (override === "conflict")
        return json({ code: "ENTITY_CONFLICT", title: "Entity conflict", detail: "The entity id is already saved." }, 409);
      if (override === "server")
        return json({ code: "SERVER_ERROR", title: "Server error", detail: "The entity store could not be written." }, 500);
      const pluginId = decodeURIComponent(entityRoute[1]);
      const payload = body as { entityId: string; definitionId: string; name?: string; description?: string; schemaVersion?: string; definitionVersion?: string; fields: Array<Record<string, unknown>> };
      const saved = {
        definitionId: payload.definitionId,
        entityId: payload.entityId,
        name: payload.name ?? "",
        description: payload.description ?? "",
        pluginId,
        namespace: pluginId,
        schemaVersion: payload.schemaVersion ?? "1.0.0",
        definitionVersion: payload.definitionVersion ?? "1.0.0",
        fields: payload.fields
      };
      const current = entities.get(pluginId) ?? [];
      entities.set(pluginId, [...current.filter(item => item.entityId !== payload.entityId), saved]);
      return json({ items: entities.get(pluginId) });
    }
    if (entityRoute && method === "DELETE") {
      const pluginId = decodeURIComponent(entityRoute[1]);
      const entityId = decodeURIComponent(entityRoute[2] ?? "");
      entities.set(pluginId, (entities.get(pluginId) ?? []).filter(item => item.entityId !== entityId));
      return new Response(null, { status: 204 });
    }
    if (url.includes("/available-plugins") && method === "GET") {
      const applicationId = decodeURIComponent(url.split("/applications/")[1]?.split("/")[0] ?? "");
      const draft = drafts.find(item => item.applicationId === applicationId);
      const composed = new Set(((draft?.plugins as Array<{ pluginId: string }> | undefined) ?? []).map(item => item.pluginId));
      return json({ items: plugins.filter(plugin => !composed.has(String(plugin.pluginId))) });
    }
    if (url.endsWith("/plugins") && method === "GET")
      return json({ items: plugins });
    if (url.endsWith("/plugins") && method === "POST") {
      const plugin = cataloguePlugin(body as Record<string, unknown>);
      plugins = [...plugins, plugin];
      return json(plugin, 201);
    }
    if (method === "GET" && /\/plugins\/[^/]+$/.test(url))
      return json(plugins.find(plugin => url.endsWith(`/plugins/${plugin.pluginId}`)) ?? plugins[0]);
    if (method === "PUT" && /\/plugins\/[^/]+$/.test(url)) {
      const plugin = cataloguePlugin(body as Record<string, unknown>);
      plugins = plugins.map(item => item.pluginId === plugin.pluginId ? plugin : item);
      return json(plugin);
    }
    if (method === "DELETE" && /\/plugins\/[^/]+$/.test(url)) {
      if (blockDelete)
        return json({ code: "PLUGIN_IN_USE", title: "Plugin catalogue rejected", detail: "The catalogue was not changed.", errors: [{ field: "applications/druchi-academy", code: "PLUGIN_IN_USE", message: "Application druchi-academy composes this plugin." }] }, 400);
      plugins = plugins.filter(plugin => !url.endsWith(`/plugins/${plugin.pluginId}`));
      return new Response(null, { status: 204 });
    }
    if (url.endsWith("/applications") && method === "GET")
      return json({ items: drafts });
    if (url.endsWith("/applications") && method === "POST") {
      const draft = { ...(body as object), lifecycle: "Draft", revision: 1, status: "Active", plugins: [], entities: [] };
      drafts = [...drafts, draft];
      return json(draft, 201);
    }
    if (method === "PUT" && /\/applications\/[^/]+$/.test(url)) {
      const applicationId = decodeURIComponent(url.split("/applications/")[1] ?? "");
      const payload = body as Record<string, string>;
      if (payload.applicationId && payload.applicationId !== applicationId)
        return json({ title: "Authoring rejected", detail: "The draft was not saved.", errors: [{ field: "applicationId", code: "InvalidCombination", message: "Application id is the draft key and cannot be changed." }] }, 400);
      const current = drafts.find(item => item.applicationId === applicationId);
      if (!current)
        return json({ code: "APPLICATION_NOT_FOUND", title: "Application draft not found", detail: "No authoring draft is saved for this application id." }, 404);
      if (drafts.some(item => item.applicationId !== applicationId && item.applicationCode === payload.applicationCode))
        return json({ title: "Authoring rejected", detail: "The draft was not saved.", errors: [{ field: "applicationCode", code: "InvalidCombination", message: "An application code cannot be declared for a different application id." }] }, 400);
      const next = { ...current, ...payload, applicationId, revision: Number(current.revision ?? 1) + 1 };
      drafts = drafts.map(item => item.applicationId === applicationId ? next : item);
      return json(next);
    }
    if (method === "DELETE" && /\/applications\/[^/]+$/.test(url)) {
      const applicationId = decodeURIComponent(url.split("/applications/")[1] ?? "");
      if (!drafts.some(item => item.applicationId === applicationId))
        return json({ code: "APPLICATION_NOT_FOUND", title: "Application draft not found", detail: "No authoring draft is saved for this application id." }, 404);
      drafts = drafts.filter(item => item.applicationId !== applicationId);
      return new Response(null, { status: 204 });
    }
    if (url.includes("/composition") && method === "PUT") {
      const applicationId = url.split("/applications/")[1]?.split("/")[0];
      const items = (body as { items: unknown[] }).items;
      drafts = drafts.map(draft => draft.applicationId === applicationId ? { ...draft, revision: Number(draft.revision ?? 1) + 1, plugins: items } : draft);
      return json(drafts.find(draft => draft.applicationId === applicationId));
    }
    if (url.endsWith("/entities") && method === "POST") {
      if (entityResponse)
        return entityResponse();
      const payload = body as { entityId: string; definitionId: string; name?: string; description?: string; pluginId: string; fields: Array<Record<string, unknown>> };
      const applicationId = url.split("/applications/")[1]?.split("/")[0];
      drafts = drafts.map(draft => draft.applicationId === applicationId ? {
        ...draft,
        revision: Number(draft.revision ?? 1) + 1,
        entities: [{
          definitionId: payload.definitionId,
          entityId: payload.entityId,
          name: payload.name ?? "",
          description: payload.description ?? "",
          pluginId: payload.pluginId,
          namespace: payload.pluginId,
          schemaVersion: "1.0.0",
          definitionVersion: "1.0.0",
          fields: payload.fields
        }]
      } : draft);
      return json(drafts.find(draft => draft.applicationId === applicationId));
    }
    if (url.endsWith("/preview")) {
      const applicationId = url.split("/applications/")[1]?.split("/")[0];
      const draft = drafts.find(item => item.applicationId === applicationId) ?? drafts[0];
      const composed = (draft?.plugins as Array<{ pluginId: string }> | undefined) ?? [];
      const owned = composed.flatMap(plugin => entities.get(plugin.pluginId) ?? []);
      return json({
        label: "Design-time preview",
        metadataExecution: false,
        notice: "This preview shows the saved application, plugin, entity, and field structure. It does not execute calculations or business transactions.",
        definition: { ...draft, entities: owned }
      });
    }
    throw new Error(`Unexpected request ${method} ${url}`);
  }));
}

function cataloguePlugin(source?: Record<string, unknown>) {
  return {
    revision: 1,
    savedAtUtc: "2026-12-03T17:15:00Z",
    status: "Active",
    pluginId: "sample-plugin-alpha",
    pluginCode: "catalogue",
    name: "Sample Plugin Alpha",
    description: "Sample plugin",
    publisherId: "druchi",
    version: "1.0.0",
    contractCompatibility: "^1.0.0",
    schemaCompatibility: "^1.0.0",
    supportedApplications: [{ applicationId: "druchi-commerce", versionRange: "^1.0.0" }],
    dependencies: [],
    declaredCapabilities: [],
    requiredCapabilities: [],
    databaseRequirements: [],
    ...source
  };
}

function savedDraft(applicationId: string, name: string, composed: Array<Record<string, unknown>> = []) {
  return {
    lifecycle: "Draft",
    revision: 1,
    applicationId,
    applicationCode: applicationId.replace("druchi-", ""),
    name,
    description: "",
    version: "1.0.0",
    status: "Active",
    metadataNamespace: applicationId,
    plugins: composed,
    entities: []
  };
}
