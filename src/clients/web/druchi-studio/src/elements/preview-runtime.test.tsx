import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeAll, describe, expect, it } from "vitest";
import DruChiElementsLibrary from "./DruChiElementsLibrary";
import { ELEMENT_CATALOGUE, ELEMENT_CATALOGUE_COUNTS } from "./catalogue/element-catalogue";

function selectComponent(id: string): void {
  const item = ELEMENT_CATALOGUE.find((entry) => entry.id === id);
  if (!item) throw new Error(`Unknown catalogue entry: ${id}`);
  const card = Array.from(document.querySelectorAll<HTMLButtonElement>(".de-component-card"))
    .find((candidate) => candidate.textContent?.includes(item.name));
  if (!card) throw new Error(`Catalogue card not found: ${item.name}`);
  fireEvent.click(card);
}

beforeAll(() => {
  if (typeof HTMLDialogElement === "undefined") return;
  if (typeof HTMLDialogElement.prototype.showModal !== "function") {
    HTMLDialogElement.prototype.showModal = function showModal() { this.open = true; };
  }
  if (typeof HTMLDialogElement.prototype.close !== "function") {
    HTMLDialogElement.prototype.close = function close() {
      this.open = false;
      this.dispatchEvent(new Event("close"));
    };
  }
});

describe("DruChi Elements Library preview runtime", () => {
  it("keeps the canonical catalogue counts and renders every catalogue preview", () => {
    expect(ELEMENT_CATALOGUE_COUNTS.total).toBe(37);
    expect(ELEMENT_CATALOGUE_COUNTS.publicExports).toBe(30);
    expect(new Set(ELEMENT_CATALOGUE.map((item) => item.id)).size).toBe(ELEMENT_CATALOGUE.length);

    render(<DruChiElementsLibrary />);

    for (const item of ELEMENT_CATALOGUE) {
      selectComponent(item.id);
      expect(document.querySelector(".de-inspector-head strong")?.textContent).toBe(item.name);
      const preview = document.querySelector(".de-preview-component");
      expect(preview?.textContent?.trim().length).toBeGreaterThan(0);
    }
  });

  it("applies the selected light or dark token set to the component preview", () => {
    render(<DruChiElementsLibrary />);
    const preview = document.querySelector(".de-preview-component");
    expect(preview).toBeTruthy();
    expect(getComputedStyle(preview as HTMLElement).getPropertyValue("--color-background").trim()).toBe("#ffffff");

    fireEvent.click(screen.getByRole("button", { name: "Dark" }));
    expect(getComputedStyle(preview as HTMLElement).getPropertyValue("--color-background").trim()).toBe("#111d2e");

    fireEvent.click(screen.getByRole("button", { name: "Light" }));
    expect(getComputedStyle(preview as HTMLElement).getPropertyValue("--color-background").trim()).toBe("#ffffff");
  });

  it("keeps text, selection and toggle previews interactive", async () => {
    const user = userEvent.setup();
    render(<DruChiElementsLibrary />);

    selectComponent("input");
    const workspaceName = screen.getByLabelText("Workspace name");
    await user.clear(workspaceName);
    await user.type(workspaceName, "New workspace");
    expect(screen.getByText("Value: New workspace")).toBeTruthy();

    selectComponent("checkbox");
    await user.click(screen.getByLabelText("Enable notifications"));
    expect(screen.getByText("Notifications disabled")).toBeTruthy();

    selectComponent("switch");
    const stockAlerts = screen.getByRole("switch", { name: /Automatic stock alerts/ });
    await user.click(stockAlerts);
    expect(screen.getByText("Off")).toBeTruthy();

    selectComponent("select");
    await user.selectOptions(screen.getByLabelText("Subscription plan"), "enterprise");
    expect(screen.getByText("Selected: enterprise")).toBeTruthy();

    selectComponent("lookup");
    await user.click(screen.getByRole("combobox"));
    await user.click(screen.getByRole("option", { name: "Pen blue" }));
    expect(screen.getByText("Selected ID: starter")).toBeTruthy();
  });

  it("exercises dialog, alert dialog, tabs, accordion and dropdown menu interactions", async () => {
    const user = userEvent.setup();
    render(<DruChiElementsLibrary />);

    selectComponent("dialog");
    await user.click(screen.getByRole("button", { name: "Open dialog" }));
    expect(screen.getByRole("dialog")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Close" }));
    expect(screen.queryByRole("dialog")).toBeNull();

    selectComponent("alert-dialog");
    await user.click(screen.getByRole("button", { name: "Open confirmation" }));
    expect(screen.getByRole("alertdialog")).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Confirm" }));
    expect(screen.queryByRole("alertdialog")).toBeNull();

    selectComponent("tabs");
    await user.click(screen.getByRole("tab", { name: "Activity" }));
    expect(screen.getByText("Recent changes and events.")).toBeTruthy();

    selectComponent("accordion");
    const disclosure = screen.getByRole("button", { name: "What is DruChi Elements?" });
    expect(screen.getByText(/A governed library of reusable interface components/)).toBeTruthy();
    await user.click(disclosure);
    expect(screen.queryByRole("region", { name: "What is DruChi Elements?" })).toBeNull();

    selectComponent("dropdown-menu");
    await user.click(screen.getByRole("button", { name: /More actions/ }));
    await user.click(screen.getByRole("menuitem", { name: "Edit" }));
    expect(screen.getByText("Edit selected")).toBeTruthy();
  });

  it("keeps composite form previews focused and field arrays editable", async () => {
    const user = userEvent.setup();
    render(<DruChiElementsLibrary />);

    selectComponent("field-array");
    expect(screen.getByRole("heading", { name: "Field array" })).toBeTruthy();
    expect(screen.getByRole("textbox", { name: "Person 1" })).toBeTruthy();
    await user.click(screen.getByRole("button", { name: "Add person" }));
    expect(screen.getByRole("textbox", { name: "Person 3" })).toBeTruthy();

    selectComponent("form-wizard");
    expect(screen.getByRole("heading", { name: "Wizard" })).toBeTruthy();
    expect(screen.getByLabelText("Account email")).toBeTruthy();

    selectComponent("date-range-picker");
    expect(screen.getByRole("heading", { name: "Dates" })).toBeTruthy();
    expect(screen.getByLabelText("Arrival")).toBeTruthy();
    expect(screen.getByLabelText("Departure")).toBeTruthy();

    selectComponent("file-upload");
    expect(screen.getByRole("heading", { name: "Files" })).toBeTruthy();
    expect(screen.getByLabelText("Attachment")).toBeTruthy();
  });

  it("supports keyboard focus on catalogue cards and retains accessible control names", async () => {
    const user = userEvent.setup();
    render(<DruChiElementsLibrary />);
    const firstCard = document.querySelector<HTMLButtonElement>(".de-component-card");
    expect(firstCard).toBeTruthy();
    firstCard?.focus();
    expect(document.activeElement).toBe(firstCard);
    expect(firstCard?.getAttribute("type")).toBe("button");

    selectComponent("tooltip");
    const trigger = screen.getByRole("button", { name: "Hover or focus for help" });
    trigger.focus();
    expect(document.activeElement).toBe(trigger);
  });
});
