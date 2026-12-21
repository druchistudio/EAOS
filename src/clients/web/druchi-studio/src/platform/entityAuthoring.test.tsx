import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { ModelsWorkspace } from "./EntityAuthoring";
import type { AuthoringEntity, CataloguePlugin, DefineEntityInput } from "./platformAuthoringApi";

const plugin: CataloguePlugin = {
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
  pluginId: "sample-plugin-alpha",
  namespace: "sample-plugin-alpha",
  schemaVersion: "1.0.0",
  definitionVersion: "1.2.0",
  fields: [{
    declarationId: "product-name",
    fieldId: "name",
    displayLabel: "Name",
    dataType: "Text",
    required: true,
    nullable: false,
    financial: false,
    calculated: false,
    readOnly: false
  }]
};

function renderModels(entities: AuthoringEntity[], onSave: (input: DefineEntityInput) => Promise<boolean> = async () => false) {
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

describe("entity and metadata authoring", () => {
  it("keeps identity stable, edits metadata in the parent form, and discards a cancelled form", async () => {
    const user = userEvent.setup();
    const saved: DefineEntityInput[] = [];
    renderModels([product], async input => {
      saved.push(input);
      return false;
    });
    await user.click(await screen.findByRole("button", { name: "Edit product" }));
    const dialog = await screen.findByRole("tabpanel", { name: "Edit product" });
    const name = within(dialog).getByLabelText("Entity name") as HTMLInputElement;
    const code = within(dialog).getByLabelText("Entity code") as HTMLInputElement;
    const definition = within(dialog).getByLabelText("Definition id") as HTMLInputElement;
    expect(code.disabled).toBe(true);
    expect(definition.disabled).toBe(true);
    expect((within(dialog).getByLabelText("Entity namespace") as HTMLInputElement).value).toBe("sample-plugin-alpha");
    expect((within(dialog).getByLabelText("Entity namespace") as HTMLInputElement).disabled).toBe(true);
    expect((within(dialog).getByLabelText("Definition version") as HTMLInputElement).value).toBe("1.2.0");

    await user.clear(name);
    await user.type(name, "Renamed product");
    expect(code.value).toBe("product");
    expect(definition.value).toBe("product-definition");
    const preview = within(dialog).getByRole("region", { name: "Entity design preview" });
    expect(within(preview).getByRole("heading", { name: "Renamed product" })).toBeTruthy();
    expect(within(preview).getByText("Sellable item")).toBeTruthy();
    expect(within(preview).getByRole("cell", { name: "Name" })).toBeTruthy();
    expect(within(preview).getByRole("cell", { name: "Required" })).toBeTruthy();
    expect(within(preview).getByText(/not Metadata Engine execution/)).toBeTruthy();

    const schema = within(dialog).getByLabelText("Schema version") as HTMLInputElement;
    await user.clear(schema);
    await user.type(schema, "1.1.0");
    await user.click(screen.getByRole("button", { name: "Save" }));
    expect(saved).toHaveLength(1);
    expect(saved[0]?.name).toBe("Renamed product");
    expect(saved[0]?.entityId).toBe("product");
    expect(saved[0]?.definitionId).toBe("product-definition");
    expect(saved[0]?.schemaVersion).toBe("1.1.0");
    expect(saved[0]?.definitionVersion).toBe("1.2.0");
    expect(saved[0]?.namespace).toBeUndefined();
    expect(screen.getByRole("tabpanel", { name: "Edit product" })).toBeTruthy();
    expect(screen.queryByRole("dialog", { name: "Edit Entity" })).toBeNull();

    await user.click(screen.getByRole("button", { name: "Cancel" }));
    await user.click(await screen.findByRole("button", { name: "Discard" }));
    expect(screen.queryByRole("tabpanel", { name: "Edit product" })).toBeNull();
    await user.click(screen.getByRole("button", { name: "Edit product" }));
    const reopened = await screen.findByRole("tabpanel", { name: "Edit product" });
    expect((within(reopened).getByLabelText("Entity name") as HTMLInputElement).value).toBe("Product");
    expect((within(reopened).getByLabelText("Schema version") as HTMLInputElement).value).toBe("1.0.0");
    expect((within(reopened).getByLabelText("Entity code") as HTMLInputElement).value).toBe("product");
  });

  it("shows data-type metadata, keeps a cancelled field popup local, and previews the unsaved field", async () => {
    const user = userEvent.setup();
    renderModels([]);
    await user.click(await screen.findByRole("button", { name: "New Entity" }));
    const entityDialog = await screen.findByRole("tabpanel", { name: "New Entity" });
    expect(within(entityDialog).getByRole("heading", { name: "Entity Properties" })).toBeTruthy();
    expect(within(entityDialog).getByRole("heading", { name: "Entity Metadata" })).toBeTruthy();
    expect(within(entityDialog).getByRole("heading", { name: "Advanced Metadata" })).toBeTruthy();
    expect((within(entityDialog).getByLabelText("Entity namespace") as HTMLInputElement).value).toBe("sample-plugin-alpha");

    await user.click(within(entityDialog).getByRole("button", { name: "Add Field" }));
    let fieldDialog = await screen.findByRole("dialog", { name: "Add Field" });
    await user.selectOptions(within(fieldDialog).getByLabelText("Data type"), "Boolean");
    expect(within(fieldDialog).queryByLabelText("Precision")).toBeNull();
    expect(within(fieldDialog).queryByRole("checkbox", { name: "Financial" })).toBeNull();
    expect(within(fieldDialog).getByText(/true or false/)).toBeTruthy();
    await user.selectOptions(within(fieldDialog).getByLabelText("Data type"), "Date");
    expect(within(fieldDialog).getByText(/YYYY-MM-DD/)).toBeTruthy();
    expect(within(fieldDialog).queryByLabelText("Precision")).toBeNull();
    await user.selectOptions(within(fieldDialog).getByLabelText("Data type"), "Decimal");
    expect((within(fieldDialog).getByLabelText("Precision") as HTMLInputElement).value).toBe("38");
    expect((within(fieldDialog).getByLabelText("Scale") as HTMLInputElement).value).toBe("6");
    expect(within(fieldDialog).getByLabelText("Rounding policy")).toBeTruthy();
    expect(within(fieldDialog).getByRole("checkbox", { name: "Financial" })).toBeTruthy();
    await user.type(within(fieldDialog).getByLabelText("Display label"), "Price draft");
    await user.click(within(fieldDialog).getByRole("button", { name: "Cancel" }));
    expect(screen.queryByRole("dialog", { name: "Add Field" })).toBeNull();
    expect(within(entityDialog).getByText("No fields in the current form.")).toBeTruthy();

    await user.click(within(entityDialog).getByRole("button", { name: "Add Field" }));
    fieldDialog = await screen.findByRole("dialog", { name: "Add Field" });
    await user.type(within(fieldDialog).getByLabelText("Field name"), "price");
    await user.type(within(fieldDialog).getByLabelText("Declaration id"), "product-price");
    await user.type(within(fieldDialog).getByLabelText("Display label"), "Price");
    await user.selectOptions(within(fieldDialog).getByLabelText("Data type"), "Decimal");
    await user.clear(within(fieldDialog).getByLabelText("Precision"));
    await user.type(within(fieldDialog).getByLabelText("Precision"), "18");
    await user.click(within(fieldDialog).getByRole("checkbox", { name: "Financial" }));
    await user.click(within(fieldDialog).getByRole("button", { name: "Save Field" }));
    const preview = within(entityDialog).getByRole("region", { name: "Entity design preview" });
    expect(within(preview).getByRole("cell", { name: "Price" })).toBeTruthy();
    expect(within(preview).getByRole("cell", { name: "Decimal" })).toBeTruthy();
    expect(within(preview).getByRole("cell", { name: "Required" })).toBeTruthy();
  });
});
